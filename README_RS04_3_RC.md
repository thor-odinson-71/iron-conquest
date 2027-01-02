# RS-04.3 — Iron Conquest 1.1.0-rc.1
Install on top of the working RS-04.2c project. Close Unity first. Keep
your manually adjusted map materials and all scene/prefab changes.

## Prepare
From the game root:

    git status --short
    python3 Tools/Release/prepare-rc110.py
    python3 Tools/Release/prepare-rc110.py --apply --confirm-mit

The first command is read-only. The second explicitly confirms MIT for the
bundled, project-owned localization library, not the Unity engine or other third
party dependencies. The installer uses the existing 0.1.0 Unity package artifact
and verifies it against the local adapter sources and existing Release DLL.
It copies the Core sources and self-tests into Tools/LocalizationSource.
The independent localization development project is not modified.

The installer updates the root README, license scope, packages manifest,
the corresponding lock entry, Player Settings version (1.1.0), Git ignore
exception for one DLL and the existing preflight/packaging scripts.
It checks known source anchors and refuses unknown text before writing any file.
It does not change Assets, create commits, tags, or upload anything.
If interrupted mid-write, inspect git diff before attempting to recover.
Override the localization checkout path using --localization-root if needed.

## Validate
Reopen Unity and let it resolve packages. Package Manager should display
Isle of Byte Localization for Unity 0.1.0 as Embedded, not Local.
Do not rerun styling commands or reset the materials.

    python3 Tools/Release/prepare-rc110.py --check
    python3 Tools/Release/check-localization.py
    python3 Tools/Release/preflight-release.py
    dotnet run -c Release --project Tools/LocalizationSource/tests/IsleOfByte.Localization.SelfTest
    dotnet run -c Release --project Tools/IronConquest.Simulation -- self-test

If the checker says only the embedded DLL is missing from Git's candidates,
inspect the ignore rule and stage exactly that DLL with git add -f.
Run all checks again. Verify applied project changes with git diff and git status.
Review third-party package notices (including installed Newtonsoft.Json license)
and existing remaining preflight review warnings before public distribution.
Do not ship private Unity Assistant settings.

## Build
Create fresh empty folders outside the Git project:

    mkdir -p ~/Builds/IronConquest/v1.1.0-rc.1/{linux-x64,windows-x64}

Unity Player version: 1.1.0. Use the existing Linux and Windows profiles,
x86-64, Mono as in the previous release, Development Build off.
Linux executable: IronConquest.x86_64. Windows: IronConquest.exe.
If Unity creates a DoNotShip directory, move it outside the build folder
before packaging. Keep everything required to launch the players.

Run each build, test all six languages (including restart/persistence),
territory names & contrast at both zoom levels, dropdowns with six players,
start/save/load an existing 1.0.0 save copy, attacks, missions, end of game,
mute/unmute and language changes during a paused game. Test both platforms.

    bash Tools/Release/package-release.sh 1.1.0-rc.1

The output will be under ~/Builds/IronConquest/v1.1.0-rc.1/distribution:
two ZIPs, SHA256SUMS.txt and RELEASE_NOTES.md. Re-extract to fresh locations
and test again. Do not overwrite an existing distribution directory.
The packaging script does not identify a build's source commit or inspect
every runtime resource; use fresh builds of the exact reviewed project.
Only tag v1.1.0-rc.1 and mark GitHub release as pre-release after validation.
Do not replace v1.0.0 or present the RC as stable.

## Authoring QA
A temporary synthetic repository exercised dry run, apply, embedded package
receipt validation, Git candidates and deliberate DLL corruption rejection.
Python syntax and generated Bash syntax passed. No real Unity build, .NET
compilation, target-platform execution or new license clearance was performed
in the authoring workspace.
