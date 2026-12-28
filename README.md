# Hideout Time Tweaker 1.1.0 (SPT 5.0.1)

Sets hideout construction time from the F12 menu. **Not yet tested in game.**

## Build
Install the .NET 10 SDK, then double-click `build.bat`. It creates `HideoutTimeTweaker-1.1.0_SPT5.zip`.

## Install
Close the game and server, then extract that zip into your SPT folder.

The F12 menu needs a ConfigurationManager build for BepInEx 6 IL2CPP.

## Use
Press F12, turn on **Instant construction** or set the multiplier, then **restart the game**.
The multiplier is greyed out while instant is on.

Running upgrades are rescaled on the next launch and keep their progress
(4 hours left, changed to 0.5x, becomes 2 hours left).

## Test
1. Start a long upgrade at 1x.
2. Set 0.5x and restart: the time left should halve.
3. Set 1x and restart: it should double back.
4. Turn instant on and restart: it should finish in about a second.

## Limits
- Multiplier range is 0.01 to 2.
- An upgrade finished by instant cannot be undone.
- Upgrades started under mod 1.0.0 are assumed to have been timed at 1x.
- Self-building stages (such as the defective wall) are unchanged.
- Times are server-wide: with Fika, the last client to start decides.
- SPT developer profiles use their own fixed build time.
- `state.json` in the server mod folder records the last setting. Keep it when updating.

## If something fails
Open an issue with the build errors, or `BepInEx/LogOutput.log` and the server log.

## Credits
[SkinService](https://github.com/Avehulian/SkinService) was used as a reference for how SPT 5 mods are set up.

## License
MIT, see [LICENSE](LICENSE).
