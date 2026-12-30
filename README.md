<div align="center">

<img src="Assets/Sprites/Animals/Monkey_Sprite.png" height="64" alt="Monkey">
<img src="Assets/Sprites/Animals/Parrot_Sprite.png" height="64" alt="Parrot">
<img src="Assets/Sprites/Animals/Giraffe_Sprite.png" height="64" alt="Giraffe">
<img src="Assets/Sprites/Animals/Hippo_Sprite.png" height="64" alt="Hippo">
<img src="Assets/Sprites/Animals/Penguin_Sprite.png" height="64" alt="Penguin">
<img src="Assets/Sprites/Animals/Snake_Sprite.png" height="64" alt="Snake">

# Animal Matching

A 2D match-3 puzzle game made with Unity: 12 levels, power-ups that combine, and obstacles to clear.

![Unity](https://img.shields.io/badge/Unity-2022.3_LTS-000000?logo=unity&logoColor=white)
![C#](https://img.shields.io/badge/C%23-512BD4)
![DOTween](https://img.shields.io/badge/Animation-DOTween-E8590C)

**[▶ Play in your browser](https://raynoz.itch.io/animal-match)**

[Gameplay](#gameplay) · [Code structure](#code-structure) · [Getting started](#getting-started) · [Android build](#building-for-android) · [Adding a level](#adding-a-level)

</div>

## Demo

<div align="center">

<img src="docs/images/demo.gif" width="480" alt="Matching animals, power-ups and boosters in Animal Matching">

</div>

## Gameplay

Swipe an animal, or tap two neighbors, to line up three or more of the same kind or to form a 2×2 square. Finish every objective before you run out of moves. Matches caused by falling animals raise the score multiplier.

### Power-ups

| | Power-up | How to make it | Effect |
|:---:|---|---|---|
| <img src="docs/images/rocket.png" width="56" alt="Rocket"> | **Rocket** | Match 4 in a line | Clears a whole row or column |
| <img src="docs/images/bomb.png" width="56" alt="Bomb"> | **Bomb** | Match an L, T or cross shape | Clears a 3×3 area |
| <img src="docs/images/rainbow-pig.png" width="56" alt="Rainbow pig"> | **Rainbow pig** | Match 5 in a line | Clears every animal of the kind it is swapped with |
| <img src="docs/images/fish.png" width="56" alt="Fish"> | **Fish** | Match a 2×2 square | Clears the cells next to it, then swims to a cell that helps the objectives |

Double-tap a power-up to set it off, or swap two of them for a combo:

| Combo | Result |
|---|---|
| Rocket + Rocket | Clears one row and one column |
| Rocket + Bomb | Clears three rows and three columns |
| Bomb + Bomb | Clears a 5×5 area |
| Fish + Fish | Sends out three fish |
| Fish + Rocket or Bomb | The fish carries the other power-up and sets it off where it arrives |
| Rainbow pig + Rocket, Bomb or Fish | Turns every animal of that kind into the same power-up, then sets them all off |
| Rainbow pig + Rainbow pig | Hits the whole board |

### Boosters

Boosters cost coins, which you earn by winning levels. They don't use up a move.

| | Booster | Price | Effect |
|:---:|---|:---:|---|
| <img src="Assets/Sprites/UI/icon_fish.png" width="40" alt="Fish"> | **Fish** | 100 | Three fish swim to the cells that help the objectives most |
| <img src="Assets/Sprites/UI/icon_hammer.png" width="40" alt="Hammer"> | **Hammer** | 60 | Hits one cell |
| <img src="Assets/Sprites/UI/icon_swap.png" width="40" alt="Free swap"> | **Free swap** | 50 | Swaps two neighbors, even if they don't match |
| <img src="Assets/Sprites/UI/icon_wand.png" width="40" alt="Wand"> | **Wand** | 120 | Turns an animal into a rainbow pig |
| <img src="Assets/Sprites/UI/icon_shuffle.png" width="40" alt="Shuffle"> | **Shuffle** | 40 | Mixes the animals on the board |

You can also buy five extra moves for 100 coins when you run out.

### Obstacles

| | Obstacle | How to clear it |
|:---:|---|---|
| <img src="Assets/Sprites/Blocks/block_crate_1.png" width="48" alt="Crate"> <img src="Assets/Sprites/Blocks/block_crate_2.png" width="48" alt="Reinforced crate"> | **Crate** | Match next to it or hit it with a power-up. Reinforced crates take two hits. |
| <img src="Assets/Sprites/Blocks/block_grass_1.png" width="48" alt="Grass"> <img src="Assets/Sprites/Blocks/block_grass_2.png" width="48" alt="Thick grass"> | **Grass** | Clear the animal on top of it. Thick grass has two layers. |

### Also in the game

- **Four objective types:** reach a score, collect animals, clear grass and break crates.
- **Progress:** stars, high scores, coins and unlocked levels are saved between sessions.
- **Win streaks:** win levels in a row to start the next one with free power-ups.
- **Help when stuck:** a hint appears after five seconds, and the board shuffles itself when no move is left.
- **Responsive UI:** separate layouts for landscape and portrait.

## Code structure

The rules are plain C# classes, separate from the scene objects that draw them. The same code runs the game, the unit tests and the bot that measures level difficulty.

```mermaid
flowchart LR
    Data["LevelData<br/>(ScriptableObject)"] --> Session
    subgraph Core["Core: game rules"]
        Session["LevelSession<br/>moves, score, objectives"] --> Model["BoardModel<br/>matches, power-ups, falling"]
    end
    Screen["GameScreen<br/>level flow"] --> Session
    View["Board, Tile, BoardEffects<br/>input and animation"] --> Session
    Tests["Unit tests"] --> Core
    Bot["LevelSimulator"] --> Core
```

| Path | Contents |
|---|---|
| [`Assets/Scripts/Core`](Assets/Scripts/Core) | Game rules, in their own assembly |
| [`Assets/Scripts`](Assets/Scripts) | Board view, input, effects, UI and save data |
| [`Assets/Levels`](Assets/Levels) | One asset per level |
| [`Assets/Tests/EditMode`](Assets/Tests/EditMode) | Unit tests for the rules |
| [`Assets/Editor`](Assets/Editor) | Level simulator |

## Getting started

You need **Unity 2022.3.47f1** and [Git](https://git-scm.com/), which Unity uses to download one of the packages.

1. Clone the repository:

   ```bash
   git clone https://github.com/AD72001/AnimalMatching.git
   ```

2. Add the folder in Unity Hub and open it with Unity 2022.3.47f1.
3. Open `Assets/Scenes/StartScene.unity` and press **Play**.

To run the tests, open **Window > General > Test Runner**, select **EditMode** and click **Run All**.

## Building for Android

Choose **File > Build Settings > Android** and click **Build**. The project is set to Mono and ARMv7, which only makes a 32-bit app. For phones that need a 64-bit app, first open **Player Settings > Other Settings**, set **Scripting Backend** to **IL2CPP** and check **ARM64**.

## Adding a level

1. In the Project window, choose **Create > AnimalMatching > Level**.
2. Set the moves, the number of animal types and the objectives.
3. Draw the board in `layout`, one line of text per row:

   | Symbol | Cell | Symbol | Cell |
   |:---:|---|:---:|---|
   | `.` | Normal | `_` | Hole |
   | `g` | Grass | `G` | Thick grass |
   | `c` | Crate | `C` | Reinforced crate |

   For example, this is the board of level 12:

   ```text
   _......_
   ........
   ..cCCc..
   ..CGGC..
   ..CGGC..
   ..cCCc..
   ........
   _......_
   ```

4. Add the level to `Assets/Resources/LevelCatalog`.
5. Run **AnimalMatching > Simulate Levels**. A bot plays every level 150 times and logs the win rates and scores, which helps to set the difficulty and the star scores.

## Credits

- Animal sprites: [Animal Pack](https://kenney.nl/assets/animal-pack) by Kenney
- Animation: [DOTween](https://dotween.demigiant.com/) by Demigiant
- Fonts: Bangers ([SIL Open Font License](Assets/Fonts/Bangers%20-%20OFL.txt)) and Roboto
