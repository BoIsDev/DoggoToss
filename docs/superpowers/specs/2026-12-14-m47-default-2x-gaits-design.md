# M47 — Trận mặc định x2, chỉnh nhịp bước quái, đá băng nảy như slime

Ngày 14/12/2026 · thiết kế ngắn · theo yêu cầu người dùng

## Ý định

Người dùng muốn trận chạy nhanh hơn: tốc độ x2 thành mặc định. Ở x2, slime và dơi trông ổn; các con có chân **bước quá nhanh** (người dùng xác nhận). Đá băng thì bỏ chân, vẽ lại bằng Google Flow, di chuyển nảy như slime.

## Hiện tại

- `RunScreen.Speed` bắt đầu ở 1f; nút tốc độ HUD chỉ hiện ở bản development, vòng 1x → 2x → 4x. Speed nhân vào thời gian trận (`FixedStepper.Steps`), nên độ khó/tỉ lệ thắng (tính theo thời gian trận) không đổi.
- Vòng bước theo đồng hồ trận: `EnemyGait.Rate(kind)` × thời gian trận / `FrameBox.Steps`. Ở x2 nhịp bước gấp đôi: gà ~26 khung/giây, cá ~29, heo rừng ~21, khỉ ~18, gấu mèo ~16, King ~8, rùa ~7.

## Mục tiêu

1. Mỗi trận bắt đầu ở **2x**; HUD ghi "2x". Nút dev vòng 2x → 4x → 1x.
2. Nhịp bước ở x2 trông như lúc người dùng duyệt M46b ở x1.
3. Đá băng: khối băng không chân, nén–nảy như slime nhưng nặng hơn.

**Không làm:** đổi độ khó, tốc độ di chuyển hay thời gian wave trong sim; đổi slime và dơi; cho người chơi (bản release) chọn tốc độ.
**Thất bại nếu:** tỉ lệ thắng trong báo cáo kinh tế đổi; slime/dơi trông khác đi; chân trượt rõ đến mức xấu hơn bước nhanh.

## Cách làm đã cân nhắc

| Cách | Đánh đổi |
|---|---|
| **A. Hạ `Rate` từng loại khoảng một nửa (chọn)** | Một bảng số; trói/làm chậm/húc vẫn tác động như cũ; x1 dev trông chậm hơn trước. Chân có thể hơi trượt vì quái đi nhanh gấp đôi. |
| B. Cho nhịp bước theo quãng đường đi (khoá chân) | Chân không trượt, nhưng ở x2 vẫn bước gấp đôi: đúng cái người dùng chê. |
| C. Nhịp bước theo giờ thật thay vì thời gian trận | Không đổi số, nhưng x1/x4 dev và làm chậm phải viết lại cách tính; lệch với logic đồng hồ M45. |

## Thiết kế

- `RunScreen.Speed` mặc định 2f; vòng nút: 2 → 4 → 1 → 2.
- `EnemyGait.Rate`: Slime 1.6 (giữ) · Khỉ 2.2 → 1.1 · Gà 3.2 → 1.6 · Gấu mèo 2.0 → 1.0 · Heo rừng 2.6 → 1.3 · Rùa 0.9 → 0.45 · King 1.0 → 0.5 · Cá 2.4 → 1.2 · Đá băng → 1.2 (nảy chậm hơn slime). Số chốt sau khi người dùng chơi thử.
- Đá băng: `KindOf('I')` vẫn là Kind.Ice nhưng dùng khung Flow mới. 6 khung đi (nén → bật lên → đáp → nén, giống slime), 4 khung đánh; chạy qua `tools/kit/flow/process_enemies.py`, cập nhật `FrameBox 'I'`. Prompt Flow ghi vào spec M46 flow prompts.
- Test: cập nhật test nhịp/tốc độ mặc định; chạy EditMode + PlayMode; build Mac để người dùng duyệt; flipbook mới.

## Để người làm tự quyết

Số `Rate` cụ thể có thể lệch ±20 % sau khi xem; dáng nảy của đá băng (bao nhiêu nén) theo mắt, miễn nặng hơn slime.

## Phụ thuộc

Vẽ lại đá băng cần người dùng đăng nhập Google Flow trong khung trình duyệt của app.
