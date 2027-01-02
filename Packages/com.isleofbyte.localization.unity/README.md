# Isle of Byte Localization — Unity adapter (LOC-06)

## Scope
Unity 6.x, uGUI / TextMeshPro, existing .NET Standard 2.1 core.
Source package; the build script supplies the actual compiled core DLL.
No application-specific translations or gameplay code are included.

- LocalizationContext: one service per scope; lazy initialization from JSON
  TextAssets or injection of an existing AppLocalization instance.
- LocalizedText: static or parameterized TMP text, refreshed on settings changes,
  with enable/disable subscription management.
- LanguageDropdown: native language names, explicit language codes, no regional
  format change and no feedback loop on programmatic updates.
- UnityJsonCatalogueLoader: immutable core catalogue from Unity TextAssets;
  duplicate JSON properties and non-string values rejected.

Dependencies are Unity uGUI 2.0.0 (includes TMP), Unity Newtonsoft JSON 3.2.2
(already present in the inspected Iron Conquest manifest), and the core DLL.
The adapter avoids the static L facade, changes no ambient culture, and does
not enforce a singleton, persist preferences, or locate scene objects globally.
All context/binding mutations must run on Unity's main thread.

## Build
From the repository root:
```bash
bash Tools/build-unity-package.sh
```
The script builds the core, runs its regression tests, then stages the package
with the DLL under artifacts/unity/com.isleofbyte.localization.unity.
Do not install the unbuilt src package. The script refuses to overwrite an existing
artifact; stop Unity and move the old artifact aside before a new build.
The source package is not dependent on a .NET SDK after staging.

## Install into a Unity project
Use a disposable Unity 6 project first:
- Player settings: API Compatibility Level .NET Standard 2.1.
- Window > Package Manager > + > Install package from disk.
- Select the staged package.json.
- Import the Basic localization sample from the package's Samples tab.
- Follow its README. If using this package in a team, embed or distribute
  a pinned package rather than committing a workstation-specific absolute path.

## Catalogue format
One JSON TextAsset per language:
```json
{
  "language": "en",
  "texts": {
    "Menu.Play": "Play",
    "Status.Amount": "Amount: {0:N2}",
    "Status.Hidden": ""
  }
}
```
The language must match a supported CultureInfo name. Keys are case-sensitive.
Empty strings are valid and distinct from missing keys. Translation fallback
and composite formatting are handled by the core. The Newtonsoft parser also
accepts some JSON extensions; this is not a full strict JSON schema validator.
Missing/extra keys and format-placeholder QA across languages are future work.
The JSON loader is Unity-specific for now; a shared provider can later replace it.

## Integration API
Create a context on a common ancestor of localized UI elements, or assign it
explicitly. Do not initialize a context twice with different services.
```csharp
context.SetLanguage("en");
context.SetRegionalCulture("de-DE");
context.Apply("de", "en-GB"); // atomic change of both settings
statusText.SetMessage("Status.Amount", 1234.5m);
statusText.SetArguments(2345.67m);
string description = context.Get("Menu.Play");
```
For programmatically created TMP labels, create the GameObject inactive,
add LocalizedText, call Bind(context, target, key, arguments), then enable it.
On an inactive binding, changes are reflected when it is enabled again.
Dropdowns manage their own option list; do not attach conflicting selection
listeners. The host may save language and region and inject its restored
AppLocalization before any binding is enabled. For runtime-created contexts,
initialize before enabling child bindings. Formatting errors from invalid
composite templates propagate from the core; catalogue QA is a separate step.
If scene reload is disabled, Unity may retain scene state; explicitly reset
the test scene or use ordinary Play Mode reloads while verifying defaults.

## Unity tests
Install Unity Test Framework in the host (already present in Iron Conquest).
Add the package name to the top-level testables array in Packages/manifest.json,
preserving the rest of the manifest:
```json
"testables": ["com.isleofbyte.localization.unity"]
```
Window > General > Test Runner: run both EditMode and PlayMode tests.
Import TMP Essential Resources before PlayMode tests.
Test coverage: Unicode and empty translation, malformed entries, duplicate
properties/languages, independent locale settings, missing keys, rejection of
unsupported language, dynamic text arguments, inactive/reactivated binding,
and destruction without stale subscriptions.

The existing 47 core checks passed on the developer's Ubuntu workstation.
This adapter's source and packaging were inspected but neither Unity nor a .NET
SDK was available in the authoring environment. Unity compilation and tests
are required before adopting it in an application.
