<div align="center">
  <img src="docs/screenshots/title.webp" alt="Iron Conquest title screen" width="900">

  # Iron Conquest

  **Conquer the world. Outsmart your rivals.**

  An open-source, turn-based strategy game for up to six players, human or AI,
  featuring six distinctive AI personalities, tactical warfare, strategic conquest,
  and an original orchestral soundtrack inspired by the 17th and 18th centuries.
</div>

## The game

Iron Conquest is a turn-based world-conquest game. Assemble your forces,
choose your battles, secure your borders and work towards victory. Every
player faces the same game rules; the challenge comes from strategic decisions,
rival commanders and the uncertainty of dice.

- Local games for **2–6 players**, with human and computer-controlled seats.
- Two victory conditions: secret missions or world domination.
- Reinforcement, attack and troop movement phases; territory and continent bonuses.
- Bonus cards, save/load, configurable difficulty and audio settings.
- A parchment-and-gold interface, commander portraits and contextual territory information.
- Original seven-track orchestral soundtrack, *Crown & Compass*.

The interface supports **German, English, Spanish, French, Italian and Portuguese**.
Change the language in Settings. Country labels and game messages follow your selection.
Map labels adapt their contrast to the underlying territory colours.

## Gameplay

![A live attack, highlighted territories and the commander information sidebar](docs/screenshots/ai-battle.webp)

Plan each turn, reinforce your frontiers and follow every attack through the
territory information panel. Dice results resolve the battle; after a conquest,
choose how many troops to move into the captured territory.

| Combat results | Troop movement |
| --- | --- |
| [![Attack and dice results](docs/screenshots/battle.webp)](docs/screenshots/battle.webp) | [![Troop movement after conquest](docs/screenshots/troop-movement.webp)](docs/screenshots/troop-movement.webp) |

[View all eight screenshots](docs/screenshots/README.md).

## Commanders

Choose opponents explicitly, let the game select them at random, or face
unknown opponents whose identity remains hidden. Classic AI is also available.
Personality and difficulty are separate design concepts; the easy mode uses
the classic approach.

![Player setup with Napoleon, Hannibal and an unknown AI opponent](docs/screenshots/player-setup.webp)

| Commander | Gameplay personality |
| --- | --- |
| Napoleon | Offensive expansion with a preference for completing strategic objectives. |
| Genghis Khan | Fast, bold expansion and sustained offensive pressure. |
| Hannibal | Tactical opportunities, efficient attacks and exploitation of weak positions. |
| Fabius Maximus | Defence, preservation of forces and selective attacks. |
| Alexander the Great | Concentrated offensives towards a chosen objective. |
| Julius Caesar | Balanced tactics, defence and consolidation. |

These are fictional strategic archetypes, not historical simulations or
claims about the real individuals. Their tendencies affect decision-making,
not the dice or reinforcement rules. Seeded variation prevents a personality
from following an identical script in every match.

## Getting started

### From source

1. Obtain this repository as a ZIP or clone it using the URL on its GitHub page.
2. Install Unity Editor **6000.4.2f1** (Unity 6.4) through Unity Hub, including
   the build support for your target platform.
3. Add the project folder (the folder containing `Assets`, `Packages` and
   `ProjectSettings`) to Unity Hub and open it.
4. Let the Package Manager resolve the dependencies. Open
   `Assets/Scenes/SampleScene.unity` and press Play.
5. Select **New Game** (in your selected language) and configure the players, victory condition and
   difficulty.

Windows and Linux desktop build profiles are included. See the [build guide](docs/BUILD.md)
for instructions. Downloadable desktop builds will be provided separately
when they have been tested and published; this repository contains project source,
not the Unity editor or installed package cache.

## Development

The embedded Isle of Byte Localization package (0.1.0) is included in this repository.
Its Core source and self-tests are available in `Tools/LocalizationSource`.
No external local checkout is required to open the Unity project.

The game uses C# and Unity. A Unity-independent core supports both the in-game
AI and a .NET tournament simulation tool for repeatable strategy comparisons.

From the project root, with the .NET 10 SDK installed:

```bash
dotnet run -c Release --project Tools/IronConquest.Simulation -- self-test
```

See the [developer guide](docs/DEVELOPMENT.md) for running tournaments, testing,
and the project structure.

## Soundtrack — Crown & Compass

Seven original instrumental pieces arranged and generated for Iron Conquest
with AI assistance and mastered for game playback. The music takes inspiration
from Baroque and early Classical orchestral colours, without using recordings
of existing works as reference material.

## Inspiration & independence

Iron Conquest is an independently developed game inspired by the classic
territorial conquest board game RISK (known as Risiko in Germany).

Iron Conquest is an independent project by Isle of Byte. It is not an
official RISK product and is not affiliated with, endorsed by, sponsored by,
or developed in cooperation with Hasbro. References to RISK identify the
game that inspired this project, not its publisher or an official partnership.

## License and credits

Original source code and associated project-authored documentation: [MIT](LICENSE).
Original project artwork and audio: [CC BY 4.0](MEDIA_LICENSE.md), to the extent
the project holds rights it can license.

Fonts, Unity resources and other third-party materials retain their own terms.
See the [license scope](LICENSE_SCOPE.md), [third-party notices](THIRD_PARTY_NOTICES.md),
and [credits](CREDITS.md). The [asset manifest](ASSET_MANIFEST.csv) documents media
provenance, including historical assets which are not distributed.

Developed by **Isle of Byte**.
