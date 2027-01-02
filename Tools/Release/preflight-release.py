#!/usr/bin/env python3
"""Read-only checks on the prospective Git source inventory."""
from pathlib import Path, PurePosixPath
import csv
import hashlib
import json
import re
import subprocess
import sys
from collections import Counter

ROOT = Path(__file__).resolve().parents[2]
MEDIA = {'.png', '.jpg', '.jpeg', '.gif', '.webp', '.svg', '.psd', '.tga',
         '.bmp', '.mp3', '.wav', '.ogg', '.flac', '.aiff', '.ttf', '.otf'}
TEXT = {'.cs', '.json', '.xml', '.yaml', '.yml', '.asset', '.unity', '.prefab',
        '.txt', '.md', '.sh', '.py', '.ini', '.cfg', '.csv', '.csproj', '.meta'}
FORBIDDEN_ROOT = {'library', 'temp', 'obj', 'build', 'builds', 'logs',
                  'usersettings', 'linux', '.agents', '.claude', 'simulationresults'}
FORBIDDEN_EXT = {'.dll', '.exe', '.so', '.dylib', '.pfx', '.p12', '.pem', '.jks',
                 '.keystore', '.zip', '.7z', '.tar', '.gz'}
PATTERNS = [
    rb'-----BEGIN (?:[A-Z]+ )?PRIVATE KEY-----',
    rb'gh[pousr]_[A-Za-z0-9_]{30,}',
    rb'github_pat_[A-Za-z0-9_]{30,}',
    rb'sk-(?:proj-)?[A-Za-z0-9_-]{30,}',
    rb'AKIA[0-9A-Z]{16}',
]
def git(*args):
    return subprocess.check_output(['git', '-C', str(ROOT), *args])
def main():
    errors, warnings = [], []
    def err(message): errors.append(message)
    def warn(message): warnings.append(message)
    if git('rev-parse', '--show-toplevel').decode().strip() != str(ROOT):
        raise RuntimeError('Run from an initialized repository rooted at the project.')
    paths = {p.decode('utf-8', 'surrogateescape') for p in
             git('ls-files', '-z', '--cached', '--others', '--exclude-standard').split(b'\0') if p}
    manifest = list(csv.DictReader((ROOT/'ASSET_MANIFEST.csv').open(
        encoding='utf-8-sig', newline=''), delimiter=';'))
    if len({r['path'] for r in manifest}) != len(manifest):
        err('Duplicate manifest paths')
    current = {r['path'] for r in manifest if 'legacy' not in r['type'].lower()}
    legacy = {r['path'] for r in manifest if 'legacy' in r['type'].lower()}
    media = {p for p in paths if p.startswith('Assets/') and PurePosixPath(p).suffix.lower() in MEDIA}
    for p in sorted(current-paths): err('Manifest entry missing: '+p)
    for p in sorted(media-current): err('Unlisted media: '+p)
    for p in sorted(legacy & paths): err('Historical audio in candidate set: '+p)
    mandatory = {'LICENSE', 'LICENSE_SCOPE.md', 'MEDIA_LICENSE.md', 'CREDITS.md',
                 'THIRD_PARTY_NOTICES.md', 'ASSET_MANIFEST.csv', 'README.md',
                 'Licenses/CC-BY-4.0.txt', 'Packages/manifest.json',
                 'Packages/packages-lock.json', 'ProjectSettings/ProjectVersion.txt'}
    for p in sorted(mandatory-paths): err('Required source/notice missing: '+p)
    localization_ok = False
    if (ROOT / 'Packages/com.isleofbyte.localization.unity').exists():
        localization_ok = subprocess.run([sys.executable, str(ROOT/'Tools/Release/prepare-rc110.py'), '--check']).returncode == 0
        if not localization_ok: err('Embedded localization package verification failed')
    elif re.search(r'^\s*bundleVersion: 1\.1\.0\s*$', (ROOT/'ProjectSettings/ProjectSettings.asset').read_text(), re.M):
        err('Embedded localization package missing')
    # Check actual working-tree bytes, not a staged snapshot.
    for p in sorted(paths):
        path = ROOT/p
        parts = PurePosixPath(p).parts
        suffix = path.suffix.lower()
        if (parts[0].lower() in FORBIDDEN_ROOT or p.lower().startswith('assets/_recovery/')
            or p.lower() == 'assets/_recovery.meta' or (suffix in FORBIDDEN_EXT and not (localization_ok and p == 'Packages/com.isleofbyte.localization.unity/Plugins/IsleOfByte.Localization.Core.dll'))
            or path.name.lower() == '.env' or path.name.lower().startswith('.env.')):
            err('Excluded binary, cache or potentially private path: '+p)
        if path.is_symlink() or not path.is_file():
            err('Not a regular working-tree file: '+p)
            continue
        if path.stat().st_size > 20*1024*1024:
            warn('File over 20 MiB: '+p)
        if p.startswith('Assets/') and suffix != '.meta' and p+'.meta' not in paths:
            err('Unity .meta missing: '+p)
        if suffix in TEXT and path.stat().st_size <= 10*1024*1024:
            # Do not print matching text, which could contain credentials.
            if any(re.search(pattern, path.read_bytes(), re.I) for pattern in PATTERNS):
                err('Possible credential pattern (inspect locally): '+p)
    tracks = json.loads((ROOT/'Tools/Release/soundtrack.json').read_text(encoding='utf-8'))['tracks']
    expected_music = {'Assets/Sound/Music/'+t['file'] for t in tracks}
    if expected_music != {p for p in media if p.startswith('Assets/Sound/Music/')}:
        err('Soundtrack track list mismatch')
    for track in tracks:
        p = ROOT/'Assets/Sound/Music'/track['file']
        if not p.is_file() or hashlib.sha256(p.read_bytes()).hexdigest() != track['sha256']:
            err('Soundtrack SHA-256 mismatch: '+track['file'])
    counts = Counter(PurePosixPath(p).suffix.lower() for p in media)
    print(f'Git source candidates: {len(paths)}')
    print(f'Current asset manifest entries: {len(current)}; media files: {len(media)}')
    print('Media:', ', '.join(f'{k}={v}' for k,v in sorted(counts.items())))
    print(f'Soundtrack tracks checked: {len(tracks)}')
    if 'Licenses/Unity/uGUI-LICENSE.md' not in paths:
        warn('Installed uGUI notice has not been added; consult docs/RELEASE_CHECKLIST.md.')
    if 'ProjectSettings/Packages/com.unity.ai.assistant/Settings.json' in paths:
        warn('Inspect AI Assistant settings locally for private fields.')
    warn('Manual checks remain: Unity terms, font derivative names, media rights and platform builds.')
    print('Checks:', f'{len(errors)} error(s), {len(warnings)} review warning(s)')
    for e in errors: print('ERROR:', e)
    for w in warnings: print('REVIEW:', w)
    print('No files, Git index or commits changed.')
    return int(bool(errors))

if __name__ == '__main__':
    try: sys.exit(main())
    except (OSError, ValueError, KeyError, RuntimeError, subprocess.CalledProcessError) as exc:
        print('Preflight could not complete:', exc, file=sys.stderr)
        sys.exit(2)
