#!/usr/bin/env python3
"""Fix the embedded localization test assembly references and their receipt."""
import argparse
import hashlib
import json
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[2]
NAME = 'com.isleofbyte.localization.unity'
PACKAGE = ROOT/'Packages'/NAME
RECEIPT = ROOT/'Tools/Release/localization-0.1.0-lock.json'
FILES = {
    'Tests/Editor/IsleOfByte.Localization.Unity.Tests.asmdef': True,
    'Tests/Runtime/IsleOfByte.Localization.Unity.PlayModeTests.asmdef': False,
}

def require(condition, message):
    if not condition:
        raise ValueError(message)

def sha(data):
    return hashlib.sha256(data).hexdigest()

def encode(data):
    return (json.dumps(data, indent=2, ensure_ascii=False)+'\n').encode()

def fix(old, editor):
    data = json.loads(old)
    expected_name = 'IsleOfByte.Localization.Unity.' + ('Tests' if editor else 'PlayModeTests')
    require(data['name'] == expected_name, 'Unexpected test assembly name')
    require(data.get('autoReferenced') is False, 'Unexpected autoReferenced setting')
    refs = data['references']
    require('IsleOfByte.Localization.Unity' in refs, 'Missing adapter assembly reference')
    for ref in ['UnityEngine.TestRunner'] + (['UnityEditor.TestRunner'] if editor else []):
        if ref not in refs:
            refs.append(ref)
    data['overrideReferences'] = True
    libs = data.setdefault('precompiledReferences', [])
    for lib in ('IsleOfByte.Localization.Core.dll', 'nunit.framework.dll'):
        if lib not in libs:
            libs.append(lib)
    # Retain modern explicit references instead of the legacy TestAssemblies shortcut.
    legacy = data.pop('optionalUnityReferences', [])
    require(not set(legacy)-{'TestAssemblies'}, 'Unexpected optionalUnityReferences')
    # Explicit NUnit reference marks this as a test assembly; do not disable tests.
    constraints = data.setdefault('defineConstraints', [])
    if 'UNITY_INCLUDE_TESTS' not in constraints:
        constraints.append('UNITY_INCLUDE_TESTS')
    return encode(data)

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    parser.add_argument('--sync-source', type=Path, help='Also update the separate local localization adapter source and artifact.')
    args = parser.parse_args()
    receipt = json.loads(RECEIPT.read_bytes())
    require(receipt['version'] == '0.1.0', 'Unexpected package version')
    require(json.loads((PACKAGE/'package.json').read_bytes())['name'] == NAME, 'Embedded package not found')
    lock = json.loads((ROOT/'Packages/packages-lock.json').read_bytes())
    print('Unity package lock:', lock.get('dependencies',{}).get(NAME, 'not resolved yet'))
    require(NAME not in json.loads((ROOT/'Packages/manifest.json').read_bytes())['dependencies'],
            'Old local manifest dependency is still present')
    changes = {}
    for rel, editor in FILES.items():
        path = PACKAGE/rel
        key = path.relative_to(ROOT).as_posix()
        old = path.read_bytes()
        require(sha(old) == receipt['sha256'][key], 'Original receipt hash mismatch: '+key)
        new = fix(old, editor)
        changes[path] = new
        receipt['sha256'][key] = sha(new)
        if args.sync_source:
            base = args.sync_source.resolve()
            for other in (base/'src/IsleOfByte.Localization.Unity'/rel,
                          base/'artifacts/unity'/NAME/rel):
                current = other.read_bytes()
                require(fix(current, editor) == new, 'Local adapter differs: '+str(other))
                changes[other] = new
    changes[RECEIPT] = encode(receipt)
    for path in changes:
        require(not path.is_symlink(), 'Refusing symbolic link: '+str(path))
    if args.apply:
        for path, data in changes.items():
            path.write_bytes(data)
        print('PASS test assembly references and matching SHA-256 receipt updated.')
    else:
        print('DRY RUN:',len(changes),'files validated; nothing changed. Repeat with --apply.')
    print('No DLL, game assets, scene, package GUID, Git index or commit changed.')

if __name__ == '__main__':
    try: main()
    except (OSError,ValueError,KeyError) as exc: sys.exit('ABBRUCH: '+str(exc))
