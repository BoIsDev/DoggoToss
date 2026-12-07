# M1 — Data & Inventory · Design

- **Ngày:** 2026-12-07
- **Nguồn:** `docs/DoggoToss_BuildPrompt.md` (mục 4, 5, 12, 13) + GD https://zoo-shoot-game-docs.vercel.app/gd.html (mục 3, 4, 5.1)
- **Trạng thái:** Đã chốt (người dùng giao toàn quyền quyết định — "auto toàn bộ"). Mọi lựa chọn dưới đây là **quyết định của Claude**, có lý do kèm theo, người dùng có thể đảo lại.

---

## 1. Mục đích & lý do

M1 dựng **nền dữ liệu và ba lô** cho Doggo Toss: mọi thứ người chơi làm trong pha Prepare (trừ shop) phải đúng luật GD và **không bao giờ mất/nhân đôi đồ hay xu**. Kéo-thả là thao tác chính của game nên phải cầm trên tay thử sớm, trước khi đầu tư art/feel ở M4.

Khi xong M1, mở app trên điện thoại sẽ thấy: ba lô 4×4, stash 5 ô, vùng Supplies (bán), số xu — kéo-thả/ghép/bán được thật, chạm món xem thông tin, thấy món nào đang được buff.

## 2. Goals / Non-goals / Anti-goals

**Goals**
1. Project Unity mới `DoggoToss` khởi tạo đúng (Unity 6 LTS, URP 2D, khóa dọc, Input System, test framework, git).
2. Dữ liệu đủ **12 vũ khí, 12 quái, 5 wave, kinh tế, balance** dưới dạng ScriptableObject, số liệu khớp GD, có version (`BalanceConfig_v1`).
3. Lõi logic inventory **pure C#** (không phụ thuộc UnityEngine): grid 4×4 có footprint, stash 5, move/stash/merge/sell dạng transaction, adjacency buff resolver, run state khởi đầu.
4. Màn hình Prepare **thô** (uGUI, khối màu + chữ) cho kéo-thả cảm ứng thật, preview xanh/đỏ/ghép, bán ở Supplies, panel chi tiết khi chạm.
5. Bộ **EditMode test** phủ toàn bộ luật inventory + kiểm số liệu data, chạy headless được.

**Non-goals (để milestone sau)**
- Shop, reroll, thưởng wave (M3). Combat, projectile, quái chạy (M2/M3).
- Art, animation, VFX, haptic, audio, tutorial, Reduce Motion (M4).
- Điều khiển bàn phím / screen reader (GD 9.2) — M4.
- Tối ưu GC/atlas/build store (M5). Git LFS cho art — khi có art thật (M4).

**Anti-goals (coi là thất bại dù "chạy được")**
- Bất kỳ đường đi nào làm item hoặc xu bị mất/nhân đôi (kể cả hủy kéo, mất pointer, xoay màn hình giữa chừng).
- Số liệu hard-code trong logic hoặc lệch GD.
- Logic inventory nằm trong MonoBehaviour/UI (không test được).
- UI đổi state trực tiếp không qua service.

## 3. Ràng buộc

- Máy chỉ có **Unity 6000.0.71f1** → dùng bản này (HeroSurvival dùng 2022.3 nhưng không cài; Unity 6 LTS được hỗ trợ lâu hơn).
- Mobile dọc 9:16 → 9:19.5+, safe area, touch ≥ 44 px, lề ≥ 14 px.
- Test chạy headless bằng Unity batchmode.
- Repo: `~/Documents/GitHub/DoggoToss`, remote dự kiến `BoIsDev/DoggoToss` (private) — tạo khi `gh` đã đăng nhập.

## 4. Approaches đã cân nhắc

| | Cách | Được | Mất |
|---|---|---|---|
| A | Chỉ lõi logic + test, chưa có UI | Nhanh, chắc | Không cầm thử kéo-thả được tới M4 |
| **B ✅** | Lõi logic + test **+ màn Prepare thô kéo-thả được** | Thử cảm giác thao tác chính sớm trên máy thật; UI thô bị bỏ dần ở M4 cũng rẻ | Thêm ~30% công so với A |
| C | B + shop/reroll | Đủ trọn pha Prepare | M1 phình gấp đôi; shop phụ thuộc pool/seed thuộc M3 |

**Chọn B.** Kéo-thả là động tác người chơi làm nhiều nhất; phát hiện sớm vấn đề ngón tay che món, kích thước ô, vùng bán. Shop để M3 cùng pool/seed cho gọn.

**UI framework:** uGUI (Canvas + EventSystem `IBeginDragHandler/IDragHandler/IEndDragHandler`) thay vì UI Toolkit — kéo-thả cảm ứng, sorting, safe area đều đã có pattern chín trên mobile; UI Toolkit runtime drag-drop phải tự viết nhiều hơn.

**Nguồn số liệu:** một Editor importer (`DoggoToss/Data/Rebuild v1 from GD`) tạo/ghi đè các asset SO từ **một bảng C# duy nhất** (`GdV1Table.cs`) chép từ GD. Lý do: nhập tay 24 asset dễ sai; có bảng trong code thì test so được với GD và diff được trên git. Chỉnh balance sau này sửa asset trực tiếp hoặc tạo `BalanceConfig_v2`.

## 5. Thiết kế

### 5.1 Cấu trúc project & assembly

```
Assets/_Game/
  Scripts/
    Core/            DoggoToss.Core.asmdef   (noEngineReferences = true)
      Data/          ItemDef, EnemyDef, WaveDef, EconomyDef, Footprint, ItemKind, TargetMask
      Inventory/     BackpackGrid, Stash, InventoryService, InvResult, AdjacencyResolver, ItemInstance
      Run/           RunState, RunFactory
    Data/            DoggoToss.Data.asmdef   (UnityEngine) WeaponSO, EnemySO, WaveSO, EconomySO, BalanceConfigSO → ToDef()
    Presentation/    DoggoToss.Presentation.asmdef  PrepareScreen, BackpackView, StashView, ItemView,
                     DragController, SuppliesZone, ItemDetailPanel, SafeAreaFitter, Bootstrap
    Editor/          DoggoToss.Editor.asmdef  GdV1Table, DataImporter, ProjectSetup
  Data/v1/           *.asset (Weapons/, Enemies/, Waves/, Economy.asset, BalanceConfig_v1.asset)
  Scenes/            Prepare.unity
  Tests/EditMode/    DoggoToss.Tests.EditMode.asmdef → Core, Data
```
- Core không tham chiếu UnityEngine ⇒ test nhanh, đảm bảo logic tách khỏi presentation.
- SO là "kho chứa" trong Editor; runtime chuyển sang `*Def` bất biến (`ToDef()`), Core chỉ biết `*Def`.

### 5.2 Data model

**ItemDef**: `Id` (string như GD: `tennis-ball`…), `DisplayName`, `Kind` (Attack | Support), `Footprint` (danh sách ô tương đối, anchor = ô trên-trái của bounding box), `Price`, `BaseDamage`, `Cooldown`, `Range`, `Targets` (Ground | GroundAndAir | None), `LevelValues` (mảng 4 phần tử cho chỉ số theo cấp của từng món: vd Biscuit `cdReduction = .20/.25/.30/.35`, Jar `dmg = .25/.35/.45/.55` + `crit = .05/.08/.11/.14`, Tennis `maxTargets 3/3/4/4`…), `Tunable` flags cho giá trị †.
- Footprint theo GD: 1×1, 2×1 (rộng 2 cao 1), 1×2 (rộng 1 cao 2), 2×2, L = {(0,0),(1,0),(0,1)}. Quy ước tọa độ: x = cột (trái→phải), y = hàng (trên→dưới).
- `M(level) = 1 + 0.6 × (level − 1)` là hàm trong `BalanceDef`, không lưu bảng.

**EnemyDef / WaveDef / EconomyDef**: nhập đủ số GD (HP factor, tốc, giáp, leak, wave từ, kỹ năng params; chuỗi spawn 5 wave + khoảng cách; giá reroll, thưởng 14/16/18/20, tỉ lệ bán 75%, start 18 xu, 100 HP, starter items). M1 chỉ **dùng** phần inventory/kinh tế bán; phần còn lại được nhập và test số liệu để M2/M3 dùng ngay.

**BalanceConfig_v1**: trỏ tới tất cả các SO trên + `Version = 1`.

### 5.3 Inventory core

- `ItemInstance { int Uid; ItemDef Def; int Level (1–4); int Invested; }` — `Uid` tăng dần trong RunState; `Invested` = tổng giá mua (starter = giá catalog).
- `BackpackGrid` 4×4: map ô → Uid; `CanPlace(def, anchor, ignoreUid)` kiểm trong biên + không chồng ô thật (ô khuyết L để trống, món khác đặt được).
- `Stash` 5 slot có chỉ số cố định (slot trống giữ chỗ, không dồn).
- `InventoryService` — **mọi thao tác trả về `InvResult` (Ok | lý do lỗi) và chỉ đổi state khi Ok** (validate toàn bộ trước, mutate sau):
  - `MoveToBag(uid, anchor)` từ bag hoặc stash; ô đích hợp lệ khi bỏ qua chính món đó.
  - `MoveToStash(uid, slot)` slot trống → ok; slot có món → lỗi (không swap — GD chỉ định "trả về").
  - `Merge(sourceUid, targetUid)` — target phải ở bag, cùng `Id`, cùng `Level`, `Level < 4`, source ≠ target. Kết quả: target `Level+1`, `Invested += source.Invested`, source bị xóa khỏi nơi chứa; vị trí target giữ nguyên.
  - `Sell(uid)` — `floor(0.75 × Invested)` cộng vào xu, xóa món. Cho phép bán từ bag hoặc stash.
  - `PreviewDrop(uid, target)` → `{ Place | Merge | Stash | Sell(price) | Invalid }` để UI vẽ preview **dùng cùng logic** với thao tác thật (không có 2 nguồn sự thật).
  - `HasAttackItemInBag()` cho nút Battle (M2 dùng).
- **Drop lên một món trong bag:** nếu hợp lệ merge → Merge; ngược lại → Invalid (không đặt chồng, không swap).
- **Hủy kéo / mất pointer / đổi orientation khi đang kéo:** UI chỉ gọi service lúc thả; hủy = không gọi gì ⇒ state không đổi (bất biến theo cấu trúc).
- Tính bất biến kiểm trong test: tổng số món + tổng `Invested` + xu luôn bảo toàn đúng theo từng thao tác; không Uid nào xuất hiện ở 2 nơi.

### 5.4 Adjacency buff

`AdjacencyResolver.Resolve(grid) → Dictionary<uid, Buffs { CdReduction, DmgBonus, CritBonus, SourceUids }>` cho mỗi món Attack trong bag:
- Kề = có ít nhất một cặp ô thật chung cạnh (trên/dưới/trái/phải); không chéo, không tính ô khuyết của L.
- Mỗi nguồn support tính 1 lần dù chạm nhiều cạnh; nhiều Biscuit → lấy mức cao nhất; nhiều Jar → lấy mức cao nhất; Biscuit + Jar cùng áp được; support không buff support.
- Tính lại sau mỗi thao tác thành công (bag nhỏ, rẻ).

### 5.5 Run state khởi đầu

`RunFactory.NewRun(balance)` → 18 xu, 100/100 HP, bag: **Bone L1 tại (0,0)**, **Tennis L1 tại (2,0)**; stash slot 0: **Water L1**. (Vị trí starter GD không quy định → quyết định của Claude: góc trên-trái, chừa nhiều chỗ trống liền khối cho người chơi.)

### 5.6 Màn Prepare thô (Presentation)

Bố cục dọc (Canvas Scale With Screen Size, ref 1080×1920, match 0.5, `SafeAreaFitter`):
```
┌──────────────────────────┐
│ HP 100/100     🪙 18      │  HUD tối giản
│                          │
│   (vùng sân — trống M1)  │
│                          │
│  ┌──┬──┬──┬──┐           │
│  │  │  │  │  │ Backpack  │  4×4 ô vuông
│  ├──┼──┼──┼──┤           │
│  …                        │
│  [ ][ ][ ][ ][ ] Stash    │  5 ô vuông
│  [ Supplies — thả để bán ]│  hiện giá khi đang kéo vào
│  [Debug: +item ▼]          │  chỉ trong Development build
└──────────────────────────┘
```
- **ItemView**: khối màu theo món, chữ tên ngắn; cấp thể hiện bằng **độ đậm/viền** (không dùng sao — GD). Món đang được buff có viền sáng mảnh.
- **Kéo**: nhấc món (scale 1.1), món đi theo ngón với offset lên trên ~1 ô để ngón không che; đổ bóng ô đích: **xanh** = đặt được, **đỏ** = không, **vàng** = sẽ ghép, Supplies hiện "Bán +N". Thả: gọi service; Invalid → món bay về chỗ cũ.
- **Chạm (tap không kéo)**: `ItemDetailPanel` hiện tên, Level, giá bán, footprint, dmg/hồi/tầm, skill; nếu là support thì highlight các món nhận buff.
- **Hủy**: `OnApplicationFocus(false)`, đổi kích thước/orientation, hoặc pointer bị hủy → trả món về, không gọi service.
- **Debug panel** (chỉ Development build/Editor): thêm món L1 bất kỳ vào stash (thay shop trong M1), Reset run.

### 5.7 Test (EditMode, headless)

- **Data:** đủ 12 item/12 enemy/5 wave; giá, footprint, damage, CD, range đúng GD; H(wave) = 100/155/210/265/320; wave counts 8/10/12/14/16 và chuỗi spawn đúng; thưởng 14/16/18/20.
- **Grid:** đặt trong biên; vượt cột/hàng 4 bị từ chối; chồng bị từ chối; ô khuyết L dùng được.
- **Stash:** 5 slot; đầy thì từ chối; slot có món thì từ chối.
- **Merge:** L1+L1→L2 … L3+L3→L4; L4 từ chối; khác loại/khác cấp từ chối; target ở stash từ chối; Invested cộng đúng; vị trí giữ nguyên.
- **Sell:** floor(75%); starter dùng giá catalog; 2 Tennis ghép L2 bán 9 (ví dụ GD).
- **Adjacency:** cạnh vs chéo; ô khuyết L; một nguồn chạm nhiều cạnh tính 1 lần; nhiều Biscuit lấy mạnh nhất; Biscuit+Jar cộng; support không buff support.
- **Bất biến:** chuỗi thao tác ngẫu nhiên (property test, seed cố định, ~1000 bước) → không mất/nhân đôi món, xu chỉ tăng đúng bằng tiền bán.
- **Run khởi đầu:** 18 xu, 100 HP, đúng 3 món ở đúng chỗ.

## 6. Phần để lại cho người thực thi (builder)

- Tên class/method chi tiết, cách tổ chức file trong từng thư mục.
- Màu placeholder, font, kích thước chữ.
- Cách setup URP 2D Renderer & Input System UI module (miễn chạy được trên Editor + build Android dev).
- Cách viết property test (tự viết vòng lặp seed cố định là đủ, không cần thư viện).

## 7. Tiêu chí xong M1

1. Mở `Prepare.unity` trong Editor (và build Android dev nếu có thiết bị) → kéo-thả/ghép/bán/chạm xem info hoạt động như 5.6.
2. Toàn bộ EditMode test xanh khi chạy headless; output test được đính kèm khi báo xong.
3. `DataImporter` chạy lại không tạo diff (idempotent).
4. Prompt cập nhật mục "Trạng thái hiện tại" + Nhật ký; commit & push.
