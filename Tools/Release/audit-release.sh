#!/usr/bin/env bash
# Read-only inspection; no staging, commits, history rewrites or asset changes.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/../.."
echo '=== Fonts: installed metadata ==='
python3 - <<'PY'
from pathlib import Path
try:
    from fontTools.ttLib import TTFont
except ImportError:
    print("fontTools is missing; optionally install Ubuntu package python3-fonttools.")
    raise SystemExit(0)
for p in sorted(Path('Assets').rglob('*.ttf')):
    print('\n'+str(p))
    with TTFont(p, lazy=True) as f:
        for i, label in [(0,'Copyright'), (1,'Family'), (5,'Version'), (13,'License'), (14,'License URL')]:
            values = []
            for name in f['name'].names:
                if name.nameID != i: continue
                try: v = name.toUnicode()
                except UnicodeError: continue
                if v not in values: values.append(v)
            print(label+': '+ ' | '.join(values))
PY
echo
echo '=== Old Freesound source and metadata ==='
find Assets/Sound -iname '*abstraktgeneriert*' -print
echo
echo '=== Git ==='
if git rev-parse --is-inside-work-tree >/dev/null 2>&1; then
    git status --short
    printf '\nAudio entries in current index:\n'
    git ls-files -- Assets/Sound
    printf '\nCommits that touched audio (all local refs):\n'
    git log --all --format='%h %s' -- Assets/Sound/Music Assets/Sound/SFX
else
    echo 'No local Git repository yet.'
fi
