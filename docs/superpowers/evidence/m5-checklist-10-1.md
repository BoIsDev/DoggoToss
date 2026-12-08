# GD 10.1 checklist → evidence (M5a)

Each row of the GD "Definition of Done" (prompt §13) with the tests that prove it. EditMode = `tools/run-tests.sh`,
PlayMode = `PLATFORM=PlayMode tools/run-tests.sh`, Player = `PLATFORM=StandaloneOSX tools/run-tests.sh DoggoToss.Tests.PlayMode.PerformanceTests`.

| Area | GD requirement | Evidence (tests) | Status |
|---|---|---|---|
| Inventory | Only inside the 16 cells | `CanPlace_InsideBounds`, `MoveToBag_OutOfBounds_Fails`, `OverlappedUids_IgnoresOutOfBounds` | ✅ |
| Inventory | L-shape gap usable | `CanPlace_AllowsLGap`, `ItemInLGap_IsAdjacentToBone`, `GrabOffset_OnLGapOrOutside_FallsBackToFirstCell` | ✅ |
| Inventory | Merge / sell / cancelled drag never lose or duplicate | `InventoryInvariantTests` (random walks), `CancelMidDrag_ChangesNothing`, `OsCancelledTouch_OverSupplies_DoesNotSell`, `DragInProgress_WhenBattleStarts_IsCancelled_NoSell`, `DropOnShop_Sells` | ✅ |
| Inventory | L4 cannot merge further | `Merge_ChainToL4_ThenMaxLevel` | ✅ |
| Combat | Targets by range / ground / air | `NoTargetInRange_CooldownFrozen_NoThrow`, `Turtle_Armor3_Leak40_Bat_Flying`, `AntiAirWarning_OnlyBagCounts` | ✅ |
| Combat | Release at 0.625 s | `FirstThrow_ReleasesAt_Offset_Plus_0625`, `ItemReadyAfterRelease_WaitsNextMotion`, `ThrowFrame_MapsReleaseToFrame30` | ✅ |
| Combat | Each direction hits once | `Frisbee_PiercesEveryEnemyOnLine_Once` (+ boomerang return tests) | ✅ |
| Combat | Armour / crit / buff formulas | `Final_ArmorAndWeaken_Example`, `Fish_IgnoresArmor`, `CritChance_TennisPlusJar_CappedAt50`, `EdgeAdjacent_Buffs`, `Diagonal_DoesNotBuff` | ✅ |
| Status | Refresh never stacks forever | `Slow_RefreshKeepsStrongest`, `Dot_Refresh_KeepsRhythm_ExtendsEnd`, `Weaken_Strongest_SameRefreshes_WeakerIgnored` | ✅ |
| Status | CC immunity | `IceCube_Armor1_ImmuneSlow`, `IceCube_ImmuneToControl_StillDamaged`, `Push_Bat_Immune` | ✅ |
| Status | Boss ½ | `Boss_Control_HalfDuration`, `Boss_Slow_HalfDuration_FullStrength`, `Push_Boss_Half` | ✅ |
| Status | Jumping fish can't be hit | `Fish_Jumping_Untargetable_NoSplash_NoDotTick` | ✅ |
| Status | Dead enemies never leak | `EnemyKilled_OnTheTickItWouldCross_NeverLeaks` + control `EnemyAboutToCross_WithoutDamage_Leaks` (M5a), `Dot_StopsWhenEnemyDies` | ✅ |
| Economy | Buy / reroll / sell / rewards | `Buy_Ok_ChargesPrice_ToStash_MarksSold`, `Reroll_Costs2Then3Then4_ResetsOnOpen`, `Drag_ToSupplies_Sells`, `WaveCleared_AddsReward_NextPrepare`, `CashBeforeWave5_Is86` | ✅ |
| Economy | Failed purchase costs nothing | `Buy_NotEnoughCoins_NoCharge`, `Buy_StashFull_Rejected`, `DoubleBuy_ChargesOnce`, `Reroll_NotEnoughCoins_NoChange` | ✅ |
| Economy | Raccoon never makes coins negative | `Raccoon_Leak_ReducesReward_NotBelowZero` (penalty only reduces the reward) | ✅ |
| Economy | Shop seed independent of crits | `ShopSeed_IndependentOfCombat` | ✅ |
| Waves | 8/10/12/14/16 enemies | `Wave_Counts_8_10_12_14_16`, `Counts_12Items_12Enemies_5Waves_Version1` | ✅ |
| Waves | Summons count for wave end | `Children_CountForWaveEnd`, `Boss_At60_Summons2_At30_Summons2_Once` | ✅ |
| Waves | Boss leak −60 | `Gorilla_FixedHp1450_Leak60` | ✅ |
| Waves | Defeat wins ties | `LeakKillsDoggo_SameTickAsLastEnemy_IsDefeat` | ✅ |
| Waves | Restart clears state | `Defeat_ShowsResult_PlayAgainResets`, `ResetRunDuringDrag_CancelsDrag_AndInputStillWorks`, `TutorialDone_NotShownOnNextRun` | ✅ |
| UI | Combat shows only the bag | `StartBattle_HidesStashAndSupplies_ShowsField`, `PhaseChange_ArenaDoesNotMove` | ✅ |
| UI | Safe area | `SafeAreaFitter` on the stage; `Arena_CoversTheWholeCanvas_NotJustTheSafeArea` | ✅ (device check in M5b) |
| UI | No stars / no toasts | Design: levels shown by rank art, errors shown in place (`Buy_NotEnoughCoins_NoCharge` detail text) | ✅ by design |
| UI | No cut buttons on short screens; touch ≥ 44 px | `Compute_DockFitsAndNeverOverlaps` (7 sizes incl. 1200×1500), `Hud_PillsFitAndDoNotOverlap` | ✅ |
| Perf | 0 B GC per battle frame | Player: `Battle_ZeroGcPerFrame`, `GcProbe_DetectsAllocation`; sim: `SimQualityTests` | ✅ (macOS player) |
| Perf | 60 FPS on target device | `Bootstrap_Targets60Fps`; atlases + ASTC + IL2CPP (`AtlasTests`, `BuildConfig_MatchesPrompt`) | ⏳ measure on device (M5b) |
