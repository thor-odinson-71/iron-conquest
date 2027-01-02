#!/usr/bin/env python3
"""Apply literal, counted RS04.2c hotfix edits only after every source file passes preflight."""
import argparse
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SPEC = Path(__file__).with_name("rs04-2c-edits.json")

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--apply", action="store_true", help="Write the validated source files")
    args = parser.parse_args()
    changes = {}
    errors = []
    for rel, edits in json.loads(SPEC.read_text(encoding="utf-8")).items():
        path = ROOT / rel
        try:
            raw = path.read_bytes()
            text = raw.decode("utf-8-sig").replace("\r\n", "\n")
        except (OSError, UnicodeError) as exc:
            errors.append(f"{rel}: {exc}")
            continue
        # Exact completion marker per file; do not silently assume partial installations.
        final_old, final_new, _ = edits[-1]
        if final_new and final_new in text and all(new in text for _, new, _ in edits if new):
            print(f"ALREADY APPLIED {rel}")
            continue
        for old, new, count in edits:
            actual = text.count(old)
            if actual != count:
                errors.append(f"{rel}: expected {count}, found {actual}: {old[:100]!r}")
                break
            text = text.replace(old, new)
        else:
            if b"\r\n" in raw:
                text = text.replace("\n", "\r\n")
            encoded = text.encode("utf-8")
            if raw.startswith(b"\xef\xbb\xbf"):
                encoded = b"\xef\xbb\xbf" + encoded
            changes[path] = encoded
    if errors:
        print("\n".join(errors))
        print("ABORT: no existing project source file changed. Inspect the differences before retrying.")
        return 1
    for path in changes:
        print(f"PASS {path.relative_to(ROOT)}")
    if args.apply:
        for path, data in changes.items():
            path.write_bytes(data)
        print(f"Updated {len(changes)} files. Review git diff before opening Unity.")
    else:
        print(f"Preflight passed for {len(changes)} files; no project source changed. Use --apply to install.")
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
