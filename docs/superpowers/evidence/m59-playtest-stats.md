# M59 — Bot tự chơi 20 level: thắng/thua, thời gian, độ khó, yếu tố thắng/thua

Tạo bởi `PlaytestStats` trên `main` hiện tại (mô phỏng không hình, đúng luật game, không hồi sinh). Mỗi level:
- **Ngẫu nhiên**: 100 lượt, chọn túi khởi đầu ngẫu nhiên, mua đồ ngẫu nhiên trong số đồ đủ tiền và vừa ba lô (có lúc dừng sớm, có lúc reroll) — giống người chơi đang thử.
- **Giỏi**: bot mua hợp lý (BuyerBot), 32 lượt mỗi túi — mức trần.
- **Không mua**: chỉ túi khởi đầu, 8 lượt mỗi túi — mức sàn.
Tổng 6320 lượt. Thời gian trận đo từ mô phỏng (60 tick/giây); thời gian qua màn = các trận + ước 25 giây chuẩn bị mỗi wave.

Độ khó (theo tỉ lệ thắng của lượt ngẫu nhiên): Dễ ≥70% · Vừa 50–69% · Khó 30–49% · Rất khó 15–29% · Cực khó <15%.

## 1. Bảng tổng theo level

| Level | Độ khó | Thắng / 100 lượt ngẫu nhiên | Mục tiêu | Lệch | Thắng khi build đúng* | Thắng khi xem QC** | Thua ở wave | Bot giỏi thắng | Không mua thắng | Thời gian qua màn (thắng) | Thời gian lượt thua | HP còn khi thắng | Số lần thử TB để thắng |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 Backyard | **Dễ** | **73** | 72% | +1 | 77% (83) | 75% (+2, 0.7 QC) | w3: 1%, w4: 10%, w5: 16% | 94% | 0% | 5:22 | 4:47 | 83 | 1.4 |
| 2 Night Flyers | **Dễ** | **74** | 66% | +8 | 76% (75) | 78% (+4, 0.7 QC) | w2: 1%, w3: 5%, w4: 11%, w5: 9% | 79% | 0% | 5:38 | 4:28 | 38 | 1.4 |
| 3 Shell Shock | **Vừa** | **62** | 60% | +2 | 69% (68) | 68% (+6, 0.9 QC) | w1: 3%, w3: 6%, w4: 4%, w5: 25% | 66% | 0% | 6:15 | 5:19 | 63 | 1.6 |
| 4 Slippery Tricks | **Khó** | **48** | 54% | -6 | 29% (52) | 52% (+4, 0.9 QC) | w3: 1%, w4: 1%, w5: 50% | 47% | 0% | 5:59 | 5:48 | 53 | 2.1 |
| 5 Last Stand | **Khó** | **36** | 40% | -4 | 36% (61) | 50% (+14, 0.9 QC) | w4: 3%, w5: 61% | 47% | 0% | 5:54 | 5:51 | 40 | 2.8 |
| 6 Bat Cave | **Vừa** | **53** | 58% | -5 | 49% (71) | 61% (+8, 0.7 QC) | w3: 1%, w4: 2%, w5: 44% | 71% | 0% | 5:41 | 5:36 | 36 | 1.9 |
| 7 Hard Shells | **Khó** | **44** | 52% | -8 | 44% (64) | 50% (+6, 0.7 QC) | w1: 2%, w2: 4%, w3: 5%, w4: 9%, w5: 36% | 53% | 0% | 6:41 | 5:37 | 60 | 2.3 |
| 8 Sticky Business | **Khó** | **44** | 48% | -4 | 38% (65) | 53% (+9, 0.9 QC) | w4: 3%, w5: 53% | 34% | 0% | 6:17 | 6:01 | 62 | 2.3 |
| 9 Stampede | **Khó** | **37** | 44% | -7 | 40% (62) | 45% (+8, 0.8 QC) | w3: 1%, w4: 8%, w5: 54% | 47% | 0% | 6:04 | 5:48 | 41 | 2.7 |
| 10 Moonlit Wings | **Rất khó** | **29** | 34% | -5 | 27% (75) | 34% (+5, 0.7 QC) | w2: 1%, w3: 1%, w4: 6%, w5: 63% | 40% | 0% | 6:07 | 5:48 | 33 | 3.4 |
| 11 Iron Shells | **Khó** | **41** | 50% | -9 | 40% (72) | 47% (+6, 0.7 QC) | w1: 4%, w2: 2%, w3: 4%, w4: 8%, w5: 41% | 61% | 0% | 6:40 | 5:44 | 56 | 2.4 |
| 12 Splash Zone | **Khó** | **42** | 46% | -4 | 44% (62) | 44% (+2, 0.9 QC) | w2: 2%, w3: 1%, w4: 12%, w5: 43% | 41% | 0% | 6:24 | 5:51 | 54 | 2.4 |
| 13 King's Guard | **Vừa** | **53** | 42% | +11 | 53% (53) | 59% (+6, 0.8 QC) | w3: 1%, w4: 5%, w5: 41% | 53% | 0% | 6:08 | 5:56 | 49 | 1.9 |
| 14 Bat Storm | **Rất khó** | **29** | 38% | -9 | 27% (75) | 43% (+14, 0.7 QC) | w2: 4%, w3: 1%, w4: 9%, w5: 57% | 40% | 0% | 6:08 | 5:39 | 35 | 3.4 |
| 15 Rock Wall | **Khó** | **33** | 30% | +3 | 40% (67) | 42% (+9, 0.8 QC) | w1: 6%, w2: 6%, w3: 8%, w4: 7%, w5: 40% | 34% | 0% | 7:05 | 5:30 | 62 | 3.0 |
| 16 Slime Party | **Khó** | **44** | 44% | +0 | 48% (60) | 51% (+7, 0.8 QC) | w1: 1%, w2: 2%, w3: 1%, w4: 6%, w5: 46% | 42% | 0% | 6:31 | 6:02 | 49 | 2.3 |
| 17 Royal Rumble | **Khó** | **39** | 40% | -1 | 45% (62) | 50% (+11, 0.9 QC) | w4: 11%, w5: 50% | 51% | 0% | 6:12 | 6:02 | 46 | 2.6 |
| 18 Fortress | **Khó** | **30** | 36% | -6 | 36% (67) | 35% (+5, 0.7 QC) | w1: 5%, w2: 5%, w3: 5%, w4: 15%, w5: 40% | 51% | 0% | 7:09 | 5:39 | 56 | 3.3 |
| 19 Trick Shot | **Rất khó** | **25** | 32% | -7 | 21% (62) | 31% (+6, 0.8 QC) | w2: 3%, w3: 3%, w4: 13%, w5: 56% | 22% | 0% | 6:49 | 6:06 | 46 | 4.0 |
| 20 Final Showdown | **Rất khó** | **21** | 25% | -4 | 27% (55) | 29% (+8, 0.7 QC) | w2: 2%, w3: 8%, w4: 16%, w5: 53% | 33% | 0% | 6:37 | 5:46 | 40 | 4.8 |

Số lần thử TB để thắng = 1 ÷ tỉ lệ thắng ngẫu nhiên. HP tối đa của Doggo: 100.
\* Build đúng = lượt ngẫu nhiên mà ba lô trận cuối có đồ bắn được quái bay và ít nhất một đồ đã ghép lên cấp 2 (số trong ngoặc: bao nhiêu lượt như vậy).
\*\* Xem QC = cùng người chơi ngẫu nhiên đó (cùng seed, cùng bộ khởi đầu) nhưng mỗi khi hết tiền thì xem quảng cáo nhận vàng rồi mua tiếp (trong ngoặc: chênh so với không xem, và số QC xem trung bình một lượt).

**Trúng mục tiêu (±7 điểm): 15/20 level.**

## 2. Quái theo level

| Level | Số quái w1→w5 | Số loại | Loại mới | Quái gây mất máu nhiều nhất (lượt ngẫu nhiên) |
|---|---|---|---|---|
| 1 | 8→10→12→14→16 | 3 | Slime xanh, Slime đỏ, Khỉ | Slime đỏ 48%, Slime xanh 33%, Khỉ 19% |
| 2 | 10→12→14→16→18 | 4 | Dơi | Dơi 76%, Slime xanh 9%, Slime đỏ 8% |
| 3 | 11→12→14→16→18 | 7 | Rùa, Heo rừng, Vua (boss) | Dơi 39%, Vua (boss) 23%, Heo rừng 11% |
| 4 | 11→13→14→16→18 | 9 | Slime tím, Gà | Dơi 47%, Vua (boss) 28%, quái con (m) 18% |
| 5 | 11→14→16→18→21 | 11 | Gấu mèo, Cục băng | Dơi 63%, Vua (boss) 17%, quái con (m) 11% |
| 6 | 11→13→15→18→21 | 5 | – | Dơi 72%, Vua (boss) 15%, quái con (m) 9% |
| 7 | 12→13→15→18→20 | 7 | – | Dơi 29%, Vua (boss) 21%, Rùa 16% |
| 8 | 12→14→15→18→20 | 9 | – | Dơi 46%, Vua (boss) 26%, quái con (m) 17% |
| 9 | 12→15→17→20→23 | 11 | – | Dơi 62%, Vua (boss) 15%, quái con (m) 9% |
| 10 | 12→14→17→19→23 | 5 | – | Dơi 63%, Vua (boss) 17%, quái con (m) 8% |
| 11 | 13→14→17→19→22 | 7 | – | Dơi 29%, Vua (boss) 21%, quái con (m) 19% |
| 12 | 13→15→17→19→22 | 9 | – | Dơi 42%, Vua (boss) 20%, quái con (m) 14% |
| 13 | 13→16→19→21→24 | 11 | – | Dơi 68%, Vua (boss) 12%, quái con (m) 9% |
| 14 | 12→15→18→21→24 | 5 | – | Dơi 62%, Vua (boss) 12%, quái con (m) 11% |
| 15 | 13→15→18→21→23 | 7 | – | Dơi 25%, Rùa 20%, Vua (boss) 18% |
| 16 | 13→16→18→21→23 | 9 | – | Dơi 39%, Vua (boss) 26%, quái con (m) 17% |
| 17 | 13→17→20→23→24 | 11 | – | Dơi 62%, Vua (boss) 13%, quái con (m) 11% |
| 18 | 14→16→19→22→24 | 7 | – | Dơi 23%, Vua (boss) 20%, Rùa 17% |
| 19 | 14→17→19→22→24 | 9 | – | Dơi 34%, Vua (boss) 26%, quái con (m) 15% |
| 20 | 14→18→21→24→24 | 11 | – | Dơi 54%, Vua (boss) 11%, quái con (m) 8% |

## 3. Yếu tố dễ thắng / dễ thua (mọi lượt ngẫu nhiên, 20 level)

So tỉ lệ thắng của các lượt có / không có yếu tố đó (ba lô lúc vào trận cuối). Chênh lệch dương = giúp thắng.

| Yếu tố | Có | Thắng khi có | Thắng khi không | Chênh lệch |
|---|---|---|---|---|
| Có đồ bắn được quái bay | 66% lượt | 44% | 41% | +2 điểm |
| Cấp đồ TB ≥ 2 (đã ghép nhiều) | 3% lượt | 41% | 43% | -2 điểm |
| Từ 4 đồ tấn công trở lên | 98% lượt | 44% | 0% | +44 điểm |
| Tiêu nhiều xu (≥ 67, trung vị) | 51% lượt | 63% | 22% | +42 điểm |

Từng món đồ (có trong ba lô trận cuối):

| Món | Có trong | Thắng khi có | Thắng khi không | Chênh lệch |
|---|---|---|---|---|
| Bóng nước | 86% lượt | 48% | 11% | +37 điểm |
| Gà cao su | 45% lượt | 58% | 30% | +28 điểm |
| Bóng tennis | 96% lượt | 44% | 24% | +20 điểm |
| Dây thừng | 41% lượt | 49% | 38% | +11 điểm |
| Bóng bùn | 54% lượt | 48% | 37% | +10 điểm |
| Bánh xương | 42% lượt | 49% | 39% | +10 điểm |
| Boomerang xương | 76% lượt | 45% | 36% | +8 điểm |
| Đĩa frisbee | 48% lượt | 45% | 41% | +4 điểm |
| Cá đồ chơi | 75% lượt | 42% | 44% | -2 điểm |
| Hũ bánh | 5% lượt | 35% | 43% | -8 điểm |
| Túi hạt | 26% lượt | 36% | 45% | -9 điểm |
| Vỏ chuối | 41% lượt | 33% | 50% | -17 điểm |

Quái làm thua nhiều nhất (mọi lượt ngẫu nhiên):

| Quái | % máu bị mất do nó | % lượt thua nó ra đòn cuối |
|---|---|---|
| Dơi | 49% | 6% |
| Vua (boss) | 17% | 46% |
| quái con (m) | 12% | 14% |
| Rùa | 4% | 8% |
| quái con (p) | 4% | 4% |
| Heo rừng | 4% | 7% |
| Slime đỏ | 3% | 3% |
| Slime xanh | 3% | 6% |
| Khỉ | 2% | 3% |
| Cục băng | 1% | 1% |
| Slime tím | 0% | 1% |
| Gà | 0% | 1% |
| Gấu mèo | 0% | 0% |

## 4. Theo túi khởi đầu (bot giỏi / ngẫu nhiên)

| Level | Túi 1 | Túi 2 | Túi 3 |
|---|---|---|---|
| 1 | Khởi đầu GD: 94% / 73% | – | – |
| 2 | Splash Start: 75% / 69% | Muddy Paws: 81% / 74% | Classic: 81% / 81% |
| 3 | Pellet Party: 69% / 62% | Shell Cracker: 66% / 53% | Classic: 62% / 70% |
| 4 | Push Back: 50% / 62% | Slow & Steady: 47% / 44% | Classic: 44% / 33% |
| 5 | Hard Hitters: 41% / 35% | Splash Guard: 50% / 35% | Classic: 50% / 38% |
| 6 | Splash Start: 69% / 41% | Muddy Paws: 78% / 57% | Classic: 66% / 61% |
| 7 | Pellet Party: 56% / 41% | Shell Cracker: 50% / 42% | Classic: 53% / 50% |
| 8 | Push Back: 41% / 63% | Slow & Steady: 25% / 35% | Classic: 38% / 36% |
| 9 | Hard Hitters: 38% / 26% | Splash Guard: 50% / 43% | Classic: 53% / 46% |
| 10 | Splash Start: 34% / 27% | Muddy Paws: 41% / 25% | Classic: 44% / 35% |
| 11 | Pellet Party: 53% / 42% | Shell Cracker: 66% / 38% | Classic: 66% / 43% |
| 12 | Push Back: 41% / 43% | Slow & Steady: 41% / 42% | Classic: 41% / 41% |
| 13 | Hard Hitters: 44% / 31% | Splash Guard: 59% / 69% | Classic: 56% / 56% |
| 14 | Splash Start: 34% / 14% | Muddy Paws: 38% / 34% | Classic: 47% / 42% |
| 15 | Pellet Party: 31% / 46% | Shell Cracker: 34% / 27% | Classic: 38% / 29% |
| 16 | Push Back: 44% / 37% | Slow & Steady: 41% / 39% | Classic: 41% / 54% |
| 17 | Hard Hitters: 44% / 32% | Splash Guard: 56% / 38% | Classic: 53% / 47% |
| 18 | Pellet Party: 50% / 37% | Shell Cracker: 50% / 26% | Classic: 53% / 23% |
| 19 | Push Back: 28% / 23% | Slow & Steady: 22% / 29% | Classic: 16% / 23% |
| 20 | Hard Hitters: 22% / 19% | Splash Guard: 34% / 26% | Classic: 44% / 14% |

Mọi lượt chơi: `docs/superpowers/evidence/m55-playtest-m59.csv`.
