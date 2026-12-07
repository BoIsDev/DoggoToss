# M3a — Combat Content Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Đủ 12 vũ khí, 12 quái + boss + quái sinh thêm, hệ hiệu ứng GD 6.4 và 5 wave trong sim M2, kèm hiển thị thô và bot chơi thử 5 wave.

**Architecture:** Mở rộng `CombatSim` (partial files): `EnemyState` thêm trạng thái; một `CombatSim.Status.cs` áp/hết hạn mọi hiệu ứng; vũ khí mới là `ProjectileKind` mới (+ mảng bẫy); quái đặc biệt qua cờ `EnemySkill` + hằng `CombatDef`. RunFlow trừ thưởng gấu mèo. View đọc state/event như M2.

**Tech Stack:** Unity 6000.0.71f1, C# Core noEngineReferences, NUnit EditMode/PlayMode.

**Spec:** `docs/superpowers/specs/2026-12-08-m3a-combat-content-design.md`

## Global Constraints

- Branch `m3a/combat-content`; commit mỗi task (tiếng Anh, `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`), danh tính repo = `baodev183@gmail.com` (đã đặt local).
- Số GD chỉ trong `GdV1.cs`; `CombatDef` không giá trị mặc định.
- `CombatSim.Tick()` 0 cấp phát (`Is.Not.AllocatingGCMemory`), deterministic theo seed.
- Bảng hiệu ứng spec 5.1 là luật duy nhất; mọi áp hiệu ứng đi qua `CombatSim.Status.cs`.
- Đóng Unity Editor trước khi chạy `tools/run-tests.sh`.

## Review Focus

1. **Quái chết trong lúc đang bị DoT / root / có bẫy chờ** — không tick lên quái chết, không giữ wave. → Task 2 `Dot_StopsWhenEnemyDies`, Task 4 `Traps_DoNotHoldWave`.
2. **Boss bị một hit vượt cả hai mốc 60% & 30%** — gọi đúng 4, đòn kết liễu không gọi. → Task 7 `Boss_OneHitCrossesBoth_Summons4`, `Boss_KillingBlow_NoSummon`.
3. **Hiệu ứng lên quái miễn nhiễm (băng, dơi)** — không có tác dụng, không lỗi, hit vẫn gây damage. → Task 2 `IceCube_ImmuneToControl_StillDamaged`, Task 6 `Bat_IgnoresTrapsAndPush`.
4. **Cá đang nhảy giữa đường đạn/splash/DoT** — không trúng, không bị chọn, DoT không kéo dài. → Task 6 `Fish_Jumping_Untargetable_NoSplash_NoDotTick`.
5. **Wave 5 tràn pool (64)** — không xảy ra với lịch GD kể cả tách/gọi tối đa; nếu tràn thì báo rõ. → Task 7 `Wave5_WorstCase_NoOverflow_IdsBelow64`, Task 1 `Overflow_IsReported`.

---

### Task 1: Data & core hygiene

**Files:** Modify `Core/Data/{CombatDef,EnemyDef,EnemySkill,GdV1,BalanceDef}.cs`, `Data/EnemySO.cs`, `Core/Combat/{CombatSim.cs,CombatEvent.cs}`, `Tests/EditMode/Core/{GdV1Tests,CombatDefTests}.cs`, `Tests/EditMode/Data/DataImporterTests.cs`; Test `Tests/EditMode/Combat/SimCoreTests.cs`

**Interfaces — Produces:**
- `EnemySkill` thêm: `ImmuneControl = 4` (I), `ChargeOnce = 8` (O), `Jumper = 16` (F), `SplitOnDeath = 32` (P), `BossSummons = 64` (K), `StealsReward = 128` (Q), `Boss = 256` (K), `Armored = 512` (T — dùng cho Chicken nửa quãng). Dơi dùng `Flying` có sẵn.
- `EnemyDef.IsSummon` (bool, ctor tham số cuối mặc định false). GdV1 thêm `slime-child` code `'p'` (HpFactor .3, tốc 1.2, giáp 0, lọt 10, IsSummon) và `monkey-summon` code `'m'` (HpFactor .5, tốc 1.1, lọt 20, DodgeFirstHit, IsSummon). `BalanceDef.Enemies` gồm cả 2 (14 phần tử); test "12 quái" đổi thành `Enemies.Count(e => !e.IsSummon) == 12`.
- `CombatDef` thêm (giá trị trong GdV1): `TrapLife 7`, `TrapRadius 0.09`, `ChickenRadius 0.12`, `ChickenStun 0.25`, `KibbleSpreadDeg 30`, `KibbleSpeed 1.4`, `KibbleMaxDistance 0.45`, `PelletRadius 0.055` **[Claude: dùng bán kính quét GD 6.2]**, `MudWeakenDuration 4`, `MudDotTicks 4`, `MudDotInterval 1`, `MudDotBase 2`, `RopePull 0.03`, `BoarChargeAtP 0.32`, `BoarChargeMul 2.5`, `BoarChargeDuration 1.5`, `FishJumpInterval 3`, `FishJumpDuration 0.4`, `FishJumpDistance 0.05`, `SplitCount 2`, `SummonThresholds {0.6, 0.3}`, `SummonCount 2`, `BossControlFactor 0.5`, `ArmoredPushFactor 0.5`, `RaccoonPenalty 3`; `RunWaveCount` = **5**.
- `CombatSim`: `int TickCount`; `Time => TickCount * Dt`; `bool Overflowed`; `CombatEventType.Overflow`; Spawn/projectile/trap đầy → `Overflowed = true` + 1 event `Overflow` (một lần).
- Leak event thêm `CombatEvent.Code` (char) để RunFlow nhận ra gấu mèo.

- [ ] **Step 1:** Tests: `GdV1_M3Constants` (từng hằng trên), `GdV1_SummonDefs` (p, m đúng số), `GdV1_EnemySkills_M3` (I/O/F/P/K/Q/T đúng cờ), `GdV1_RunWaveCount5`, `Time_IsTickCountTimesDt` (sau 1000 tick, `Time == 1000 * Dt` chính xác), `Overflow_IsReported` (DebugPlaceEnemy 65 lần → `Overflowed`, đúng 1 event Overflow); sửa `Counts_12Items_12Enemies_5Waves_Version1`, `CombatDefTests.RunWaveCount` → 5; RunFlowTests `NewRun_StartsInPrepare_Wave1` WaveCount 5, `LastWave_Cleared_IsVictory` chạy đủ 5 wave (bag mạnh: thêm Kibble L4 để có anti-air).
- [ ] **Step 2:** FAIL → **Step 3:** implement + `DataImporter.RebuildV1` → **Step 4:** PASS (cả EditMode + PlayMode, vì RunLoopTests dùng WaveCount).
- [ ] **Step 5:** Commit `feat(data): M3 enemy skills, summon defs, combat constants; int tick time; overflow reporting`.

---

### Task 2: Status system (root/stun, push/pull, weaken, DoT, immunities, boss)

**Files:** Create `Core/Combat/CombatSim.Status.cs`; Modify `EnemyState.cs`, `CombatSim.cs` (movement dùng status), `CombatSim.Hits.cs`; Test `Tests/EditMode/Combat/StatusTests.cs`

**Interfaces — Produces:**
- `EnemyState` thêm: `float ControlUntil` (root/stun chung), `float WeakenAmount`, `float WeakenUntil`, `float DotDamage` (raw/tick đã gồm M và Jar), `int DotItemUid`, `float DotNextTick`, `float DotUntil`, `int DotArmorBypass` (0).
- `internal void ApplyControl(int slot, float duration)`, `internal void ApplyPush(int slot, float progress, bool fromChicken)`, `internal void ApplyWeaken(int slot, float amount, float duration)`, `internal void ApplyDot(int slot, float rawPerTick, int itemUid, float firstTickDelay, float duration)`, `ApplySlow` giữ chữ ký M2 nhưng áp miễn/boss. `void UpdateDots()` chạy trong pha "đòn tới" theo thứ tự slot→id.
- Damage cuối dùng `WeakenAmount` khi `Time < WeakenUntil` (kể cả tick DoT đúng lúc hết hạn: so sánh `<=` cho DoT).
- Luật: bảng spec 5.1. Boss = cờ `Boss`; miễn control/slow/push = `ImmuneControl`; push miễn thêm `Flying`; Chicken lên `Armored` hoặc `Boss` ×0.5 một lần.

- [ ] **Step 1:** Tests: `Root_StopsMovement_LatestEndWins` (root 1 s rồi 0.5 s sau 0.2 s → hết ở 1.0); `Stun_And_Root_ShareLock`; `Push_ReducesProgress_Clamped0`; `Push_Boss_Half`, `Push_Armored_Chicken_Half_NotDoubleOnBoss`; `Push_Bat_Immune`; `IceCube_ImmuneToControl_StillDamaged` (slow/root/push không đổi state, hit vẫn trừ HP); `Boss_Control_HalfDuration`, `Boss_Slow_HalfDuration_FullStrength`; `Weaken_Strongest_SameRefreshes_WeakerIgnored`; `Weaken_AmplifiesDamage` (22, armor 0, weaken .25 → 28 (round 27.5)); `Dot_FourTicks_At1s_2s_3s_4s` (Mud L1 không Jar: 4 Hit amount 2 tại +1..+4 s); `Dot_Refresh_KeepsRhythm_ExtendsEnd`; `Dot_NoCrit_RespectsArmor` (rùa giáp 3: tick 2 → 1); `Dot_TickAtExpiry_StillWeakened`; `Dot_StopsWhenEnemyDies`; `Root_PausesBoarChargeAndFishTimer` (để Task 6 kiểm — ở đây chỉ assert tốc 0 khi root).
- [ ] **Step 2:** FAIL → **Step 3:** implement → **Step 4:** PASS (+ suite cũ).
- [ ] **Step 5:** Commit `feat(combat): status system with control, push, weaken, dot, immunities and boss halving`.

---

### Task 3: Single-target arc weapons — Fish, Mud, Rope

**Files:** Modify `DamageCalc.cs` (HitInfo), `CombatSim.Projectiles.cs`, `CombatSim.Hits.cs`; Test `Tests/EditMode/Combat/ArcWeaponTests.cs`

**Interfaces — Produces:** `HitInfo` thêm `bool IgnoreArmor` (Fish), `float WeakenAmount`, `float DotRawPerTick` (= MudDotBase × M × (1 + DmgBonus)), `float ControlDuration` (Rope root), `float PushDistance` (Rope pull = RopePull; Chicken từ LevelStat), `bool FromChicken`; `HitInfo.For` điền từ LevelStats/CombatDef. `ApplyHit` gọi Status sau damage (không áp nếu né). Arc mất mục tiêu: Fish/Mud/Rope **không** hit, emit `Land`.

- [ ] **Step 1:** Tests: `Fish_IgnoresArmor` (rùa: Fish L1 → 22, Frisbee L1 → 13); `Fish_CritChanceByLevel` (HitInfo CritChance L1 .15, L4 .30); `Mud_HitThenWeakenAndDot` (hit 6, weaken .25 hạn +4 s, 4 tick); `Mud_L4_Weaken40`; `Rope_RootAndPullBack` (p giảm 0.03, ControlUntil = t + 1.2); `Rope_Boss_HalfPullHalfRoot`; `LostTarget_FishMudRope_NoRetarget` (giết mục tiêu giữa chừng, quái khác gần đó không bị hit).
- [ ] **Step 2–4:** FAIL → implement → PASS.
- [ ] **Step 5:** Commit `feat(combat): fish, mud and rope`.

---

### Task 4: Banana traps & Chicken area

**Files:** Create `Core/Combat/TrapState.cs`; Modify `CombatSim.Projectiles.cs` (+ `CombatSim.Traps.cs`); Test `Tests/EditMode/Combat/TrapAndAreaTests.cs`

**Interfaces — Produces:** `struct TrapState { bool Active; Vec2 Pos; float Until; HitInfo Hit; }`; `CombatSim.TrapCapacity` (32), `ref readonly TrapState Trap(int i)`; `CombatEventType.TrapSet`, `TrapTriggered`. Banana arc rơi → đặt bẫy (kể cả mục tiêu chết); mỗi tick (pha đòn tới) bẫy kiểm quái **đất** sống, không nhảy, trong TrapRadius → hit + root `RootDuration(level)` → bẫy tắt; hết `TrapLife` → tắt. Chicken arc rơi → mọi quái hittable trong ChickenRadius: hit 8×M, `ApplyPush(PushDistance(level), fromChicken: true)`, `ApplyControl(ChickenStun)`.

- [ ] **Step 1:** Tests: `Banana_SetsTrapAtLanding_NoHitInFlight`; `Banana_FirstGroundEnemyTriggers_RootsAndConsumes` (2 quái đi qua → chỉ con đầu bị hit); `Banana_TrapExpiresAfter7s`; `Banana_TargetDead_StillSetsTrap`; `Traps_DoNotHoldWave` (bẫy còn sống, hết quái → WaveCleared); `Chicken_AreaPushStun` (2 quái trong 0.12 bị đẩy L1 0.04, stun 0.25; quái ngoài vùng không); `Chicken_Armored_HalfPush`.
- [ ] **Step 2–4:** FAIL → implement → PASS.
- [ ] **Step 5:** Commit `feat(combat): banana traps and rubber chicken area`.

---

### Task 5: Kibble pellets

**Files:** Modify `ProjectileState.cs` (`ProjectileKind.Pellet`), `CombatSim.Projectiles.cs`; Test `Tests/EditMode/Combat/KibbleTests.cs`

Luật: lúc release sinh `Pellets(level)` projectile `Pellet` cùng lúc; góc chia đều trong quạt `KibbleSpreadDeg` quanh hướng Doggo→mục tiêu (n hạt: góc = −15° + i·30/(n−1)); bay thẳng `KibbleSpeed`, hết khi đi đủ `KibbleMaxDistance`; quét đoạn mỗi tick bán kính `PelletRadius`, dừng ở quái hittable (đất + bay) **đầu tiên** → `ApplyHit` (crit/né riêng từng hạt).

- [ ] **Step 1:** Tests: `Kibble_L1_FiresFivePellets_InFan` (5 projectile Pellet, hướng ±15°); `Kibble_EachPelletStopsAtFirstEnemy` (1 quái chắn giữa quạt: số Hit = số hạt cắt qua nó, quái phía sau không trúng bởi các hạt đó); `Kibble_HitsBats`; `Kibble_MaxDistance` (quái ở 0.5 không trúng); `Kibble_PelletConsumesMonkeyDodge`.
- [ ] **Step 2–4:** FAIL → implement → PASS.
- [ ] **Step 5:** Commit `feat(combat): kibble pellet fans`.

---

### Task 6: Enemy behaviours — raccoon, bat, boar, fish, ice

**Files:** Modify `CombatSim.cs` (movement), `CombatSim.Status.cs`, `Core/Run/RunFlow.cs`; Test `Tests/EditMode/Combat/EnemyBehaviourTests.cs`, `Tests/EditMode/Core/RunFlowTests.cs`

**Interfaces — Produces:** `EnemyState` thêm `bool Charging; bool ChargeUsed; float ChargeUntil; float JumpTimer; bool Jumping; float JumpEnd; float JumpFromP`. `Targeting.CanHit` loại `Jumping`. `RunFlow` đếm Leak có `StealsReward` trong wave → `LastReward = max(0, reward − RaccoonPenalty × count)`; `RunFlow.LastPenalty`.

- [ ] **Step 1:** Tests: `Boar_ChargesOnceAtP032_For1_5s` (tốc ×2.5 trong 1.5 s rồi về thường, không charge lại); `Boar_RootCancelsCharge_NoRecharge`; `Fish_JumpsEvery3s_Plus005p` (đáp sau 0.4 s, p +0.05); `Fish_Jumping_Untargetable_NoSplash_NoDotTick`; `Fish_RootPausesJumpTimer`; `Fish_JumpToEnd_Leaks`; `Bat_IgnoresTrapsAndPush`; `Bat_OnlyFrisbeeKibbleTarget` (Tennis không ném khi chỉ có dơi); `IceCube_Armor1_ImmuneSlow`; RunFlow `Raccoon_Leak_Minus3Reward_NotBelowZero` (2 gấu mèo lọt ở wave 1 thưởng 14 → 8; 6 lọt → 0, xu không giảm).
- [ ] **Step 2–4:** FAIL → implement → PASS.
- [ ] **Step 5:** Commit `feat(combat): raccoon, bat, boar charge, jumping fish and ice cube`.

---

### Task 7: Split & boss summons

**Files:** Modify `CombatSim.Hits.cs` (death), `CombatSim.cs`; Test `Tests/EditMode/Combat/SummonTests.cs`

Luật spec 5.3: Slime tím chết (không phải lọt) → `SplitCount` con `'p'` tại p/lane mẹ, sinh trong pha chết (sau mọi hit của tick); Vua khỉ: sau mỗi hit còn sống, mỗi mốc `SummonThresholds` vừa bị vượt (HP/Max ≤ mốc, chưa dùng) → `SummonCount` khỉ `'m'` tại p/lane boss; đòn kết liễu không gọi. HP quái sinh thêm theo `WaveHp(wave)` × HpFactor.

- [ ] **Step 1:** Tests: `PurpleSlime_Death_SpawnsTwoChildren_AtParent` (HP round(0.3H), id mới); `PurpleSlime_Leak_NoSplit`; `Children_CountForWaveEnd`; `Boss_At60_Summons2_At30_Summons2_Once`; `Boss_OneHitCrossesBoth_Summons4`; `Boss_KillingBlow_NoSummon`; `Summoned_Monkey_DodgesFirstHit_HalfHp`; `Wave5_WorstCase_NoOverflow_IdsBelow64` (wave 5 lịch GD, chỉ cho slime tím chết và boss qua mốc: tổng id < 64, không Overflowed).
- [ ] **Step 2–4:** FAIL → implement → PASS.
- [ ] **Step 5:** Commit `feat(combat): purple slime split and gorilla summons`.

---

### Task 8: Five waves — quality & balance

**Files:** Modify `Tests/EditMode/Combat/{SimQualityTests,BalanceSmokeTests}.cs`

- [ ] **Step 1:** Tests: `AllWaves_EndWithin120s_WithReferenceBag` (bag tham chiếu: Frisbee L4, Kibble L4, Fish L4, Water L3, Jar L2 kề Fish — chạy wave 1..5 liên tiếp, mỗi wave kết thúc ≤ 7200 tick, HP > 0 → Victory); `Tick_AllocatesZero_Wave5` (Is.Not.AllocatingGCMemory, bag tham chiếu); `Determinism_Wave5`; `SingleL1Item_CannotWinRun` (mỗi món tấn công L1 một mình: không món nào thắng cả 5 wave — fail nếu thắng); `PierceOnly_StrugglesBeforeBoss_Report` (Frisbee L2 + Bone L2: `Assert.Pass` với HP/lọt mỗi wave).
- [ ] **Step 2:** Run. Fail ở `AllWaves_…` hoặc `SingleL1Item_…` = phát hiện cân bằng hoặc bug: điều tra bằng `superpowers:systematic-debugging`; nếu là số GD → `[Ignore("GD balance finding: …")]` + ledger, **không sửa số GD**.
- [ ] **Step 3:** Commit `test(combat): five-wave quality and balance smoke`.

---

### Task 9: Presentation & 5-wave playtest

**Files:** Modify `Presentation/{EnemyView,BattleView,RunScreen}.cs`, `Tests/PlayMode/Playtest/FullRunPlaytest.cs`, `Tests/PlayMode/RunLoopTests.cs` (5 wave); Test `Tests/EditMode/Presentation/EnemyLookTests.cs`

**Interfaces — Produces:** `EnemyLook.ColorFor(char code)` (12 + p/m màu khác nhau), `EnemyLook.SizeFactor(EnemyDef)` (boss 1.6, armored 1.15, child 0.7, còn lại 1), `EnemyLook.StatusRim(in EnemyState, float time)` → `Color?` theo ưu tiên control > weaken > dot > slow. BattleView vẽ bẫy (chấm vàng), hạt Kibble (projectile Pellet nhỏ), dơi cao hơn 0.03, cá nhảy nâng theo parabol, viền trạng thái, nổi "−3 coins" khi Leak có `StealsReward`.

- [ ] **Step 1:** Tests `EnemyLook_ColorsDistinct` (14 code → 14 màu khác nhau), `EnemyLook_BossBiggest`, `StatusRim_Priority`.
- [ ] **Step 2–4:** FAIL → implement → PASS; chạy lại `PrepareSceneBuilder` nếu scene đổi.
- [ ] **Step 5:** Bot: `FullRunPlaytest` dựng bag tham chiếu qua debug panel (kéo-thả thật), chạy 5 wave ở 4×, chụp mỗi wave 2 ảnh + kết quả. Xem ảnh; lỗi tìm thấy → test + sửa trong task này (ledger từng cái).
- [ ] **Step 6:** Commit `feat(ui): show M3a enemies, statuses, traps and pellets; five-wave playtest`.

---

### Task 10: Verification & handoff

- [ ] Hai suite xanh; importer idempotent; final review (reviewer độc lập) → sửa Critical/Important (TDD); ledger `docs/superpowers/evidence/m3a-execution-ledger.md`; cập nhật mục 0 + Nhật ký (bước kế: brainstorming M3b); merge `m3a/combat-content` → `main`, push.
