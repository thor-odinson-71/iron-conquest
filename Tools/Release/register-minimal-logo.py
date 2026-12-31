#!/usr/bin/env python3
"""Document logo_minimal.png only after the developer confirms provenance."""
import argparse
import csv
from pathlib import Path

p = argparse.ArgumentParser(description=__doc__)
p.add_argument('--confirm-original', action='store_true', required=True,
               help='Confirm the logo is project-created and eligible for the project media license.')
p.parse_args()
root = Path(__file__).resolve().parents[2]
manifest = root / 'ASSET_MANIFEST.csv'
rel = 'Assets/img/logos/logo_minimal.png'
if not (root / rel).is_file() or not (root / (rel + '.meta')).is_file():
    raise SystemExit('Logo or Unity .meta file missing.')
with manifest.open(encoding='utf-8-sig', newline='') as f:
    reader = csv.DictReader(f, delimiter=';')
    fields = reader.fieldnames
    rows = list(reader)
expected_fields = ['path', 'type', 'title', 'creator', 'source', 'license', 'status']
if fields != expected_fields:
    raise SystemExit('Unexpected manifest structure; no changes made.')
if any(row['path'] == rel for row in rows):
    print('Logo already documented; no changes made.')
    raise SystemExit(0)
if not manifest.read_bytes().endswith(b'\n'):
    raise SystemExit('Manifest has no final newline; no changes made.')
with manifest.open('a', encoding='utf-8', newline='') as f:
    csv.DictWriter(f, fieldnames=fields, delimiter=';').writerow({
        'path': rel, 'type': 'Artwork', 'title': 'logo_minimal',
        'creator': 'Isle of Byte / Iron Conquest project',
        'source': 'Project-created artwork; developer confirmed provenance',
        'license': 'CC-BY-4.0 (to extent applicable rights exist)',
        'status': 'Developer-confirmed original media'
    })
print('Added:', rel)
