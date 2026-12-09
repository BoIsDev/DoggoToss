# M14 — Five hand-made levels + level unlock (step 2: vertical slice) · Design + Plan

- **Date:** 2026-12-10. **Process step:** 2 (vertical slice of 5 levels, lock UI/visual). **Not** steps 7–8: no generator, no 20 levels.
- **Request (user via the Windows session, 2026-12-10 night):** "make the next step yourself, give the gameplay feeling and a friendly UI/UX";
  levels 2–5 + level unlocking, each level with something new, difficulty rising, readable UI, clear level/unlock flow.
- Every choice below is **[Claude]** (user delegated). L1 stays the GD run exactly.

## Goals
1. Levels 1–5, each one run of 5 waves with the same items/shop/economy. L2–5 waves are written by hand, each level with a twist
   that is named and explained to the player:
   - L1 **Backyard** — the GD run.
   - L2 **Night Flyers** — bats from wave 2 and raccoons stealing coins (flying: only Frisbee/Kibble hit).
   - L3 **Shell Shock** — turtles, boars and ice cubes early: tanky, charging, CC-immune.
   - L4 **Slippery Tricks** — jumping fish and splitting slimes from wave 1–2.
   - L5 **Last Stand** — everything, the biggest waves, the King at the end.
2. Difficulty rises: wave sizes grow (L1 60 → L5 ≈ 80 enemies) plus a per-level HP scale picked from BuyerBot win rates
   (EditMode test pins: every level winnable by buying well, never by the starter bag, L5 win rate < L1).
3. Progress saved on the device: unlocked level, current level, best stars per level. A win unlocks the next level.
4. Friendly flow:
   - HUD chip "LEVEL n" under the wave pill (prepare + battle).
   - Run start shows a level banner: "LEVEL 3" + name + one line about the twist (skipped on L1's first run with the tutorial).
   - Victory: "LEVEL n+1 UNLOCKED!" line; primary button **NEXT LEVEL** (L<5) or **PLAY AGAIN** (L5); VIEW BAG stays.
   - Defeat: **TRY AGAIN** (same level).
   - **Level map** popup (Settings → LEVELS, and the HUD level chip while preparing): five big cards, each with number, name,
     best stars, a lock on locked ones; tapping an opened level starts it at once (same as RESTART, no "sure?").

## Non-goals / anti-goals
Non: new items/enemies/map art, meta upgrades, generator/tuner (branch m8/levels stays parked).
Anti: changing any GD number for L1; an unwinnable level; text overflow; per-frame allocations.

## Approaches
| | How | Gains | Costs |
|---|---|---|---|
| **A ✅** | Hand-written wave strings per level + one HP scale each, measured with BuyerBot | Each level has a clear identity (step 2 wants a hand-made slice) | HP scales picked by hand from a measured table |
| B | Reuse the m8 generator for 5 levels | Less writing | "Machine" levels, no clear twist; it is step 7–8 work the user parked |
| C | HP scale only | Trivial | All levels feel the same |

## Plan (Native, TDD, one final opus review)
1. Core: `WaveDef.HpScale`, `CombatSim.Spawn` uses it; `Levels` (Count 5, Name, Twist, Waves, HpScale, Build); `GameSettings` Level/Unlocked/BestStars.
   Tests first: LevelsTests (L1 = GD, 5 waves each, King closes wave 5, each level ≥ previous enemy count, twist enemy appears by wave 2),
   HpScale spawn test, GameSettings save/load/clamp tests, LevelBalanceTests (bot).
2. Presentation: Bootstrap level runs, HUD chip, level banner, result NEXT LEVEL/unlocked line, LevelMapPanel. PlayMode tests first.
3. Bots + gallery screenshots → evidence/m14; review screenshots for overflow/overlap; opus review; fix; merge; push.
