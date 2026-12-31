# Iron Conquest – RS-03.2b: Credits and license notices

Baseline RS-02.7b plus accepted RS-03.2a. Copy into the project root and replace
the listed source files. Do not copy over scene or prefab files; none are included.

## UI
- Small "Mitwirkende" button in the main menu footer. Original six buttons remain.
- Uses the existing SettingsPanel parchment sprite and its TMP font assets.
- Scrollable credits with artists, fonts, original sound effects and historical recognition.
- "Zurück", Escape or the menu button return to the main menu. The AI stays paused
  while in the credits and while back in the main menu. Resume only through the usual command.
- Uses the existing ModalRootUI blocker and menu state checks.
- Uses the public project name Isle of Byte, not the developer's personal full name.

## License documents
Five original upstream Google Fonts OFL notices (verified Git blob SHA) and the existing
Liberation Sans OFL are under Licenses/Fonts. Their correspondence to the exact local TTF
versions still needs checking. Original music remains unchanged; source distribution is
not yet cleared. CREDITS.md, THIRD_PARTY_NOTICES.md and ASSET_MANIFEST.csv replace the
RS-03.2a drafts. Manifest covers listed audio/font assets, not every artwork or dependency.

## Verify
Exit Play Mode, extract, let Unity import the new script meta. Start the game.
1. Open Mitwirkende from the startup menu; scroll to the bottom.
2. Close with Zurück and reopen; the text starts at the top.
3. Close with Escape; menu remains visible.
4. Open menu during an opponent turn; open credits; verify AI stops.
5. Close credits; return to main menu, then explicitly resume. Verify exactly one turn continuation.
6. Settings and all other menu operations work as in RS-02.7b.
7. Check readability in 16:9 and a smaller window; report screenshots if controls overlap.
8. Run existing core self-test as usual.
9. From project root run: bash Tools/Release/audit-release.sh
   This is read-only. Paste the output for license checks and Git preparation.

The new UI is constructed at runtime. Unity and .NET were not available in the
preparation environment; static source and archive checks only. No public repository
was created. No Git history was modified, no release license selected and no background
music changed. Final public release is blocked on the remaining rights and Git checks.
