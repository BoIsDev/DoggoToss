# SDD ledger — plan: /Users/bao.nguyen/Documents/GitHub/DoggoToss/docs/superpowers/plans/2026-12-08-m3a-combat-content.md

Pre-flight: T1 data/consts → all; T2 Status API (ApplyControl/Push/Weaken/Dot) → T3,T4,T6,T7; T3 HitInfo fields → T4,T5; T6 EnemyState jump/charge → T2 movement (T2 adds speed hooks, T6 fills) — ok; T9 depends on all.
Task 1: Ruling: RunFlow strong-bag test removes Tennis to fit Kibble and sets Hp 100000 for the 5-wave victory test — that test checks transitions, survival is Task 8 balance; note: 2×Frisbee L4 + Kibble L4 + Bone L1 LOSES within 5 waves at 100 HP (balance data point for Task 8)
Task 1: Ruling: CombatEvent gains Code (enemy char) for every enemy event; Spawn/Leak set it — RunFlow and View identify raccoons/bosses without slot lookups — none
Task 1: complete (commits b28d391..44e91ca, tests: tools/run-tests.sh → total="217" passed="217" failed="0" )
Task 2: Ruling: DoT ticks are never dodged (Monkey dodge consumes only projectile/area hits) — GD says dodge eats "a valid hit"; a tick is not a thrown hit — monkeys take slightly more DoT damage than a stricter reading
Task 2: Ruling: death handling extracted to CombatSim.Die(slot, itemUid, heal) shared by hits and DoT; ApplySlow(ref) replaced by ApplySlowFor(slot) with immunity + boss halving — single place for GD 6.4 rules — none
Task 2: complete (commits 44e91ca..3bb1cc8, tests: tools/run-tests.sh → total="233" passed="233" failed="0" )
Task 3: Ruling: effects (slow, weaken, DoT, root/stun, push/pull) apply only if the hit leaves the enemy alive and was not dodged; per-item flags in HitInfo.For keyed by item id (fish/mud/rope/chicken) like KindOf — consistent with M2 ruling — renamed ids silently lose effects
Task 3: complete (commits 3bb1cc8..1a00fac, tests: tools/run-tests.sh → total="243" passed="243" failed="0" )
Task 4: Ruling: when several ground enemies stand in a trap on the same tick, the lowest id (earliest spawn) triggers it — GD says "first to step in" without a tie rule — designer may prefer the one furthest along
Task 4: Ruling: a trap hit is a normal hit (Monkey dodge consumes it, the trap is still spent) — GD gives no exception — monkeys can waste a banana
Task 4: complete (commits 1a00fac..0c39465, tests: tools/run-tests.sh → total="249" passed="249" failed="0" )
Task 5: Ruling: Kibble pellets spawn at release only (one Throw event for the volley); a pellet hitting a dodging monkey is spent — GD: "one pellet is enough to use up the dodge" — none
Task 5: complete (commits 0c39465..b71580e, tests: tools/run-tests.sh → total="255" passed="255" failed="0" )
Task 6: Ruling: raccoon leaks counted by the sim (RewardStealingLeaks) and applied by RunFlow (LastPenalty); Bat_IgnoresTrapsAndPush split — push immunity is covered in StatusTests.Push_Bat_Immune — none
Task 6: Ruling: a rooted boar that has not reached p 0.32 yet can still charge later; only a running charge is cancelled for good — GD: "cancels a running charge, no re-charge" — none
Task 6: complete (commits b71580e..3b8eee0, tests: tools/run-tests.sh → total="267" passed="267" failed="0" )
Task 7: Ruling: split/summon spawns are queued during the hit phase and spawned right after hits/DoT (before movement) — GD 6.4 "death and summons" step; children never receive hits already resolved this tick — none
Task 7: Ruling: DoT damage can also cross boss summon thresholds — GD ties summons to HP %, not to the damage source — none
Task 7: complete (commits 3b8eee0..5166543, tests: tools/run-tests.sh → total="276" passed="276" failed="0" )
Task 8: balance — reference bag (Frisbee L4, Kibble L4, Fish L4, Jar L2, Water L3, Mud L3) wins 5/5 waves on seeds 1-3 with 0 leaks (likely too easy, but L4s cost ~8 copies each: revisit with real prices in M3b); every attack item alone at L1 loses wave 1 (5 leaks); pierce-only Frisbee L2 + Bone L2 dies in wave 3 (bats) — all three GD 8 targets hold
Task 8: Ruling: tests in FiveWaveTests.cs (not split into SimQuality/BalanceSmoke files as the plan listed) — one place for 5-wave scenarios — none
Task 8: complete (commits 5166543..907716a, tests: tools/run-tests.sh → total="282" passed="282" failed="0" )
Task 9: playtest (UiBot, bag built via UI: sell starters, place Frisbee/Kibble/Fish/Jar/Water/Mud, merge Frisbee) ran 5 waves → Victory → Play again. Found: (1) buff glow drew gold seams inside multi-cell items — fixed (glows under all tiles), verified by screenshot; (2) first Battle tap after a wave "hit nothing" — bot artifact: UI enabled this frame is not raycastable until drawn once; bot now waits a frame (a human finger cannot be that fast).
Task 9: balance note — L1/L2 mid bag (Frisbee L2, Kibble/Fish/Jar/Water/Mud L1) took 140 dmg in wave 4 and 260 in wave 5: with real 100 HP it dies at wave 4, so winning needs upgrades — input for M3b prices/rewards
Task 9: Ruling: playtest raises HP to 100000 after building the bag to watch all five waves (visual check, not balance) — HUD then shows "HP 100000/100" — none
Task 9: Ruling: ItemView.FirstTile replaces GetChild(1) in PlayMode tests — child order changed when glows moved under tiles — none
Task 9: complete (commits 907716a..c5d629a, tests: bash -c 'tools/run-tests.sh && PLATFORM=PlayMode tools/run-tests.sh' → total="20" passed="19" failed="0" )
Final review: opus subagent — 0 Critical, 1 Important, 8 Minor; no gameplay-rule bug; verdict "ready to merge with fixes"
Final: fixed pool overflow never surfaced (spec 2.7) — BattleView logs an error on the Overflow event; BattleView_LogsError_WhenSimOverflows RED→GREEN
Final: fixed (re-graded Minor→Important) same-strength slow could shorten a longer running slow (Water L4 then L1) — Slow_SameStrength_NeverShortens RED(2.7 vs 3.1)→GREEN
Final: fixed (re-graded Minor→Important, it backs Review Focus 5) worst-case overflow test did not prove splits/summons happened — now asserts 2 children per purple slime and 4 summoned monkeys in wave 5; passed immediately (the worst case was real), EditMode 287/287, PlayMode 19/19 (+1 explicit playtest)
Final: minor (deferred): hit phase resolves in slot order (spec says "by id") — deterministic; matters only for dodge/kill attribution after slot reuse; doc comment on CombatSim misses the death+summons step
Final: minor (deferred): raccoon "-3 coins" text hard-coded ('Q', 3) and shown even when the reward is already 0; RunFlow.LastPenalty is nominal (can exceed coins actually lost) — M3b UI must use the real amount
Final: minor (deferred): brown DoT rim almost never visible (Mud weaken outranks it for the whole DoT)
Final: minor (deferred): zero-GC test window (~25 s) may end before boss summons; event buffer (256) drops silently without Overflowed
Final: minor (deferred): BattleView trap pool size hard-coded 32 instead of sim.TrapCapacity; missing 'p'/'m' defs would silently disable split/summon
