# RS-04.2c — Adaptive Map Contrast

Requires RS-04.2a and RS-04.2b installed. Exit Play Mode. Save local work.
From the Unity project root:

    python3 Tools/Release/apply-rs04-2c.py
    python3 Tools/Release/apply-rs04-2c.py --apply

After compilation, run **Tools > Iron Conquest > Apply Adaptive Map Contrast**.
This creates four NEW material presets in Assets/fonts/MapContrast and assigns
them to the NameLabelPrefab and ArmyBadgePrefab. Existing RS-04.2b presets and
font assets are preserved. Do not run the old Apply Map Label Contrast menu.
No scene save is required for the prefab migration.

## Implementation
- Read & Write is enabled only on the visible map texture world_with_bg.png.
  The service reads the imported base pixels once per map. CPU memory grows by
  the readable texture copy and one Color32 array (4 bytes per pixel each,
  e.g. about 32 MiB total for two 2048x2048 RGBA32-equivalent copies).
- Samples 15 points inside the generated text bounds and icon rect, transformed
  to map UV coordinates. The existing neighbor and selection overlay arrays
  participate in the alpha compositing in layer order.
- Compares relative luminance contrast for ivory and dark brown, combining
  average log contrast and a penalty for the worst sample. Player hue provides
  a secondary decision term for the icon edge only.
- Names and army digits use dynamic light/dark faces with a thin inverse outline.
  Icons retain their player tint; their outline selects light/dark independently.
- Dirty events: labels created, language change, army count or owner change,
  overlay texture updates, visibility changes and map rect resizing.
  No per-frame pixel readback, no material copies per label, no custom shader.
- Font asset stays the one already assigned in each prefab. No gameplay,
  localization keys, territory data, positions or save format are changed.
- Fallback: if the visible map is unreadable, a warning is logged and legacy
  styling remains. If the editor migration was not run, material fields will
  not be configured for adaptive names.
- New presets intentionally use conservative values: names outline .10 /
  face dilate .25, digits .14 / .20, icon outline distance 1.2. Tune in Inspector.
  Re-running the new menu regenerates these default values.

## Local smoke test
1. At overview zoom examine Alaska, Northwest Territory, Greenland, Ukraine,
   North Africa and Argentina. On light areas text is dark; on dark areas light.
2. Check all six player colors. Numbers follow the background, icons follow the owner.
3. Select/deselect a territory, attack, conquer, and station armies; inspect
   selected and neighbor overlays for refreshed contrast. Verify 1/2/3-digit counts.
4. Switch languages (long names), pan/zoom, resize, then load a saved game.
5. Confirm no exceptions, no repeated material allocation, and readable labels.
6. Review and commit changed code, importer .meta, both prefabs plus the four
   new .mat assets and corresponding Unity .meta files.

Source installer and deterministic contrast math checked outside Unity. Local
Unity compilation and visual/player testing still required. Sampling is an
approximation, not a guarantee of legibility on mixed-color coastlines or
at extremely small screen sizes.
