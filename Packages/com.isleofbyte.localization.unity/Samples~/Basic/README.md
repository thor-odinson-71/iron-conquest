# Basic localization sample

Import TMP Essential Resources if the project does not already contain them.

1. Import this sample using Package Manager.
2. Create an empty Canvas (or use an existing Canvas).
3. Add a child GameObject named Localization and attach LocalizationContext.
4. Assign the imported de.json and en.json TextAssets to Catalogues.
5. Set fallback language to en, initial language to de, initial regional culture to de-DE.
6. Under Localization, add a TextMeshPro UI Text. Attach LocalizedText.
   Set Key to Menu.Title. Context and Target may be explicit or auto-resolved
   from the parent and the same GameObject.
7. Under Localization, add a TextMeshPro Dropdown. Attach LanguageDropdown.
   Enter Play Mode. Select English and Deutsch.
8. Add two buttons and configure their On Click events to call
   LocalizationContext.SetRegionalCulture(string), with de-DE and en-GB.
   Regional culture must not change the selected language.

For a dynamic text, supply arguments in code:
```csharp
amountText.SetMessage("Status.Amount", 1234.5m);
```
The rendered value is `Betrag: 1.234,50` with German text and German region,
and `Betrag: 1,234.50` with German text and British region.

The sample does not overwrite scene files, add fonts, persist preferences or
modify any existing UI. Assign a TMP font asset with the necessary glyphs.
