# RS-04.2 — Scrollbars and game localization

Requires RS-04.1a (settings localization and dropdown padding) and the existing
Isle of Byte Localization for Unity package.

## Installation

1. Save the scene and leave Play Mode. Close Unity before extraction.
   Commit or back up your existing work. The archive adds new scripts and
   replaces the six RS-04.1a catalogues; it does not overwrite scene/prefab files.
2. Extract into the Iron Conquest repository root.
3. Run:
   
       python3 Tools/Release/apply-localization-ui.py
       python3 Tools/Release/apply-localization-ui.py --apply
       python3 Tools/Release/check-localization.py

   The first command checks all 12 target files. The second applies only the
   counted source snippets, preserving other edits and line endings. On a
   mismatch the tool aborts without writing any existing C# source. Do not
   bypass the preflight or overwrite a divergent file. The catalogue check
   should report 141 keys / 846 translations, 42 territory IDs and 10 missions.
4. Open SampleScene in Unity, outside Play Mode. Run
   **Tools > Iron Conquest > Apply Scrollbar Design** and confirm.
   The player setup row prefab is saved immediately; the scene is not.
   This updates the frame created by the earlier Fix Dropdown Padding command.
5. Run **Tools > Iron Conquest > Bind Static Text Keys**. This attaches
   explicit serialized keys to recognized static captions. Review the
   scene and save it (Ctrl+S). Inspect the Git diff before committing it.

## Scope

- Native Scrollbar behavior retained, including proportional thumb size.
  The original game's slider background, green fill and gem become
  rotated art children. The scrollbar itself is not rotated. Legacy handle
  offsets are cleared. The dropdown frame padding is increased to 22 units;
  the text viewport reserves room for the scrollbar. List items use the
  caption's typeface and material. A size-change callback fits artwork,
  without allocating new UI each frame.
- Shared skin also styles the runtime Credits scrollbar using the existing
  settings slider, if present.
- The six languages include authored menu/setup/dialog headings, setup
  options, sidebar and action captions, geography, card and combat results,
  reinforcement text, missions, save/load notifications and credits.
- Geography reads by unchanged ID; mission descriptions read by unchanged
  mission ID or target player. Existing names in save data, opponent IDs,
  secret personalities, mission rules, save DTOs, dice and strategy are
  unchanged. Existing custom player names remain as supplied.
- Default newly created human names and setup options use selected language.
  Existing public player display names and historical commander proper
  names are deliberately not rewritten. Existing hidden labels in a saved
  game remain unchanged. Combat loss results use concise numeric counts.
- Static captions are bound in the scene; no blind runtime replacement of
  arbitrary text. Dynamic panels update when they next open; the map, sidebar
  and action UI refresh immediately on language changes. Settings already
  have reactive bindings from RS-04.1a. Technical logs remain German.
- Credits prose is translated, with unchanged track titles, artist names
  and attribution; content height follows the translated text.

## Acceptance checks

- Scroll the AI list from top to bottom and back: all items including
  Classic, hidden/random and each available commander are reachable and the
  gold scrollbar remains within the frame. Verify short lists hide it.
- Check settings language list and victory/difficulty selection, narrow
  window, keyboard/mouse navigation and click outside to dismiss.
- Open Credits; drag the scrollbar and scroll to the last line. Verify
  all attributions remain visible. Inspect font accents (six languages).
- Switch German → Spanish → English in the main menu and during a paused
  game. Check map, sidebar, menu, setup, cards, combat, reinforcement,
  mission screen and results; save/load and ensure display language persists.
- Change language during a game after an action. Ensure selection, armies,
  game state and opponent IDs are unchanged. Existing saved names remain.
- Verify static menu captions (German source expected) and any customized
  scene captions not covered by the authoring migration; report remaining
  texts for the final localization QA pass.
- Run the existing simulation self-test.

## Verification

The source edit tool was tested against the locally assembled RS-03/04
source base, including repeat execution and refusal to write on conflict.
Catalogue parity, numbered format fields, IDs and scrollbar anchor
arithmetic were checked. No Unity editor or .NET SDK was available in the
authoring workspace. Actual Unity compilation, masks, layout, font glyphs,
and all interactive gameplay checks must be verified in the user project.
