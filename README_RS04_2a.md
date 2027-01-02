# RS-04.2a — Scrollbar margins and localized map labels

Requires RS-04.2 installed. Exit Unity Play Mode and save the scene before installation.

From the Unity project root:

    python3 Tools/Release/apply-rs04-2a.py
    python3 Tools/Release/apply-rs04-2a.py --apply
    git diff --stat

After Unity recompiles, open SampleScene outside Play Mode. Run
**Tools > Iron Conquest > Apply Scrollbar Design**, confirm, then save the scene.
This reapplies the existing artwork without duplicating it.

## Changes
- Sliding Area: symmetric normalized 13% inset at both track ends, horizontal
  and vertical, matching the existing slider's ornamental end caps. No new sprites.
- Player setup: fixed 23-unit right gutter and symmetric 4-unit outer track
  insets; AutoHide rather than AutoHideAndExpandViewport (which drove the track
  with an asymmetric reservation for the unused horizontal scrollbar).
- Map: Show Names At Overview defaults to true. The old absolute zoom threshold
  is still available if the option is deliberately disabled in the Inspector.
  Name-label visibility also refreshes on map fit/reset, canvas dimensions change
  and language changes. Empty/missing territory translations fall back to the
  existing display name.
- No changes to language catalogues, territory IDs, map coordinates, gameplay,
  or save format.

## Unity smoke test
1. Open player setup with 2 and 6 players. Scroll to both endpoints: first
   and last rows fully reachable, green thumb stays inside the gold end caps.
2. Open long dropdowns and Credits; test drag, wheel and selection.
3. At startup and during play, all 42 territory labels are visible at the
   fitted overview. Zoom, reset, resize and switch between German and Spanish;
   confirm names update and army badges are unchanged.
4. Save the scene and check Git diff.

The installer was checked against the reconstructed RS-04.2 source, including
idempotence and conflict rejection. Unity rendering and compilation require
the local editor; this is not a tested Unity build.
