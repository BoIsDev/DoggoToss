# M2 — Combat Core Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Sim chiến đấu pure C# (deterministic, 0 GC) cho 4 vũ khí + 3 quái + wave 1–2, vòng chơi Prepare↔Battle→Victory/Defeat, và màn Battle thô chơi được.

**Architecture:** `DoggoToss.Core` thêm `CombatDef` (số GD), `CombatSim` (mảng struct cấp sẵn, tick 1/60 s, event buffer) và `RunFlow` (state machine của run). Presentation thêm `BattleView` đọc state/event sau mỗi tick, `RunScreen` điều phối Prepare/Battle/Result. Không dùng Physics2D.

**Tech Stack:** Unity 6000.0.71f1, C# (Core noEngineReferences), uGUI + legacy Text, NUnit EditMode/PlayMode.

**Spec:** `docs/superpowers/specs/2026-12-07-m2-combat-core-design.md` (số liệu: bảng 5.1; luật: 5.2–5.3).

## Global Constraints

- Branch `m2/combat-core`; commit mỗi task, message tiếng Anh + `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- Core không UnityEngine; số GD chỉ trong `GdV1.cs` (+ asset qua importer).
- Tick cố định `Dt = 1/60 s`; RNG riêng của sim (xorshift32), không dùng `UnityEngine.Random`/`System.Random`.
- 0 cấp phát trong `CombatSim.Tick()` sau khi khởi tạo; mảng cấp sẵn: enemy 64, projectile 64, event 256.
- Bag khóa trong Battle; projectile snapshot level/buff lúc phóng.
- Chạy test: đóng Unity Editor; `tools/run-tests.sh` (EditMode), `PLATFORM=PlayMode tools/run-tests.sh`.

## Review Focus

1. **Mục tiêu chết khi đồ đang bay** — arc bay tới vị trí cuối; Water vẫn nổ; Tennis tìm tiếp; không exception, không đánh quái đã chết. → Task 5 `Arc_TargetDiesMidFlight_LandsAtLastKnownPoint`, Task 6 `Tennis_FirstTargetDies_HopsFromLandingPoint`.
2. **Thua và hết wave cùng một tick** — thua thắng. → Task 2 `LeakKillsDoggo_SameTickAsLastEnemy_IsDefeat`.
3. **Không có mục tiêu trong tầm** — hồi chiêu đứng yên, không ném vào khoảng không, động tác không bắt đầu. → Task 3 `NoTargetInRange_CooldownFrozen_NoThrow`.
4. **Bag không có món tấn công / chỉ có support** — không vào được Battle. → Task 9 `StartBattle_WithoutAttackItem_Refused`.
5. **App bị pause/đổi tốc độ giữa trận** — sim không nhảy cóc, kết quả không đổi theo frame rate. → Task 8 `Determinism_SameSeed_SameEvents_RegardlessOfChunking`, Task 10 PlayMode `Pause_StopsSim`.

---

### Task 1: Combat data (CombatDef, enemy skills) + asset

**Files:**
- Create: `Assets/_Game/Scripts/Core/Data/{Vec2,CombatDef,EnemySkill}.cs`, `Assets/_Game/Scripts/Data/CombatSO.cs`
- Modify: `EnemyDef.cs` (+`Skills`), `BalanceDef.cs` (+`Combat`), `GdV1.cs`, `EnemySO.cs`, `BalanceConfigSO.cs`, `Editor/DataImporter.cs`, `Tests/EditMode/Data/DataImporterTests.cs` (so sánh thêm Combat + Skills)
- Test: `Assets/_Game/Tests/EditMode/Core/CombatDefTests.cs`, `Vec2Tests.cs`

**Interfaces — Produces:**
- `readonly struct Vec2 { float X, Y; Vec2(float x, float y); +, -, * float; float Length; static float Distance(Vec2 a, Vec2 b); static Vec2 Lerp(Vec2 a, Vec2 b, float t); static float DistanceToSegment(Vec2 p, Vec2 a, Vec2 b); }`
- `[Flags] enum EnemySkill { None = 0, EnrageBelowHalf = 1, DodgeFirstHit = 2 }`; `EnemyDef.Skills` (ctor thêm tham số cuối `EnemySkill skills = EnemySkill.None`). R = EnrageBelowHalf, M = DodgeFirstHit.
- `sealed class CombatDef` — public fields, giá trị từ spec 5.1: `DoggoPos (0.16,0.70)`, `PathStartX 1.08`, `PathEndX 0.28`, `LaneY {0.53,0.68,0.83}`, `ConvergeFromP 0.55`, `ConvergeY 0.70`, `BaseSpeed 0.0384`, `ThrowMotion 0.9583`, `ThrowRelease 0.625`, `StartOffset 0.3`, `StartOffsetStep 0.28`, `CritCap 0.5`, `CritMultiplier 2`, `ArcDuration 0.48`, `ArcHeight 0.13`, `PierceDuration 0.85`, `PierceCurve 0.018`, `PierceRadius 0.055`, `TennisHopDuration 0.24`, `TennisHopHeight 0.07`, `TennisHopRadius 0.32`, `TennisHopFactor 0.72`, `WaterRadius 0.18`, `WaterSlow 0.5`, `BoneHealCapPerWave 10`, `EnrageHpRatio 0.5`, `EnrageSpeedMul 1.3`, `SpawnGap 1.5`, `FlyerGroupGap 0.25`, `BossGap 2`, `FieldMinX 0`, `FieldMaxX 1.12`, `FieldMinY 0.45`, `FieldMaxY 0.95`, `RunWaveCount 2`.
- `BalanceDef.Combat` (ctor thêm tham số cuối `CombatDef combat`); `BalanceConfigSO.combat : CombatSO` với `FromDef/ToDef`.

- [ ] **Step 1:** Tests: `Vec2_DistanceToSegment` (p (0,1), a (−1,0), b (1,0) → 1; p ngoài đầu mút (3,0) → 2); `GdV1_Combat_Values` (assert đủ các giá trị trên, tol 1e-5); `GdV1_EnemySkills` (R Enrage, M Dodge, B None); cập nhật `AssertEqual` trong DataImporterTests so Combat + Skills.
- [ ] **Step 2:** `tools/run-tests.sh` → FAIL (compile).
- [ ] **Step 3:** Implement; chạy `-executeMethod DoggoToss.Editor.DataImporter.RebuildV1` để sinh `Combat.asset` + cập nhật enemy assets.
- [ ] **Step 4:** Run → PASS (toàn suite).
- [ ] **Step 5:** Commit `feat(data): add combat constants and enemy skills from GD`.

---

### Task 2: Sim skeleton — spawn, movement, leak, outcome

**Files:**
- Create: `Assets/_Game/Scripts/Core/Combat/{XorShift,EnemyState,CombatEvent,CombatOutcome,Field,CombatSim}.cs`
- Test: `Assets/_Game/Tests/EditMode/Combat/{FieldTests,CombatSimEnemyTests}.cs` (+ helper `SimHarness.cs`: `RunUntil(sim, Func<bool>, maxTicks)`, `NewRunWithBag(params (string id, int x, int y, int level)[])`)

**Interfaces — Produces:**
- `struct XorShift { XorShift(uint seed /* 0 → 1 */); uint Next(); float NextFloat() /* [0,1) */; }`
- `struct EnemyState { int Id; EnemyDef Def; bool Alive; int Hp; int MaxHp; float P; int Lane; float SlowMul; float SlowUntil; bool Enraged; bool DodgeAvailable; }`
- `enum CombatEventType { Spawn, Throw, Hit, Dodge, Kill, Leak, Heal, Land }`; `struct CombatEvent { CombatEventType Type; int EnemyId; int ItemUid; int Amount; bool Crit; Vec2 Pos; }`
- `enum CombatOutcome { Running, WaveCleared, Defeat }`
- `static class Field { static Vec2 EnemyPos(CombatDef c, float p, int lane); static bool InField(CombatDef c, Vec2 pos); }` — x = PathStartX + (PathEndX − PathStartX)·p; y = LaneY[lane] tới ConvergeFromP rồi lerp tuyến tính tới ConvergeY tại p = 1.
- `sealed class CombatSim { const float Dt = 1f/60f; CombatSim(BalanceDef balance, RunState run, WaveDef wave, uint seed); float Time; CombatOutcome Outcome; int EnemyCapacity; ref readonly EnemyState Enemy(int slot); int EventCount; ref readonly CombatEvent Event(int i); void Tick(); }` — `Tick` xóa event cũ đầu tick, rồi chạy 5 pha theo spec 5.2. Lane = thứ tự sinh % 3. Lịch: t₀ = 0, khoảng cách `SpawnGap`, `FlyerGroupGap` giữa hai 'A' liền nhau, `BossGap` trước 'K'. HP = `FixedHp` > 0 ? FixedHp : round(WaveHp(wave.Number) × HpFactor). Tốc = BaseSpeed × SpeedFactor × (Enraged ? EnrageSpeedMul : 1) × (Time < SlowUntil ? SlowMul : 1). p ≥ 1 → Leak, run.Hp −= LeakDamage, enemy chết (không Kill event). Hp ≤ 0 → Defeat (ưu tiên hơn WaveCleared).

- [ ] **Step 1:** Tests: `EnemyPos_Start_Lane0` ((1.08,0.53)); `EnemyPos_End_Converged` (p 1 → (0.28,0.70)); `EnemyPos_BeforeConverge_StaysInLane` (p 0.55 lane 2 → y 0.83); `Spawn_Times_And_Lanes` (wave "BBR": spawn tại 0, 1.5, 3.0 s, lane 0,1,2; HP wave 1 B = 100, R = 80); `Enemy_ReachesDoggo_After26s` (B không bị đánh, bag rỗng: Leak sau 26.04 s ±1 tick, Hp 100 → 80); `WaveCleared_OnlyWhenScheduleDoneAndNoneAlive`; `LeakKillsDoggo_SameTickAsLastEnemy_IsDefeat` (run.Hp = 20, wave "B" → Defeat, không WaveCleared); `RedSlime_Enrage_SpeedsUpBelowHalf` (set Hp qua harness hook `sim.DebugSetHp(slot, hp)` → bước kế tiếp P tăng nhanh ×1.3).
- [ ] **Step 2:** Run → FAIL. **Step 3:** Implement (+ `internal void DebugSetHp(int slot, int hp)`; test asmdef đã có quyền qua `InternalsVisibleTo("DoggoToss.Tests.EditMode")` trong `Core/AssemblyInfo.cs`). **Step 4:** Run → PASS.
- [ ] **Step 5:** Commit `feat(combat): sim skeleton with spawning, movement, leaks and outcome`.

---

### Task 3: Targeting, throw batch, cooldowns

**Files:**
- Create: `Assets/_Game/Scripts/Core/Combat/{ItemRuntime,Targeting,ProjectileState}.cs`
- Modify: `CombatSim.cs`
- Test: `Assets/_Game/Tests/EditMode/Combat/ThrowBatchTests.cs`

**Interfaces — Produces:**
- `struct ItemRuntime { int Uid; ItemDef Def; int Level; float CdReduction; float DmgBonus; float CritBonus; float Cooldown /* còn lại */; bool Ready; bool InBatch; }` — lập từ bag + `AdjacencyResolver` lúc tạo sim, chỉ món Attack, sắp y→x→uid theo anchor; Cooldown ban đầu = StartOffset + StartOffsetStep × index.
- `static class Targeting { static int Select(CombatSim sim, TargetMask mask, float range) /* slot hoặc −1 */; }` — sống, hittable (Ground mask bỏ quái `Flying`), Distance(DoggoPos, pos) ≤ range, P lớn nhất, hòa → Id nhỏ.
- `struct ProjectileState { bool Active; int Kind; ... }` (Task 5–7 điền chi tiết) + `CombatSim.ProjectileCapacity`, `ref readonly ProjectileState Projectile(int i)`; Task 3 chỉ cần sinh event `Throw{ItemUid, EnemyId = target id}` và giữ chỗ projectile.
- `CombatSim.MotionActive`, `CombatSim.MotionTime`; `EffectiveCooldown(ItemRuntime) = max(ThrowMotion, Def.Cooldown × (1 − CdReduction))`.

Luật (spec 5.2): CD giảm chỉ khi `Targeting.Select` cho món đó ≠ −1; CD ≤ 0 → Ready. Không có motion và có món Ready có mục tiêu → bắt đầu motion, mọi món Ready vào batch, CD = Effective. Món Ready trước MotionTime ≥ ThrowRelease cũng vào batch đang chạy. Tại release: mỗi món InBatch chọn lại mục tiêu → có thì phóng + `Throw`, không thì Ready lại với CD 0. Motion kết thúc ở ThrowMotion.

- [ ] **Step 1:** Tests: `FirstThrow_ReleasesAt_Offset_Plus_0625` (chỉ Tennis tại index 0, một B đặt sẵn trong tầm qua `sim.DebugPlaceEnemy(p)`: Throw ở 0.3 + 0.625 s ±1 tick); `TwoItems_ReadyBeforeRelease_ShareOneMotion`; `ItemReadyAfterRelease_WaitsNextMotion`; `EffectiveCooldown_FloorsAtMotion` (Tennis + Biscuit L4: max(0.9583, 1.15 × 0.65) = 0.9583); `NoTargetInRange_CooldownFrozen_NoThrow` (quái ở p 0 — ngoài tầm 0.68: không Throw trong 5 s, Cooldown không đổi); `TargetsHighestProgress_TieByLowerId`; `TargetLostBeforeRelease_ItemStaysReady` (giết quái bằng `DebugSetHp` trước 0.625 → không Throw, Ready).
- [ ] **Step 2:** Run → FAIL. **Step 3:** Implement (+ `internal int DebugPlaceEnemy(char code, float p, int lane)`). **Step 4:** Run → PASS.
- [ ] **Step 5:** Commit `feat(combat): targeting, throw batches and cooldowns`.

---

### Task 4: Damage, crit, dodge, kill

**Files:**
- Create: `Assets/_Game/Scripts/Core/Combat/DamageCalc.cs`
- Modify: `CombatSim.cs` (`internal bool ApplyHit(int slot, in HitInfo hit)`)
- Test: `Assets/_Game/Tests/EditMode/Combat/DamageTests.cs`

**Interfaces — Produces:**
- `struct HitInfo { int ItemUid; ItemDef Def; int Level; float DmgBonus; float CritChance; int Hop; float SlowDuration; }`
- `static class DamageCalc { static float Raw(float baseDmg, int level, float dmgBonus, float hopFactorPow, bool crit, float critMul); static int Final(float raw, int armor, float weaken); static float CritChance(ItemDef def, int level, float critBonus, float cap); }` — công thức spec 5.2; `Final = max(1, round(max(1, raw − armor) × (1 + weaken)))`, round half away from zero.
- `ApplyHit`: quái chết/không hittable → false; DodgeAvailable → tiêu, `Dodge` event, false; else crit = rng.NextFloat() < CritChance; trừ HP; `Hit`; áp slow (mạnh nhất, cùng mức làm mới); HP ≤ 0 → `Kill{ItemUid}` + nếu Def là Bone → heal (cap/wave, max HP, `Heal` event). Enrage cập nhật khi HP < EnrageHpRatio × MaxHp.

- [ ] **Step 1:** Tests: `Final_FishExample` (Raw 22×1.6 = 35.2, armor 3 bỏ qua (Fish) → 35; crit → 70); `Final_ArmorAndWeaken_Example` (22, armor 3, weaken .25 → 24); `Final_NeverBelow1`; `CritChance_CappedAt50` (Tennis .10 + Jar .14 → .24; giả lập bonus .6 → .5); `Crit_Frequency_SeededNear10Percent` (10 000 mẫu từ XorShift(42) → 0.09–0.11); `Monkey_DodgesFirstHit_ThenTakesDamage`; `Kill_ByBone_Heals_CappedAt10PerWave` (run.Hp 50, 6 kill bằng Bone L4 → +10 tổng); `Heal_NeverAboveMax`; `Slow_RefreshKeepsStrongest`.
- [ ] **Step 2:** Run → FAIL. **Step 3:** Implement. **Step 4:** Run → PASS.
- [ ] **Step 5:** Commit `feat(combat): damage formula, crit, dodge, kills and bone heal`.

---

### Task 5: Arc projectiles + Water

**Files:** Modify `ProjectileState.cs`, `CombatSim.cs`; Test `Assets/_Game/Tests/EditMode/Combat/ArcProjectileTests.cs`

**Interfaces — Produces:** `ProjectileKind { Arc, Tennis, Pierce, Boomerang }`; `ProjectileState { Active; Kind; HitInfo Hit; Vec2 Start; Vec2 End; int TargetId; float T; float Duration; Vec2 Pos; float Height /* chỉ để vẽ */; ulong HitMask; int Phase; int FlightsLeft; int TargetsLeft; Vec2 Dir; }`. Arc: Pos = Lerp(Start, vị trí mục tiêu hiện tại nếu còn sống, ngược lại End cuối) theo T/Duration; Height = 4·ArcHeight·u(1−u). Tới nơi: mục tiêu sống → `ApplyHit`; Water → `Land` + hit mọi quái hittable trong WaterRadius quanh điểm rơi (mỗi quái 1 lần), slow `WaterSlow` × `SlowDuration(level)`.

- [ ] **Step 1:** Tests: `Arc_HitsAfter048s`; `Arc_TargetDiesMidFlight_LandsAtLastKnownPoint` (không Hit, có Land, không exception); `Water_SplashHitsAllWithinRadius_AndSlows` (2 quái cách điểm rơi 0.1 và 0.25 → chỉ quái thứ nhất; SlowMul 0.5, SlowUntil = t + 2.2); `Water_SplashConsumesMonkeyDodge`.
- [ ] **Step 2:** FAIL. **Step 3:** Implement. **Step 4:** PASS.
- [ ] **Step 5:** Commit `feat(combat): arc projectiles and water splash`.

---

### Task 6: Tennis bounce

**Files:** Modify `CombatSim.cs`; Test `Assets/_Game/Tests/EditMode/Combat/TennisTests.cs`

Luật (spec 5.2, **[Claude]** cho mất mục tiêu ban đầu): mỗi chuyến bay (đầu 0.48 s, hop 0.24 s/cao 0.07) tiêu 1 flight; FlightsLeft = 1 + MaxBounces(level); TargetsLeft = MaxTargets(level), chỉ trừ khi hit. Sau mỗi lần tới nơi (hit hay không) và còn flight + target: tìm quái hittable chưa có trong HitMask, gần điểm hiện tại nhất, trong TennisHopRadius → bay tiếp; không có → kết thúc. Hit thứ k (k = số chuyến đã bay trước đó) nhân TennisHopFactor^k.

- [ ] **Step 1:** Tests: `Tennis_L1_HitsUpTo3_NoRepeat` (4 quái gần nhau → đúng 3 Hit, 3 Id khác nhau, damage 12 / round(8.64)=9 / round(6.22)=6 khi không crit — seed chọn sao cho không crit, hoặc set `CritChance` 0 qua item không có Jar và seed kiểm trước); `Tennis_L3_HitsUpTo4`; `Tennis_HopOnlyWithinRadius` (quái thứ 2 cách 0.4 → 1 Hit); `Tennis_FirstTargetDies_HopsFromLandingPoint`.
- [ ] **Step 2:** FAIL. **Step 3:** Implement. **Step 4:** PASS.
- [ ] **Step 5:** Commit `feat(combat): tennis bounce chains`.

---

### Task 7: Pierce (Frisbee) + Boomerang (Bone)

**Files:** Modify `CombatSim.cs`; Test `Assets/_Game/Tests/EditMode/Combat/PierceTests.cs`

Luật: Dir = normalize(vị trí mục tiêu lúc phóng − DoggoPos); End = điểm tia ra khỏi biên sân (Field Min/Max); vị trí = Lerp(Start, End, u) + pháp tuyến × PierceCurve × sin(πu), u = T/PierceDuration. Mỗi tick quét đoạn [Pos cũ, Pos mới]: quái hittable với `DistanceToSegment ≤ PierceRadius` và chưa trong HitMask → ApplyHit, thêm vào mask. Frisbee: hết khi u = 1. Bone: Phase 0 → 1 tại u = 1, reset HitMask, bay ngược End → Start, hết khi về tới.

- [ ] **Step 1:** Tests: `Frisbee_PiercesEveryEnemyOnLine_Once` (3 quái cùng lane trên đường bay → 3 Hit, mỗi Id 1 lần); `Frisbee_StopsAtFieldEdge` (projectile tắt sau 0.85 s); `Bone_HitsSameEnemyOutAndBack` (1 quái sống đủ lâu → đúng 2 Hit); `Bone_Kill_Heals` (tích hợp với Task 4); `Sweep_DoesNotTunnel` (quái đặt giữa hai vị trí liên tiếp của projectile vẫn bị Hit).
- [ ] **Step 2:** FAIL. **Step 3:** Implement. **Step 4:** PASS.
- [ ] **Step 5:** Commit `feat(combat): piercing frisbee and returning bone`.

---

### Task 8: Determinism, 0 GC, balance smoke

**Files:** Test `Assets/_Game/Tests/EditMode/Combat/{SimQualityTests,BalanceSmokeTests}.cs`; Modify `CombatSim.cs` nếu cần (gỡ cấp phát)

- [ ] **Step 1:** Tests: `Determinism_SameSeed_SameEvents_RegardlessOfChunking` (bag starter + Water + Frisbee, wave 2, seed 7: chạy liền 3000 tick vs chạy theo khối 1/2/5/8 tick xen kẽ → chuỗi event (type, id, amount, crit) giống hệt); `DifferentSeed_ChangesCrits`; `Tick_AllocatesZeroBytes` (warm-up 120 tick, đo `GC.GetAllocatedBytesForCurrentThread()` quanh 600 tick → 0); `Starter_SurvivesWave1` (RunFactory.NewRun, wave 1, seed 1..10: HP > 0 cho mọi seed — GD mục 8); `Starter_Wave2_ReportOnly` (`Assert.Pass` kèm HP còn lại / số lần lọt trong message, không fail).
- [ ] **Step 2:** Run → nếu `Tick_AllocatesZeroBytes` hoặc determinism fail: sửa theo `superpowers:systematic-debugging`. Nếu `Starter_SurvivesWave1` fail: **không** sửa số GD — đánh dấu `[Ignore("GD balance finding: …")]` kèm số liệu, ghi ledger + Nhật ký.
- [ ] **Step 3:** Run → PASS (hoặc Ignore có lý do).
- [ ] **Step 4:** Commit `test(combat): determinism, zero-GC and balance smoke`.

---

### Task 9: RunFlow (Core state machine)

**Files:** Create `Assets/_Game/Scripts/Core/Run/{RunPhase,RunFlow}.cs`; Test `Assets/_Game/Tests/EditMode/Core/RunFlowTests.cs`

**Interfaces — Produces:**
- `enum RunPhase { Prepare, Battle, Victory, Defeat }`
- `sealed class RunFlow { RunFlow(BalanceDef balance, uint runSeed); RunState Run; InventoryService Inventory; RunPhase Phase; int Wave /* 1-based, wave đang/sắp đánh */; int WaveCount /* Combat.RunWaveCount */; WaveDef CurrentWave; CombatSim Battle /* null ngoài Battle */; int LastReward; bool CanStartBattle; bool StartBattle(); void Tick(); event Action PhaseChanged; }` — seed wave = runSeed × 31 + wave. WaveCleared → Coins += WaveRewards[wave−1] (wave ≤ 4), LastReward; wave = WaveCount → Victory, ngược lại Wave++ → Prepare. Defeat → Defeat.

- [ ] **Step 1:** Tests: `StartBattle_WithoutAttackItem_Refused` (bán Tennis + Bone → false, vẫn Prepare); `WaveCleared_AddsReward_NextPrepare` (chạy Tick tới hết wave 1 với bag mạnh: thêm Frisbee L4 qua `CreateItem` + `Bag.Place` — Phase Prepare, Wave 2, Coins 18 + 14); `LastWave_Cleared_IsVictory`; `Defeat_WhenHpZero` (run.Hp = 1, bag chỉ có Water ở xa? → dùng bag rỗng tấn công yếu: chỉ Water L1 → lọt → Defeat); `Hp_And_Items_PersistAcrossWaves`; `Inventory_Locked_DuringBattle` (`CanStartBattle` false trong Battle; tài liệu: Presentation không gọi Inventory khi Phase ≠ Prepare).
- [ ] **Step 2:** FAIL. **Step 3:** Implement. **Step 4:** PASS.
- [ ] **Step 5:** Commit `feat(run): run flow with battles, rewards, victory and defeat`.

---

### Task 10: Battle screen & run loop (Presentation)

**Files:**
- Create: `Assets/_Game/Scripts/Presentation/{RunScreen,BattleView,FieldMapper,EnemyView,FloatingTextPool,ResultPanel}.cs`
- Modify: `Bootstrap.cs` (tạo `RunFlow`, giao cho `RunScreen`), `PrepareScreen.cs` (+ nút Battle, dòng xem trước wave, ẩn/hiện stash/supplies/panels theo phase, khóa kéo-thả ngoài Prepare), `HudView.cs` (+ `Wave x/N`, nút Pause), `DebugPanel.cs` (+ 1×/2×/4×), `LayoutMath.cs` (+ vùng sân trong Battle), `Editor/PrepareSceneBuilder.cs`, `Editor/PrepareCapture.cs` (+ ảnh Battle)
- Test: `Assets/_Game/Tests/EditMode/Presentation/FieldMapperTests.cs`, `Assets/_Game/Tests/PlayMode/RunLoopTests.cs`

**Interfaces — Produces:**
- `struct FieldMapper { FieldMapper(CombatDef c, Rect fieldRect /* stage, y xuống */); Vector2 ToStage(Vec2 logic); float DepthScale(int lane) /* lane 0 = 0.85, lane 2 = 1.0, nội suy */ }`
- `RunScreen : MonoBehaviour { void Bind(RunFlow flow); float Speed /* 1,2,4 */; bool Paused; }` — `Update`: nếu Battle và !Paused, accumulator += unscaledDeltaTime × Speed, chạy tối đa 8 `flow.Tick()`/frame, sau mỗi tick `BattleView.Consume(sim)`; `OnApplicationPause(true)`/`OnApplicationFocus(false)` → Paused = true.
- `BattleView { void Begin(CombatSim sim); void Consume(CombatSim sim) /* event → số nổi/CRIT/DODGE */; void Sync(CombatSim sim) /* vị trí enemy/projectile mỗi frame */; void End(); }` — enemy = Image tròn màu + chữ code + thanh HP; projectile = chấm màu ItemPalette, y trừ Height; Doggo = vòng nâu tại DoggoPos.
- Prepare: nút **Battle** (enabled = `flow.CanStartBattle`), text xem trước: `"Next: " + nhóm theo loại "Blue Slime ×5, Red Slime ×3"`. Battle: ẩn stash, supplies, detail, debug-add; giữ backpack (không kéo được); sân chiếm từ HUD tới đỉnh backpack. Result: `Victory` / `Defeat — reached wave N` + `Play again` (gọi `Bootstrap.NewRun()`).

- [ ] **Step 1:** Tests EditMode: `FieldMapper_MapsDoggoAndPathEnds` (rect 0,0,1000,500: DoggoPos → x = (0.16−FieldMinX)/(FieldMaxX−FieldMinX)×1000, y = (0.70−0.45)/0.5×500); `FieldMapper_DepthScale`. PlayMode `RunLoopTests`: `BattleButton_DisabledWithoutAttackItem`; `StartBattle_HidesStashAndSupplies`; `WaveCleared_ReturnsToPrepare_WithReward` (đặt Frisbee L4 vào bag, Speed 4, chạy flow.Tick trực tiếp tới WaveCleared → Prepare hiển thị, Coins 32); `Defeat_ShowsResult_PlayAgainResets`; `Pause_StopsSim` (Paused = true, chờ 30 frame → `sim.Time` không đổi); `DragDisabled_DuringBattle`.
- [ ] **Step 2:** FAIL. **Step 3:** Implement; chạy lại `PrepareSceneBuilder.Build` (scene đổi: `RunScreen` trên Stage) và `PrepareCapture` thêm `m2-battle-1080x1920.png` (chụp sau 6 s mô phỏng wave 1). **Step 4:** EditMode + PlayMode PASS; xem ảnh: không chồng lấn, quái/đồ nhìn rõ.
- [ ] **Step 5:** Commit `feat(ui): battle screen and prepare-battle-result loop`.

---

### Task 11: Verification & handoff

- [ ] **Step 1:** Cả hai suite xanh; dán dòng tổng kết + kết quả balance smoke vào Nhật ký.
- [ ] **Step 2:** `DataImporter.RebuildV1` → `git status` sạch.
- [ ] **Step 3:** Final review (reviewer độc lập) → sửa Critical/Important (TDD) → ledger `docs/superpowers/evidence/m2-execution-ledger.md`.
- [ ] **Step 4:** Cập nhật mục 0 prompt (M2 xong → brainstorming M3) + Nhật ký; README thêm mô tả Battle.
- [ ] **Step 5:** Merge `m2/combat-core` → `main` (fast-forward), push.
