using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Hideout;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Utils;

namespace HideoutTimeTweaker.Server
{
    public record ModMetadata : IModMetadata
    {
        public string ModGuid { get; init; } = "com.hideouttimetweaker.server";
        public string Name { get; init; } = "HideoutTimeTweaker";
        public string Author { get; init; } = "you";
        public List<string>? Contributors { get; init; }
        public SemanticVersioning.Version Version { get; init; } = new("1.1.0");
        public SemanticVersioning.Range SptVersion { get; init; } = new("~5.0.0");
        public List<string>? Incompatibilities { get; init; }
        public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
        public string? Url { get; init; }
        public string License { get; init; } = "MIT";
        public bool HasPrepatcher { get; init; } = false;
    }

    public record SettingsRequest : IRequestData
    {
        [JsonPropertyName("instant")]
        public bool Instant { get; set; }

        [JsonPropertyName("multiplier")]
        public double Multiplier { get; set; }
    }

    [Injectable(InjectionType.Singleton)]
    public class ConstructionTimeService(
        HideoutTable hideoutTable,
        ProfileHelper profileHelper,
        SaveServer saveServer,
        TimeUtil timeUtil,
        ModHelper modHelper,
        ISptLogger<ConstructionTimeService> logger)
    {
        // A factor of 0 means instant
        private const double Instant = 0;

        private readonly SemaphoreSlim _gate = new(1, 1);

        // Original values, so that repeated changes never stack
        private readonly Dictionary<Stage, double> _originals = new(ReferenceEqualityComparer.Instance);

        public async ValueTask<bool> ApplyAsync(SettingsRequest request, MongoId sessionId, CancellationToken cancellationToken)
        {
            var multiplier = request.Multiplier;
            if (!request.Instant && (!double.IsFinite(multiplier) || multiplier < 0.01 || multiplier > 2))
            {
                logger.Warning($"[HideoutTimeTweaker] Ignored invalid multiplier {multiplier}");
                return false;
            }

            var factor = request.Instant ? Instant : multiplier;

            await _gate.WaitAsync(cancellationToken);
            try
            {
                ApplyToDatabase(factor);
                await RetimeRunningUpgradesAsync(factor, sessionId, cancellationToken);
            }
            finally
            {
                _gate.Release();
            }

            logger.Info($"[HideoutTimeTweaker] Construction time: {(request.Instant ? "instant" : $"{multiplier:0.##}x")}");
            return true;
        }

        private static double Duration(double original, double factor) =>
            factor == Instant ? 1 : Math.Max(1, Math.Round(original * factor));

        private double Original(Stage stage) =>
            _originals.TryGetValue(stage, out var original) ? original : stage.ConstructionTime;

        private void ApplyToDatabase(double factor)
        {
            foreach (var area in hideoutTable.Areas)
            {
                if (area.Stages is null)
                    continue;

                foreach (var stage in area.Stages.Values)
                {
                    // Leave self-building stages (defective wall etc.) and instant stages alone
                    if (stage.AutoUpgrade || stage.ConstructionTime <= 0)
                        continue;

                    var original = Original(stage);
                    _originals[stage] = original;
                    stage.ConstructionTime = Duration(original, factor);
                }
            }
        }

        // Rescales the time left, so the progress already made is kept
        private async ValueTask RetimeRunningUpgradesAsync(double factor, MongoId sessionId, CancellationToken cancellationToken)
        {
            // The factor each profile's running upgrades were last timed with, kept across restarts
            var statePath = Path.Combine(
                modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly()), "state.json");

            var state = File.Exists(statePath)
                ? JsonSerializer.Deserialize<Dictionary<string, double>>(await File.ReadAllTextAsync(statePath, cancellationToken)) ?? new()
                : new Dictionary<string, double>();

            var key = sessionId.ToString();
            var previous = state.TryGetValue(key, out var saved) ? saved : 1;
            if (previous == factor)
                return;

            // Anything timed as instant is already as good as finished, so it is not stretched out again
            if (previous == Instant)
            {
                state[key] = factor;
                await File.WriteAllTextAsync(statePath, JsonSerializer.Serialize(state), cancellationToken);
                return;
            }

            var now = timeUtil.GetTimeStamp();
            var changed = 0;

            foreach (var area in profileHelper.GetPmcProfile(sessionId)?.Hideout?.Areas ?? [])
            {
                if (area.Constructing != true || area.CompleteTime is null || area.CompleteTime <= now)
                    continue;

                Stage? stage = null;
                foreach (var dbArea in hideoutTable.Areas)
                {
                    if (dbArea.Type == area.Type)
                    {
                        dbArea.Stages?.TryGetValue((area.Level + 1).ToString()!, out stage);
                        break;
                    }
                }

                if (stage is null || stage.AutoUpgrade || Original(stage) <= 0)
                    continue;

                var left = area.CompleteTime.Value - now;
                var newLeft = factor == Instant
                    ? 1
                    : Math.Max(1, Math.Round(left * Duration(Original(stage), factor) / Duration(Original(stage), previous)));

                area.CompleteTime = (int)(now + newLeft);
                changed++;
            }

            if (changed > 0)
            {
                await saveServer.SaveProfileAsync(sessionId, cancellationToken);
                logger.Info($"[HideoutTimeTweaker] Adjusted {changed} running upgrade(s)");
            }

            state[key] = factor;
            await File.WriteAllTextAsync(statePath, JsonSerializer.Serialize(state), cancellationToken);
        }
    }

    [Injectable(TypePriority = OnLoadOrder.Routers + 1)]
    public class TweakerRouter(JsonUtil jsonUtil, ConstructionTimeService service)
        : StaticRouter(jsonUtil, new RouteAction[]
        {
            new RouteAction<SettingsRequest>(
                "/hideout-time-tweaker/set",
                async (url, info, sessionId, output, cancellationToken) =>
                    await service.ApplyAsync(info, sessionId, cancellationToken)
                        ? "{\"result\":\"ok\"}"
                        : "{\"result\":\"invalid\"}")
        });
}
