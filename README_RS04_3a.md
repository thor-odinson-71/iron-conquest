# RS-04.3a — Embedded localization test assembly hotfix

The external package was previously imported without exercising these test assemblies.
The embedded package exposes missing explicit references to the compiled Core library.
Fix the EditMode and PlayMode assembly definitions, including NUnit and the test runner.
The SHA-256 receipt is updated for only the two edited assembly definitions.
No DLL, game scripts, scenes, materials, preferences or test source are modified.

Close Unity. At the Iron Conquest repository root:

    python3 Tools/Release/fix-rc110-test-references.py
    python3 Tools/Release/fix-rc110-test-references.py --apply

Optionally use --sync-source "/mnt/data/Programmierung/IsleOfByte.Localization"
on both commands to fix the separate adapter sources and the existing local artifact
as well. The script refuses conflicting source definitions rather than overwriting them.

Reopen Unity, wait for compilation and run:

    python3 Tools/Release/prepare-rc110.py --check

If still in Safe Mode, provide the first remaining compiler error, not just its count.
Unity execution was not available in the authoring workspace. The script was tested
against the original assembly definitions in a temporary fixture, including repeat
application and receipt hashes.
