# M54 — Bot tự chơi 20 level: thắng/thua, thời gian, độ khó, yếu tố thắng/thua

Tạo bởi `PlaytestStats` trên `main` hiện tại (mô phỏng không hình, đúng luật game, không hồi sinh). Mỗi level:
- **Ngẫu nhiên**: 100 lượt, chọn túi khởi đầu ngẫu nhiên, mua đồ ngẫu nhiên trong số đồ đủ tiền và vừa ba lô (có lúc dừng sớm, có lúc reroll) — giống người chơi đang thử.
- **Giỏi**: bot mua hợp lý (BuyerBot), 32 lượt mỗi túi — mức trần.
- **Không mua**: chỉ túi khởi đầu, 8 lượt mỗi túi — mức sàn.
Tổng 4320 lượt. Thời gian trận đo từ mô phỏng (60 tick/giây); thời gian qua màn = các trận + ước 25 giây chuẩn bị mỗi wave.

Độ khó (theo tỉ lệ thắng của lượt ngẫu nhiên): Dễ ≥70% · Vừa 50–69% · Khó 30–49% · Rất khó 15–29% · Cực khó <15%.

## 1. Bảng tổng theo level

| Level | Độ khó | Thắng / 100 lượt ngẫu nhiên | Mục tiêu | Lệch | Thắng khi build đúng* | Thua ở wave | Bot giỏi thắng | Không mua thắng | Thời gian qua màn (thắng) | Thời gian lượt thua | HP còn khi thắng | Số lần thử TB để thắng |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 Backyard | **Dễ** | **73** | 72% | +1 | 77% (83) | w3: 1%, w4: 10%, w5: 16% | 94% | 0% | 5:22 | 4:47 | 83 | 1.4 |
| 2 Night Flyers | **Dễ** | **70** | 66% | +4 | 74% (66) | w3: 4%, w4: 12%, w5: 14% | 83% | 0% | 5:36 | 4:45 | 38 | 1.4 |
| 3 Shell Shock | **Vừa** | **68** | 60% | +8 | 76% (68) | w1: 3%, w3: 3%, w4: 5%, w5: 21% | 72% | 0% | 6:13 | 5:15 | 67 | 1.5 |
| 4 Slippery Tricks | **Khó** | **49** | 54% | -5 | 38% (63) | w4: 3%, w5: 48% | 40% | 0% | 5:50 | 5:43 | 54 | 2.0 |
| 5 Last Stand | **Khó** | **33** | 40% | -7 | 31% (61) | w4: 4%, w5: 63% | 42% | 0% | 5:57 | 5:51 | 41 | 3.0 |
| 6 Bat Cave | **Vừa** | **58** | 58% | +0 | 54% (68) | w4: 1%, w5: 41% | 74% | 0% | 5:36 | 5:36 | 20 | 1.7 |
| 7 Hard Shells | **Khó** | **45** | 52% | -7 | 47% (64) | w1: 2%, w2: 4%, w3: 5%, w4: 4%, w5: 40% | 51% | 0% | 6:41 | 5:43 | 58 | 2.2 |
| 8 Sticky Business | **Khó** | **41** | 48% | -7 | 40% (72) | w4: 7%, w5: 52% | 52% | 0% | 6:02 | 5:49 | 65 | 2.4 |
| 9 Stampede | **Khó** | **42** | 44% | -2 | 44% (62) | w4: 4%, w5: 54% | 52% | 0% | 6:01 | 5:56 | 35 | 2.4 |
| 10 Moonlit Wings | **Rất khó** | **28** | 34% | -6 | 34% (70) | w5: 72% | 26% | 0% | 5:29 | 5:07 | 14 | 3.6 |
| 11 Iron Shells | **Khó** | **41** | 50% | -9 | 43% (72) | w1: 4%, w2: 2%, w3: 4%, w4: 4%, w5: 45% | 59% | 0% | 6:39 | 5:49 | 59 | 2.4 |
| 12 Splash Zone | **Khó** | **48** | 46% | +2 | 50% (66) | w3: 3%, w4: 7%, w5: 42% | 51% | 0% | 6:13 | 5:47 | 60 | 2.1 |
| 13 King's Guard | **Vừa** | **57** | 42% | +15 | 57% (53) | w4: 2%, w5: 41% | 53% | 0% | 6:04 | 5:58 | 34 | 1.8 |
| 14 Bat Storm | **Khó** | **44** | 38% | +6 | 63% (68) | w5: 56% | 55% | 0% | 5:20 | 4:49 | 22 | 2.3 |
| 15 Rock Wall | **Khó** | **41** | 30% | +11 | 49% (67) | w1: 6%, w2: 5%, w3: 7%, w4: 8%, w5: 33% | 43% | 0% | 6:58 | 5:20 | 54 | 2.4 |
| 16 Slime Party | **Khó** | **41** | 44% | -3 | 33% (58) | w3: 1%, w4: 8%, w5: 50% | 47% | 0% | 6:28 | 6:05 | 56 | 2.4 |
| 17 Royal Rumble | **Khó** | **39** | 40% | -1 | 56% (62) | w4: 4%, w5: 57% | 51% | 0% | 5:54 | 5:28 | 21 | 2.6 |
| 18 Fortress | **Khó** | **33** | 36% | -3 | 41% (68) | w1: 4%, w2: 5%, w3: 1%, w4: 12%, w5: 45% | 44% | 0% | 6:59 | 5:47 | 37 | 3.0 |
| 19 Trick Shot | **Rất khó** | **23** | 32% | -9 | 22% (64) | w2: 1%, w3: 1%, w4: 15%, w5: 60% | 25% | 0% | 6:34 | 6:03 | 46 | 4.3 |
| 20 Final Showdown | **Rất khó** | **27** | 25% | +2 | 32% (57) | w3: 1%, w4: 8%, w5: 64% | 31% | 0% | 6:15 | 5:54 | 19 | 3.7 |

Số lần thử TB để thắng = 1 ÷ tỉ lệ thắng ngẫu nhiên. HP tối đa của Doggo: 100.
\* Build đúng = lượt ngẫu nhiên mà ba lô trận cuối có đồ bắn được quái bay và ít nhất một đồ đã ghép lên cấp 2 (số trong ngoặc: bao nhiêu lượt như vậy).

**Trúng mục tiêu (±7 điểm): 15/20 level.**

## 2. Quái theo level

| Level | Số quái w1→w5 | Số loại | Loại mới | Quái gây mất máu nhiều nhất (lượt ngẫu nhiên) |
|---|---|---|---|---|
| 1 | 8→10→12→14→16 | 3 | Slime xanh, Slime đỏ, Khỉ | Slime đỏ 48%, Slime xanh 33%, Khỉ 19% |
| 2 | 10→12→14→16→18 | 4 | Dơi | Dơi 78%, Slime đỏ 9%, Slime xanh 7% |
| 3 | 11→12→14→16→18 | 7 | Rùa, Heo rừng, Vua (boss) | Dơi 43%, Vua (boss) 16%, quái con (m) 12% |
| 4 | 11→13→14→16→18 | 9 | Slime tím, Gà | Dơi 46%, Vua (boss) 32%, quái con (m) 15% |
| 5 | 11→14→16→18→21 | 11 | Gấu mèo, Cục băng | Dơi 64%, quái con (m) 14%, Vua (boss) 11% |
| 6 | 11→13→15→18→21 | 5 | – | Dơi 84%, quái con (m) 9%, Vua (boss) 6% |
| 7 | 12→13→15→18→20 | 7 | – | Dơi 30%, Vua (boss) 26%, Rùa 13% |
| 8 | 12→14→15→18→20 | 9 | – | Dơi 43%, Vua (boss) 26%, quái con (m) 16% |
| 9 | 12→15→17→20→23 | 11 | – | Dơi 68%, Vua (boss) 13%, quái con (m) 12% |
| 10 | 12→14→17→19→23 | 5 | – | Dơi 98%, quái con (m) 2%, Vua (boss) 1% |
| 11 | 13→14→17→19→22 | 7 | – | Dơi 30%, Vua (boss) 24%, quái con (m) 18% |
| 12 | 13→15→17→19→22 | 9 | – | Dơi 46%, Vua (boss) 19%, quái con (m) 12% |
| 13 | 13→16→19→21→24 | 11 | – | Dơi 79%, quái con (m) 9%, Vua (boss) 7% |
| 14 | 12→15→18→21→24 | 5 | – | Dơi 100% |
| 15 | 13→15→18→21→23 | 7 | – | Dơi 33%, Rùa 17%, Vua (boss) 15% |
| 16 | 13→16→18→21→23 | 9 | – | Dơi 47%, Vua (boss) 22%, quái con (m) 14% |
| 17 | 13→17→20→23→24 | 11 | – | Dơi 94%, quái con (m) 3%, Vua (boss) 1% |
| 18 | 14→16→19→22→24 | 7 | – | Dơi 48%, quái con (m) 14%, Vua (boss) 13% |
| 19 | 14→17→19→22→24 | 9 | – | Dơi 47%, Vua (boss) 18%, quái con (m) 15% |
| 20 | 14→18→21→24→24 | 11 | – | Dơi 86%, quái con (m) 5%, Vua (boss) 4% |

## 3. Yếu tố dễ thắng / dễ thua (mọi lượt ngẫu nhiên, 20 level)

So tỉ lệ thắng của các lượt có / không có yếu tố đó (ba lô lúc vào trận cuối). Chênh lệch dương = giúp thắng.

| Yếu tố | Có | Thắng khi có | Thắng khi không | Chênh lệch |
|---|---|---|---|---|
| Có đồ bắn được quái bay | 66% lượt | 48% | 38% | +10 điểm |
| Cấp đồ TB ≥ 2 (đã ghép nhiều) | 3% lượt | 48% | 45% | +3 điểm |
| Từ 4 đồ tấn công trở lên | 99% lượt | 46% | 0% | +46 điểm |
| Tiêu nhiều xu (≥ 68, trung vị) | 50% lượt | 64% | 26% | +37 điểm |

Từng món đồ (có trong ba lô trận cuối):

| Món | Có trong | Thắng khi có | Thắng khi không | Chênh lệch |
|---|---|---|---|---|
| Bóng nước | 83% lượt | 50% | 19% | +31 điểm |
| Gà cao su | 44% lượt | 60% | 33% | +27 điểm |
| Bóng tennis | 96% lượt | 46% | 29% | +17 điểm |
| Đĩa frisbee | 46% lượt | 51% | 40% | +12 điểm |
| Bánh xương | 42% lượt | 51% | 40% | +11 điểm |
| Bóng bùn | 50% lượt | 49% | 41% | +8 điểm |
| Dây thừng | 41% lượt | 49% | 43% | +6 điểm |
| Boomerang xương | 87% lượt | 46% | 41% | +5 điểm |
| Túi hạt | 27% lượt | 42% | 46% | -4 điểm |
| Hũ bánh | 5% lượt | 40% | 45% | -5 điểm |
| Cá đồ chơi | 79% lượt | 43% | 51% | -8 điểm |
| Vỏ chuối | 37% lượt | 30% | 54% | -24 điểm |

Quái làm thua nhiều nhất (mọi lượt ngẫu nhiên):

| Quái | % máu bị mất do nó | % lượt thua nó ra đòn cuối |
|---|---|---|
| Dơi | 62% | 22% |
| Vua (boss) | 13% | 34% |
| quái con (m) | 10% | 17% |
| quái con (p) | 3% | 4% |
| Rùa | 3% | 6% |
| Heo rừng | 3% | 6% |
| Slime đỏ | 2% | 3% |
| Slime xanh | 2% | 3% |
| Khỉ | 1% | 2% |
| Slime tím | 0% | 1% |
| Gà | 0% | 1% |
| Cục băng | 0% | 0% |

## 4. Theo túi khởi đầu (bot giỏi / ngẫu nhiên)

| Level | Túi 1 | Túi 2 | Túi 3 |
|---|---|---|---|
| 1 | Khởi đầu GD: 94% / 73% | – | – |
| 2 | Splash Start: 91% / 72% | Double Trouble: 78% / 61% | Classic: 81% / 81% |
| 3 | Pellet Party: 72% / 70% | Shell Cracker: 69% / 67% | Classic: 75% / 67% |
| 4 | Push Back: 62% / 73% | Big Bite: 34% / 31% | Classic: 22% / 41% |
| 5 | Hard Hitters: 25% / 35% | Splash Guard: 50% / 29% | Classic: 50% / 34% |
| 6 | Splash Start: 75% / 62% | Double Trouble: 75% / 49% | Classic: 72% / 65% |
| 7 | Pellet Party: 53% / 41% | Shell Cracker: 56% / 50% | Classic: 44% / 42% |
| 8 | Push Back: 72% / 67% | Big Bite: 41% / 19% | Classic: 44% / 42% |
| 9 | Hard Hitters: 44% / 36% | Splash Guard: 53% / 40% | Classic: 59% / 54% |
| 10 | Splash Start: 28% / 39% | Double Trouble: 12% / 19% | Classic: 38% / 26% |
| 11 | Pellet Party: 59% / 36% | Shell Cracker: 56% / 46% | Classic: 62% / 39% |
| 12 | Push Back: 75% / 74% | Big Bite: 38% / 26% | Classic: 41% / 44% |
| 13 | Hard Hitters: 47% / 41% | Splash Guard: 56% / 69% | Classic: 56% / 58% |
| 14 | Splash Start: 59% / 39% | Double Trouble: 53% / 47% | Classic: 53% / 46% |
| 15 | Pellet Party: 44% / 54% | Shell Cracker: 50% / 32% | Classic: 34% / 40% |
| 16 | Push Back: 66% / 63% | Big Bite: 41% / 15% | Classic: 34% / 46% |
| 17 | Hard Hitters: 41% / 50% | Splash Guard: 59% / 38% | Classic: 53% / 29% |
| 18 | Pellet Party: 41% / 44% | Shell Cracker: 50% / 26% | Classic: 41% / 23% |
| 19 | Push Back: 44% / 40% | Big Bite: 12% / 6% | Classic: 19% / 23% |
| 20 | Hard Hitters: 28% / 27% | Splash Guard: 28% / 30% | Classic: 38% / 21% |

Mọi lượt chơi: `docs/superpowers/evidence/m55-playtest-pass2.csv`.
