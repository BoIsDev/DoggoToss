# M54 — Bot tự chơi 20 level: thắng/thua, thời gian, độ khó, yếu tố thắng/thua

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
| 2 Night Flyers | **Khó** | **42** | 58 | w4: 31%, w5: 27% | 81% | 0% | 4:42 | 4:10 | 57 | 2.4 |
| 3 Shell Shock | **Vừa** | **51** | 49 | w1: 3%, w3: 6%, w4: 6%, w5: 34% | 55% | 0% | 6:13 | 5:25 | 27 | 2.0 |
| 4 Slippery Tricks | **Khó** | **33** | 67 | w5: 67% | 51% | 0% | 5:18 | 4:50 | 31 | 3.0 |
| 5 Last Stand | **Khó** | **40** | 60 | w3: 2%, w4: 39%, w5: 19% | 38% | 0% | 4:59 | 3:56 | 46 | 2.5 |
| 6 Bat Cave | **Rất khó** | **27** | 73 | w4: 55%, w5: 18% | 43% | 0% | 4:49 | 3:39 | 27 | 3.7 |
| 7 Hard Shells | **Khó** | **34** | 66 | w1: 2%, w2: 4%, w3: 6%, w4: 7%, w5: 47% | 33% | 0% | 6:43 | 5:40 | 29 | 2.9 |
| 8 Sticky Business | **Khó** | **42** | 58 | w4: 2%, w5: 56% | 34% | 0% | 5:32 | 5:02 | 22 | 2.4 |
| 9 Stampede | **Khó** | **36** | 64 | w3: 2%, w4: 49%, w5: 13% | 27% | 0% | 5:12 | 3:58 | 41 | 2.8 |
| 10 Moonlit Wings | **Rất khó** | **27** | 73 | w3: 38%, w4: 21%, w5: 14% | 34% | 0% | 5:01 | 3:19 | 47 | 3.7 |
| 11 Iron Shells | **Rất khó** | **18** | 82 | w1: 5%, w2: 2%, w3: 5%, w4: 9%, w5: 61% | 29% | 0% | 6:53 | 5:55 | 27 | 5.6 |
| 12 Splash Zone | **Rất khó** | **28** | 72 | w3: 1%, w4: 1%, w5: 70% | 30% | 0% | 5:49 | 5:09 | 25 | 3.6 |
| 13 King's Guard | **Khó** | **35** | 65 | w3: 51%, w4: 4%, w5: 10% | 28% | 0% | 5:24 | 3:09 | 47 | 2.9 |
| 14 Bat Storm | **Rất khó** | **21** | 79 | w3: 48%, w4: 12%, w5: 19% | 30% | 0% | 5:03 | 3:20 | 35 | 4.8 |
| 15 Rock Wall | **Rất khó** | **27** | 73 | w1: 4%, w2: 2%, w3: 9%, w4: 11%, w5: 47% | 29% | 0% | 6:40 | 5:31 | 15 | 3.7 |
| 16 Slime Party | **Rất khó** | **19** | 81 | w3: 1%, w5: 80% | 29% | 0% | 5:54 | 5:24 | 40 | 5.3 |
| 17 Royal Rumble | **Rất khó** | **22** | 78 | w3: 58%, w4: 8%, w5: 12% | 22% | 0% | 5:25 | 3:12 | 43 | 4.5 |
| 18 Fortress | **Rất khó** | **25** | 75 | w2: 1%, w4: 22%, w5: 52% | 23% | 0% | 5:58 | 5:08 | 55 | 4.0 |
| 19 Trick Shot | **Rất khó** | **24** | 76 | w4: 52%, w5: 24% | 18% | 0% | 5:53 | 4:36 | 40 | 4.2 |
| 20 Final Showdown | **Cực khó** | **14** | 86 | w3: 59%, w4: 12%, w5: 15% | 22% | 0% | 5:35 | 3:22 | 44 | 7.1 |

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
| 7 | 12→13→15→18→20 | 7 | – | Dơi 63%, quái con (m) 8%, Heo rừng 7% |
| 8 | 12→14→15→18→20 | 9 | – | Dơi 96%, quái con (m) 1%, Vua (boss) 1% |
| 9 | 12→15→17→20→23 | 11 | – | Dơi 100% |
| 10 | 12→14→17→19→23 | 5 | – | Dơi 100% |
| 11 | 13→14→17→19→22 | 7 | – | Dơi 59%, quái con (m) 11%, Rùa 11% |
| 12 | 13→15→17→19→22 | 9 | – | Dơi 96%, quái con (p) 1%, Vua (boss) 1% |
| 13 | 13→16→19→21→24 | 11 | – | Dơi 100% |
| 14 | 12→15→18→21→24 | 5 | – | Dơi 100% |
| 15 | 13→15→18→21→23 | 7 | – | Dơi 76%, Rùa 10%, quái con (m) 4% |
| 16 | 13→16→18→21→23 | 9 | – | Dơi 96%, quái con (m) 2%, Vua (boss) 2% |
| 17 | 13→17→20→23→24 | 11 | – | Dơi 100% |
| 18 | 14→16→19→22→24 | 7 | – | Dơi 98%, Rùa 1%, Slime đỏ 0% |
| 19 | 14→17→19→22→24 | 9 | – | Dơi 98%, quái con (m) 1%, Vua (boss) 1% |
| 20 | 14→18→21→24→24 | 11 | – | Dơi 100% |

## 3. Yếu tố dễ thắng / dễ thua (mọi lượt ngẫu nhiên, 20 level)

So tỉ lệ thắng của các lượt có / không có yếu tố đó (ba lô lúc vào trận cuối). Chênh lệch dương = giúp thắng.

| Yếu tố | Có | Thắng khi có | Thắng khi không | Chênh lệch |
|---|---|---|---|---|
| Có đồ bắn được quái bay | 65% lượt | 44% | 8% | +36 điểm |
| Cấp đồ TB ≥ 2 (đã ghép nhiều) | 3% lượt | 51% | 31% | +20 điểm |
| Từ 4 đồ tấn công trở lên | 99% lượt | 32% | 0% | +32 điểm |
| Tiêu nhiều xu (≥ 62, trung vị) | 51% lượt | 50% | 12% | +38 điểm |

Từng món đồ (có trong ba lô trận cuối):

| Món | Có trong | Thắng khi có | Thắng khi không | Chênh lệch |
|---|---|---|---|---|
| Đĩa frisbee | 46% lượt | 55% | 12% | +43 điểm |
| Bóng tennis | 96% lượt | 32% | 18% | +14 điểm |
| Boomerang xương | 87% lượt | 33% | 23% | +10 điểm |
| Bóng nước | 82% lượt | 33% | 25% | +8 điểm |
| Bóng bùn | 45% lượt | 35% | 28% | +7 điểm |
| Bánh xương | 40% lượt | 35% | 29% | +6 điểm |
| Gà cao su | 43% lượt | 32% | 31% | +0 điểm |
| Túi hạt | 27% lượt | 31% | 32% | +0 điểm |
| Dây thừng | 38% lượt | 31% | 32% | -1 điểm |
| Hũ bánh | 4% lượt | 29% | 32% | -3 điểm |
| Cá đồ chơi | 77% lượt | 30% | 35% | -5 điểm |
| Vỏ chuối | 36% lượt | 18% | 39% | -22 điểm |

Quái làm thua nhiều nhất (mọi lượt ngẫu nhiên):

| Quái | % máu bị mất do nó | % lượt thua nó ra đòn cuối |
|---|---|---|
| Dơi | 90% | 79% |
| quái con (m) | 2% | 8% |
| Slime đỏ | 2% | 2% |
| Rùa | 2% | 3% |
| Slime xanh | 2% | 2% |
| Vua (boss) | 1% | 3% |
| Heo rừng | 1% | 2% |
| Khỉ | 1% | 1% |
| quái con (p) | 0% | 0% |
| Gà | 0% | 0% |
| Slime tím | 0% | 0% |

## 4. Theo túi khởi đầu (bot giỏi / ngẫu nhiên)

| Level | Túi 1 | Túi 2 | Túi 3 |
|---|---|---|---|
| 1 | Khởi đầu GD: 88% / 65% | – | – |
| 2 | Splash Start: 84% / 42% | Double Trouble: 81% / 37% | Classic: 78% / 50% |
| 3 | Pellet Party: 56% / 49% | Shell Cracker: 56% / 47% | Classic: 53% / 58% |
| 4 | Push Back: 50% / 30% | Big Bite: 50% / 42% | Classic: 53% / 26% |
| 5 | Hard Hitters: 34% / 41% | Splash Guard: 47% / 38% | Classic: 31% / 41% |
| 6 | Splash Start: 47% / 38% | Double Trouble: 38% / 26% | Classic: 44% / 16% |
| 7 | Pellet Party: 31% / 35% | Shell Cracker: 41% / 35% | Classic: 28% / 31% |
| 8 | Push Back: 31% / 43% | Big Bite: 38% / 35% | Classic: 34% / 48% |
| 9 | Hard Hitters: 25% / 38% | Splash Guard: 31% / 40% | Classic: 25% / 27% |
| 10 | Splash Start: 38% / 33% | Double Trouble: 31% / 25% | Classic: 34% / 23% |
| 11 | Pellet Party: 19% / 9% | Shell Cracker: 38% / 23% | Classic: 31% / 21% |
| 12 | Push Back: 28% / 29% | Big Bite: 22% / 29% | Classic: 41% / 26% |
| 13 | Hard Hitters: 28% / 48% | Splash Guard: 38% / 29% | Classic: 19% / 31% |
| 14 | Splash Start: 31% / 19% | Double Trouble: 31% / 21% | Classic: 28% / 23% |
| 15 | Pellet Party: 19% / 32% | Shell Cracker: 25% / 14% | Classic: 44% / 37% |
| 16 | Push Back: 31% / 20% | Big Bite: 28% / 12% | Classic: 28% / 24% |
| 17 | Hard Hitters: 22% / 38% | Splash Guard: 25% / 9% | Classic: 19% / 18% |
| 18 | Pellet Party: 34% / 40% | Shell Cracker: 12% / 7% | Classic: 22% / 20% |
| 19 | Push Back: 16% / 20% | Big Bite: 19% / 20% | Classic: 19% / 33% |
| 20 | Hard Hitters: 25% / 19% | Splash Guard: 25% / 11% | Classic: 16% / 14% |

Mọi lượt chơi: `docs/superpowers/evidence/m54-playtest-runs.csv`.
