# M55 — Cân bằng 20 level (máy Windows)

**Thước đo:** bot mua ngẫu nhiên. Mục tiêu răng cưa: khó dần trong mỗi nhóm 5 level, đỉnh ở 5/10/15/20. Mục tiêu và dung sai (±7 điểm) nằm ở `LevelTargets.cs`.

**Thay đổi luật**
- Quảng cáo khi hết xu trả số xu bằng thẻ đắt nhất đang bày (trước đây tặng lượt reroll, vô dụng khi hết tiền). Một lần mỗi wave.
- Dơi lọt trừ 8 HP từ L2 (trước là 20). Phần HP mất do dơi giảm từ khoảng 90% xuống khoảng 63%, đo trên bộ wave cũ.
- Hệ số máu của cả 20 level nằm ở `LevelTable.cs`, do `LevelSawtoothTuner` ghi (100 trận mỗi bước, 7 bước chia đôi).

**Các vòng:** 1: 14/20 · 2: 15 · 3: 19 · 4: 20 (seed mới chỉ 15: khớp quá mức với một bộ seed) · 5: 16 · 6: 17 · 7: 17 · 8: 20. Tám vòng này đo trên bộ wave cũ.

**Sau khi gộp `main`** (LevelGen không còn thêm dơi vào L6–20) phải chỉnh lại L6–20. Kiểm tra bằng 300 trận mỗi level, seed không dùng để chỉnh:

| Level | HP scale | Thắng | Mục tiêu | Lệch | Sai số ±(95%) |
|---|---|---|---|---|---|
| 1 Backyard | 1.49 | **71%** | 72% | -1 | 5 |
| 2 Night Flyers | 1.38 | **71%** | 66% | +5 | 5 |
| 3 Shell Shock | 0.96 | **66%** | 60% | +6 | 5 |
| 4 Slippery Tricks | 0.90 | **51%** | 54% | -3 | 6 |
| 5 Last Stand | 0.92 | **39%** | 40% | -1 | 6 |
| 6 Bat Cave | 1.01 | **56%** | 58% | -2 | 6 |
| 7 Hard Shells | 1.01 | **54%** | 52% | +2 | 6 |
| 8 Sticky Business | 0.95 | **50%** | 48% | +2 | 6 |
| 9 Stampede | 0.88 | **45%** | 44% | +1 | 6 |
| 10 Moonlit Wings | 1.14 | **30%** | 34% | -4 | 5 |
| 11 Iron Shells | 0.92 | **51%** | 50% | +1 | 6 |
| 12 Splash Zone | 0.92 | **44%** | 46% | -2 | 6 |
| 13 King's Guard | 0.85 | **48%** | 42% | +6 | 6 |
| 14 Bat Storm | 1.09 | **31%** | 38% | -7 | 5 |
| 15 Rock Wall | 1.03 | **36%** | 30% | +6 | 5 |
| 16 Slime Party | 0.92 | **46%** | 44% | +2 | 6 |
| 17 Royal Rumble | 0.83 | **44%** | 40% | +4 | 6 |
| 18 Fortress | 0.97 | **40%** | 36% | +4 | 6 |
| 19 Trick Shot | 0.94 | **34%** | 32% | +2 | 5 |
| 20 Final Showdown | 0.99 | **23%** | 25% | -2 | 5 |

**Trúng mục tiêu (±7 điểm): 20/20.**

**Giới hạn:** đây là bot, chưa phải người chơi thật. 300 trận vẫn sai khoảng ±5–6 điểm, nên level sát mép dung sai (L14: -7) có thể lệch thật.

**Chưa xong:** các bộ đồ khởi đầu ở L2 và L4 lệch nhau quá 15 điểm (xem `m44-economy-report.md`); `EconomyReportTests` đang đỏ vì việc này.
