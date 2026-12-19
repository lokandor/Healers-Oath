# Healer's Oath

A 2D PvE dungeon simulator where you play the healer. Your AI party fights the boss — your job is to keep them alive through direct hits, party-wide damage, AoE, debuffs and damage over time.

**Authors:** Martin Chreno, Serhii Kuklych, Marek Lešňovský

## Overview

| | |
|---|---|
| Genre | 2D PvE dungeon simulator |
| Platform | Windows |
| Art style | 16-bit pixel art, 2D isometric, static camera |
| Engine | Unity 6000.6.6f1 |

## Core loop

1. Pick a dungeon and a healer class
2. Enter the boss encounter — AI teammates attack automatically
3. Heal the party, manage mana and dodge avoidable damage
4. Victory → progress to the next boss / dungeon · Defeat (whole party dies) → retry

## Healer classes

- **Priest** — classic healer: cast spells, manage mana
- **Bard** — rhythm-based healing: hit notes in a pattern to heal (more effectively)

## Controls

| Action | Input |
|---|---|
| Move | W A S D |
| Abilities | 1–5, Q, E |
| Bard song notes | W A S D or arrow keys |
| Target | Mouse over or click a party frame |
| Pause / resume | Esc |

## Mechanics by priority

- **A (must have):** healing, instant spells, damage, DoTs, resurrect
- **B (should have):** mana, casting, buffs, debuffs, dispel, AoE damage patterns, AI teammates, boss health/phases, dungeons, movement
- **C (nice to have):** interrupt, rhythm spells, multiple healer classes, spell tree
- **Stretch ideas:** extra classes (Nethealer, Joker), random teammate reaction time

## Screens

Main menu (dungeon & healer select) · Dungeon / boss fight (party frames at the bottom) · Pause · Victory / Defeat summary (healing per second, death log)

## Development

Open the project folder in Unity Hub with Unity **6000.6.6f1**.
The repo uses **Git LFS** for images, audio, models and other binaries — run `git lfs install` once before cloning.

After cloning, open `Assets/Scenes/MainMenu.unity` and press Play. Choose a healer, dungeon, and difficulty, then select Enter. The menu's Spellbook / Tutorial page explains the controls and lists the Priest and Bard spells. Dungeons 2–3 are locked until their encounters are configured. Veteran difficulty makes boss abilities 25% faster. Esc opens the Canvas pause menu; the Canvas Victory and Defeat screens show combat statistics and allow a boss retry or return to the menu.

The result screen's mana-spent figure totals the base costs of successfully cast spells, not the mana actually taken by the Mana component.

To unlock a later dungeon, configure its `DungeonData` asset with bosses and assign that asset on the `MainMenu` component in `MainMenu.unity`. The button then becomes available. `RunSelection` carries the selected dungeon, healer, and difficulty to the result screens. Menu layouts are editable under each scene's Canvas, using the shared `MenuFrame`, `MenuButton`, and `MenuStat` prefabs. Spell descriptions are edited on the corresponding `Spell` assets.

### Project structure

| Folder | Contents |
|---|---|
| `Assets/Scripts/` | C# scripts by area: `Bard`, `Bosses`, `Combat` (health, mana, status effects), `Menus`, `Party`, `Player`, `Spells` (casting, healer classes), `UI` (HUD) |
| `Assets/ScriptableObjects/` | Data assets: spells, status effects, bosses, healer classes |
| `Assets/Prefabs/` | Party members, health bars, spell slots, cast bar, song highway |
| `Assets/Settings/` | URP, Input Actions and spell slot key bindings |
| `Assets/Scenes/` | `MainMenu`, `Game`, `Victory`, and `Defeat` |
| `Assets/Art/` | Sprites: spell icons, Bard note art, prototype shapes |
| `Assets/Audio/` | Bard harp and drum sounds; looping menu and dungeon music |

### Conventions

- **Sprites:** 16 pixels per unit, Filter Mode **Point (no filter)**, Compression **None**. No Pixel Perfect Camera; the camera is mostly static.
- **Unity settings:** Asset Serialization = Force Text, Version Control = Visible Meta Files. Don't install Unity Version Control (`com.unity.collab-proxy`); we use Git.
- **Input:** New Input System only.
- **Branches:** work on a feature branch (`feature/…`, `ui/…`, `fix/…`), open a PR into `main`. Don't push to `main` directly.

### Credits

- Spell icons: [250 Magical Pixel-art Icons](https://batareya.itch.io/250-magical-icons-pixel-art-icons) by **Batareya** (`Assets/Art/SpellIcons`). Free for commercial and non-commercial use with credit.
- Bard instruments (on the Bard spell icons): [The Musical](https://bitsmall.itch.io/the-musical) by **bitsmall**, licensed [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
- Bard sounds: folk harp (mixed into strummed chords), frame drum and claves from the [Versilian Community Sample Library](https://github.com/sgossner/VCSL) (CC0), trimmed and normalised (`Assets/Audio/Bard`).
- Menu and dungeon music: **Music by Eric Matyas — www.soundimage.org**, under the [Soundimage International Public License](https://soundimage.org/sample-page/) (attribution required in the game). The unmodified, looping OGG tracks are [Stories of Long Ago](https://soundimage.org/fantasy-13/) → main menu, [Haunted Hollow](https://soundimage.org/fantasy-8/) → Forgotten Graveyard, [Winter of Despair](https://soundimage.org/fantasy-10/) → Frozen Peaks, and [Ancient Crusades](https://soundimage.org/epic-battle/) → Crimson Halls (`Assets/Audio/Music`). Music continues through the pause and result screens; change a dungeon's track on its `DungeonData` asset.
