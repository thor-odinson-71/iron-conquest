# Iron Conquest – RS-03.2c Crown & Compass

## Voraussetzungen
RS-03.2b samt Styling-Hotfix ist installiert. Das Paket enthält sieben MP3s,
passende Unity-.meta-Dateien, die Credits-Texte und eine gezielte
Playlist-Migration. Keine vollständige Unity-Szene wird überschrieben;
AudioManager, AudioMixer und alle Einstellungen bleiben unverändert.

## Installation unter Ubuntu
1. Unity vollständig schließen. Lokalen Projektstand sichern.
2. ZIP in das bestehende Projektverzeichnis Risk entpacken (Dateien ersetzen).
3. Im Projektstamm ausführen:

    python3 Tools/Release/install-soundtrack.py

   Der Trockenlauf überprüft Dateihashes, GUIDs, Szenenreferenzen und die Liste
   der zu archivierenden Altdateien. Erst bei Erfolg ausführen:

    python3 Tools/Release/install-soundtrack.py --apply

   Der Installer verändert nur die serialisierte music-Liste von AudioManager
   in SampleScene.unity. Alte Musikdateien und ihre Metas sowie die bekannte
   alte Freesound-Rohdatei (sofern unreferenziert) werden mit der ursprünglichen
   Szene im Nachbarordner Risk-Audioarchiv-RS03_2c-... gesichert und aus dem
   Projekt entfernt. Keine Git-Historie wird geändert.
4. Unity öffnen und die Neuimporte abwarten. Im AudioManager-Inspector muss
   Music sieben AudioClips zeigen, ohne Missing-Einträge.
5. Play Mode: Der erste Titel startet automatisch; der Player rotiert wie
   bisher durch die Liste. Nach Ablauf des siebten Titels startet der erste.

## Abnahme
- Hauptmenü und Partie anhören; mindestens den ersten Titelwechsel abwarten.
- Musik stummschalten, Spiel neu starten, Einstellung erneut prüfen.
- UI- und Spieleffekte testen (nicht geändert).
- Im Credits-Dialog die sieben Titelnamen und die historischen Mitwirkenden
  prüfen. Optik bleibt der abgenommenen RS-03.2b-Fassung entsprechend.
- Optional erneuter Trockenlauf: keine Änderung mehr notwendig.
- Vor öffentlichem Push: bash Tools/Release/audit-release.sh; Git-Historie,
  unerkannte Audioquellen, Fonts und endgültige Projektlizenz prüfen; der Archivordner darf nicht Teil des Git-Repositories sein.

## Rückweg
Die Sicherung im ausgegebenen Nachbarordner enthält die vor der Migration
aktuelle Szene und sämtliche archivierten Altdateien mit ihren Metas.
Unity schließen. Diese Datei-Kopien zurück in die ursprünglichen Pfade
kopieren; zusätzlich den vorherigen Credits-Stand aus dem Projektbackup
wiederherstellen, sofern gewünscht. Die neuen Musikdateien können vorerst
lokal bleiben (nicht in der alten Playlist referenziert).

## Technische Daten
Sieben Originaltitel; sechs à 1:40, The Watch at Dusk 1:32,9; Gesamt 11:32,9. Stereo 48 kHz, MP3 VBR.
Die ersten drei MP3s sind bitidentisch zu den bereits abgenommenen Dateien.
Die vier ergänzenden Dateien wurden auf ähnliche integrierte Lautstärke
bei ausreichendem Spitzenpegel gemastert, mit sanften Ein-/Ausblendungen.
Bei The Watch at Dusk wurde eine fast stille Binnenpause um 7,1 s gekürzt.
Die AudioClip-Importe sind für Streaming-Hintergrundmusik konfiguriert.
Keine neuen UI-/SFX-Sounds, kein Shuffle, kein Crossfade und keine Änderungen
an der Spielmechanik. Das Paket enthält keine der ehemaligen Musikaufnahmen.
Audio-Dateien und Migration wurden technisch geprüft; Unity-Playtest und
subjektive Hörprüfung der neuen Titel stehen lokal aus.
