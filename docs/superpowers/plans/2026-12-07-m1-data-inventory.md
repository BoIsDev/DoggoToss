# M1 — Data & Inventory Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Tạo project Unity `DoggoToss`, nhập toàn bộ số liệu GD v1, lõi inventory pure C# có test, và màn Prepare thô kéo-thả được.

**Architecture:** `DoggoToss.Core` (pure C#, `noEngineReferences`) chứa Def + bảng GD v1 + inventory/run logic, test bằng EditMode. `DoggoToss.Data` bọc Def trong ScriptableObject do Editor importer sinh ra từ bảng GD. `DoggoToss.Presentation` (uGUI) chỉ đọc state và gọi `InventoryService`.

**Tech Stack:** Unity 6000.0.71f1, URP 2D, Input System (UI module), uGUI + TextMeshPro, Unity Test Framework (NUnit), git.

**Spec:** `docs/superpowers/specs/2026-12-07-m1-data-inventory-design.md` (đọc kèm `docs/DoggoToss_BuildPrompt.md` mục 4, 5, 7, 8 cho số liệu).

## Global Constraints

- Unity **6000.0.71f1**; project tại `~/Documents/GitHub/DoggoToss`; bundle id `com.boisdev.doggotoss`; product name `Doggo Toss`.
- Orientation **Portrait** khóa (không auto-rotate); Active Input Handling = **Input System Package (New)**.
- `DoggoToss.Core` **không** tham chiếu UnityEngine (`noEngineReferences: true`). Không số liệu GD nào hard-code ngoài `GdV1.cs`.
- Mọi thao tác inventory: validate hết rồi mới mutate; lỗi ⇒ state không đổi.
- Backpack **4×4**, stash **5**, level **1–4**, bán `floor(0.75 × Invested)`, start **18 xu / 100 HP**.
- Footprint ghi `W×H` = rộng × cao; L = {(0,0),(1,0),(0,1)}; x = cột trái→phải, y = hàng trên→dưới.
- UI: không hiển thị sao; touch target ≥ 44 px; lề ≥ 14 px + safe area; reference 1080×1920, match 0.5.
- Commit sau mỗi task, message tiếng Anh, kết thúc bằng `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- Chạy test: `tools/run-tests.sh` (Task 1) — phải đóng Unity Editor đang mở project trước khi chạy.

## Review Focus

1. **Preview không được đổi state** — UI gọi `Preview` liên tục khi kéo; chỉ một lần mutate lén là nhân đôi/mất đồ. → Task 5 test `Preview_NeverMutatesState`.
2. **Thả món vào đúng chỗ cũ của nó** — phải là Place hợp lệ, không báo chồng chính nó. → Task 5 test `Drop_OnOwnPosition_IsNoOpPlace`.
3. **Ghép khi món nguồn thò ra ngoài lưới** — ô ngoài biên bị bỏ qua khi tìm món bị chồng, ghép vẫn hợp lệ. → Task 5 test `Drop_MergeAllowed_WhenSourceOverhangsGrid`.
4. **Ghép từ stash** — sau ghép, slot stash nguồn phải trống, tổng món giảm 1. → Task 5 test `Merge_FromStash_ClearsSlot`.
5. **Bán món tấn công cuối cùng** — được phép, nhưng `HasAttackItemInBag()` = false (Battle khóa ở M2). → Task 5 test `Sell_LastAttackItem_DisablesBattle`.

---

### Task 1: Project bootstrap

**Files:**
- Create: project Unity (`Assets/`, `Packages/`, `ProjectSettings/`), `.gitignore`, `.gitattributes`, `tools/run-tests.sh`
- Create: `Assets/_Game/Scripts/Core/DoggoToss.Core.asmdef`, `Assets/_Game/Scripts/Data/DoggoToss.Data.asmdef`, `Assets/_Game/Scripts/Presentation/DoggoToss.Presentation.asmdef`, `Assets/_Game/Scripts/Editor/DoggoToss.Editor.asmdef`, `Assets/_Game/Tests/EditMode/DoggoToss.Tests.EditMode.asmdef`
- Create: `Assets/_Game/Scripts/Editor/ProjectSetup.cs`, `Assets/_Game/Scripts/Core/AssemblyMarker.cs`
- Test: `Assets/_Game/Tests/EditMode/SmokeTests.cs`

**Interfaces:**
- Produces: 5 assembly (`Core` ← `Data` ← `Presentation`; `Editor` → Core, Data, editor-only; `Tests.EditMode` → Core, Data, Editor, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, NUnit, editor-only). Namespace = tên assembly (`DoggoToss.Core`…). Lệnh `tools/run-tests.sh [filter]` exit 0 khi pass.

- [ ] **Step 1:** Tạo project: `"/Applications/Unity/Hub/Editor/6000.0.71f1/Unity.app/Contents/MacOS/Unity" -batchmode -quit -createProject ~/Documents/GitHub/DoggoToss -logFile -`. Nếu Unity từ chối vì thư mục không rỗng: tạo ở `$TMPDIR/DoggoTossNew` rồi chuyển `Assets Packages ProjectSettings` vào repo.
- [ ] **Step 2:** `.gitignore` Unity chuẩn (Library/, Temp/, Obj/, Build/, Builds/, Logs/, UserSettings/, MemoryCaptures/, TestResults/, *.csproj, *.sln, .vs/, .idea/, .DS_Store). `.gitattributes`: `* text=auto`, `*.cs diff=csharp`, `*.unity *.prefab *.asset *.mat merge=unityyamlmerge eol=lf` (chưa bật LFS).
- [ ] **Step 3:** `ProjectSetup.Run()` (static, gọi bằng `-executeMethod DoggoToss.Editor.ProjectSetup.Run`): `Client.AddAndRemove` các package `com.unity.render-pipelines.universal`, `com.unity.inputsystem`, `com.unity.test-framework`, `com.unity.ugui`, `com.unity.2d.sprite` (Package Manager chọn bản verified của 6000.0.71); PlayerSettings: portrait khóa, company `BoIsDev`, product `Doggo Toss`, bundle id như Global Constraints, `activeInputHandler` = new; tạo URP asset + 2D Renderer tại `Assets/_Game/Settings/` và gán vào Graphics + Quality. Hàm idempotent.
- [ ] **Step 4:** Viết `tools/run-tests.sh`:

```bash
#!/usr/bin/env bash
set -euo pipefail
UNITY="${UNITY:-/Applications/Unity/Hub/Editor/6000.0.71f1/Unity.app/Contents/MacOS/Unity}"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
mkdir -p "$ROOT/TestResults"
ARGS=(-batchmode -projectPath "$ROOT" -runTests -testPlatform EditMode
      -testResults "$ROOT/TestResults/editmode.xml" -logFile "$ROOT/TestResults/editmode.log")
[[ $# -gt 0 ]] && ARGS+=(-testFilter "$1")
set +e; "$UNITY" "${ARGS[@]}"; CODE=$?; set -e
grep -o '<test-run[^>]*>' "$ROOT/TestResults/editmode.xml" | grep -oE '(total|passed|failed)="[0-9]+"' | tr '\n' ' '; echo
exit $CODE
```

- [ ] **Step 5:** `SmokeTests.CoreAssembly_HasNoEngineReference`: assert `typeof(DoggoToss.Core.AssemblyMarker).Assembly.GetReferencedAssemblies()` không chứa tên bắt đầu bằng `UnityEngine`.
- [ ] **Step 6:** Chạy `tools/run-tests.sh` → Expected: `total="1" passed="1" failed="0"`, exit 0.
- [ ] **Step 7:** Commit `chore: bootstrap Unity 6 project with URP 2D, Input System and test assemblies`.

---

### Task 2: Core data definitions

**Files:**
- Create: `Assets/_Game/Scripts/Core/Data/{Cell,Footprint,ItemKind,TargetMask,StatKeys,ItemDef,EnemyDef,WaveDef,EconomyDef,BalanceDef}.cs`
- Test: `Assets/_Game/Tests/EditMode/Core/FootprintTests.cs`, `BalanceDefTests.cs`

**Interfaces:**
- Produces:
  - `readonly struct Cell { int X; int Y; Cell(int x,int y); static Cell operator +(Cell a, Cell b); }` (value equality)
  - `sealed class Footprint { IReadOnlyList<Cell> Cells; int Width; int Height; static Footprint Rect(int w,int h); static Footprint L3 { get; } }`
  - `enum ItemKind { Attack, Support }`, `enum TargetMask { None, Ground, GroundAndAir }`
  - `static class StatKeys` const string: `MaxTargets, MaxBounces, HealPerKill, CritChance, SlowDuration, RootDuration, PushDistance, Pellets, Weaken, CdReduction, DmgBonus, CritBonus`
  - `sealed class ItemDef { string Id; string Name; ItemKind Kind; Footprint Footprint; int Price; float BaseDamage; float Cooldown; float Range; TargetMask Targets; IReadOnlyDictionary<string,float[]> LevelStats; float LevelStat(string key, int level); }` — trả 0 nếu thiếu key; level 1-based.
  - `sealed class EnemyDef { string Id; char Code; string Name; float HpFactor; int FixedHp; float SpeedFactor; int Armor; int LeakDamage; int FromWave; bool Flying; }` (`FixedHp` = 0 ⇒ dùng HpFactor)
  - `sealed class WaveDef { int Number; string SpawnCodes; }`
  - `sealed class EconomyDef { int StartCoins; int StartHp; IReadOnlyList<int> WaveRewards; float SellRatio; int RerollBase; }`
  - `sealed class BalanceDef { int Version; IReadOnlyList<ItemDef> Items; IReadOnlyList<EnemyDef> Enemies; IReadOnlyList<WaveDef> Waves; EconomyDef Economy; ItemDef Item(string id); EnemyDef Enemy(char code); static float LevelMultiplier(int level); static int WaveHp(int wave); }`

- [ ] **Step 1:** Tests: `Footprint_Rect2x1_HasTwoCellsWide` (Cells {(0,0),(1,0)}, W=2, H=1); `Footprint_L3_Cells` ({(0,0),(1,0),(0,1)}, W=2, H=2, không chứa (1,1)); `LevelMultiplier` 1/1.6/2.2/2.8 (tol 1e-4); `WaveHp` 100/155/210/265/320; `LevelStat` level 3 → index 2, key thiếu → 0.
- [ ] **Step 2:** `tools/run-tests.sh DoggoToss.Tests` → FAIL (compile error).
- [ ] **Step 3:** Implement (immutable, ctor đủ field). `LevelMultiplier(l) = 1 + 0.6f*(l-1)`; `WaveHp(w) = 45 + 55*w`.
- [ ] **Step 4:** Run → PASS.
- [ ] **Step 5:** Commit `feat(core): add data definitions and footprint`.

---

### Task 3: GD v1 table

**Files:**
- Create: `Assets/_Game/Scripts/Core/Data/GdV1.cs`
- Test: `Assets/_Game/Tests/EditMode/Core/GdV1Tests.cs`

**Interfaces:**
- Consumes: Task 2 types.
- Produces: `static class GdV1 { static BalanceDef Build(); }` — `Version = 1`.

Số liệu (prompt mục 5, 7, 8). Footprint: Tennis/Water/Mud 1×1; Fish/Rope/Biscuit 2×1; Chicken 1×2; Frisbee/Banana/Kibble/Jar 2×2; Bone L3. Range 0.68, Kibble 0.45, Support 0. LevelStats:
Tennis `MaxTargets 3,3,4,4` `MaxBounces 2,2,3,3` `CritChance .10×4`; Bone `HealPerKill 1,2,3,4`; Fish `CritChance .15,.20,.25,.30`; Water `SlowDuration 2.2,2.5,2.8,3.1`; Banana `RootDuration 1,1.2,1.4,1.6`; Chicken `PushDistance .04,.05,.06,.07`; Kibble `Pellets 5,6,7,8`; Mud `Weaken .25,.30,.35,.40`; Rope `RootDuration 1.2,1.4,1.6,1.8`; Biscuit `CdReduction .20,.25,.30,.35`; Jar `DmgBonus .25,.35,.45,.55` `CritBonus .05,.08,.11,.14`.
Enemy (Code, HpFactor, Speed, Armor, Leak, FromWave, Flying): slime-blue B 1/1/0/20/1; slime-red R .8/1.15/0/20/1; monkey M .9/1.1/0/20/2; chicken C .7/1.375/0/20/3; raccoon Q 1/1/0/20/3; bat A .45/1.3/0/20/3/flying; turtle T 1.3/.75/3/40/4; boar O 1.4/.9/0/40/4; fish F .8/1/0/20/4; slime-purple P 1.2/.9/0/20/4; ice-cube I 1.1/.9/1/20/5; gorilla K FixedHp 1450/.75/0/60/5.
Waves: `BBRBRBRB`, `BRMBMRBMRB`, `BRMCQAAABMRC`, `BRMTCQOFPBMTCP`, `RMCAAAQTOPIRMCIK`. Economy: 18, 100, {14,16,18,20}, 0.75, 2.

*Quyết định plan:* tham số kỹ năng quái (enrage, charge, jump, split, summon…) chưa nhập ở M1 — thêm ở M3 cùng code dùng chúng (YAGNI).

- [ ] **Step 1:** Tests: `Counts_12Items_12Enemies_5Waves`; `Item_Prices` (đủ 12 món); `Item_Footprints` (Fish W2H1, Chicken W1H2, Bone L3, Jar 2×2); `AntiAir_OnlyFrisbeeAndKibble`; `Supports_AreBiscuitAndJar`; `Wave_Counts_8_10_12_14_16`; `Wave_Codes_AllResolveToEnemy`; `Gorilla_FixedHp1450`; `Economy_Values`; `Jar_LevelStats` (DmgBonus L4 = .55, CritBonus L2 = .08).
- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Implement `GdV1.Build()`.
- [ ] **Step 4:** Run → PASS.
- [ ] **Step 5:** Commit `feat(core): add GD v1 balance table`.

---

### Task 4: Backpack grid, stash, run state

**Files:**
- Create: `Assets/_Game/Scripts/Core/Inventory/{ItemInstance,BackpackGrid,Stash}.cs`, `Assets/_Game/Scripts/Core/Run/{RunState,RunFactory}.cs`
- Test: `Assets/_Game/Tests/EditMode/Core/{BackpackGridTests,StashTests,RunFactoryTests}.cs`

**Interfaces:**
- Produces:
  - `sealed class ItemInstance { int Uid; ItemDef Def; int Level; int Invested; }` (Level, Invested setter internal)
  - `sealed class BackpackGrid { const int Width = 4, Height = 4; bool InBounds(Cell c); bool CanPlace(ItemDef def, Cell anchor, int ignoreUid = -1); void Place(ItemInstance item, Cell anchor); bool Remove(int uid); bool TryGetAnchor(int uid, out Cell anchor); int UidAt(Cell c) /* -1 = trống */; ItemInstance Get(int uid); IReadOnlyList<Cell> CellsOf(int uid); IEnumerable<ItemInstance> Items; IReadOnlyCollection<int> OverlappedUids(ItemDef def, Cell anchor, int ignoreUid) /* bỏ qua ô ngoài biên */ }`
  - `sealed class Stash { const int Capacity = 5; ItemInstance Get(int slot); bool IsEmpty(int slot); int FirstEmpty() /* -1 nếu đầy */; void Put(int slot, ItemInstance item); bool Remove(int uid); bool TryFind(int uid, out int slot); IEnumerable<ItemInstance> Items; }`
  - `sealed class RunState { BalanceDef Balance; int Coins; int Hp; int MaxHp; BackpackGrid Bag; Stash Stash; ItemInstance CreateItem(ItemDef def, int level = 1) /* Uid tăng từ 1, Invested = def.Price */; }`
  - `static class RunFactory { static RunState NewRun(BalanceDef balance); }`
  - `Place`/`Put` ném `InvalidOperationException` nếu không hợp lệ (chỉ service gọi sau khi validate).

- [ ] **Step 1:** Tests: `CanPlace_InsideBounds`; `CanPlace_RejectsColumn4AndRow4` (2×2 tại (3,0), (0,3)); `CanPlace_RejectsOverlap`; `CanPlace_AllowsLGap` (Bone (0,0), 1×1 tại (1,1)); `CanPlace_IgnoresSelf`; `OverlappedUids_IgnoresOutOfBounds`; `Stash_FirstEmpty_FullReturnsMinus1`; `Stash_SlotsKeepPosition`; `NewRun_Start18Coins100Hp`; `NewRun_BoneAt00_TennisAt20_WaterInStash0`; `CreateItem_UidsIncrease_InvestedIsPrice`.
- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Implement (grid: `int[4,4]` uid + `Dictionary<int,(ItemInstance, Cell)>`).
- [ ] **Step 4:** Run → PASS.
- [ ] **Step 5:** Commit `feat(core): add backpack grid, stash and run state`.

---

### Task 5: InventoryService (transactions, preview, invariants)

**Files:**
- Create: `Assets/_Game/Scripts/Core/Inventory/{InvError,InvResult,DropTarget,DropPreview,InventoryService}.cs`
- Test: `Assets/_Game/Tests/EditMode/Core/{InventoryServiceTests,InventoryInvariantTests}.cs`

**Interfaces:**
- Consumes: Task 4.
- Produces:
  - `enum InvError { None, UnknownItem, OutOfBounds, Overlap, SlotOccupied, StashFull, NotMergeable, MaxLevel, TargetNotInBag, SameItem }`
  - `readonly struct InvResult { bool Ok; InvError Error; static InvResult Success; static InvResult Fail(InvError e); }`
  - `readonly struct DropTarget { DropTargetKind Kind /* BagAnchor, StashSlot, Supplies */; Cell Anchor; int Slot; static DropTarget Bag(Cell anchor); static DropTarget StashAt(int slot); static DropTarget Supplies; }`
  - `readonly struct DropPreview { DropKind Kind /* Invalid, Place, Merge, Stash, Sell */; InvError Error; int TargetUid; int SellPrice; }`
  - `sealed class InventoryService { InventoryService(RunState run); event Action Changed; InvResult MoveToBag(int uid, Cell anchor); InvResult MoveToStash(int uid, int slot); InvResult Merge(int sourceUid, int targetUid); InvResult Sell(int uid); int SellPrice(int uid); DropPreview Preview(int uid, DropTarget target); InvResult Drop(int uid, DropTarget target); bool HasAttackItemInBag(); ItemInstance AddToStash(ItemDef def) /* null nếu đầy; không trừ xu — debug; shop M3 bọc lại */ }`

Luật `Preview(uid, Bag(anchor))`: `CanPlace` (bỏ qua chính nó) → Place; ngược lại `OverlappedUids` — đúng 1 uid và mergeable (cùng Id, cùng Level, Level < 4, khác uid) → Merge(TargetUid); còn lại → Invalid với `OutOfBounds`/`Overlap`/`MaxLevel`/`NotMergeable` tương ứng. `StashAt(slot)`: slot trống hoặc là slot của chính món → Stash; có món khác → Invalid `SlotOccupied`. `Supplies` → Sell(SellPrice). `Drop` = `Preview` rồi thực hiện đúng kind; `Changed` chỉ bắn khi Ok.

- [ ] **Step 1:** Tests: `MoveToBag_FromStash_Places`; `MoveToBag_Overlap_FailsStateUnchanged`; `MoveToStash_OccupiedSlot_Fails`; `MoveToStash_Full_FromBag_Fails`; `Merge_L1L1_ToL2_KeepsTargetAnchor_SumsInvested`; `Merge_ChainToL4_ThenMaxLevel`; `Merge_DifferentLevel_Rejected`; `Merge_TargetInStash_TargetNotInBag`; `Sell_Biscuit_Gives5` (Coins 11 → 16, ví dụ GD); `Sell_TwoTennisMergedL2_Gives9`; `Preview_Supplies_ShowsPrice`; và 5 test Review Focus.
- [ ] **Step 2:** Test `RandomOps_PreserveItemsAndCoins`: `System.Random(12345)`, 1000 bước; mỗi bước chọn uid hiện có + DropTarget ngẫu nhiên (anchor −1..4, slot 0..4, Supplies 10%), thỉnh thoảng `AddToStash`. Sau mỗi bước assert: không uid nào ở cả bag và stash; mọi ô bag trỏ tới uid tồn tại; `Coins == 18 + Σ giá bán thành công`; `Σ Invested còn lại + Σ Invested đã bán == Σ Invested đã thêm`; khi `Drop` fail, snapshot (uid/vị trí/level/coins) không đổi.
- [ ] **Step 3:** Run → FAIL.
- [ ] **Step 4:** Implement `InventoryService` (validate → mutate → `Changed?.Invoke()`).
- [ ] **Step 5:** Run → PASS (toàn suite).
- [ ] **Step 6:** Commit `feat(core): add transactional inventory service with drop preview`.

---

### Task 6: Adjacency buffs

**Files:**
- Create: `Assets/_Game/Scripts/Core/Inventory/{Buffs,AdjacencyResolver}.cs`
- Test: `Assets/_Game/Tests/EditMode/Core/AdjacencyResolverTests.cs`

**Interfaces:**
- Produces: `readonly struct Buffs { float CdReduction; float DmgBonus; float CritBonus; IReadOnlyList<int> SourceUids; }`, `static class AdjacencyResolver { static IReadOnlyDictionary<int, Buffs> Resolve(BackpackGrid bag); }` — chỉ chứa món Attack có ≥ 1 nguồn.

- [ ] **Step 1:** Tests: `EdgeAdjacent_Buffs`; `Diagonal_DoesNotBuff`; `LGap_DoesNotCountAsBoneCell`; `MultiEdgeContact_CountsOnce`; `TwoBiscuits_TakesStrongest` (L1 + L3 → .30); `BiscuitAndJar_Stack` (Cd .20, Dmg .25, Crit .05); `Support_DoesNotBuffSupport`.
- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Implement: mỗi Attack → duyệt ô thật, 4 hàng xóm trong biên, gom uid Support khác vào set, lấy max theo loại.
- [ ] **Step 4:** Run → PASS.
- [ ] **Step 5:** Commit `feat(core): resolve adjacency support buffs`.

---

### Task 7: ScriptableObjects + importer

**Files:**
- Create: `Assets/_Game/Scripts/Data/{ItemSO,EnemySO,WaveSO,EconomySO,BalanceConfigSO}.cs`, `Assets/_Game/Scripts/Editor/DataImporter.cs`
- Create (generated): `Assets/_Game/Data/v1/**.asset`
- Test: `Assets/_Game/Tests/EditMode/Data/DataImporterTests.cs`

**Interfaces:**
- Consumes: `GdV1.Build()`, Def types.
- Produces: `BalanceConfigSO : ScriptableObject { int version; ItemSO[] items; EnemySO[] enemies; WaveSO[] waves; EconomySO economy; BalanceDef ToDef(); }`; mỗi SO có `FromDef(def)` và `ToDef()`; LevelStats serialize thành list `{ string key; float[] values }`, footprint thành list `Vector2Int`. `DataImporter.RebuildV1()` (menu `DoggoToss/Data/Rebuild v1 from GD`) ghi `Assets/_Game/Data/v1/{Items,Enemies,Waves}/<id>.asset`, `Economy.asset`, `BalanceConfig_v1.asset`; cập nhật tại chỗ (giữ GUID). Hằng `DataImporter.ConfigPath`.

- [ ] **Step 1:** Tests: `Rebuild_RoundTrip_EqualsGdV1` (load asset → `ToDef()` so từng field với `GdV1.Build()`); `Rebuild_Twice_IsIdempotent` (hash file `.asset` và GUID giữ nguyên).
- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Implement; chạy `-executeMethod DoggoToss.Editor.DataImporter.RebuildV1` để sinh asset.
- [ ] **Step 4:** Run → PASS.
- [ ] **Step 5:** Commit `feat(data): add balance ScriptableObjects and GD v1 importer` (kèm asset + .meta).

---

### Task 8: Prepare screen — layout & item views

**Files:**
- Create: `Assets/_Game/Scripts/Presentation/{Bootstrap,PrepareScreen,BackpackView,StashView,SuppliesZone,ItemView,HudView,SafeAreaFitter,ItemPalette,LayoutMath}.cs`
- Create: `Assets/_Game/Scripts/Editor/PrepareSceneBuilder.cs` (menu `DoggoToss/Build Prepare Scene`, idempotent) → sinh `Assets/_Game/Scenes/Prepare.unity` (Build Settings index 0) + prefab `Assets/_Game/Prefabs/UI/{ItemView,Cell}.prefab`
- Test: `Assets/_Game/Tests/EditMode/Presentation/LayoutMathTests.cs` (test asmdef thêm reference Presentation)

**Interfaces:**
- Consumes: `BalanceConfigSO`, `RunFactory`, `InventoryService`, `AdjacencyResolver`.
- Produces: `Bootstrap` (field `BalanceConfigSO config`) tạo `RunState` + `InventoryService`, gọi `PrepareScreen.Bind(InventoryService service, RunState run)`. `BackpackView { RectTransform CellRect(Cell c); bool TryScreenToCell(Vector2 screen, Camera cam, out Cell c); }`, `StashView { bool TryScreenToSlot(Vector2 screen, Camera cam, out int slot); }`, `SuppliesZone { bool Contains(Vector2 screen, Camera cam); void ShowSellPrice(int? price); }`, `ItemView { int Uid; void Render(ItemInstance item, bool buffed); }`. `static class LayoutMath { static float CellSize(float availableWidth, int columns, float spacing); static Rect ItemRect(Footprint fp, Cell anchor, float cell, float spacing); }`.

Bố cục theo spec 5.6: HUD trên (HP, xu); backpack 4×4 canh giữa nửa dưới; stash 5 ô vuông ngay dưới; Supplies full-width cao ≥ 120 px; lề 14 px + safe area. ItemView: màu theo `ItemPalette` (12 màu), tên ngắn TMP, cấp = viền 2/4/6/8 px + màu đậm dần; buffed = viền vàng mảnh. Không sao.

- [ ] **Step 1:** Tests `CellSize_FitsWidth` (1052 khả dụng, 4 cột, spacing 8 → 257) và `ItemRect_L3_SpansTwoCells` (cell 100, spacing 8 → width 208, height 208).
- [ ] **Step 2:** Run → FAIL. **Step 3:** Implement + chạy `-executeMethod DoggoToss.Editor.PrepareSceneBuilder.Build`. **Step 4:** Run → PASS.
- [ ] **Step 5:** Kiểm tay: Play `Prepare.unity` ở Game view 1080×1920 và 1170×2532 → Bone (0,0), Tennis (2,0), Water ở stash 0, xu 18; không phần tử nào bị cắt. Lưu ảnh `docs/superpowers/evidence/m1-prepare-static.png`.
- [ ] **Step 6:** Commit `feat(ui): add rough prepare screen layout`.

---

### Task 9: Drag & drop, detail panel, debug panel

**Files:**
- Create: `Assets/_Game/Scripts/Presentation/{DragController,DragMath,ItemDetailPanel,DebugPanel}.cs`
- Modify: `ItemView.cs` (pointer/drag/click handlers → `DragController`), `PrepareSceneBuilder.cs` (thêm panel)
- Test: `Assets/_Game/Tests/EditMode/Presentation/DragMathTests.cs`

**Interfaces:**
- Consumes: `InventoryService.Preview/Drop`, `AdjacencyResolver.Resolve`, các view Task 8.
- Produces: `DragController { void Begin(int uid, int pointerId, Vector2 screen); void Move(int pointerId, Vector2 screen); void End(int pointerId, Vector2 screen); void Cancel(); }`; `static class DragMath { static Cell AnchorFromPointer(Cell pointerCell, Cell grabOffset); }` (grabOffset = ô trong footprint ngón tay chạm khi nhấc).

Hành vi (spec 5.6): nhấc scale 1.1, hiển thị lệch lên 1 ô so với ngón; mỗi `Move` gọi `Preview` → ô đích xanh (Place) / đỏ (Invalid) / vàng (Merge), Supplies hiện `Sell +N`; `End` gọi `Drop`, fail → tween 0.15 s về chỗ cũ; `Cancel` khi `OnApplicationFocus(false)`, `OnApplicationPause(true)`, `Screen.width/height` đổi; pointerId khác trong lúc kéo bị bỏ qua. Tap → `ItemDetailPanel.Show(ItemInstance)`: Name, `Level N`, `Sell N`, footprint W×H, Damage/Cooldown/Range (Attack) hoặc buff theo cấp (Support) + highlight món nhận buff. `DebugPanel` chỉ khi `Debug.isDebugBuild`: dropdown 12 món → `AddToStash`, nút Reset run.

- [ ] **Step 1:** Tests `AnchorFromPointer_SubtractsGrabOffset` ((2,2) − (1,0) = (1,2)) và `AnchorFromPointer_AllowsNegative` ((0,0) − (1,1) = (−1,−1), để Preview báo OutOfBounds).
- [ ] **Step 2:** Run → FAIL. **Step 3:** Implement. **Step 4:** Run → PASS (toàn suite).
- [ ] **Step 5:** Kiểm tay trong Play mode, ghi từng dòng vào `docs/superpowers/evidence/m1-manual-checklist.md`: kéo Water stash→bag ô trống (xanh, đặt được); kéo chồng (đỏ, bay về); debug thêm Tennis rồi kéo lên Tennis trong bag (vàng → Level 2); kéo vào Supplies (hiện giá, xu tăng đúng); thả Bone đúng chỗ cũ (không lỗi); debug thêm Biscuit đặt kề Tennis → Tennis có viền buff; tap món mở panel.
- [ ] **Step 6:** Commit `feat(ui): drag and drop, item detail and debug panel`.

---

### Task 10: Verification & handoff

**Files:**
- Modify: `docs/DoggoToss_BuildPrompt.md` (mục 0 + Nhật ký)
- Create: `README.md` (mở project, chạy test, cấu trúc thư mục — ≤ 30 dòng)

- [ ] **Step 1:** `tools/run-tests.sh` → toàn bộ pass; dán dòng tổng kết vào Nhật ký.
- [ ] **Step 2:** Chạy lại `DataImporter.RebuildV1` → `git status` sạch.
- [ ] **Step 3:** Có thiết bị Android thì build Development APK thử kéo-thả; không có thì ghi "chưa thử trên máy thật" vào Nhật ký.
- [ ] **Step 4:** Cập nhật mục 0: M1 xong; Task tiếp theo = brainstorming M2; Plan mới nhất = file này.
- [ ] **Step 5:** Commit `docs: M1 handoff`; push (`gh repo create BoIsDev/DoggoToss --private --source . --push` nếu chưa có remote).
