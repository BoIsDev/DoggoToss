# M4a — Look & Feel · Design

- **Ngày:** 2026-12-08
- **Nguồn:** prompt mục 9 (Visual), 10 (Game feel), GD mục 2 (bố cục trượt), 9.1 (phản hồi).
- **Trạng thái:** người dùng giao chạy tự động qua đêm, không hỏi ("tự test tự chơi tự làm"). Mọi lựa chọn là **[Claude]**.
- **M4 chia đôi:** M4a (tài liệu này) = art procedural, juice, âm thanh tổng hợp, chuyển cảnh Prepare↔Battle. M4b = tutorial 3 bước, Reduce Motion + màn cài đặt, haptic (cần plugin native → đánh giá lại ở M4b).

## 1. Mục đích

Biến bản "khối màu + chữ" thành một game **trông dễ thương và cảm giác đã tay**, mà không cần file art/âm thanh bên ngoài: mọi sprite và tiếng được **sinh bằng code** lúc chạy (deterministic), nên repo không phụ thuộc asset chưa có quyền dùng, và art thật sau này thay thế từng phần.

## 2. Goals / Non-goals / Anti-goals

**Goals**
1. **Art procedural** (`ProceduralArt`): sprite cho 14 quái (thân tròn bóng + mắt + đặc điểm riêng: tai khỉ, cánh dơi, mai rùa, nanh heo, vây cá, sừng/vương miện boss, khối băng vuông…), Doggo (mặt chó, tai cụp, chuyển động thở), 12 icon đồ chơi (bóng tennis có đường cong, xương, đĩa, cá, bóng nước, vỏ chuối, gà cao su, túi hạt, cục bùn, nút thừng, bánh quy xương, hũ thưởng), bóng đổ ellipse. Cache texture, sinh một lần.
2. **Ba lô/stash**: món hiển thị icon trên nền màu cũ; cấp L1–L4 bằng viền + ánh sáng tăng dần (không sao).
3. **Juice** (prompt mục 10), mọi hiệu ứng tắt được bằng cờ `Juice.ReduceMotion` (giao diện bật/tắt ở M4b):
   - Kéo: nhấc scale 1.1 + bóng đổ; thả hợp lệ snap ease-out-back; sai → bay về + lắc nhẹ.
   - Ghép: squash & stretch + vòng sáng nổ + hạt.
   - Ném: Doggo anticipation (co lại) → ném (giãn) đúng nhịp release 0.625 s; đồ bay có vệt mờ ngắn và xoay theo loại.
   - Trúng: quái chớp trắng 70 ms + lùi nhẹ hình ảnh; crit: số to hơn + hit-stop 40 ms (chỉ crit/kill boss).
   - Chết: bụi poof (hạt pooled); slime tím tách có pop.
   - Lọt: Doggo giật + viền đỏ mờ + rung camera rất nhẹ; thanh HP có vệt trễ.
   - Boss: banner tên + thanh HP lớn.
   - Banner "Wave N" đầu trận, "Wave cleared +N" cuối trận.
4. **Chuyển cảnh GD 2**: vào Battle, cụm stash/supplies/shop trượt xuống/ẩn và ba lô trượt về đáy (ease-out 0.25 s); về Prepare thì ngược lại.
5. **Âm thanh tổng hợp** (`SfxSynth`): pick, drop, merge, sell, buy, reroll, throw, hit, crit, dodge, death, leak, wave start/clear, victory, defeat — sóng sine/square/noise + envelope, pitch ngẫu nhiên ±5%, pool AudioSource. Nhạc: vòng lặp ngắn tổng hợp cho Prepare (chậm) và Battle (nhanh) — âm lượng thấp.
6. **Hiệu năng**: không cấp phát mỗi frame ở các hệ juice mới (pool hạt/ảnh/âm thanh); 0 GC sim giữ nguyên.
7. Bot chơi thử chạy lại cả hai kịch bản, chụp ảnh, sửa lỗi nhìn thấy.

**Non-goals**: tutorial, cài đặt, haptic (M4b); font TextMeshPro (cần import Essential Resources có tương tác — giữ legacy Text, chọn cỡ/viền chữ đẹp hơn); art vẽ tay.

**Anti-goals**: juice làm sai thời điểm logic (hiển thị phải theo event sim, không đổi sim); hiệu ứng che thanh HP/số; âm thanh to/chói; rung camera khi ReduceMotion; cấp phát mỗi frame.

## 3. Approaches

| | Cách | Được | Mất |
|---|---|---|---|
| **A ✅** | Procedural art + synth audio sinh lúc chạy, tween tự viết (không thêm package) | Không cần asset/quyền; deterministic; test được phần toán | Art "đẹp vừa phải", chưa phải art thật |
| B | Tải bộ asset từ trang GD của team | Đúng art dự kiến | Cần tải file (phải xin phép), chưa rõ quyền/định dạng; không thể làm qua đêm không hỏi |
| C | Thêm package tween (DOTween) | Ít code tween | Thêm phụ thuộc bên thứ ba; GC; không cần cho số hiệu ứng này |

## 4. Thiết kế (tóm tắt cho builder)

- `Presentation/Art/ProceduralArt` (static): `Sprite Enemy(char code)`, `Sprite Doggo(int frame)`, `Sprite Item(string id)`, `Sprite Shadow`, `Sprite Circle` (đã có), `Sprite Particle`; mỗi cái vẽ vào `Color32[]` bằng hàm hình học (circle/ellipse/rounded rect/polygon, anti-alias 1px, đổ bóng trong), cache theo khoá.
- `Presentation/Feel/Ease` (pure static: OutBack, OutCubic, InOutSine, Punch) + `Tweener` (MonoBehaviour pool, cập nhật bằng `unscaledDeltaTime`, không cấp phát khi chạy).
- `Presentation/Feel/Juice` (cờ `ReduceMotion`, các hàm: `Pop`, `Shake`, `Flash`, `Squash`), `ParticleBurst` (pool Image), `HitStop` (tạm dừng accumulator của RunScreen).
- `Presentation/Audio/SfxSynth` (pure: sinh `float[]` mẫu cho từng `Sfx` enum, có test độ dài/không vượt ±1) + `AudioPlayer` (MonoBehaviour, pool 8 AudioSource, `Play(Sfx)` pitch ±5%).
- `BattleView` dùng sprite quái/Doggo/icon đạn + bóng; EnemyView chớp trắng; Doggo animator theo `CombatSim.MotionActive/MotionTime`.
- `PrepareScreen`/`RunScreen`: tween vị trí bag/stash/supplies/shop khi đổi phase.

## 5. Test

Pure: Ease (đầu/cuối/overshoot OutBack), SfxSynth (độ dài theo thời lượng, biên độ ≤ 1, khác nhau giữa các âm), ProceduralArt (kích thước, alpha nền 0, 14 sprite quái khác nhau, cache trả cùng object). PlayMode: ReduceMotion tắt shake/hit-stop; HitStop không làm sim nhảy cóc (tổng tick sau 2 s thực bằng không có hit-stop trừ phần dừng); chuyển phase xong thì layout về đúng vị trí đích (không kẹt giữa tween). Bot: chạy 2 playtest, đọc ảnh.

## 6. Tiêu chí xong

Ảnh chụp Prepare/Battle/Result trông như game (không còn khối màu trơn), mọi test xanh, 0 GC sim giữ, review độc lập, merge `main`.
