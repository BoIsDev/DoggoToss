# M47 — 20 levels, level tools (steps 7–8) · short design

- **Date:** 2026-12-14 (written overnight; the user said "do the steps you can do yourself, don't wait for me to approve; I'll review in the morning"). Every choice below is **[Claude]**. It reuses the idea of the parked `m8/levels` branch (wave generator + automatic tuner), rebuilt on today's main (5 hand-made levels, start kits, smart shop, level map).

## Intent
Give the game a full level ladder (step 7: tools to make levels; step 8: balance them) without touching what the user already approved: levels 1–5 stay exactly as they are.

## Goals / non-goals / anti-goals
- **Goals:** 20 levels. Levels 6–20 come from a deterministic generator built on levels 2–5: each one reuses a hand-made level's theme (bats, shells, tricks, everything), its start kits and its waves, with more enemies each tier. A tuner sets each level's HP scale so BuyerBot's win rate falls evenly from L5 (~41%) to ~22% at L20. The level map pages through the levels 5 at a time.
- **Non-goals:** new enemies, items or art; new map art; a level editor UI.
- **Anti-goals:** any change to levels 1–5 (waves, HP, kits, shop); an unwinnable level; a level the starter kit alone wins; more than 24 enemies in a wave (readability) or summon overflow; sim non-determinism.

## Approaches
| | Approach | Pros | Cons |
|---|---|---|---|
| **A ✅** | Generator at runtime from the 4 hand-made themes + tuned HP table baked into code | Deterministic, small data, themes keep their character, tuner re-runnable | Levels 6–20 resemble 2–5 (more crowded, tougher) |
| B | 75 hand-written wave strings | Full control | Not "tools"; slow to balance |
| C | HP scale only | Trivial | All levels look the same |

## Design
- `LevelGen` (Core): level → template level (6–9: 2,3,4,5; 10–13: 2,3,4,5; 14–17: 2,3,4,5; 18–20: 3,4,5) and tier (1–4). Each wave = template wave + `round(tier × (0.5 + 0.25·w))` extra enemies (capped at 24 a wave, at most 6 purple slimes), drawn with a fixed per-level RNG from the kinds already in that wave, with the theme's signature kinds weighted ×3. Extra enemies are spread evenly; the King still closes wave 5.
- `Levels.Count = 20`, `Levels.HandMade = 5`; names and twist lines for 6–20; `LevelKits.For` uses the template's kits; HP scales for 6–20 come from `LevelTable` (generated).
- `LevelTuner` (EditMode, Explicit): for each level 6–20, bisects the HP scale to hit the target curve with `EconomyBot` (average of the 3 kits), then writes `LevelTable.cs` and `docs/superpowers/evidence/m47-level-ladder.md`.
- Regular test `LevelLadderTests`: levels 6–20 are winnable, never by the starter alone, and get harder overall. The heavy existing reports stay on the 5 hand-made levels.
- Level map: the 5 coins show one page of 5 levels; ◀ ▶ arrows change the page; the subtitle says "LEVELS 6–10"; the map opens on the current level's page; the stars chip counts out of 60.

## Left to the builder
Exact arrow placement (checked on screenshots), the level names.

## As built (overnight notes)

- **Tuner:** log-scale bisection in [0.25, 1.6], 7 steps, 64 seeds per kit (36 first; too noisy: L6 and L9 came out ~10 points over target), checked on 48 other seeds. Result in `docs/superpowers/evidence/m47-level-ladder.md`: the check rates fall from 51% (L6) to 15% (L20). The bots stay noisy on single levels (±8 points), so the curve is even on average, not level by level. The "Last Stand" levels (9, 13, 17, 20) need the lowest HP scales (0.41–0.54): their waves are the biggest.
- **Arrows:** green (`btn-back-green`, right one mirrored), 0.8× the back button, just above the panel at the screen's sides. The brown art made the left one look like a second "back" (screenshot review).
- **Coin numbers:** two digits (10–20) at 0.8× size, inside the coin's face.
- **Panel gap (pre-existing, fixed):** on iPad the lowest coin's stars were cut by the panel's name tag (already in the M27 iPad shot). Coin 1's lowest point now leaves 190 px above the panel instead of 120.
- Screenshots: `docs/superpowers/evidence/m47/` (`LevelPagesGallery`, Explicit).
