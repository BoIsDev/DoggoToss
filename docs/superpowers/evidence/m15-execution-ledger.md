# M15 ledger — resume the run after the app closes (step 3: core systems / save)
Spec/plan: docs/superpowers/specs/2026-12-10-m15-run-save-design.md. Started once step 2's code was done (M13, M14).
Core: RunSnapshot (v1 one-line text: level, wave, HP, coins, run seed, next uid, shop wave/rerolls/RNG, bag, stash, shop cards),
RunFlow.Resume, ShopService.Restore, XorShift/RunState internals. RunSnapshotTests 6 (round trip; restored run finishes exactly like the
original under BuyerBot; battle/finished → nothing saved; corrupt / unknown id / truncated / locked level / overlapping / off-grid → ignored; battle mark).
Note: the first RunSnapshotTests run was already green (tests and code written in one pass) — checked by mutation: removing the shop RNG
restore turns 2 of them red.
Presentation (RunSaveTests 6, RED = compile): Bootstrap saves `dt.run` on every committed bag/stash/shop change and each new Prepare,
flushes on phase changes and app pause/quit, deletes it at Victory/Defeat, resumes in Awake.
Opus review: no critical; important, all fixed:
- closing the app mid-battle was a free undo → the save is marked when the battle starts; a marked save resumes straight into the same battle with the same bag;
- catch-all in Restore could hide bugs → only data errors are caught; Bootstrap logs a warning and keeps the bad string under `dt.run.bad`;
- a resume test could skip silently (Assume) → Assert + checked purchase.
Final: minor (deferred): after a resume the result's DEFEATED / GOT THROUGH counts only cover waves since the relaunch; "Wave n cleared" line blank until the next wave.
Final: minor (deferred): Capture uses current-culture integer formatting (non-negative ints: same text); no upper bound on Invested/Coins in a hand-edited save.
Suites: EditMode 433/433 (+1 explicit), PlayMode 202/202 (+6 explicit), bots 2/2. Player GC gate: not run tonight (display asleep).
Status: committed on branch m15/run-save only — the merge/push to main was blocked by the session's permission check; waiting for the user.
