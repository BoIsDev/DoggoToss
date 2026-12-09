# M8 — 20 Levels, auto-balanced · Design + Plan

- **Ngày:** 2026-12-09
- **Yêu cầu:** "tự tạo thêm level tầm 20 level trước, tự balance luôn". Người dùng giao Claude tự quyết; mọi lựa chọn dưới đây là **[Claude]**.
- **GD là nguồn sự thật cho một run** (5 wave, kinh tế, đồ, quái). GD không có khái niệm level, nên level là **lớp tiến trình bao ngoài run**: Level 1 = đúng run của GD (không đổi số nào); level 2–20 là biến thể khó dần của cùng luật.

## 1. Goals / Non-goals / Anti-goals
**Goals**
1. 20 level. Mỗi level vẫn là một run 5 wave, cùng shop/kinh tế/đồ; khác ở **đội hình quái** và **máu quái**.
2. Khó tăng đều: bot mua hợp lý (BuyerBot) thắng ít dần từ L1 → L20; level nào cũng thắng được; không mua thì không level nào thắng (giữ GD 8).
3. Mỗi level có "chủ đề" để chơi khác nhau (đàn đông, bầu trời, mai rùa, trò láu cá).
4. Cân bằng **tự động**: một bộ dò (tuner) chạy bot nhiều seed, tìm hệ số máu cho từng level để khớp đường cong mục tiêu, ghi bảng dữ liệu vào code; test thường kiểm tra bảng.
5. Tiến trình lưu máy: level đã mở; thắng mở level kế; chọn lại level đã mở trong Settings.

**Non-goals:** map/đồ/quái mới; meta upgrade (GD loại trừ); số wave khác 5; level select riêng một màn.
**Anti-goals:** đổi số GD của L1; level không thắng nổi; sim mất deterministic; >64 quái cùng lúc; cấp phát mỗi frame.

## 2. Approaches
| | Cách | Được | Mất |
|---|---|---|---|
| **A ✅** | Sinh wave bằng luật + 1 hệ số máu/level do tuner dò | Ít số tay, deterministic, tự cân bằng, dễ mở rộng 50 level | Đội hình "máy làm" — chủ đề giúp có cá tính |
| B | Viết tay 20×5 chuỗi wave | Kiểm soát từng wave | 100 chuỗi khó cân, không "tự balance" |
| C | Chỉ nhân máu theo level | Đơn giản | Các level giống hệt nhau, chán |

## 3. Thiết kế
**Core**
- `WaveDef.HpScale` (mặc định 1). `CombatSim.Spawn`: máu thường = `WaveHp(n) × HpFactor × HpScale`; boss `FixedHp × HpScale`.
- `LevelWaves.Generate(BalanceDef gd, int level) → WaveDef[5]` (deterministic, RNG seed theo level):
  - L1 → nguyên GD.
  - Lượng thêm mỗi wave: `extra = round((L−1) × 0.3 × (0.6 + 0.2·w))` (L20 wave 5 ≈ +9).
  - Nhóm quái được chọn cho wave w: quái thường (không boss/summon) xuất hiện lần đầu trong GD ở wave ≤ `w + (L−1)/6`.
  - Chủ đề `(L−2) mod 4`: 0 **Swarm** (B,R,C,Q ×3), 1 **Sky** (A ×4), 2 **Shell** (T,I,O ×3), 3 **Tricks** (M,F,P ×3); quái khác trọng số 1.
  - Chuỗi GD giữ nguyên làm xương sống, quái thêm chèn rải đều; wave 5 luôn kết thúc bằng K.
- `Levels`: `Count = 20`, `Build(BalanceDef gd, int level) → BalanceDef` (waves của level × `LevelTable.HpScale[level−1]`), `Theme(level)`.
- `LevelTable` (file sinh tự động): `float[20] HpScale`, `float[20] BotWinRate` (để báo cáo).
- `GameSettings`: `Level` (đang chọn), `UnlockedLevel` (1..20), lưu `dt.level`, `dt.unlocked`.

**Tự cân bằng**
- Mục tiêu tỉ lệ thắng của BuyerBot: `T(L) = W1 × (1 − 0.65·(L−1)/19)` với `W1` = tỉ lệ thắng thật ở L1 (≈ 30–35%); L20 ≈ 35% của L1.
- `LevelTuner` (EditMode, `[Explicit]`): mỗi level, chia đôi `HpScale ∈ [0.4, 4]` (7 bước, 24 seed) để tỉ lệ thắng gần `T(L)`, ràng buộc `HpScale(L) ≥ HpScale(L−1) × 0.97`… ghi `LevelTable.cs` + báo cáo `docs/superpowers/evidence/m8-level-balance.md`.
- `LevelBalanceTests` (chạy thường, 16 seed): L1 dùng đúng GD; mọi level BuyerBot thắng ≥ 1; không mua → 0 thắng ở mọi level; trung bình thắng L16–20 < L1–5.

**Presentation**
- `Bootstrap.NewRun()` dựng balance cho `Settings.Level` (cache theo level).
- HUD: "WAVE 2/5" thêm dòng nhỏ "LEVEL 3" (chip dưới pill wave, chỉ khi Prepare + Battle).
- Kết quả thắng: mở level kế; nút chính "Next level" (L<20) → run level kế; "View bag" giữ. Thua: "Try again" cùng level.
- Settings: hàng "Level ◀ N ▶" (1..đã mở) + nút "Play level N" (lưu, đóng, run mới).

## 4. Plan (thực thi Native, TDD, 1 lượt kiểm)
1. Test đỏ: `LevelWavesTests` (L1 = GD; deterministic; 5 wave; wave 5 kết thúc K; số quái tăng theo level; chủ đề đúng trọng số; không summon/boss giữa chuỗi; ≤ 40 quái/wave), `HpScaleTests` (HpScale nhân máu thường + boss), `GameSettingsTests` (level/unlocked lưu/đọc, kẹp 1..20), PlayMode `LevelFlowTests` (Victory mở level kế + nút Next level chạy level kế; Defeat Try again cùng level; Settings chọn level đã mở, không chọn được level khoá; HUD hiện LEVEL N).
2. Code Core + Presentation → xanh.
3. Chạy `LevelTuner` → `LevelTable.cs` + báo cáo; `LevelBalanceTests` xanh.
4. EditMode + PlayMode + cổng GC + bot; review opus; sửa Critical/Important; merge, push, handoff.
