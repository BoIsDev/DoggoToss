# M54 — Bot tự chơi 20 level: thắng/thua, thời gian, độ khó, yếu tố thắng/thua

Tạo bởi `PlaytestStats` trên `main` hiện tại (mô phỏng không hình, đúng luật game, không hồi sinh). Mỗi level:
- **Ngẫu nhiên**: 100 lượt, chọn túi khởi đầu ngẫu nhiên, mua đồ ngẫu nhiên trong số đồ đủ tiền và vừa ba lô (có lúc dừng sớm, có lúc reroll) — giống người chơi đang thử.
- **Giỏi**: bot mua hợp lý (BuyerBot), 32 lượt mỗi túi — mức trần.
- **Không mua**: chỉ túi khởi đầu, 8 lượt mỗi túi — mức sàn.
Tổng 6320 lượt. Thời gian trận đo từ mô phỏng (60 tick/giây); thời gian qua màn = các trận + ước 25 giây chuẩn bị mỗi wave.

Độ khó (theo tỉ lệ thắng của lượt ngẫu nhiên): Dễ ≥70% · Vừa 50–69% · Khó 30–49% · Rất khó 15–29% · Cực khó <15%.

## 1. Bảng tổng theo level

| Level | Độ khó | Thắng / 100 lượt ngẫu nhiên | Mục tiêu | Lệch | Thắng khi build đúng* | Thắng khi xem QC** | Thua ở wave | Bot giỏi thắng | Không mua thắng | Thời gian qua màn (thắng) | Thời gian lượt thua | HP còn khi thắng | Số lần thử TB để thắng |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 Backyard | **Dễ** | **76** | 72% | +4 | 80% (88) | 80% (+4, 0.7 QC) | w3: 5%, w4: 4%, w5: 15% | 94% | 0% | 5:22 | 4:37 | 80 | 1.3 |
| 2 Night Flyers | **Vừa** | **60** | 66% | -6 | 61% (72) | 72% (+12, 1.0 QC) | w3: 5%, w4: 14%, w5: 21% | 84% | 0% | 5:36 | 4:47 | 31 | 1.7 |
| 3 Shell Shock | **Vừa** | **54** | 60% | -6 | 61% (61) | 61% (+7, 0.8 QC) | w1: 5%, w2: 2%, w3: 6%, w4: 2%, w5: 31% | 78% | 0% | 6:17 | 5:13 | 64 | 1.9 |
| 4 Slippery Tricks | **Vừa** | **57** | 54% | +3 | 60% (60) | 62% (+5, 0.8 QC) | w4: 4%, w5: 39% | 52% | 0% | 5:50 | 5:39 | 60 | 1.8 |
| 5 Last Stand | **Khó** | **47** | 40% | +7 | 47% (58) | 58% (+11, 0.9 QC) | w4: 3%, w5: 50% | 61% | 0% | 5:49 | 5:42 | 48 | 2.1 |
| 6 Bat Cave | **Vừa** | **60** | 58% | +2 | 55% (65) | 65% (+5, 1.0 QC) | w5: 40% | 58% | 0% | 5:33 | 5:37 | 22 | 1.7 |
| 7 Hard Shells | **Vừa** | **66** | 52% | +14 | 70% (70) | 61% (-5, 0.8 QC) | w1: 2%, w2: 2%, w3: 5%, w4: 3%, w5: 22% | 72% | 0% | 6:31 | 5:28 | 55 | 1.5 |
| 8 Sticky Business | **Khó** | **45** | 48% | -3 | 37% (59) | 43% (-2, 0.8 QC) | w4: 6%, w5: 49% | 46% | 0% | 6:12 | 5:54 | 67 | 2.2 |
| 9 Stampede | **Vừa** | **51** | 44% | +7 | 56% (61) | 57% (+6, 0.8 QC) | w4: 4%, w5: 45% | 58% | 0% | 5:57 | 5:48 | 38 | 2.0 |
| 10 Moonlit Wings | **Rất khó** | **23** | 34% | -11 | 29% (65) | 33% (+10, 1.0 QC) | w5: 77% | 38% | 0% | 5:32 | 5:03 | 20 | 4.3 |
| 11 Iron Shells | **Khó** | **46** | 50% | -4 | 53% (70) | 53% (+7, 0.8 QC) | w1: 3%, w2: 1%, w3: 4%, w4: 6%, w5: 40% | 64% | 0% | 6:54 | 5:57 | 57 | 2.2 |
| 12 Splash Zone | **Khó** | **44** | 46% | -2 | 38% (56) | 56% (+12, 0.9 QC) | w5: 56% | 50% | 0% | 6:15 | 6:16 | 65 | 2.3 |
| 13 King's Guard | **Khó** | **36** | 42% | -6 | 44% (54) | 45% (+9, 0.8 QC) | w2: 1%, w3: 1%, w4: 4%, w5: 58% | 45% | 0% | 6:07 | 6:00 | 31 | 2.8 |
| 14 Bat Storm | **Khó** | **39** | 38% | +1 | 51% (70) | 44% (+5, 0.9 QC) | w5: 61% | 46% | 0% | 5:23 | 4:51 | 21 | 2.6 |
| 15 Rock Wall | **Khó** | **34** | 30% | +4 | 36% (55) | 42% (+8, 0.8 QC) | w1: 5%, w2: 7%, w3: 7%, w4: 9%, w5: 38% | 45% | 0% | 7:07 | 5:30 | 53 | 2.9 |
| 16 Slime Party | **Vừa** | **52** | 44% | +8 | 52% (66) | 62% (+10, 1.0 QC) | w3: 2%, w4: 7%, w5: 39% | 58% | 0% | 6:24 | 5:57 | 57 | 1.9 |
| 17 Royal Rumble | **Khó** | **37** | 40% | -3 | 41% (58) | 43% (+6, 0.8 QC) | w4: 4%, w5: 59% | 53% | 0% | 5:54 | 5:20 | 23 | 2.7 |
| 18 Fortress | **Rất khó** | **29** | 36% | -7 | 29% (69) | 38% (+9, 0.7 QC) | w1: 4%, w3: 2%, w4: 9%, w5: 56% | 57% | 0% | 7:01 | 6:14 | 36 | 3.4 |
| 19 Trick Shot | **Rất khó** | **28** | 32% | -4 | 25% (59) | 32% (+4, 0.8 QC) | w2: 1%, w3: 1%, w4: 14%, w5: 56% | 32% | 0% | 6:41 | 6:01 | 48 | 3.6 |
| 20 Final Showdown | **Khó** | **40** | 25% | +15 | 38% (61) | 39% (-1, 0.7 QC) | w3: 2%, w4: 6%, w5: 52% | 35% | 0% | 6:14 | 5:50 | 17 | 2.5 |

Số lần thử TB để thắng = 1 ÷ tỉ lệ thắng ngẫu nhiên. HP tối đa của Doggo: 100.
\* Build đúng = lượt ngẫu nhiên mà ba lô trận cuối có đồ bắn được quái bay và ít nhất một đồ đã ghép lên cấp 2 (số trong ngoặc: bao nhiêu lượt như vậy).
\*\* Xem QC = cùng người chơi ngẫu nhiên đó (cùng seed, cùng bộ khởi đầu) nhưng mỗi khi hết tiền thì xem quảng cáo nhận vàng rồi mua tiếp (trong ngoặc: chênh so với không xem, và số QC xem trung bình một lượt).

**Trúng mục tiêu (±7 điểm): 16/20 level.**

## 2. Quái theo level

| Level | Số quái w1→w5 | Số loại | Loại mới | Quái gây mất máu nhiều nhất (lượt ngẫu nhiên) |
|---|---|---|---|---|
| 1 | 8→10→12→14→16 | 3 | Slime xanh, Slime đỏ, Khỉ | Slime đỏ 56%, Slime xanh 29%, Khỉ 15% |
| 2 | 10→12→14→16→18 | 4 | Dơi | Dơi 73%, Slime đỏ 11%, Slime xanh 9% |
| 3 | 11→12→14→16→18 | 7 | Rùa, Heo rừng, Vua (boss) | Dơi 35%, Vua (boss) 25%, Rùa 13% |
| 4 | 11→13→14→16→18 | 9 | Slime tím, Gà | Dơi 49%, Vua (boss) 30%, quái con (m) 15% |
| 5 | 11→14→16→18→21 | 11 | Gấu mèo, Cục băng | Dơi 68%, Vua (boss) 12%, quái con (m) 9% |
| 6 | 11→13→15→18→21 | 5 | – | Dơi 85%, quái con (m) 8%, Vua (boss) 5% |
| 7 | 12→13→15→18→20 | 7 | – | Dơi 36%, Vua (boss) 26%, quái con (m) 15% |
| 8 | 12→14→15→18→20 | 9 | – | Dơi 46%, Vua (boss) 24%, quái con (m) 14% |
| 9 | 12→15→17→20→23 | 11 | – | Dơi 75%, quái con (m) 9%, Vua (boss) 8% |
| 10 | 12→14→17→19→23 | 5 | – | Dơi 98%, Vua (boss) 1%, quái con (m) 1% |
| 11 | 13→14→17→19→22 | 7 | – | Dơi 32%, Vua (boss) 25%, quái con (m) 17% |
| 12 | 13→15→17→19→22 | 9 | – | Dơi 45%, Vua (boss) 26%, quái con (m) 19% |
| 13 | 13→16→19→21→24 | 11 | – | Dơi 72%, quái con (m) 12%, Vua (boss) 10% |
| 14 | 12→15→18→21→24 | 5 | – | Dơi 99%, quái con (m) 1% |
| 15 | 13→15→18→21→23 | 7 | – | Dơi 32%, Rùa 20%, Vua (boss) 17% |
| 16 | 13→16→18→21→23 | 9 | – | Dơi 52%, Vua (boss) 20%, quái con (m) 12% |
| 17 | 13→17→20→23→24 | 11 | – | Dơi 97%, quái con (m) 1%, Vua (boss) 1% |
| 18 | 14→16→19→22→24 | 7 | – | Dơi 50%, Vua (boss) 20%, quái con (m) 15% |
| 19 | 14→17→19→22→24 | 9 | – | Dơi 49%, Vua (boss) 18%, quái con (p) 13% |
| 20 | 14→18→21→24→24 | 11 | – | Dơi 88%, quái con (m) 4%, Vua (boss) 3% |

## 3. Yếu tố dễ thắng / dễ thua (mọi lượt ngẫu nhiên, 20 level)

So tỉ lệ thắng của các lượt có / không có yếu tố đó (ba lô lúc vào trận cuối). Chênh lệch dương = giúp thắng.

| Yếu tố | Có | Thắng khi có | Thắng khi không | Chênh lệch |
|---|---|---|---|---|
| Có đồ bắn được quái bay | 64% lượt | 49% | 42% | +7 điểm |
| Cấp đồ TB ≥ 2 (đã ghép nhiều) | 2% lượt | 56% | 46% | +10 điểm |
| Từ 4 đồ tấn công trở lên | 98% lượt | 47% | 0% | +47 điểm |
| Tiêu nhiều xu (≥ 67, trung vị) | 53% lượt | 64% | 26% | +38 điểm |

Từng món đồ (có trong ba lô trận cuối):

| Món | Có trong | Thắng khi có | Thắng khi không | Chênh lệch |
|---|---|---|---|---|
| Bóng nước | 84% lượt | 52% | 17% | +34 điểm |
| Gà cao su | 47% lượt | 61% | 33% | +27 điểm |
| Bóng tennis | 96% lượt | 47% | 24% | +23 điểm |
| Bánh xương | 45% lượt | 54% | 40% | +13 điểm |
| Đĩa frisbee | 44% lượt | 53% | 41% | +11 điểm |
| Boomerang xương | 87% lượt | 47% | 39% | +8 điểm |
| Dây thừng | 39% lượt | 51% | 43% | +8 điểm |
| Bóng bùn | 51% lượt | 48% | 44% | +4 điểm |
| Hũ bánh | 5% lượt | 43% | 46% | -3 điểm |
| Túi hạt | 27% lượt | 40% | 48% | -8 điểm |
| Cá đồ chơi | 76% lượt | 44% | 55% | -11 điểm |
| Vỏ chuối | 37% lượt | 32% | 55% | -22 điểm |

Quái làm thua nhiều nhất (mọi lượt ngẫu nhiên):

| Quái | % máu bị mất do nó | % lượt thua nó ra đòn cuối |
|---|---|---|
| Dơi | 63% | 25% |
| Vua (boss) | 13% | 35% |
| quái con (m) | 9% | 16% |
| Rùa | 3% | 5% |
| Slime đỏ | 3% | 3% |
| quái con (p) | 3% | 3% |
| Heo rừng | 2% | 5% |
| Slime xanh | 2% | 3% |
| Khỉ | 1% | 3% |
| Cục băng | 0% | 1% |
| Gà | 0% | 0% |
| Slime tím | 0% | 0% |

## 4. Theo túi khởi đầu (bot giỏi / ngẫu nhiên)

| Level | Túi 1 | Túi 2 | Túi 3 |
|---|---|---|---|
| 1 | Khởi đầu GD: 94% / 76% | – | – |
| 2 | Splash Start: 97% / 83% | Double Trouble: 78% / 39% | Classic: 78% / 58% |
| 3 | Pellet Party: 78% / 49% | Shell Cracker: 78% / 43% | Classic: 78% / 70% |
| 4 | Push Back: 78% / 84% | Big Bite: 34% / 33% | Classic: 44% / 52% |
| 5 | Hard Hitters: 38% / 32% | Splash Guard: 72% / 56% | Classic: 75% / 53% |
| 6 | Splash Start: 66% / 59% | Double Trouble: 56% / 63% | Classic: 53% / 58% |
| 7 | Pellet Party: 81% / 74% | Shell Cracker: 66% / 52% | Classic: 69% / 77% |
| 8 | Push Back: 72% / 67% | Big Bite: 19% / 22% | Classic: 47% / 52% |
| 9 | Hard Hitters: 28% / 38% | Splash Guard: 78% / 57% | Classic: 69% / 62% |
| 10 | Splash Start: 44% / 27% | Double Trouble: 31% / 11% | Classic: 38% / 32% |
| 11 | Pellet Party: 66% / 58% | Shell Cracker: 50% / 44% | Classic: 75% / 36% |
| 12 | Push Back: 72% / 63% | Big Bite: 28% / 26% | Classic: 50% / 44% |
| 13 | Hard Hitters: 25% / 14% | Splash Guard: 56% / 43% | Classic: 53% / 47% |
| 14 | Splash Start: 56% / 39% | Double Trouble: 41% / 32% | Classic: 41% / 50% |
| 15 | Pellet Party: 53% / 25% | Shell Cracker: 38% / 38% | Classic: 44% / 37% |
| 16 | Push Back: 75% / 77% | Big Bite: 50% / 30% | Classic: 50% / 51% |
| 17 | Hard Hitters: 53% / 29% | Splash Guard: 56% / 50% | Classic: 50% / 32% |
| 18 | Pellet Party: 69% / 26% | Shell Cracker: 44% / 33% | Classic: 59% / 30% |
| 19 | Push Back: 59% / 57% | Big Bite: 9% / 9% | Classic: 28% / 17% |
| 20 | Hard Hitters: 16% / 42% | Splash Guard: 50% / 37% | Classic: 41% / 43% |

Mọi lượt chơi: `docs/superpowers/evidence/m55-playtest-pass5.csv`.
