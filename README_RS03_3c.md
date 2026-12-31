# RS-03.3c – Lizenzpaket

Dieses Paket setzt die Entscheidung vom 30.12.2026 um:
MIT für den eigenen Quellcode, CC BY 4.0 für die eigenen Medien.
Drittmaterial behält seine bestehenden Lizenzen.

## Installation
ZIP im Projektstamm entpacken. Es enthält nur Dokumentation,
Lizenztexte und das aktualisierte Asset-Verzeichnis. Keine Unity-Szene,
keine C#-Datei und keine Mediendatei wird verändert.

## Lokale Prüfung
1. Änderungen in LICENSE, LICENSE_SCOPE.md und MEDIA_LICENSE.md lesen.
2. Historische Credits und aktualisiertes ASSET_MANIFEST.csv prüfen.
3. In der bereits vorhandenen .gitignore ggf. ergänzen:
   /linux/
   /.agents/
   /.claude/
   /Assets/_Recovery/
   /Assets/_Recovery.meta
   Keine alten Builds, Backups oder lokalen Agenteneinstellungen publizieren.
4. `bash Tools/Release/audit-release.sh` ausführen.
5. `git status --short --untracked-files=normal` und
   `git ls-files --cached --others --exclude-standard` prüfen.
6. TMP-Ressourcen, Font-Ableitungen und die übrigen Drittkomponenten vor
   der öffentlichen Freigabe prüfen. Die Medienliste beruht auf dem
   übermittelten Projektstand und der lokalen Audio-/Font-Inventur;
   zusätzliche lokale Assets können vorhanden sein.
7. Erst nach dieser Prüfung den initialen Commit vorbereiten. Kein Push,
   kein öffentliches Repository und keine Veröffentlichung durch dieses Paket.

Der vollständige englische CC BY 4.0 Lizenztext stammt aus SPDX; die offizielle
Fassung ist unter https://creativecommons.org/licenses/by/4.0/legalcode.en
verfügbar. Der Copyright-/Attributionsname ist wie im bestehenden Spiel
und den Credits "Isle of Byte". Sollte ein anderer Name gewünscht sein,
vor der ersten Freigabe in allen Lizenzdateien konsistent ändern.
