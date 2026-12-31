# Development

## Layout

| Path | Responsibility |
| --- | --- |
| Assets/Scripts/GamePlay/Core | Unity-independent rules, strategy and simulation |
| Assets/Scripts/GamePlay/Core/Strategy | Decision engine, profiles, opponent selection |
| Assets/Scripts/GamePlay/Core/Simulation | Headless match execution and state |
| Assets/Scripts/Player | Unity AI integration and player setup |
| Assets/Scripts/GamePlay | Session and gameplay services, save mapping |
| Assets/Scripts/UI | Menus, overlays and battle presentation |
| Assets/Tests/EditMode | Unity Edit Mode regression tests |
| Assets/data | Territory topology and mission definitions |
| Tools/IronConquest.Simulation | .NET 10 command-line simulation and analysis |

The simulation project links the actual shared core C# sources instead of
requiring a second rules implementation. It does not execute Unity animations,
input, UI or serialization callbacks. Changes to turn flow or UI must also be
tested in Unity.

## Tests

In Unity use Window > General > Test Runner, select EditMode and run all tests.
Test actual game flow in Play mode as well. From the project root:

```bash
dotnet run -c Release --project Tools/IronConquest.Simulation -- self-test
```

## Tournament example

```bash
dotnet run -c Release --project Tools/IronConquest.Simulation -- tournament \
  --games 60 \
  --seed 3000 \
  --max-turns 400 \
  --workers 4 \
  --profiles napoleon-adaptive,genghis-adaptive,hannibal-adaptive,fabius-adaptive,alexander-adaptive,caesar-adaptive \
  --output SimulationResults/readme-example
```

The example uses adaptive variants (as used by personality-enabled runtime AI).
To test normal difficulty, append `-normal` to each profile. Bare IDs use the
reference strategy, not the adaptive variant. Output directories must be new.
The tournament rounds the requested match count up to a complete rotation
block. The turn limit counts individual player turns. See the tool's help:

```bash
dotnet run --project Tools/IronConquest.Simulation -- --help
```

Use serial or parallel matches with reproducible seeds and rotated seats.
Review match outcomes, losses, cards and behavioral fingerprints, not only win
rates. A headless test is not a full Unity integration test.

## Contributions

- Keep rules and scoring changes in the shared core where possible.
- Keep the existing Unity asset GUIDs when moving or editing assets.
- Add a focused regression test for behavior changes.
- Describe changes and test results in pull requests.
- Only contribute media you have the right to distribute, and update the
  asset manifest and relevant notices. See LICENSE_SCOPE.md.

Do not commit generated binaries or results. Never change third-party license
terms to the project's MIT or CC BY terms.
