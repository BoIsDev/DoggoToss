# M4d — Demo Layout · Design

- **Ngày:** 2026-12-08
- **Nguồn:** bản demo của GD (https://zoo-shoot-game-docs.vercel.app/demo/, mã `battle.mjs`, `render.mjs`, `scenery.mjs`, `gameplay-layout.mjs`, `hero-animation.mjs`), ảnh "Hai trạng thái, cùng một sân đấu", GD 6.1. Người dùng: "duyệt, giữ 4×4, viết plan rồi làm luôn".
- **Trạng thái:** hướng đã duyệt; chi tiết là **[Claude]**.

## 1. Mục đích
Giao diện giống bản demo của team: một cảnh đồng cỏ cố định phủ màn hình, quái quay mặt về Doggo, HUD dạng viên nổi, khi đánh chỉ còn ba lô ở đáy, khi chuẩn bị cả cụm Backpack/Stash/Supplies/BATTLE trượt lên. Luật chơi không đổi (ba lô **4×4** theo GD 10.1).

## 2. Goals / Non-goals / Anti-goals
**Goals**
1. **Sân (arena)** = từ đỉnh màn hình tới mép trên ba lô lúc đánh (+20 chồng lên), đứng yên ở mọi phase. Nền `meadow-map` phủ cả màn hình, cắt kiểu "cover", giữ đường chân trời ảnh (27%) ở 35% chiều cao arena như demo.
2. **Ánh xạ như demo**: điểm logic (x, y) → (x·W, y·H_arena). Kích thước: quái rộng `min(W·.18, H·.39)·depth` (boss .27), depth = .90 + (y − .50)·.35; Doggo cao `min(W·.245, H·.48)·depth·1.25`; đạn `W·.08` (xương .10); bẫy `W·.09`.
3. **Diễn viên**: đặt chân tại (x, y) (vẽ lên 95% chiều cao), **quái lật ngang quay về Doggo**, nhún `|sin(8t + id)|·2.4px` (tắt khi Reduce Motion), bóng đổ dưới chân, **con nào y lớn hơn vẽ đè lên** (Doggo cũng được xếp chung); thanh máu trên đầu.
4. **HUD viên nổi** trên trời: HP (track/fill + chữ trắng trong viên), xương "WAVE n/5", ví xu, nút vuông (Pause khi đánh, Settings khi chuẩn bị). DEV/tốc độ chỉ bản dev, hàng phụ nhỏ.
5. **Dock**:
   - Đánh: Backpack panel (nhãn BACKPACK) đáy màn hình.
   - Chuẩn bị: Backpack + **Stash gắn liền** (nhãn STASH, ô xanh) + **Supplies = shop** (3 món: icon + chip giá có đồng xu, SOLD; nút **REROLL cam** có giá) + nút **BATTLE ▶** to. Kéo đồ thả vào Supplies để **bán** (hiện "Sell +N" phủ lên khi kéo).
   - Chuyển phase: dock trượt (0.25 s OutCubic, tắt khi Reduce Motion), arena đứng yên.
6. **Dải thông tin** giữa HUD và dock lúc chuẩn bị: tóm tắt wave vừa xong, "Wave N" + icon quái của wave tới (tối đa 8 loại), 1 dòng mối đe dọa mới (GD 9.2), chữ có viền để đọc trên trời. Panel chi tiết món mở trong dải này (không che ba lô); bong bóng tutorial cũng ở đây.
7. Bố cục không chồng lấn ở 1080×1920, 1170×2532 (tỉ lệ), 1536×2048, 9:21, và màn thấp; ô ≥ 44 px; Battle ≥ 200 đơn vị rộng.

**Non-goals**: ba lô 5×4; luật/cân bằng; art mới cho món/quái thiếu.
**Anti-goals**: sân nhảy khi đổi phase; HUD che quái; chữ khó đọc trên nền trời; mất chỗ bán đồ; chi tiết món che ba lô.

## 3. Approaches
| | Cách | Được | Mất |
|---|---|---|---|
| **A ✅** | Viết lại `LayoutMath.Compute` (dock + arena) và các view theo hình học demo, giữ kiến trúc uGUI hiện có | đúng demo, giữ test/bot, thay từng phần | sửa nhiều view |
| B | Chuyển sân sang SpriteRenderer + camera thế giới | sort/scale tự nhiên | đổi kiến trúc lớn, mất pool uGUI và test |
| C | Chỉ thay nền + lật quái | nhanh | vẫn khác demo (người dùng đã chỉ ra) |

## 4. Thiết kế (tóm tắt)
- `LayoutMath.Compute(W, H, debug)` trả `PrepareLayout` mới: `HudHeight`, `ArenaHeight`, `Cell` (4×4, tối đa bằng ô của lưới 5 cột để tỉ lệ giống demo), Backpack panel prep/combat, Stash, Supplies (shop bên trong + reroll), Battle, dải thông tin (Summary/Preview/Threat/Detail). Dock prep đặt sát đáy; phần dư thành dải thông tin (≥ chiều cao panel chi tiết 240).
- `FieldMapper(W, H_arena)`: `ToLocal`, `Depth(y)`, `EnemyWidth/HeroHeight/ProjectileSize/TrapSize`.
- `ArenaBackground` (Image + tính rect cover/horizon thuần). `BattleView` rect = arena; Doggo vào cùng layer với quái; sắp xếp theo y không cấp phát.
- `BackpackView/StashView/SuppliesZone/ShopView/HudView/RunScreen` theo §2.

## 5. Test
EditMode: layout không chồng lấn + ô ≥ 44 + dock vừa màn hình ở 6 kích thước; arena kết thúc ở mép trên ba lô combat (+20); FieldMapper theo demo; rect nền cover giữ chân trời; depth/size theo công thức. PlayMode: quái lật mặt (scale x < 0), thứ tự vẽ theo y, shop nằm trong Supplies, thả lên shop thì bán, sân không đổi vị trí khi đổi phase, các test cũ xanh. Bot + ảnh so với demo.

## 6. Tiêu chí xong
Ảnh Prepare/Battle cạnh ảnh demo trông cùng một game; mọi test xanh; review độc lập; merge `main`.
