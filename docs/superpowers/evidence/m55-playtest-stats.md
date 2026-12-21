# M55 (sau cân bằng lại L2, L6–20) — Bot tự chơi 20 level: thắng/thua, thời gian, độ khó, yếu tố thắng/thua

Tạo bởi `PlaytestStats` trên `main` hiện tại (mô phỏng không hình, đúng luật game, không hồi sinh). Mỗi level:
- **Ngẫu nhiên**: 100 lượt, chọn túi khởi đầu ngẫu nhiên, mua đồ ngẫu nhiên trong số đồ đủ tiền và vừa ba lô (có lúc dừng sớm, có lúc reroll) — giống người chơi đang thử.
- **Giỏi**: bot mua hợp lý (BuyerBot), 32 lượt mỗi túi — mức trần.
- **Không mua**: chỉ túi khởi đầu, 8 lượt mỗi túi — mức sàn.
Tổng 4320 lượt. Thời gian trận đo từ mô phỏng (60 tick/giây); thời gian qua màn = các trận + ước 25 giây chuẩn bị mỗi wave.

Độ khó (theo tỉ lệ thắng của lượt ngẫu nhiên): Dễ ≥70% · Vừa 50–69% · Khó 30–49% · Rất khó 15–29% · Cực khó <15%.

## 1. Bảng tổng theo level

| Level | Độ khó | Thắng / 100 lượt ngẫu nhiên | Thua | Thua ở wave | Bot giỏi thắng | Không mua thắng | Thời gian qua màn (thắng) | Thời gian lượt thua | HP còn khi thắng | Số lần thử TB để thắng |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 Backyard | **Vừa** | **65** | 35 | w3: 5%, w4: 11%, w5: 19% | 88% | 0% | 5:26 | 4:37 | 81 | 1.5 |
| 2 Night Flyers | **Vừa** | **51** | 49 | w4: 31%, w5: 18% | 90% | 0% | 4:37 | 4:03 | 56 | 2.0 |
| 3 Shell Shock | **Vừa** | **51** | 49 | w1: 3%, w3: 6%, w4: 6%, w5: 34% | 55% | 0% | 6:13 | 5:25 | 27 | 2.0 |
| 4 Slippery Tricks | **Khó** | **33** | 67 | w5: 67% | 51% | 0% | 5:18 | 4:50 | 31 | 3.0 |
| 5 Last Stand | **Khó** | **40** | 60 | w3: 2%, w4: 39%, w5: 19% | 38% | 0% | 4:59 | 3:56 | 46 | 2.5 |
| 6 Bat Cave | **Vừa** | **59** | 41 | w4: 35%, w5: 6% | 77% | 0% | 4:40 | 3:45 | 75 | 1.7 |
| 7 Hard Shells | **Khó** | **46** | 54 | w2: 4%, w3: 5%, w4: 4%, w5: 41% | 57% | 0% | 6:25 | 5:47 | 31 | 2.2 |
| 8 Sticky Business | **Khó** | **46** | 54 | w4: 1%, w5: 53% | 41% | 0% | 5:26 | 4:57 | 35 | 2.2 |
| 9 Stampede | **Vừa** | **51** | 49 | w4: 29%, w5: 20% | 49% | 0% | 4:59 | 4:05 | 70 | 2.0 |
| 10 Moonlit Wings | **Khó** | **36** | 64 | w4: 39%, w5: 25% | 53% | 0% | 5:04 | 4:09 | 53 | 2.8 |
| 11 Iron Shells | **Khó** | **38** | 62 | w1: 4%, w2: 2%, w3: 4%, w4: 4%, w5: 48% | 54% | 0% | 6:33 | 5:46 | 28 | 2.6 |
| 12 Splash Zone | **Vừa** | **56** | 44 | w4: 1%, w5: 43% | 60% | 0% | 5:33 | 5:03 | 33 | 1.8 |
| 13 King's Guard | **Khó** | **43** | 57 | w3: 1%, w4: 33%, w5: 23% | 42% | 0% | 5:19 | 4:16 | 49 | 2.3 |
| 14 Bat Storm | **Rất khó** | **26** | 74 | w4: 40%, w5: 34% | 40% | 0% | 5:12 | 4:17 | 36 | 3.8 |
| 15 Rock Wall | **Khó** | **34** | 66 | w1: 4%, w2: 3%, w3: 11%, w4: 8%, w5: 40% | 39% | 0% | 6:50 | 5:36 | 31 | 2.9 |
| 16 Slime Party | **Vừa** | **59** | 41 | w4: 2%, w5: 39% | 68% | 0% | 5:50 | 5:22 | 31 | 1.7 |
| 17 Royal Rumble | **Khó** | **47** | 53 | w4: 26%, w5: 27% | 52% | 0% | 5:19 | 4:27 | 80 | 2.1 |
| 18 Fortress | **Khó** | **33** | 67 | w1: 3%, w2: 5%, w3: 2%, w4: 12%, w5: 45% | 50% | 0% | 6:53 | 5:51 | 31 | 3.0 |
| 19 Trick Shot | **Khó** | **42** | 58 | w4: 5%, w5: 53% | 49% | 0% | 6:03 | 5:29 | 41 | 2.4 |
| 20 Final Showdown | **Khó** | **33** | 67 | w4: 35%, w5: 32% | 40% | 0% | 5:39 | 4:37 | 48 | 3.0 |

Số lần thử TB để thắng = 1 ÷ tỉ lệ thắng ngẫu nhiên. HP tối đa của Doggo: 100.

## 2. Quái theo level

| Level | Số quái w1→w5 | Số loại | Loại mới | Quái gây mất máu nhiều nhất (lượt ngẫu nhiên) |
|---|---|---|---|---|
| 1 | 8→10→12→14→16 | 3 | Slime xanh, Slime đỏ, Khỉ | Slime đỏ 48%, Slime xanh 36%, Khỉ 17% |
| 2 | 10→12→14→16→18 | 4 | Dơi | Dơi 100% |
| 3 | 11→12→14→16→18 | 7 | Rùa, Heo rừng, Vua (boss) | Dơi 71%, quái con (m) 8%, Rùa 7% |
| 4 | 11→13→14→16→18 | 9 | Slime tím, Gà | Dơi 95%, Vua (boss) 3%, quái con (m) 2% |
| 5 | 11→14→16→18→21 | 11 | Gấu mèo, Cục băng | Dơi 100% |
| 6 | 11→13→15→18→21 | 5 | – | Dơi 100% |
| 7 | 12→13→15→18→20 | 7 | – | Dơi 68%, quái con (m) 10%, Vua (boss) 8% |
| 8 | 12→14→15→18→20 | 9 | – | Dơi 96%, Vua (boss) 3%, quái con (m) 1% |
| 9 | 12→15→17→20→23 | 11 | – | Dơi 100% |
| 10 | 12→14→17→19→23 | 5 | – | Dơi 100% |
| 11 | 13→14→17→19→22 | 7 | – | Dơi 66%, quái con (m) 10%, Rùa 8% |
| 12 | 13→15→17→19→22 | 9 | – | Dơi 98%, quái con (m) 1%, Vua (boss) 1% |
| 13 | 13→16→19→21→24 | 11 | – | Dơi 100% |
| 14 | 12→15→18→21→24 | 5 | – | Dơi 100% |
| 15 | 13→15→18→21→23 | 7 | – | Dơi 60%, Rùa 14%, quái con (m) 7% |
| 16 | 13→16→18→21→23 | 9 | – | Dơi 93%, Vua (boss) 3%, quái con (m) 3% |
| 17 | 13→17→20→23→24 | 11 | – | Dơi 100% |
| 18 | 14→16→19→22→24 | 7 | – | Dơi 59%, Rùa 11%, quái con (m) 9% |
| 19 | 14→17→19→22→24 | 9 | – | Dơi 89%, Vua (boss) 4%, quái con (m) 4% |
| 20 | 14→18→21→24→24 | 11 | – | Dơi 100% |

## 3. Yếu tố dễ thắng / dễ thua (mọi lượt ngẫu nhiên, 20 level)

So tỉ lệ thắng của các lượt có / không có yếu tố đó (ba lô lúc vào trận cuối). Chênh lệch dương = giúp thắng.

| Yếu tố | Có | Thắng khi có | Thắng khi không | Chênh lệch |
|---|---|---|---|---|
| Có đồ bắn được quái bay | 66% lượt | 60% | 15% | +45 điểm |
| Cấp đồ TB ≥ 2 (đã ghép nhiều) | 3% lượt | 58% | 44% | +14 điểm |
| Từ 4 đồ tấn công trở lên | 99% lượt | 45% | 0% | +45 điểm |
| Tiêu nhiều xu (≥ 65, trung vị) | 50% lượt | 64% | 25% | +38 điểm |

Từng món đồ (có trong ba lô trận cuối):

| Món | Có trong | Thắng khi có | Thắng khi không | Chênh lệch |
|---|---|---|---|---|
| Đĩa frisbee | 46% lượt | 71% | 21% | +50 điểm |
| Bóng tennis | 96% lượt | 45% | 23% | +22 điểm |
| Bóng nước | 83% lượt | 47% | 31% | +16 điểm |
| Boomerang xương | 87% lượt | 46% | 31% | +15 điểm |
| Bóng bùn | 49% lượt | 47% | 42% | +5 điểm |
| Bánh xương | 42% lượt | 45% | 44% | +2 điểm |
| Dây thừng | 40% lượt | 44% | 45% | -1 điểm |
| Gà cao su | 44% lượt | 43% | 45% | -2 điểm |
| Túi hạt | 27% lượt | 42% | 45% | -3 điểm |
| Cá đồ chơi | 78% lượt | 43% | 49% | -5 điểm |
| Hũ bánh | 5% lượt | 37% | 45% | -8 điểm |
| Vỏ chuối | 37% lượt | 26% | 55% | -29 điểm |

Quái làm thua nhiều nhất (mọi lượt ngẫu nhiên):

| Quái | % máu bị mất do nó | % lượt thua nó ra đòn cuối |
|---|---|---|
| Dơi | 86% | 68% |
| quái con (m) | 3% | 12% |
| Vua (boss) | 2% | 7% |
| Rùa | 2% | 5% |
| Slime đỏ | 2% | 2% |
| Slime xanh | 2% | 2% |
| Heo rừng | 2% | 3% |
| Khỉ | 1% | 1% |
| quái con (p) | 0% | 0% |
| Gà | 0% | 0% |
| Slime tím | 0% | 0% |

## 4. Theo túi khởi đầu (bot giỏi / ngẫu nhiên)

| Level | Túi 1 | Túi 2 | Túi 3 |
|---|---|---|---|
| 1 | Khởi đầu GD: 88% / 65% | – | – |
| 2 | Splash Start: 88% / 58% | Double Trouble: 94% / 42% | Classic: 88% / 54% |
| 3 | Pellet Party: 56% / 49% | Shell Cracker: 56% / 47% | Classic: 53% / 58% |
| 4 | Push Back: 50% / 30% | Big Bite: 50% / 42% | Classic: 53% / 26% |
| 5 | Hard Hitters: 34% / 41% | Splash Guard: 47% / 38% | Classic: 31% / 41% |
| 6 | Splash Start: 75% / 62% | Double Trouble: 78% / 60% | Classic: 78% / 55% |
| 7 | Pellet Party: 59% / 44% | Shell Cracker: 59% / 42% | Classic: 53% / 54% |
| 8 | Push Back: 41% / 53% | Big Bite: 44% / 43% | Classic: 38% / 42% |
| 9 | Hard Hitters: 47% / 59% | Splash Guard: 53% / 49% | Classic: 47% / 42% |
| 10 | Splash Start: 53% / 45% | Double Trouble: 53% / 28% | Classic: 53% / 35% |
| 11 | Pellet Party: 56% / 42% | Shell Cracker: 50% / 38% | Classic: 56% / 32% |
| 12 | Push Back: 62% / 57% | Big Bite: 53% / 53% | Classic: 66% / 59% |
| 13 | Hard Hitters: 44% / 59% | Splash Guard: 47% / 40% | Classic: 34% / 33% |
| 14 | Splash Start: 41% / 22% | Double Trouble: 38% / 29% | Classic: 41% / 27% |
| 15 | Pellet Party: 34% / 43% | Shell Cracker: 47% / 24% | Classic: 34% / 37% |
| 16 | Push Back: 69% / 50% | Big Bite: 66% / 52% | Classic: 69% / 73% |
| 17 | Hard Hitters: 50% / 56% | Splash Guard: 56% / 44% | Classic: 50% / 41% |
| 18 | Pellet Party: 50% / 37% | Shell Cracker: 47% / 26% | Classic: 53% / 33% |
| 19 | Push Back: 59% / 40% | Big Bite: 34% / 31% | Classic: 53% / 57% |
| 20 | Hard Hitters: 44% / 35% | Splash Guard: 44% / 33% | Classic: 31% / 32% |

Mọi lượt chơi: `docs/superpowers/evidence/m54-playtest-runs.csv`.
