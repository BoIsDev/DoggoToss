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
| 3 Shell Shock | **Vừa** | **55** | 60% | -5 | 59% (68) | w1: 3%, w3: 7%, w4: 6%, w5: 29% | 59% | 0% | 6:22 | 5:22 | 61 | 1.8 |
| 4 Slippery Tricks | **Khó** | **49** | 54% | -5 | 38% (63) | w4: 3%, w5: 48% | 40% | 0% | 5:50 | 5:43 | 54 | 2.0 |
| 5 Last Stand | **Khó** | **44** | 40% | +4 | 48% (61) | w4: 2%, w5: 54% | 52% | 0% | 5:51 | 5:50 | 43 | 2.3 |
| 6 Bat Cave | **Vừa** | **58** | 58% | +0 | 54% (68) | w4: 1%, w5: 41% | 74% | 0% | 5:36 | 5:36 | 20 | 1.7 |
| 7 Hard Shells | **Vừa** | **50** | 52% | -2 | 54% (65) | w2: 4%, w3: 5%, w4: 2%, w5: 39% | 66% | 0% | 6:35 | 5:49 | 64 | 2.0 |
| 8 Sticky Business | **Vừa** | **52** | 48% | +4 | 53% (72) | w4: 5%, w5: 43% | 62% | 0% | 5:53 | 5:48 | 64 | 1.9 |
| 9 Stampede | **Khó** | **42** | 44% | -2 | 44% (62) | w4: 4%, w5: 54% | 52% | 0% | 6:01 | 5:56 | 35 | 2.4 |
| 10 Moonlit Wings | **Khó** | **38** | 34% | +4 | 43% (70) | w5: 62% | 41% | 0% | 5:26 | 5:03 | 16 | 2.6 |
| 11 Iron Shells | **Vừa** | **57** | 50% | +7 | 58% (73) | w1: 3%, w2: 2%, w3: 3%, w4: 1%, w5: 34% | 69% | 0% | 6:29 | 5:47 | 63 | 1.8 |
| 12 Splash Zone | **Khó** | **48** | 46% | +2 | 50% (66) | w3: 3%, w4: 7%, w5: 42% | 51% | 0% | 6:13 | 5:47 | 60 | 2.1 |
| 13 King's Guard | **Rất khó** | **26** | 42% | -16 | 23% (53) | w3: 1%, w4: 7%, w5: 66% | 35% | 0% | 6:20 | 5:57 | 29 | 3.8 |
| 14 Bat Storm | **Khó** | **34** | 38% | -4 | 50% (68) | w5: 66% | 56% | 0% | 5:20 | 4:54 | 21 | 2.9 |
| 15 Rock Wall | **Rất khó** | **26** | 30% | -4 | 32% (65) | w1: 9%, w2: 8%, w3: 8%, w4: 12%, w5: 37% | 27% | 0% | 7:14 | 5:12 | 51 | 3.8 |
| 16 Slime Party | **Khó** | **41** | 44% | -3 | 33% (58) | w3: 1%, w4: 8%, w5: 50% | 47% | 0% | 6:28 | 6:05 | 56 | 2.4 |
| 17 Royal Rumble | **Khó** | **39** | 40% | -1 | 56% (62) | w4: 4%, w5: 57% | 51% | 0% | 5:54 | 5:28 | 21 | 2.6 |
| 18 Fortress | **Khó** | **33** | 36% | -3 | 41% (68) | w1: 4%, w2: 5%, w3: 1%, w4: 12%, w5: 45% | 44% | 0% | 6:59 | 5:47 | 37 | 3.0 |
| 19 Trick Shot | **Khó** | **38** | 32% | +6 | 34% (64) | w3: 1%, w4: 8%, w5: 53% | 33% | 0% | 6:25 | 6:04 | 43 | 2.6 |
| 20 Final Showdown | **Rất khó** | **27** | 25% | +2 | 32% (57) | w3: 1%, w4: 8%, w5: 64% | 31% | 0% | 6:15 | 5:54 | 19 | 3.7 |

Số lần thử TB để thắng = 1 ÷ tỉ lệ thắng ngẫu nhiên. HP tối đa của Doggo: 100.
\* Build đúng = lượt ngẫu nhiên mà ba lô trận cuối có đồ bắn được quái bay và ít nhất một đồ đã ghép lên cấp 2 (số trong ngoặc: bao nhiêu lượt như vậy).

**Trúng mục tiêu (±7 điểm): 19/20 level.**

## 2. Quái theo level

| Level | Số quái w1→w5 | Số loại | Loại mới | Quái gây mất máu nhiều nhất (lượt ngẫu nhiên) |
|---|---|---|---|---|
| 1 | 8→10→12→14→16 | 3 | Slime xanh, Slime đỏ, Khỉ | Slime đỏ 48%, Slime xanh 33%, Khỉ 19% |
| 2 | 10→12→14→16→18 | 4 | Dơi | Dơi 78%, Slime đỏ 9%, Slime xanh 7% |
| 3 | 11→12→14→16→18 | 7 | Rùa, Heo rừng, Vua (boss) | Dơi 35%, Vua (boss) 22%, quái con (m) 16% |
| 4 | 11→13→14→16→18 | 9 | Slime tím, Gà | Dơi 46%, Vua (boss) 32%, quái con (m) 15% |
| 5 | 11→14→16→18→21 | 11 | Gấu mèo, Cục băng | Dơi 66%, Vua (boss) 14%, quái con (m) 13% |
| 6 | 11→13→15→18→21 | 5 | – | Dơi 84%, quái con (m) 9%, Vua (boss) 6% |
| 7 | 12→13→15→18→20 | 7 | – | Dơi 33%, Vua (boss) 24%, quái con (m) 17% |
| 8 | 12→14→15→18→20 | 9 | – | Dơi 47%, Vua (boss) 26%, quái con (m) 17% |
| 9 | 12→15→17→20→23 | 11 | – | Dơi 68%, Vua (boss) 13%, quái con (m) 12% |
| 10 | 12→14→17→19→23 | 5 | – | Dơi 98%, Vua (boss) 1%, quái con (m) 1% |
| 11 | 13→14→17→19→22 | 7 | – | Dơi 36%, Vua (boss) 23%, quái con (m) 20% |
| 12 | 13→15→17→19→22 | 9 | – | Dơi 46%, Vua (boss) 19%, quái con (m) 12% |
| 13 | 13→16→19→21→24 | 11 | – | Dơi 72%, Vua (boss) 10%, quái con (m) 9% |
| 14 | 12→15→18→21→24 | 5 | – | Dơi 99%, Vua (boss) 1% |
| 15 | 13→15→18→21→23 | 7 | – | Dơi 28%, Rùa 19%, Vua (boss) 15% |
| 16 | 13→16→18→21→23 | 9 | – | Dơi 47%, Vua (boss) 22%, quái con (m) 14% |
| 17 | 13→17→20→23→24 | 11 | – | Dơi 94%, quái con (m) 3%, Vua (boss) 1% |
| 18 | 14→16→19→22→24 | 7 | – | Dơi 48%, quái con (m) 14%, Vua (boss) 13% |
| 19 | 14→17→19→22→24 | 9 | – | Dơi 51%, Vua (boss) 24%, quái con (m) 12% |
| 20 | 14→18→21→24→24 | 11 | – | Dơi 86%, quái con (m) 5%, Vua (boss) 4% |

## 3. Yếu tố dễ thắng / dễ thua (mọi lượt ngẫu nhiên, 20 level)

So tỉ lệ thắng của các lượt có / không có yếu tố đó (ba lô lúc vào trận cuối). Chênh lệch dương = giúp thắng.

| Yếu tố | Có | Thắng khi có | Thắng khi không | Chênh lệch |
|---|---|---|---|---|
| Có đồ bắn được quái bay | 66% lượt | 48% | 39% | +9 điểm |
| Cấp đồ TB ≥ 2 (đã ghép nhiều) | 3% lượt | 42% | 45% | -3 điểm |
| Từ 4 đồ tấn công trở lên | 99% lượt | 46% | 0% | +46 điểm |
| Tiêu nhiều xu (≥ 68, trung vị) | 50% lượt | 64% | 26% | +38 điểm |

Từng món đồ (có trong ba lô trận cuối):

| Món | Có trong | Thắng khi có | Thắng khi không | Chênh lệch |
|---|---|---|---|---|
| Bóng nước | 83% lượt | 50% | 20% | +30 điểm |
| Gà cao su | 44% lượt | 60% | 33% | +27 điểm |
| Bóng tennis | 96% lượt | 46% | 28% | +18 điểm |
| Đĩa frisbee | 46% lượt | 51% | 40% | +12 điểm |
| Bánh xương | 42% lượt | 51% | 41% | +10 điểm |
| Bóng bùn | 50% lượt | 49% | 41% | +8 điểm |
| Dây thừng | 41% lượt | 49% | 42% | +7 điểm |
| Boomerang xương | 87% lượt | 46% | 39% | +6 điểm |
| Túi hạt | 27% lượt | 41% | 46% | -5 điểm |
| Cá đồ chơi | 79% lượt | 43% | 51% | -8 điểm |
| Hũ bánh | 5% lượt | 37% | 45% | -8 điểm |
| Vỏ chuối | 37% lượt | 31% | 53% | -22 điểm |

Quái làm thua nhiều nhất (mọi lượt ngẫu nhiên):

| Quái | % máu bị mất do nó | % lượt thua nó ra đòn cuối |
|---|---|---|
| Dơi | 62% | 22% |
| Vua (boss) | 13% | 35% |
| quái con (m) | 10% | 16% |
| Rùa | 3% | 7% |
| quái con (p) | 3% | 3% |
| Slime đỏ | 3% | 4% |
| Heo rừng | 2% | 5% |
| Slime xanh | 2% | 4% |
| Khỉ | 1% | 2% |
| Cục băng | 0% | 1% |
| Gà | 0% | 1% |
| Slime tím | 0% | 1% |

## 4. Theo túi khởi đầu (bot giỏi / ngẫu nhiên)

| Level | Túi 1 | Túi 2 | Túi 3 |
|---|---|---|---|
| 1 | Khởi đầu GD: 94% / 73% | – | – |
| 2 | Splash Start: 91% / 72% | Double Trouble: 78% / 61% | Classic: 81% / 81% |
| 3 | Pellet Party: 62% / 54% | Shell Cracker: 66% / 57% | Classic: 50% / 55% |
| 4 | Push Back: 62% / 73% | Big Bite: 34% / 31% | Classic: 22% / 41% |
| 5 | Hard Hitters: 47% / 44% | Splash Guard: 56% / 41% | Classic: 53% / 47% |
| 6 | Splash Start: 75% / 62% | Double Trouble: 75% / 49% | Classic: 72% / 65% |
| 7 | Pellet Party: 66% / 53% | Shell Cracker: 66% / 48% | Classic: 66% / 50% |
| 8 | Push Back: 84% / 70% | Big Bite: 50% / 41% | Classic: 53% / 48% |
| 9 | Hard Hitters: 44% / 36% | Splash Guard: 53% / 40% | Classic: 59% / 54% |
| 10 | Splash Start: 38% / 48% | Double Trouble: 41% / 33% | Classic: 44% / 32% |
| 11 | Pellet Party: 75% / 58% | Shell Cracker: 66% / 51% | Classic: 66% / 64% |
| 12 | Push Back: 75% / 74% | Big Bite: 38% / 26% | Classic: 41% / 44% |
| 13 | Hard Hitters: 22% / 14% | Splash Guard: 38% / 31% | Classic: 47% / 31% |
| 14 | Splash Start: 59% / 28% | Double Trouble: 47% / 34% | Classic: 62% / 42% |
| 15 | Pellet Party: 19% / 32% | Shell Cracker: 31% / 24% | Classic: 31% / 23% |
| 16 | Push Back: 66% / 63% | Big Bite: 41% / 15% | Classic: 34% / 46% |
| 17 | Hard Hitters: 41% / 50% | Splash Guard: 59% / 38% | Classic: 53% / 29% |
| 18 | Pellet Party: 41% / 44% | Shell Cracker: 50% / 26% | Classic: 41% / 23% |
| 19 | Push Back: 59% / 57% | Big Bite: 16% / 11% | Classic: 25% / 47% |
| 20 | Hard Hitters: 28% / 27% | Splash Guard: 28% / 30% | Classic: 38% / 21% |

Mọi lượt chơi: `docs/superpowers/evidence/m55-playtest-pass3.csv`.
