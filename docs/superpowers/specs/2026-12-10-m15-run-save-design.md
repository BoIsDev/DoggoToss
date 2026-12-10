# M15 — Resume a run after the app closes (step 3: core systems / save) · Design + Plan

- **Date:** 2026-12-10. **Step:** 3 (core systems, progression, save). Started after step 2's code was done (M13 art, M14 levels);
  the user allowed going on to step 3 once step 2 was complete (relayed from the Windows session, and "tự làm bước tiếp theo").
- **Why:** on a phone the OS kills apps in the background all the time; today a run in progress is lost (level progress is saved since M14).
- Every choice is **[Claude]**.

## Goals
1. While preparing, the run is saved on every change (bag, stash, coins, shop, rerolls) and when a new wave's Prepare opens.
2. Next launch resumes it: same level, wave, HP, coins, items (uid, level, invested, place), stash slots, shop cards + sold marks,
   reroll count, shop RNG and run seed — so the rest of the run plays out exactly as it would have.
3. Closed during a battle → resumes at that wave's Prepare with the bag as it was when the battle started (the battle replays).
4. Victory / Defeat / RESTART / a new level clears or replaces the save. A corrupt or foreign save is ignored (fresh run), never a crash.

## Non-goals / anti-goals
Non: cloud save, several slots, saving mid-battle state. Anti: any allocation per battle frame; resuming into a locked level; a save that
grants coins or items (e.g. restore after a win).

## Approaches
| | How | Gains | Costs |
|---|---|---|---|
| **A ✅** | `RunSnapshot` (Core, pure C#): versioned one-line text, captured only in Prepare; `RunFlow.Restore` | Small, testable in EditMode, deterministic | Battle progress is replayed, not resumed |
| B | Serialize the live battle too | Resume mid-fight | CombatSim has ~60 enemy/projectile structs + RNG — large, fragile for little gain |
| C | JsonUtility DTOs in Presentation | Familiar | Core types not serializable as is; tests need Unity |

## Plan (Native, TDD, opus review at the end)
1. Core: XorShift state access, ShopService snapshot/restore, RunState next uid, RunFlow.Restore, RunSnapshot.Capture/Restore.
   Tests: round trip at wave 1 after buy/reroll/move; wave 2 after a played battle then BuyerBot finishes original and restored runs identically;
   battle phase → null; corrupt/unknown/overlapping/version → null.
2. Presentation: Bootstrap saves to PlayerPrefs `dt.run` on Prepare changes and app pause; clears on Victory/Defeat; resumes in Awake.
   PlayMode: resume at wave 2, defeat clears, locked-level save ignored, new run replaces the save.
3. Suites, review, ledger, merge, push.
