#!/usr/bin/env python3
"""Prepare the first 1.1.0 release candidate without changing game assets."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys
import uuid

ROOT = Path(__file__).resolve().parents[2]
NAME = 'com.isleofbyte.localization.unity'
PACKAGE = 'Packages/' + NAME
SOURCE = 'Tools/LocalizationSource'
DLL = PACKAGE + '/Plugins/IsleOfByte.Localization.Core.dll'
RECEIPT = 'Tools/Release/localization-0.1.0-lock.json'
NOTICE = 'Licenses/IsleOfByte.Localization-MIT.txt'
VERSION = '0.1.0'

def require(condition, message):
    if not condition:
        raise ValueError(message)

def read(path):
    return (ROOT / path).read_text(encoding='utf-8')

def json_bytes(value):
    return (json.dumps(value, indent=2, ensure_ascii=False) + '\n').encode()

def digest(data):
    return hashlib.sha256(data).hexdigest()

def replace_once(text, old, new, label):
    require(text.count(old) == 1, 'Unexpected source: ' + label + '; no edit performed.')
    return text.replace(old, new, 1)

def inventory(base):
    result = {}
    for p in sorted(base.rglob('*')):
        require(not p.is_symlink(), 'Unexpected symbolic link: ' + str(p))
        if p.is_file():
            result[p.relative_to(base).as_posix()] = p.read_bytes()
    return result

def git_candidates():
    raw = subprocess.check_output(['git', '-C', str(ROOT), 'ls-files', '-z',
                                   '--cached', '--others', '--exclude-standard'])
    return set(raw.decode('utf-8', 'surrogateescape').split('\0'))

def check():
    receipt = json.loads(read(RECEIPT))
    require(receipt['version'] == VERSION, 'Unexpected localization version in receipt')
    manifest = json.loads(read('Packages/manifest.json'))
    require(NAME not in manifest['dependencies'], 'Remove old local dependency')
    lock = json.loads(read('Packages/packages-lock.json'))['dependencies'][NAME]
    require(lock['source'] == 'embedded', 'Unity must resolve the embedded package first')
    require(lock['version'] in ('file:' + NAME, VERSION), 'Unexpected embedded lock version')
    meta = json.loads(read(PACKAGE + '/package.json'))
    require(meta['name'] == NAME and meta['version'] == VERSION, 'Package identity mismatch')
    paths = git_candidates()
    for path, expected in receipt['sha256'].items():
        require(path in paths, 'Missing Git source candidate: ' + path)
        require(not (ROOT / path).is_symlink() and digest((ROOT/path).read_bytes()) == expected,
                'Package/source hash mismatch: ' + path)
    for path in inventory(ROOT/PACKAGE):
        full = PACKAGE + '/' + path
        require(full in receipt['sha256'] or
                (path.endswith('.meta') and
                 ((ROOT/PACKAGE/path[:-5]).exists()) and full in paths),
                'Unexpected package file: ' + full)
    require(DLL in receipt['sha256'], 'Core DLL missing from receipt')
    require(re.search(r'^\s*bundleVersion: 1\.1\.0\s*$', read('ProjectSettings/ProjectSettings.asset'), re.M),
            'Wrong player version')
    print('PASS embedded localization package, source snapshot, Git inventory and SHA-256')

def prepare(local, apply, confirm):
    require((ROOT/'Assets').is_dir() and (ROOT/'ProjectSettings').is_dir(), 'Not a Unity project')
    require(not (ROOT/PACKAGE).exists() and not (ROOT/SOURCE).exists() and not (ROOT/RECEIPT).exists(),
            'Already prepared or conflicting directories. Use --check or inspect manually.')
    artifact = local/'artifacts/unity'/NAME
    original = local/'src/IsleOfByte.Localization.Unity'
    package = inventory(artifact)
    src = inventory(original)
    require(src and all(package.get(k) == v for k,v in src.items()), 'Unity artifact differs from adapter source; rebuild locally')
    core = local/'src/IsleOfByte.Localization.Core'
    dll_name = 'Plugins/IsleOfByte.Localization.Core.dll'
    require(set(package) == set(src) | {dll_name}, 'Unexpected files in local package; inspect before packaging')
    binary = package[dll_name]
    require(binary.startswith(b'MZ') and binary == (core/'bin/Release/netstandard2.1/IsleOfByte.Localization.Core.dll').read_bytes(),
            'Artifact DLL does not match local Release output')
    metadata = json.loads(package['package.json'])
    require(metadata['name'] == NAME and metadata['version'] == VERSION, 'Not the tested 0.1.0 package')
    manifest = json.loads(read('Packages/manifest.json'))
    dep = manifest['dependencies'].get(NAME, '')
    require(isinstance(dep,str) and dep.startswith('file:'), 'Expected existing local Unity dependency')
    # Resolve the original Unity file reference relative to Packages.
    from urllib.parse import unquote
    ref = Path(unquote(dep[5:]))
    if not ref.is_absolute():
        ref = ROOT/'Packages'/ref
    require(ref.resolve() == artifact.resolve(), 'Installed reference is not the selected local artifact')
    del manifest['dependencies'][NAME]
    lock = json.loads(read('Packages/packages-lock.json'))
    lock['dependencies'].pop(NAME, None)
    changes = {}
    lic = read('LICENSE')
    require(lic.startswith('MIT License') and 'Isle of Byte' in lic, 'Expected project MIT license')
    lic = re.sub(r'Copyright \(c\) \d{4} Isle of Byte', 'Copyright (c) 2027 Isle of Byte', lic, count=1)
    metadata['author'] = {'name':'Isle of Byte'}
    metadata['license'] = 'MIT'
    package['package.json'] = json_bytes(metadata)
    package['LICENSE.md'] = lic.encode()
    package['LICENSE.md.meta'] = ('fileFormatVersion: 2\nguid: ' + uuid.uuid5(uuid.NAMESPACE_URL, NAME+'/LICENSE.md').hex + '\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n').encode()
    for k,v in package.items():
        changes[PACKAGE+'/'+k] = v
    for folder in ('src/IsleOfByte.Localization.Core','tests/IsleOfByte.Localization.SelfTest'):
        base = local/folder
        files = [p for p in base.rglob('*') if p.is_file() and p.suffix in ('.cs','.csproj')
                 and not {'bin','obj'}.intersection(p.relative_to(base).parts)]
        require(any(p.suffix == '.csproj' for p in files) and any(p.suffix == '.cs' for p in files), 'Missing source: '+folder)
        for p in files:
            require(not p.is_symlink(), 'Unexpected source link')
            changes[SOURCE+'/'+folder+'/'+p.relative_to(base).as_posix()] = p.read_bytes()
    changes[SOURCE+'/LICENSE'] = lic.encode()
    changes[SOURCE+'/README.md'] = b'Isle of Byte Localization Core 0.1.0 source snapshot.\\nRun dotnet run -c Release --project tests/IsleOfByte.Localization.SelfTest from this directory. The Unity adapter source is in Packages/com.isleofbyte.localization.unity.\\n'.replace(b'\\n', b'\n')
    changes[NOTICE] = lic.encode()
    changes[RECEIPT] = json_bytes({'version':VERSION, 'sha256':{k:digest(v) for k,v in sorted(changes.items())}})
    changes['Packages/manifest.json'] = json_bytes(manifest)
    changes['Packages/packages-lock.json'] = json_bytes(lock)
    settings_path = 'ProjectSettings/ProjectSettings.asset'
    settings = read(settings_path)
    for key,value in [('companyName','Isle of Byte'),('productName','Iron Conquest')]:
        require(re.search(r'^\s*'+key+': '+value+r'\s*$',settings,re.M), 'Unexpected '+key)
    settings,n = re.subn(r'^(\s*bundleVersion: )1\.0\.0(?=\r?$)',r'\g<1>1.1.0',settings,flags=re.M)
    require(n == 1 or re.search(r'^\s*bundleVersion: 1\.1\.0\s*$',settings,re.M), 'Unexpected version')
    changes[settings_path] = settings.encode()
    path = 'README.md'
    text = read(path)
    text = replace_once(text, 'The current game interface is in German. This English README introduces the\nproject to an international audience.',
      'The interface supports **German, English, Spanish, French, Italian and Portuguese**.\nChange the language in Settings. Country labels and game messages follow your selection.\nMap labels adapt their contrast to the underlying territory colours.',path)
    text = replace_once(text,'**Neues Spiel**','**New Game** (in your selected language)',path)
    text = text.replace('## Development\n','## Development\n\nThe embedded Isle of Byte Localization package (0.1.0) is included in this repository.\nIts Core source and self-tests are available in `Tools/LocalizationSource`.\nNo external local checkout is required to open the Unity project.\n')
    changes[path] = text.encode()
    path='LICENSE_SCOPE.md'
    changes[path] = (read(path).rstrip()+'\n\nThe bundled Isle of Byte Localization 0.1.0 code and Core DLL are covered by the MIT license in `Licenses/IsleOfByte.Localization-MIT.txt`. Third-party Unity dependencies retain their respective terms.\n').encode()
    path='Tools/Release/preflight-release.py'
    text=read(path)
    text=replace_once(text,'    # Check actual working-tree bytes, not a staged snapshot.',
        "    localization_ok = False\n    if (ROOT / 'Packages/com.isleofbyte.localization.unity').exists():\n        localization_ok = subprocess.run([sys.executable, str(ROOT/'Tools/Release/prepare-rc110.py'), '--check']).returncode == 0\n        if not localization_ok: err('Embedded localization package verification failed')\n    elif re.search(r'^\\s*bundleVersion: 1\\.1\\.0\\s*$', (ROOT/'ProjectSettings/ProjectSettings.asset').read_text(), re.M):\n        err('Embedded localization package missing')\n    # Check actual working-tree bytes, not a staged snapshot.",path)
    text=replace_once(text,"or p.lower() == 'assets/_recovery.meta' or suffix in FORBIDDEN_EXT",
        "or p.lower() == 'assets/_recovery.meta' or (suffix in FORBIDDEN_EXT and not (localization_ok and p == '"+DLL+"'))",path)
    changes[path]=text.encode()
    path='Tools/Release/package-release.sh'
    text=read(path)
    text=replace_once(text,'^[0-9]+\\.[0-9]+\\.[0-9]+$','^[0-9]+\\.[0-9]+\\.[0-9]+(-rc\\.[1-9][0-9]*)?$',path)
    text=replace_once(text,'Version muss X.Y.Z sein.','Version muss X.Y.Z oder X.Y.Z-rc.N sein.',path)
    text=replace_once(text,'version = sys.argv[3]','version = sys.argv[3].split("-rc.", 1)[0]',path)
    # Use separate notes, keep the 1.0.0 notes intact.
    text=replace_once(text,'[[ -s "$root/Tools/Release/RELEASE_NOTES.md" ]]', 'notes="$root/Tools/Release/RELEASE_NOTES.md"\n[[ "$version" != *-rc.* ]] || notes="$root/Tools/Release/RELEASE_NOTES_$version.md"\n[[ -s "$notes" ]]',path)
    text=text.replace('grep -Fxq "# Iron Conquest v$version" "$root/Tools/Release/RELEASE_NOTES.md"','grep -Fxq "# Iron Conquest v$version" "$notes"').replace('cp -- "$root/Tools/Release/RELEASE_NOTES.md" "$stage/output/RELEASE_NOTES.md"','cp -- "$notes" "$stage/output/RELEASE_NOTES.md"')
    changes[path]=text.encode()
    # Restrict the allowlist to one compiled project-owned dependency.
    ignore=read('.gitignore')
    changes['.gitignore']=(ignore.rstrip()+'\n\n# Embedded, verified Isle of Byte localization binary\n!/'+DLL+'\n').encode()
    print('Prepared plan:',len(changes),'files; no game assets or prefabs affected.')
    if not apply:
        print('DRY RUN: no files/index changed. Use --apply --confirm-mit with Unity closed.')
        return
    require(confirm,'Confirm MIT licensing of the bundled library with --confirm-mit')
    for key,data in changes.items():
        p=ROOT/key
        require(not p.is_symlink(),'Unexpected target link: '+key)
    for key,data in changes.items():
        p=ROOT/key
        p.parent.mkdir(parents=True,exist_ok=True)
        p.write_bytes(data)
    print('RC preparation applied. Reopen Unity and wait for Package Manager; then run --check.')
    print('No Git commit, tag or push performed.')

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--localization-root',type=Path,default=Path('/mnt/data/Programmierung/IsleOfByte.Localization'))
    parser.add_argument('--apply',action='store_true')
    parser.add_argument('--confirm-mit',action='store_true')
    parser.add_argument('--check',action='store_true')
    args=parser.parse_args()
    require(not(args.check and args.apply),'Choose check or apply')
    if args.check: check()
    else: prepare(args.localization_root.resolve(),args.apply,args.confirm_mit)

if __name__ == '__main__':
    try: main()
    except (OSError,ValueError,KeyError,subprocess.CalledProcessError) as exc:
        sys.exit('ABBRUCH: '+str(exc))
