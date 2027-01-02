# RS-04.1a — Dropdown frame padding

The existing ScrollRect templates use AutoHideAndExpandViewport. That mode
drives the viewport dimensions and can overwrite an authored inset.
TMP also sizes its generated dropdown root to the item content height.
A vertical inset on the old viewport alone can therefore remove visible space
from the first and last rows.

The migration separates the decorative Image from the logical popup:
- a noninteractive copy of the original frame extends 12 UI units above and
  below the scrolling area;
- fixed horizontal viewport insets, ordinary AutoHide scrollbar behavior;
- 24-unit item rows; up to six visible entries, larger lists remain scrollable;
- dedicated checkmark and label areas, caption inset and text autosizing;
- existing sprite, font, selection, UnityEvents and game behavior are preserved.
The original root graphic remains in place and becomes transparent.

## Installation
1. Close Unity or exit Play Mode; unpack the ZIP in the game repository root.
2. Open Unity and SampleScene.
3. Choose Tools > Iron Conquest > Fix Dropdown Padding.
4. Confirm the dialog, review the result and save SampleScene (Ctrl+S).
   The player setup row prefab is saved by the migration. Review/revert it with
   Git if required. The scene migration supports Undo before saving.
5. Enter Play Mode. The language dropdown is cloned from the corrected
   difficulty row; the migration must therefore be run in Edit Mode.
6. Verify all six languages, the short victory list, the difficulty list and
   the larger AI-character dropdown (scrolling, first/last item, checkmark,
   click, selected value). Test with a narrower game window as well.

The menu command targets the active SampleScene and the authored player row
prefab only. It ignores incompatible template hierarchies rather than guessing,
and skips already migrated templates. It is not a permanent per-frame runtime
operation. No scene/prefab is overwritten by ZIP extraction.

Expected existing source: four authored dropdowns in SampleScene and one in the
player row prefab. If the scene has changed, counts can differ. The exact visual
padding choice (12 units) is a starting point for the current decorated frame.
The authoring environment has no Unity editor; actual visual verification,
compiler checks and scrolling must be performed in the user project.

## Mute labels

This patch also replaces the RS-04.1 SettingsUI and SettingsLocalizationUI
sources with a narrowly scoped change: the three serialized Toggle references
are passed to the settings localization component, and their existing TMP
labels bind to Settings.Audio.Mute. All six JSON catalogues add this one key.
The audio model, mute state, saved values, checkbox graphics and button
listeners are unchanged. Existing RS-04.1 metadata is retained.

Run the existing catalogue check:
    python3 Tools/Release/check-localization.py

Expected: 6 catalogues, 14 keys, 84 translations.
Check mute captions in all languages and switch each toggle on/off while
confirming audio still follows the toggle state.
