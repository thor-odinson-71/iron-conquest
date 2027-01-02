#!/usr/bin/env python3
"""Check catalogue parity and numbered format placeholders before Unity import."""
import json
import string
import collections
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CATALOGUES = ROOT / "Assets/Resources/Localization"
LANGUAGES = {"de", "en", "es", "fr", "it", "pt"}


def unique_pairs(items):
    result = {}
    for key, value in items:
        if key in result:
            raise ValueError(f"Duplicate property: {key}")
        result[key] = value
    return result


def main():
    catalogues = {}
    for path in sorted(CATALOGUES.glob("*.json")):
        data = json.loads(path.read_text(encoding="utf-8"), object_pairs_hook=unique_pairs)
        assert data["language"] == path.stem
        assert data["language"] not in catalogues
        texts = data["texts"]
        assert isinstance(texts, dict) and texts
        assert all(isinstance(key, str) and key.strip() and isinstance(text, str)
                   and text.strip() for key, text in texts.items())
        catalogues[data["language"]] = texts
    assert set(catalogues) == LANGUAGES
    reference = set(catalogues["de"])
    def placeholders(value):
        return collections.Counter(field for _, field, _, _ in string.Formatter().parse(value)
                                   if field is not None)
    for language, texts in catalogues.items():
        assert set(texts) == reference, (language, reference - set(texts), set(texts) - reference)
        for key in reference:
            assert placeholders(texts[key]) == placeholders(catalogues["de"][key]), (language, key)
        print(f"PASS {language}: {len(texts)} translations and format placeholders")
    territory_data = ROOT / "Assets/data/territories.json"
    if territory_data.exists():
        territories = json.loads(territory_data.read_text(encoding="utf-8-sig"))["territories"]
        assert {"Territory." + t["id"] for t in territories} <= reference
        print(f"PASS {len(territories)} territory IDs")
    missions = ROOT / "Assets/data/missions.json"
    if missions.exists():
        data = json.loads(missions.read_text(encoding="utf-8-sig"))["missions"]
        assert {"Mission." + m["id"] for m in data if m["type"] != "DestroyPlayer"} <= reference
        print(f"PASS {len(data)} mission definitions")
    print(f"PASS {len(catalogues)} catalogues, {len(reference)} keys, "
          f"{len(reference) * len(catalogues)} translations")


if __name__ == "__main__":
    main()
