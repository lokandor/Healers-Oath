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
| Target | Mouse over or click a party frame |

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

After cloning, open `Assets/Scenes/Game.unity` and press Play.

### Project structure

| Folder | Contents |
|---|---|
| `Assets/Scripts/` | Runtime C# scripts |
| `Assets/ScriptableObjects/` | Data assets (spells, bosses, difficulty, …) |
| `Assets/Prefabs/` | Prefabs |
| `Assets/Scenes/` | `Game` (main scene), `Movement` (movement test scene), `StatusEffects` (status effect test scene) |
| `Assets/Art/` | Sprites, tilesets, UI art |
| `Assets/Audio/` | Music and SFX |

### Conventions

- **Sprites:** 16 pixels per unit, Filter Mode **Point (no filter)**, Compression **None**. No Pixel Perfect Camera; the camera is mostly static.
- **Unity settings:** Asset Serialization = Force Text, Version Control = Visible Meta Files. Don't install Unity Version Control (`com.unity.collab-proxy`); we use Git.
- **Input:** New Input System only.
- **Branches:** work on a feature branch (`feature/…`, `ui/…`, `fix/…`), open a PR into `main`. Don't push to `main` directly.
