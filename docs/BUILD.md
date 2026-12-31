# Build and run

## Requirements

- Unity Hub and Unity Editor 6000.4.2f1, as specified by
  `ProjectSettings/ProjectVersion.txt`.
- Appropriate Windows or Linux Standalone build support installed with Unity.
- A valid Unity engine license.
- Package Manager access on first import. Keep `Packages/manifest.json` and
  `Packages/packages-lock.json` together.

The .NET 10 SDK is only needed for the stand-alone simulation tool.

## Open in the editor

Add the directory containing Assets, Packages and ProjectSettings to Unity Hub.
Use the project editor version. Wait for package import and compilation.
Open Assets/Scenes/SampleScene.unity, enter Play mode and start a new game.

Do not import TMP Examples & Extras. The repository includes the required TMP
resources and font assets; observe their separate licenses.

## Create a standalone build

1. Exit Play mode. Open File > Build Profiles.
2. Select the included Linux or Windows profile and switch to that platform.
   Verify the target architecture and installed build support in the profile.
3. Check that SampleScene is enabled in the scene list.
4. Disable Development Build for a release.
5. Build into a directory outside the repository, not into Assets.
6. Launch the freshly built game and run the smoke test below.

Archive the full build output together with its required license and third-party
notices, not only the executable. Do not copy the Unity editor or package cache.
A local source checkout is not proof of a tested binary release.

## Release smoke test

- Launch a new 2-player and a 6-player game.
- Try mixed human/AI seats, selected and hidden commanders.
- Complete placement, attacks, troop movement and turn handover.
- Save, relaunch and load a game at a supported stable phase.
- Verify settings persist after restarting; test mute and volume controls.
- Open the menu on an AI turn and verify return/quit/settings.
- Verify portraits, active-territory highlights, mission and victory screens.
- Listen to the soundtrack and sound effects; open Credits.
- Repeat on each platform you intend to distribute.

## Source repository hygiene

Keep Assets and their .meta files, Packages and ProjectSettings.
Exclude Library, Temp, Logs, UserSettings, build outputs, recovery scenes,
local agent settings and simulation results. Never publish API keys,
private signing files, local backups or old builds.
