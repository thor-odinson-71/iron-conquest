# Iron Conquest – RS-03.2a – Original Sound Design

Basis RS-02.7b. Austauschpaket mit zehn neu generierten, originalen MP3-Dateien
(Sound / OpenAI), ohne Verwendung der bisherigen Aufnahmen als Vorlage.
Keine Änderungen an C#, Szenen, Prefabs, Mixer oder Unity-Metadaten.

## Installation

1. Unity Play Mode verlassen. Bestehende Audiodateien separat sichern:
   ```bash
   cd "/mnt/data/Programmierung/Unity Projekte/Risiko/Risk"
   backup="$HOME/IronConquest-Audio-Backup-$(date +%Y%m%d-%H%M%S)"
   mkdir -p "$backup"
   cp -a Assets/Sound/SFX "$backup/"
   ```
2. ZIP im Projektordner entpacken und die zehn MP3-Dateien in Assets/Sound/SFX
   ersetzen. Vorhandene .meta-Dateien unbedingt behalten.
3. Die alte Rohaufnahme 217482__abstraktgeneriert__clicks.wav (mit ihrer .meta)
   aus dem Projekt nehmen, nachdem sie im Backup gesichert wurde.
   In der vorliegenden Quellbasis ist ihr GUID in keinem anderen Asset
   referenziert. Das bitte in deinem aktuellen Projekt nochmals prüfen.
   Nicht die gesamte SFX-Mappe entfernen.
4. Unity neu importieren lassen. Sounds und Musik in Settings getrennt prüfen.

## Abnahme

- Klicks/Hover: kurz, leise, nicht störend.
- Würfelwurf, Gewinn/Verlust einer Würfelrunde: klar unterscheidbar.
- Eroberung, Phasenwechsel, Niederlage, Sieg: passende Akzente.
- Master/Musik/SFX-Lautstärke und Stummschaltung funktionieren.
- Sieg- und Niederlagensignal werden vollständig und ohne Unterbrechung abgespielt.

Die Dateien sind MP3, stereo, 48 kHz; Dauer wurde an den bisherigen Dateien
orientiert. Bei sehr kurzen Sounds enthält MP3 zusätzliche Encoder-Frames;
dekodierte Nutzsignale wurden auf die Zielzeiten zugeschnitten. Siegesfanfare
am Ende ausgeblendet, Eroberungssignal mit kurzer Raumreflexion nachbearbeitet.
Die Dateien wurden auf Dekodierbarkeit, Pegel und Dauer geprüft. Ein vollwertiger
akustischer Hörtest und Unity-Laufzeittest waren in der Arbeitsumgebung nicht
möglich.

## Lizenz-/Veröffentlichungsstatus

ASSET_MANIFEST.csv, CREDITS.md und THIRD_PARTY_NOTICES.md sind Arbeitsstände für
die neue versionierte Lizenzdokumentation, noch keine abschließende Freigabe.
Die sechs bestehenden Hintergrundmusikstücke und die Fonts sind nicht Bestandteil
dieses Austauschpakets. Pixabay-Rohdateien bis zur Freigabe nicht in ein öffentliches
Repository aufnehmen. Für die US-Army-Aufnahmen muss die Identität des konkreten
Masters verifiziert werden. Lizenztexte der tatsächlich installierten Font-Versionen
noch beilegen. Die alte WAV-Quelle bleibt dokumentiert, auch wenn sie aus dem Projekt
entfernt wird. Falls Git bereits benutzt wird, auch dessen Historie vor einer
öffentlichen Freigabe auf nicht freigegebene Assets prüfen.

Die generierten Effekte sind nicht von den früheren Künstlern übernommen.
Credits-Dialog folgt nach Bestätigung dieses Pakets und Abschluss der Lizenzprüfung.
