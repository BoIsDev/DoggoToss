# M6 — Gameplay fidelity (GD 4.2 / 7 / 9.1–9.2) · Design

- **Ngày:** 2026-12-08 · **Nguồn:** đối chiếu GD 4.2, 7.1–7.2, 9.1–9.2 với game; người dùng: "làm đúng gameplay trước… kiểm tra vũ khí, UI, quái", "làm tiếp phần tiếp" (art AI tạm dừng vì hết lượt tạo ảnh).
- **Luật (sim) đã đúng và có test từ M2–M3b.** M6 làm phần người chơi *nhìn thấy* cho khớp luật, và các mục UI GD còn thiếu.

## Phạm vi (đã đề xuất cho người dùng; [Claude] chọn bỏ C5, chờ art cho B4/C6)
- **A1** Bóng nước chạm đất: vòng loang xanh bán kính đúng 0,18. **A2** Gà cao su: sóng vàng bán kính 0,12 (quái bị đẩy đã thấy nhờ sim). **A3** Bùn: vệt bùn nâu khi rơi.
- **A4** Đồ bay hiện đúng cấp sao (art theo `Hit.Level`).
- **A5** Trong trận, mỗi món tấn công có thanh hồi chiêu mảnh dưới món (đầy = sẵn sàng), như vạch xanh của demo.
- **B1** Heo đang lao: thân nghiêng về phía trước + bụi sau chân. **B2** Slime đỏ nổi giận (<50% HP): thân ửng đỏ nhấp nháy. **B3** Khống chế trúng quái miễn nhiễm (Ice): chữ "IMMUNE".
- **C1** Pause là modal giữa vùng khả dụng: Resume / Settings / Restart (hỏi xác nhận). **C2** Màn kết quả có "View bag" (ẩn hộp kết quả, chừa nút Play again). **C3** Kết quả mở sau khi bụi chết tan (~0,6 s). **C4** Chọn món support (Biscuit/Jar) trong ba lô → ô các món nó buff sáng lên.
- **Không làm:** C5 bàn phím/screen reader (game mobile), B4/C6 art (chờ lượt tạo ảnh).

## Ràng buộc
Không đổi sim/cân bằng; cổng 0 GC/frame vẫn xanh (hiệu ứng mới dùng pool); Reduce Motion tắt nghiêng/nhấp nháy/rung.

## Test
PlayMode cho từng mục (vòng nước xuất hiện khi Water rơi; thanh hồi chiêu thay đổi theo sim; IMMUNE khi Water trúng Ice; modal Pause + xác nhận Restart; kết quả trễ + View bag; support highlight; heo/slime đỏ phản ánh cờ sim; đạn L2 dùng art L2). Bot chơi vài lượt + ảnh, sửa một lần.
