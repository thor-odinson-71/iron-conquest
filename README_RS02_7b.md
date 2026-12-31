# Iron Conquest – RS-02.7b: Einstellungen und Audio

Basis: RS-02.7a. Nur Quellcode, neue Tests und zugehörige neue .meta-Dateien.
Vor dem Entpacken Unity Play Mode verlassen. Bestehende Dateien ersetzen.
Szenen, Prefabs, Audio-Assets, KI-Strategien und Karten bleiben unverändert.

## Fehlerbehebung

- PlayerPrefs werden in Awake gelesen, die Mixer-Pegel erst in Start angewendet.
- Mute wird zusätzlich an den drei AudioSources durchgesetzt; ein fehlgeschlagenes
  SetFloat wird mit Parametername protokolliert. Für nicht angewendete Pegel gibt
  es einen AudioSource-Fallback. Die ursprünglichen Source-Pegel bleiben erhalten.
- Master-Mute übersteuert beide Kanäle, ohne deren Mute-Status oder Pegel zu ändern.
  Musik und die gemeinsame Gruppe Spiel-/UI-Effekte bleiben getrennt. Nullpegel
  bleibt exakt null; Aufheben der Stummschaltung stellt den gespeicherten Pegel wieder her.
- UI/SFX nutzen denselben Wert. Bestehende SFX-Prefs haben Vorrang, falls vorhanden,
  sonst wird der bisherige UI-Wert geladen. Beide alten Keys werden synchron geschrieben.
- Dialog liest die Werte ohne Change-Events; Listener werden einmal in Awake registriert.
- Änderungen werden unmittelbar gespeichert; fehlgeschlagene Audio-Speichervorgänge
  werden bei Bestätigung oder Beenden erneut versucht.
- Gespeicherte Spielvorgaben (Siegbedingung/KI-Schwierigkeit) beim Spielstart lesen;
  während eines Spiels sind die entsprechenden Controls weiterhin gesperrt.
  Der Siegmodus eines geladenen regulären Spielstands wird aus vorhandenen Missions-IDs
  bestimmt, nicht aus der aktuellen Einstellung (kein Formatwechsel).
- Bestehende PlayerPrefs werden nicht gelöscht.

## Abnahme auf Ubuntu

1. Spiel starten und Einstellungen öffnen. Master 70 %, Musik 25 %, Effekte 50 %.
2. Musik stummschalten; Klick-/Spieleffekte bleiben hörbar.
3. Effekte stummschalten; beide Effekttypen sind stumm. Musik wieder aktivieren.
4. Gesamtsound stummschalten und wieder aktivieren. Individuelle Stummschaltungen
   und Reglerwerte bleiben erhalten. Einen Slider auf 0 ziehen und wieder höher.
5. Dialog mehrfach öffnen und schließen; Werte und Häkchen dürfen sich nicht verändern.
6. Spiel bzw. Unity vollständig beenden und neu starten. Einstellungen vergleichen
   und tatsächliche Wiedergabe prüfen. Beide Tests auch mit laufendem KI-Spiel.
7. Siegbedingung/Schwierigkeit im Hauptmenü ändern, beenden, neu starten und
   das Spielersetup prüfen. Einen gespeicherten Missions- bzw. Welteroberungsspielstand
   mit jeweils anders eingestelltem Standard laden und den Siegmodus prüfen.
8. Unity Console auf Warnungen mit "AudioMixer" oder "konnte nicht gespeichert werden"
   kontrollieren. Im Fall eines Persistenzfehlers die PlayerPrefs-Datei und Rechte
   prüfen (Ubuntu: find "$HOME/.config/unity3d" -type f -name prefs -print).

## Tests

Neue AudioPreferenceRulesTests in Unity Edit Mode. Zusätzlich:
    dotnet run --project Tools/IronConquest.Simulation -- self-test

Quell- und ZIP-Struktur statisch geprüft. .NET und Unity stehen in der
Arbeitsumgebung nicht zur Verfügung; die Tests und die tatsächliche Audiowiedergabe
konnten nicht ausgeführt werden. Der Mixer selbst war in der selektiven Quellbasis
nicht enthalten, daher konnten die exponierten Mixer-Parameter nicht unmittelbar
geprüft werden.
