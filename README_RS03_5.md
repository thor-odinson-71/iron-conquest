# RS-03.5 — Release packaging
Install from project root, then inspect current player settings and each build's
matching data directory's app.info (with or without the space in the executable name). Both app.info files must list Isle of Byte and Iron Conquest.
If the new logo is original project artwork, document it once:
```bash
python3 Tools/Release/register-minimal-logo.py --confirm-original
```
Run packaging (requires python3, file, zip, unzip, sha256sum):
```bash
bash Tools/Release/package-release.sh 1.0.0
```
Outputs in ~/Builds/IronConquest/v1.0.0/distribution. Existing output directory is
protected. Original builds are never changed. The script checks structure,
architecture, source version, names, archive integrity and checksums; it does not
prove that the source commit exactly corresponds to compiled binaries, inspect
runtime behavior, verify licenses, upload, create Git tags or publish anything.
If app.info doesn't match, generate a fresh build and re-test it. For subsequent
releases update RELEASE_NOTES.md and change the version argument.
