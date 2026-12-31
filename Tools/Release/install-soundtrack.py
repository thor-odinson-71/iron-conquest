#!/usr/bin/env python3
"""Safely migrate SampleScene's existing AudioManager playlist. Dry-run by default."""
import argparse
import datetime
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[2]
MUSIC = ROOT / "Assets/Sound/Music"
SCENE = ROOT / "Assets/Scenes/SampleScene.unity"
MANIFEST = ROOT / "Tools/Release/soundtrack.json"
AUDIO_MANAGER = "3a1754f693b806a4889a4f89b2f87282"
OLD = {
    "freesound_community-boismortiers-concerto-for-five-flutes-no-4-mvt-ii-allegro-36.mp3": "ccf9fc65b97aeba4ca6668ce4c613e89",
    "freesound_community-reveille-variationdrum-callslow-scotchquick-scotchyankee-doodlemont-35.mp3": "189042defcd57c94290f36d017b6e3f1",
    "freesound_community-simple-giftssimple-interludestorm-in-the-valley-from-the-simple-gifts-show-13.mp3": "ab33cb72e881be84a81cfd6fe50d3204",
    "freesound_community-the-presidents-march-33.mp3": "ae0cc5a02fc16ea4cb8597cc6fafb559",
    "juliush-waldhorn-orchester-french-horn-orchestra-2778.mp3": "b2f102733de6ca54883fff60e375deb4",
    "nesrality-edvard-grieg-morning-mood-remix-full-orchester-113029.mp3": "6fb4386e9a1527c4c85f0af510ec2f08",
}
GUID = re.compile(r"(?m)^guid: ([0-9a-f]{32})\s*$")

def fail(message):
    raise RuntimeError(message)

def guid(p):
    m = GUID.search(p.read_text(encoding="utf-8-sig"))
    if not m:
        fail(f"Keine gültige GUID: {p}")
    return m.group(1)

def atomic_write(path, data):
    fd, temp = tempfile.mkstemp(prefix=".soundtrack-", suffix=".tmp", dir=path.parent)
    try:
        with os.fdopen(fd, "wb") as stream:
            stream.write(data)
            stream.flush()
            os.fsync(stream.fileno())
        shutil.copymode(path, temp)
        os.replace(temp, path)
    finally:
        if os.path.exists(temp):
            os.unlink(temp)

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--apply", action="store_true", help="Playlist umstellen und alte Dateien außerhalb des Projekts archivieren")
    args = parser.parse_args()
    tracks = json.loads(MANIFEST.read_text(encoding="utf-8"))["tracks"]
    target_guids = [t["guid"] for t in tracks]
    if not tracks or len(set(target_guids)) != len(tracks):
        fail("Playlist-Manifest ist ungültig.")
    for t in tracks:
        p = MUSIC / t["file"]
        meta = p.with_name(p.name + ".meta")
        if not p.is_file() or not meta.is_file() or guid(meta) != t["guid"]:
            fail(f"Datei oder Meta passt nicht: {p}")
        if hashlib.sha256(p.read_bytes()).hexdigest() != t["sha256"]:
            fail(f"Prüfsumme stimmt nicht: {p.name}")

    # Scan current asset identity; no assumption that the local scene is untouched.
    owners = {}
    for meta in (ROOT / "Assets").rglob("*.meta"):
        try:
            g = GUID.search(meta.read_text(encoding="utf-8-sig", errors="replace"))
        except OSError as e:
            fail(str(e))
        if g:
            owners.setdefault(g.group(1), []).append(meta)
    for t in tracks:
        expected = MUSIC / (t["file"] + ".meta")
        if owners.get(t["guid"]) != [expected]:
            fail(f"GUID-Kollision für {t['file']}: {owners.get(t['guid'])}")

    original = SCENE.read_bytes()
    source = original.decode("utf-8")
    nl = "\r\n" if "\r\n" in source else "\n"
    docs = list(re.finditer(r"(?m)^--- !u!114 &\d+[^\r\n]*\r?\n[\s\S]*?(?=^--- !u!|\Z)", source))
    managers = [m for m in docs if f"guid: {AUDIO_MANAGER}" in m.group() and "  musicSource:" in m.group()]
    if len(managers) != 1:
        fail(f"Genau ein AudioManager erwartet, gefunden: {len(managers)}")
    manager = managers[0]
    # Replace only the serialized playlist, not the mixer, sources or clips.
    lists = list(re.finditer(r"(?m)^  music:(?: \[\])?\r?\n(?:  - \{[^\r\n]+\}\r?\n)*", manager.group()))
    if len(lists) != 1:
        fail("Playlist konnte nicht eindeutig gelesen werden.")
    playlist = lists[0]
    refs = re.findall(r"guid: ([a-f0-9]{32})", playlist.group())
    if not refs or any(g not in set(OLD.values()) | set(target_guids) for g in refs):
        fail("Unbekannte Playlist-Einträge: bitte Szene manuell prüfen.")
    newlist = "  music:" + nl + "".join(
        f"  - {{fileID: 8300000, guid: {g}, type: 3}}" + nl for g in target_guids
    )
    start, stop = manager.start() + playlist.start(), manager.start() + playlist.end()
    changed = (source[:start] + newlist + source[stop:]).encode("utf-8")
    old_guids = set(OLD.values())
    if any(g.encode() in changed for g in old_guids):
        fail("Alte Musik wird noch an anderer Stelle in SampleScene referenziert.")

    # Archive only known originals, with their original .meta. Never archive arbitrary audio.
    archive_files = []
    for name, g in OLD.items():
        p, meta = MUSIC / name, MUSIC / (name + ".meta")
        if meta.exists() and guid(meta) != g:
            fail(f"Unerwartete GUID der Altdatei: {meta}")
        if any(owner != meta for owner in owners.get(g, [])):
            fail(f"Alt-GUID wird an anderem Ort verwendet: {g}")
        archive_files += [x for x in (p, meta) if x.exists()]
    # The known legacy raw click source was replaced in RS-03.2a; archive only if unreferenced.
    raw = ROOT / "Assets/Sound/SFX/217482__abstraktgeneriert__clicks.wav"
    rawmeta = raw.with_name(raw.name + ".meta")
    if rawmeta.exists():
        old_guids.add(guid(rawmeta))
    archive_files += [x for x in (raw, rawmeta) if x.exists()]
    # Check all Unity text-serialized assets for old GUIDs, not just the sample scene.
    for p in (ROOT / "Assets").rglob("*"):
        if p.suffix.lower() not in {".unity", ".prefab", ".asset", ".controller", ".overridecontroller", ".playable", ".mixer", ".mat"}:
            continue
        data = changed if p == SCENE else p.read_bytes()
        if any(g.encode() in data for g in old_guids):
            fail(f"Alte Audio-GUID noch referenziert in {p.relative_to(ROOT)}; nichts geändert.")

    print(f"Neue Playlist: {len(tracks)} Tracks")
    for t in tracks:
        print("  " + t["file"])
    print(f"Zu archivierende Altdateien: {len(archive_files)}")
    for p in archive_files:
        print("  " + str(p.relative_to(ROOT)))
    if changed == original and not archive_files:
        print("Bereits migriert; keine Änderungen notwendig.")
        return
    if not args.apply:
        print("Trockenlauf erfolgreich. Unity schließen und erneut mit --apply ausführen.")
        return

    stamp = datetime.datetime.now().strftime("%Y%m%d-%H%M%S-%f")
    backup = ROOT.parent / (ROOT.name + "-Audioarchiv-RS03_2c-" + stamp)
    backup.mkdir(mode=0o700)
    for p in [SCENE] + archive_files:
        dest = backup / p.relative_to(ROOT)
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(p, dest)
    removed = []
    try:
        atomic_write(SCENE, changed)
        for p in archive_files:
            p.unlink()
            removed.append(p)
    except Exception:
        for p in removed:
            shutil.copy2(backup / p.relative_to(ROOT), p)
        atomic_write(SCENE, original)
        raise
    print(f"Migration erfolgreich. Originale und Szenenbackup: {backup}")

if __name__ == "__main__":
    try:
        main()
    except (RuntimeError, OSError, ValueError, KeyError) as e:
        print(f"ABBRUCH: {e}", file=sys.stderr)
        sys.exit(1)
