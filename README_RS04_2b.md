# RS-04.2b — Map label contrast

Requires the current Iron Conquest project (RS-04.2a). Exit Play Mode.

From the Unity project root:

    python3 Tools/Release/apply-rs04-2b.py
    python3 Tools/Release/apply-rs04-2b.py --apply

After compilation, run **Tools > Iron Conquest > Apply Map Label Contrast**.
The editor creates three persistent TMP SDF material presets in
Assets/fonts/MapContrast and saves NameLabelPrefab and ArmyBadgePrefab.
No scene save is required for this prefab-only migration. Inspect the Git diff;
commit the two prefabs, their material presets and all generated Unity .meta files.

## Design

- Territory names: original dark glyph color and typeface, ivory outline,
  slight stroke strengthening. Width .38, Face Dilate .32.
- Army count: original player color, selectable ivory/dark outline,
  width .40, Face Dilate .30. At luminance below .17, use ivory; otherwise dark.
- The existing army icon receives a uGUI Outline, 1.5 canvas units in both
  axes. It follows the same contrast choice as the digits.
- Neutral white numbers use the dark outline. Owner changes update the
  contrast without modifying player colors or instantiating materials.
- Font shared materials outside the two prefabs are untouched. No changes to
  shaders, font files, coordinates, rules, localization or save format.

Tune the three presets in the Inspector if needed. The icon's contour uses the
chosen preset's Outline Color. Reapplying the menu resets the presets to the
values above, so do not rerun it after manual fine-tuning unless desired.

## Visual smoke test

Test full overview, zoom and language switch in Unity. Pay attention to
red troops on red regions, black/blue on dark regions, green and yellow on
bright regions, and the neutral white counters before the game starts.
Conquer a territory and verify the icon and numeric outline change with
the owner. Verify that the name of the Northwest Territory is legible
and longer translations and numbers are not clipped. Test both editor
and platform build. Shader/appearance tuning is not a compiled Unity test.

The guarded source installer is idempotent and aborts on unexpected source
differences. Generated materials are saved as standalone .mat assets so
they are editable and included in Unity builds.
