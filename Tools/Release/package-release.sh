#!/usr/bin/env bash
# Package freshly built and locally tested Unity standalone players.
set -euo pipefail
export LC_ALL=C
die() { printf 'ABBRUCH: %s\n' "$*" >&2; exit 1; }
root="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/../.." && pwd -P)"
version="${1:-1.0.0}"
buildroot="${2:-$HOME/Builds/IronConquest/v$version}"
[[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+(-rc\.[1-9][0-9]*)?$ ]] || die "Version muss X.Y.Z oder X.Y.Z-rc.N sein."
[[ -d "$buildroot" ]] || die "Build-Verzeichnis fehlt: $buildroot"
buildroot="$(cd -- "$buildroot" && pwd -P)"
out="$buildroot/distribution"
[[ ! -e "$out" && ! -L "$out" ]] || die "Ziel existiert bereits: $out"
for tool in python3 file zip unzip sha256sum; do
    command -v "$tool" >/dev/null || die "Programm fehlt: $tool"
done
for notice in LICENSE LICENSE_SCOPE.md MEDIA_LICENSE.md THIRD_PARTY_NOTICES.md CREDITS.md ASSET_MANIFEST.csv; do
    [[ -s "$root/$notice" ]] || die "Lizenz-/Credit-Datei fehlt: $notice"
done
[[ -d "$root/Licenses" ]] || die "Licenses fehlt."
notes="$root/Tools/Release/RELEASE_NOTES.md"
[[ "$version" != *-rc.* ]] || notes="$root/Tools/Release/RELEASE_NOTES_$version.md"
[[ -s "$notes" ]] || die "RELEASE_NOTES.md fehlt."
grep -Fxq "# Iron Conquest v$version" "$notes" || die "Release Notes passen nicht zur Version."
python3 "$root/Tools/Release/preflight-release.py" || die "Quellbaum-Preflight fehlgeschlagen."
python3 - "$root" "$buildroot" "$version" <<'PY'
from pathlib import Path
import re, sys
root, build = map(Path, sys.argv[1:3])
version = sys.argv[3].split("-rc.", 1)[0]
settings = (root / 'ProjectSettings/ProjectSettings.asset').read_text(encoding='utf-8')
for key, expected in [('companyName', 'Isle of Byte'), ('productName', 'Iron Conquest'), ('bundleVersion', version)]:
    match = re.search(r'^\s*' + key + r':\s*(.*?)\s*$', settings, re.M)
    if not match or match[1].strip('"\'') != expected:
        sys.exit(f'ABBRUCH: Player Settings {key} muss {expected!r} sein.')
for platform, executable, required in [
    ('linux-x64', 'IronConquest.x86_64', ['UnityPlayer.so']),
    ('windows-x64', 'IronConquest.exe', ['UnityPlayer.dll', 'MonoBleedingEdge'])]:
    source = build / platform
    candidates = [executable, executable.replace('IronConquest', 'Iron Conquest')]
    present = [e for e in candidates if (source / e).is_file()]
    if len(present) != 1:
        sys.exit(f'ABBRUCH: {platform}: genau eine passende Executable erforderlich.')
    executable = present[0]
    data = source / (executable.rsplit('.', 1)[0] + '_Data')
    if not data.is_dir():
        sys.exit(f'ABBRUCH: {platform}: passendes Datenverzeichnis fehlt: {data.name}')
    if any(p.is_dir() and p != data for p in (source/'IronConquest_Data', source/'Iron Conquest_Data', source/'Iron onquest_Data')):
        sys.exit(f'ABBRUCH: {platform}: altes Datenverzeichnis vorhanden; neu in leeren Ordner bauen.')
    for item in required:
        if not (source / item).exists():
            sys.exit(f'ABBRUCH: {platform}: fehlt: {item}')
    app_info = data / 'app.info'
    if not app_info.is_file():
        sys.exit(f'ABBRUCH: {platform}: app.info fehlt; Build manuell prüfen.')
    if app_info.read_text(encoding='utf-8-sig').splitlines()[:2] != ['Isle of Byte', 'Iron Conquest']:
        sys.exit(f'ABBRUCH: {platform}: falscher Name in app.info; neu bauen.')
    for item in source.rglob('*'):
        if (item.is_symlink() or item.name.endswith('_BackUpThisFolder_ButDontShipItWithYourGame')
            or item.name.endswith('_BurstDebugInformation_DoNotShip') or item.suffix.lower() == '.pdb'):
            sys.exit(f'ABBRUCH: {platform}: unerwartete Datei/Link: {item.relative_to(source)}')
    print(f'PASS {platform}: product and company name, build layout')
PY
linux_exe=IronConquest.x86_64
[[ -f "$buildroot/linux-x64/$linux_exe" ]] || linux_exe="Iron Conquest.x86_64"
windows_exe=IronConquest.exe
[[ -f "$buildroot/windows-x64/$windows_exe" ]] || windows_exe="Iron Conquest.exe"
file "$buildroot/linux-x64/$linux_exe" | grep -Eq 'ELF 64-bit.*x86-64' || die "Linux-Executable nicht x86-64."
file "$buildroot/windows-x64/$windows_exe" | grep -Eq 'PE32\+.*x86-64' || die "Windows-Executable nicht x86-64."
stage="$(mktemp -d "$buildroot/.package-stage.XXXXXX")"
trap 'rm -rf -- "$stage"' EXIT
mkdir "$stage/output"
for platform in linux-x64 windows-x64; do
    name="IronConquest-v$version-$platform"
    destination="$stage/$name"
    mkdir "$destination"
    cp -a -- "$buildroot/$platform/." "$destination/"
    for notice in LICENSE LICENSE_SCOPE.md MEDIA_LICENSE.md THIRD_PARTY_NOTICES.md CREDITS.md ASSET_MANIFEST.csv Licenses README-RELEASE.txt; do
        [[ ! -e "$destination/$notice" && ! -L "$destination/$notice" ]] || die "Build enthält schon $notice; keine Überschreibung."
    done
    cp -a -- "$root/LICENSE" "$root/LICENSE_SCOPE.md" "$root/MEDIA_LICENSE.md" \
        "$root/THIRD_PARTY_NOTICES.md" "$root/CREDITS.md" "$root/ASSET_MANIFEST.csv" "$root/Licenses" "$destination/"
    if [[ "$platform" == linux-x64 ]]; then
        exe="$linux_exe"
        chmod 755 "$destination/$exe"
        launch="Run \"./$exe\" from the extracted directory. If your extractor drops executable permissions, run chmod +x \"$exe\" first."
    else
        exe="$windows_exe"
        launch="Run $exe from the extracted directory."
    fi
    printf 'Iron Conquest v%s\nIsle of Byte\n\nExtract the complete archive. Keep the executable and all accompanying files together.\n%s\n\nSee LICENSE_SCOPE.md, MEDIA_LICENSE.md, THIRD_PARTY_NOTICES.md and Licenses/ for licensing. Unity runtime and third-party components are not licensed under the project MIT license.\n' "$version" "$launch" > "$destination/README-RELEASE.txt"
    printf 'Packaging %s ...\n' "$name"
    (cd "$stage" && zip -q -r "$stage/output/$name.zip" "$name")
    unzip -tq "$stage/output/$name.zip"
    python3 - "$stage/output/$name.zip" "$name" "$platform" "$exe" <<'PY'
from zipfile import ZipFile
from pathlib import PurePosixPath
import sys
archive, name, platform, exe = sys.argv[1:]
data = exe.rsplit('.', 1)[0] + '_Data'
with ZipFile(archive) as z:
    names = set(z.namelist())
    for item in names:
        p = PurePosixPath(item)
        if p.is_absolute() or '..' in p.parts or p.parts[0] != name:
            sys.exit('ABBRUCH: Ungültiger Archivpfad')
    for item in [exe, data+'/app.info', 'LICENSE', 'LICENSE_SCOPE.md', 'MEDIA_LICENSE.md', 'THIRD_PARTY_NOTICES.md', 'CREDITS.md', 'ASSET_MANIFEST.csv', 'README-RELEASE.txt']:
        if name+'/'+item not in names:
            sys.exit('ABBRUCH: Fehlender Archiveintrag: '+item)
    if platform == 'linux-x64' and not ((z.getinfo(name+'/'+exe).external_attr >> 16) & 0o100):
        sys.exit('ABBRUCH: Linux-Ausführungsrecht im ZIP fehlt')
print('PASS archive layout and executable permissions')
PY
    rm -rf -- "$destination"
done
cp -- "$notes" "$stage/output/RELEASE_NOTES.md"
(cd "$stage/output" && sha256sum IronConquest-v"$version"-{linux-x64,windows-x64}.zip > SHA256SUMS.txt && sha256sum -c SHA256SUMS.txt)
mkdir -- "$out" || die "Ziel existiert bereits: $out"
mv -- "$stage/output/"* "$out/"
printf '\nRelease-Kandidaten erstellt: %s\n' "$out"
ls -lh "$out"
printf '\nVor Veröffentlichung: ZIPs frisch entpacken und beide Spieler erneut testen; manuelle Lizenz- und Rechteprüfungen abschließen. Kein Git-Commit, Tag oder Upload ausgeführt.\n'
