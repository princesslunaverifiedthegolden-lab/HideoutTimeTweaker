using System;
using System.Text.Json;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using SPTushonka.Common.Http;
using UnityEngine;

namespace HideoutTimeTweaker.Client
{
    // ConfigurationManager finds this class by its name and reads these fields
    internal sealed class ConfigurationManagerAttributes
    {
        public int? Order;
        public bool? HideDefaultButton;
        public Action<ConfigEntryBase> CustomDrawer;
    }

    [BepInPlugin("com.hideouttimetweaker.client", "Hideout Time Tweaker", "1.1.0")]
    [BepInDependency("com.sptushonka.core")]
    public sealed class Plugin : BasePlugin
    {
        private ConfigEntry<bool> _instant;
        private ConfigEntry<float> _multiplier;

        public override void Load()
        {
            _instant = Config.Bind(
                "General",
                "Instant construction",
                false,
                new ConfigDescription(
                    "Upgrades take 1 second and the multiplier is locked. RESTART THE GAME to apply.",
                    null,
                    new ConfigurationManagerAttributes { Order = 2 }));

            _multiplier = Config.Bind(
                "General",
                "Construction time multiplier",
                1.0f,
                new ConfigDescription(
                    "1 = normal, 0.5 = half, 2 = double. RESTART THE GAME to apply a change.",
                    new AcceptableValueRange<float>(0.01f, 2f),
                    new ConfigurationManagerAttributes
                    {
                        Order = 1,
                        HideDefaultButton = true,
                        CustomDrawer = DrawMultiplier
                    }));

            // Sent only at startup, before the game downloads the hideout and profile data,
            // so the times shown in game always match the times the server uses.
            try
            {
                var body = JsonSerializer.Serialize(new { instant = _instant.Value, multiplier = _multiplier.Value });
                var reply = RequestHandler.PostJson("/hideout-time-tweaker/set", body);

                if (reply != null && reply.Contains("\"ok\""))
                    Log.LogInfo($"Applied: instant={_instant.Value}, multiplier={_multiplier.Value}");
                else
                    Log.LogError($"Server did not accept the settings. Is the server mod 1.1.0 installed? Reply: {reply}");
            }
            catch (Exception e)
            {
                Log.LogError($"Could not send the settings to the server: {e}");
            }
        }

        // Draws the slider ourselves so it can be greyed out while instant is on
        private void DrawMultiplier(ConfigEntryBase entry)
        {
            var wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && !_instant.Value;

            var current = _multiplier.Value;
            var next = GUILayout.HorizontalSlider(current, 0.01f, 2f, new[] { GUILayout.ExpandWidth(true) });
            if (next != current)
                _multiplier.Value = (float)Math.Round(next, 2);

            GUILayout.Label(_multiplier.Value.ToString("0.00") + "x", new[] { GUILayout.Width(50f) });

            if (GUILayout.Button("Reset", new[] { GUILayout.ExpandWidth(false) }))
                _multiplier.Value = 1f;

            GUI.enabled = wasEnabled;
        }
    }
}
