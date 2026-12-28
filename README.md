# Hideout Time Tweaker 1.1.0 (SPT 5.0.1)

Sets hideout construction time from the F12 menu. Tested in game and proves successful.

## Build From Source
Install the .NET 10 SDK, then double-click `build.bat`. It creates `HideoutTimeTweaker-1.1.0_SPT5.zip`.

## Install
1. Extract `HideoutTimeTweaker-1.1.0_SPT5.zip`
2. Drag contents into SPT directory
3. Done

Mod is customizable with the F12 menu, or ConfigurationManager build for BepInEx 6 IL2CPP.

## Use
Press F12, turn on **Instant construction** or set a time multiplier, then **restart the game**.
The multiplier is greyed out while instant is on.

Running upgrades are rescaled on the next launch and keep their progress
(ex: 4 hours left, changed to 0.5x, becomes 2 hours left).

## Limits
- Multiplier range is 0.01 to 2.
- Self-building stages (such as the defective wall) are unchanged.
- Times are server-wide: with Fika, the last client to start decides.
- SPT developer profiles use their own fixed build time.
- `state.json` in the server mod folder records the last setting. Keep it when updating.

## If something fails
Open an issue with the build errors, or `BepInEx/LogOutput.log` and the server log.

## Credits
[SkinService](https://github.com/Avehulian/SkinService) was used as a reference for how SPT 5 mods are set up.

## Disclaimer
THIS IS A MOD FOR SPT AND HAS ZERO CONNECTION TO THE EFT LIVE BUILD OR BSG THEMSELVES. DO NOT TRY AND USE THIS ON LIVE BUILDS IT WILL NOT WORK.

## License
MIT, see [LICENSE](LICENSE).
