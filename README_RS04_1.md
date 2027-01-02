# RS-04.1 — Localization foundation

## Scope

Iron Conquest 1.1.0 development step. This patch targets the existing 1.0.0
SettingsUI.cs (Git blob 389156c9ceb88d38e35e1cb493f57817a4439efe).
The installed Isle of Byte Localization for Unity 0.1.0 package is required.
No scene, prefab, graph, save DTO, AI, rules, audio settings or game-manager
file is changed. The misspelled existing SettiongsUI name is retained for scene
compatibility; the new types have matching file names.

- GameLocalization creates one persistent application context before the first
  scene, loading all language TextAssets in Resources/Localization.
- LocalizationPreferenceStore owns PlayerPrefs language and region keys.
  Existing saves and audio settings are untouched. German and de-DE are defaults.
  An unsupported stored language or invalid stored region falls back separately.
- SettingsLocalizationUI extends the existing panel at runtime. It reuses the
  actual difficulty dropdown row art and fonts, enlarges the parchment by 60
  canvas units and appends the language row after audio. Inherited dropdown
  listeners are replaced, so language selection cannot invoke difficulty changes.
- Settings labels and existing dropdown captions are translated now. Option
  order, values and interactability remain unchanged. Other panels remain
  German until RS-04.2/03. All six languages currently contain the settings keys.
- Language changes apply immediately and are saved with PlayerPrefs.Save().
  Regional culture remains independent, with default de-DE; no regional format
  UI is introduced in this step.
- Runtime bindings use the already installed UPM adapter and do not duplicate
  its DLL or configure a separate static L facade.
- The package is still a local development dependency. A portable pinned
  package and author metadata are release work, not part of this patch.

## Installation

Close Unity. Check the existing SettingsUI.cs for uncommitted changes before
unpacking (the UPM manifest will already have a local modification, which is not
overwritten). Back up SettingsUI.cs if you changed it locally.

    git diff -- Assets/Scripts/UI/SettingsUI.cs
    git hash-object Assets/Scripts/UI/SettingsUI.cs

The expected Git blob is listed above. If the hash differs because the local
file uses different line endings, inspect the diff; the only edits are a using
directive, one Install call after BindEvents and one FlushSettings call in Confirm.
Do not overwrite divergent local edits.

Unpack the ZIP at the game repository root, not the localization repository.
Run:

    python3 Tools/Release/check-localization.py

Open Unity, let scripts compile, launch the game, go to Settings.

## Acceptance checks

1. Fresh install/default German: all existing settings visible; language row
   with the same gold dropdown styling. Check glyphs and text width.
2. Select English: all settings labels, difficulty and victory options change
   immediately. Other screens are intentionally not translated yet.
3. Select each language; check accented labels, option clipping and dropdown
   position. The original TMP fonts are retained; glyph coverage may need
   expansion during RS-04.4.
4. Select a language, change sound settings, close/reopen settings. Neither
   language selection nor sound settings should reset or affect each other.
5. Start and load a game. Victory/difficulty must be disabled as before;
   Language must remain enabled when the settings panel is available. Verify
   no change to the active player, turn phase, army counts or existing selection.
6. Exit and restart; selected language must survive. Switch back to German.
7. Run the existing headless regression test:

       dotnet run -c Release --project Tools/IronConquest.Simulation -- self-test

   Core simulation files are unchanged.

The catalogue check and patch source checks were run in the authoring workspace.
No Unity editor or .NET SDK was available here, so Unity compilation, rendering,
persistence and the headless regression run must be verified locally first.
