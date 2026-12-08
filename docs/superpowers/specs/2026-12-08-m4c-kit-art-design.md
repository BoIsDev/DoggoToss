# M4c — Kit Art · Design

- **Ngày:** 2026-12-08
- **Nguồn:** bộ asset của GD (https://zoo-shoot-game-docs.vercel.app/asset-kit.html, manifest v3, hero-animation), người dùng: "Lựa chọn asset cần thiết để tải và triển khai đi".
- **Trạng thái:** hướng đã duyệt; chi tiết là **[Claude]**.

## 1. Mục đích
Thay art tự vẽ (M4a) bằng art thật của team ở mọi chỗ bộ asset có, để game trông đúng như GD/demo. Chỗ bộ asset chưa có thì giữ art procedural, hai bộ cùng tồn tại mà không vỡ phong cách.

## 2. Goals / Non-goals / Anti-goals
**Goals**
1. **Asset chọn lọc** (122 file, 9.4 MB): 7 loại đồ × 4 cấp sao, 6 quái, Doggo 27 frame idle (bỏ nửa phát ngược) + 46 frame ném, 14 GUI (bỏ play/help/control), nền cỏ `meadow-ground`. Không tải ảnh nguồn/zip 48 MB. Script `tools/kit/import_kit.py` tải + thu nhỏ theo cỡ hiển thị (đồ 512, quái 256, Doggo 224, GUI/nền 512) → `Assets/_Game/Resources/Kit/`, chạy lại ra cùng kết quả.
2. **Đồ chơi**: món có kit art hiển thị ảnh đúng cấp sao (L1–L4) phủ cả footprint (ảnh đã vẽ theo ô, L-shape của Bone khớp); bỏ tên/viền cấp trên món đó (cấp thể hiện bằng art). Ô footprint vẫn có nền nhạt để thấy ô chiếm. Shop, đạn bay, bẫy chuối dùng ảnh kit.
3. **Quái**: B, R, M (+ m), C, T, K dùng ảnh kit; chớp trắng dùng silhouette sinh từ ảnh kit.
4. **Doggo**: animation idle 24 fps lặp ping-pong; ném ánh xạ theo sim — frame 0→30 trong 0→0.625 s (release đúng frame 30 của kit), 30→45 trong 0.625→0.9583 s. Reduce Motion: idle đứng yên frame 0, ném vẫn chạy (là thông tin gameplay).
5. **GUI skin** (9-slice): khung ba lô quanh lưới, ô ba lô/stash `painted-cell`, Supplies `supplies-panel`, nút chính (Battle, Buy, Play again, Close của Settings) `button-primary`, nút phụ/nhỏ `label-plaque`, HP bar `hp-track/fill`, xu `wallet + pawcoin`, wave `wave-badge`, đóng chi tiết `painted-close`, thẻ reroll `painted-reroll`. Sân đấu lát `meadow-ground`.
6. Không đổi gameplay/sim; mọi test cũ xanh; 2 bot chơi thử chụp ảnh.

**Non-goals**: vẽ art cho 5 món + 6 quái còn thiếu (giữ procedural); atlas/nén ASTC (M5); animation quái.
**Anti-goals**: art che số/HP/viền xanh-đỏ khi kéo; chữ trên nút khó đọc; footprint L không còn nhìn ra ô trống; repo phình vì ảnh 2K.

## 3. Approaches
| | Cách | Được | Mất |
|---|---|---|---|
| **A ✅** | Resources + loader tĩnh `KitArt` (cache mảng, không key chuỗi lúc chạy) + fallback procedural; importer Editor đặt 9-slice/không mipmap | đơn giản, chạy trong build, test EditMode được | Resources load đồng bộ (122 file nhỏ, ổn) |
| B | ScriptableObject registry gán tay trong scene | rõ ràng | phải dựng/giữ asset tham chiếu, dễ lệch khi thêm ảnh |
| C | Addressables | tải động | thêm package, thừa cho bản này |

## 4. Thiết kế
- `Presentation/Art/KitArt` (static): `Sprite Item(string id, int level)`, `Sprite Enemy(char code)`, `Sprite EnemyFlash(char code)`, `Sprite DoggoIdle(int frame)`, `Sprite DoggoThrow(int frame)`, `Sprite Gui(KitGui id)`; `static int IdleFrame(float seconds)` (0..51 → ảnh 0..26..1), `static int ThrowFrame(float motionTime, float release, float motion)` (0..45). Trả null khi không có → caller dùng `ProceduralArt`.
- `Presentation/Art/GameArt` (static facade): `Item(id, level)`, `Enemy(code)`, `EnemyFlash(code)`, `HasKitItem(id)`.
- `Presentation/UiSkin`: `Sliced(Image, Sprite, float edge)` (9-slice với độ dày viền mong muốn bằng `pixelsPerUnitMultiplier`).
- `Editor/KitImporter : AssetPostprocessor` cho `Resources/Kit/`: Sprite, không mipmap, clamp (Map: repeat), border 9-slice theo bảng tên file, quái readable (silhouette).

## 5. Test
EditMode: 28 ảnh đồ tồn tại và khác nhau theo cấp; cấp >4 kẹp 4; id lạ → null; 6 mã quái có ảnh, mã khác null; đủ 27/46 frame; `IdleFrame` ping-pong và vòng lặp; `ThrowFrame` tại 0/release/motion/vượt; GUI 9-slice có border; fallback GameArt cho kibble/bat. PlayMode: món kit ẩn tên; Doggo đổi frame theo sim (frame 30 khi release); nút Battle dùng sprite primary; mọi test cũ xanh. Bot: ảnh Prepare/Battle/Result.

## 6. Tiêu chí xong
Ảnh chụp giống phong cách demo, mọi test xanh, review độc lập, merge `main`.
