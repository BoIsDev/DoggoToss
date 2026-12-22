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
| 2 Night Flyers | **Vừa** | **68** | 66% | +2 | 90% (69) | w5: 32% | 97% | 0% | 4:47 | 4:46 | 51 | 1.5 |
| 3 Shell Shock | **Vừa** | **69** | 60% | +9 | 75% (69) | w2: 2%, w3: 4%, w4: 3%, w5: 22% | 72% | 0% | 6:08 | 5:25 | 56 | 1.4 |
| 4 Slippery Tricks | **Khó** | **46** | 54% | -8 | 38% (63) | w4: 3%, w5: 51% | 52% | 0% | 5:42 | 5:38 | 45 | 2.2 |
| 5 Last Stand | **Khó** | **42** | 40% | +2 | 52% (61) | w4: 1%, w5: 57% | 42% | 0% | 5:40 | 5:21 | 20 | 2.4 |
| 6 Bat Cave | **Khó** | **49** | 58% | -9 | 72% (68) | w5: 51% | 61% | 0% | 4:49 | 4:25 | 48 | 2.0 |
| 7 Hard Shells | **Khó** | **42** | 52% | -10 | 45% (65) | w1: 1%, w2: 3%, w3: 6%, w4: 4%, w5: 44% | 55% | 0% | 6:37 | 5:49 | 52 | 2.4 |
| 8 Sticky Business | **Khó** | **44** | 48% | -4 | 44% (72) | w4: 7%, w5: 49% | 51% | 0% | 5:55 | 5:46 | 50 | 2.3 |
| 9 Stampede | **Khó** | **46** | 44% | +2 | 69% (62) | w4: 1%, w5: 53% | 55% | 0% | 5:38 | 5:06 | 26 | 2.2 |
| 10 Moonlit Wings | **Khó** | **33** | 34% | -1 | 47% (70) | w4: 39%, w5: 28% | 48% | 0% | 5:06 | 4:07 | 47 | 3.0 |
| 11 Iron Shells | **Khó** | **43** | 50% | -7 | 42% (73) | w1: 3%, w2: 2%, w3: 3%, w4: 6%, w5: 43% | 62% | 0% | 6:32 | 5:52 | 51 | 2.3 |
| 12 Splash Zone | **Khó** | **48** | 46% | +2 | 46% (67) | w3: 1%, w4: 5%, w5: 46% | 51% | 0% | 6:06 | 5:53 | 47 | 2.1 |
| 13 King's Guard | **Khó** | **37** | 42% | -5 | 70% (53) | w4: 1%, w5: 62% | 39% | 0% | 5:32 | 5:00 | 46 | 2.7 |
| 14 Bat Storm | **Khó** | **43** | 38% | +5 | 63% (68) | w4: 47%, w5: 10% | 55% | 0% | 5:04 | 3:48 | 43 | 2.3 |
| 15 Rock Wall | **Khó** | **43** | 30% | +13 | 51% (67) | w1: 4%, w2: 3%, w3: 11%, w4: 8%, w5: 31% | 45% | 0% | 6:50 | 5:21 | 46 | 2.3 |
| 16 Slime Party | **Khó** | **40** | 44% | -4 | 32% (59) | w3: 1%, w4: 3%, w5: 56% | 52% | 0% | 6:19 | 6:07 | 44 | 2.5 |
| 17 Royal Rumble | **Rất khó** | **29** | 40% | -11 | 48% (61) | w3: 32%, w4: 23%, w5: 16% | 29% | 0% | 5:34 | 3:41 | 40 | 3.4 |
| 18 Fortress | **Khó** | **34** | 36% | -2 | 39% (70) | w1: 3%, w2: 4%, w3: 2%, w4: 9%, w5: 48% | 47% | 0% | 6:51 | 5:52 | 17 | 2.9 |
| 19 Trick Shot | **Rất khó** | **28** | 32% | -4 | 23% (64) | w3: 1%, w4: 12%, w5: 59% | 22% | 0% | 6:25 | 5:59 | 27 | 3.6 |
| 20 Final Showdown | **Khó** | **30** | 25% | +5 | 52% (58) | w4: 33%, w5: 37% | 30% | 0% | 5:38 | 4:41 | 46 | 3.3 |

Số lần thử TB để thắng = 1 ÷ tỉ lệ thắng ngẫu nhiên. HP tối đa của Doggo: 100.
\* Build đúng = lượt ngẫu nhiên mà ba lô trận cuối có đồ bắn được quái bay và ít nhất một đồ đã ghép lên cấp 2 (số trong ngoặc: bao nhiêu lượt như vậy).

**Trúng mục tiêu (±7 điểm): 14/20 level.**

## 2. Quái theo level

| Level | Số quái w1→w5 | Số loại | Loại mới | Quái gây mất máu nhiều nhất (lượt ngẫu nhiên) |
|---|---|---|---|---|
| 1 | 8→10→12→14→16 | 3 | Slime xanh, Slime đỏ, Khỉ | Slime đỏ 48%, Slime xanh 33%, Khỉ 19% |
| 2 | 10→12→14→16→18 | 4 | Dơi | Dơi 100% |
| 3 | 11→12→14→16→18 | 7 | Rùa, Heo rừng, Vua (boss) | Dơi 58%, Vua (boss) 14%, Rùa 7% |
| 4 | 11→13→14→16→18 | 9 | Slime tím, Gà | Dơi 63%, Vua (boss) 18%, quái con (m) 14% |
| 5 | 11→14→16→18→21 | 11 | Gấu mèo, Cục băng | Dơi 94%, quái con (m) 3%, Vua (boss) 2% |
| 6 | 11→13→15→18→21 | 5 | – | Dơi 100% |
| 7 | 12→13→15→18→20 | 7 | – | Dơi 43%, Vua (boss) 21%, quái con (m) 12% |
| 8 | 12→14→15→18→20 | 9 | – | Dơi 62%, Vua (boss) 16%, quái con (m) 13% |
| 9 | 12→15→17→20→23 | 11 | – | Dơi 97%, Vua (boss) 2%, quái con (m) 1% |
| 10 | 12→14→17→19→23 | 5 | – | Dơi 100% |
| 11 | 13→14→17→19→22 | 7 | – | Dơi 43%, Vua (boss) 22%, quái con (m) 15% |
| 12 | 13→15→17→19→22 | 9 | – | Dơi 62%, Vua (boss) 15%, quái con (m) 11% |
| 13 | 13→16→19→21→24 | 11 | – | Dơi 100%, Gà 0% |
| 14 | 12→15→18→21→24 | 5 | – | Dơi 100% |
| 15 | 13→15→18→21→23 | 7 | – | Dơi 51%, Rùa 13%, Vua (boss) 9% |
| 16 | 13→16→18→21→23 | 9 | – | Dơi 66%, Vua (boss) 13%, quái con (m) 12% |
| 17 | 13→17→20→23→24 | 11 | – | Dơi 100% |
| 18 | 14→16→19→22→24 | 7 | – | Dơi 70%, quái con (m) 9%, Rùa 8% |
| 19 | 14→17→19→22→24 | 9 | – | Dơi 70%, quái con (m) 10%, Vua (boss) 10% |
| 20 | 14→18→21→24→24 | 11 | – | Dơi 100% |

## 3. Yếu tố dễ thắng / dễ thua (mọi lượt ngẫu nhiên, 20 level)

So tỉ lệ thắng của các lượt có / không có yếu tố đó (ba lô lúc vào trận cuối). Chênh lệch dương = giúp thắng.

| Yếu tố | Có | Thắng khi có | Thắng khi không | Chênh lệch |
|---|---|---|---|---|
| Có đồ bắn được quái bay | 66% lượt | 54% | 25% | +28 điểm |
| Cấp đồ TB ≥ 2 (đã ghép nhiều) | 3% lượt | 46% | 44% | +1 điểm |
| Từ 4 đồ tấn công trở lên | 99% lượt | 45% | 0% | +45 điểm |
| Tiêu nhiều xu (≥ 66, trung vị) | 51% lượt | 63% | 24% | +39 điểm |

Từng món đồ (có trong ba lô trận cuối):

| Món | Có trong | Thắng khi có | Thắng khi không | Chênh lệch |
|---|---|---|---|---|
| Đĩa frisbee | 46% lượt | 61% | 30% | +30 điểm |
| Bóng nước | 83% lượt | 48% | 26% | +22 điểm |
| Gà cao su | 44% lượt | 53% | 37% | +16 điểm |
| Bóng tennis | 96% lượt | 45% | 31% | +14 điểm |
| Bóng bùn | 49% lượt | 50% | 39% | +11 điểm |
| Bánh xương | 42% lượt | 49% | 41% | +8 điểm |
| Boomerang xương | 87% lượt | 45% | 41% | +4 điểm |
| Dây thừng | 40% lượt | 46% | 43% | +2 điểm |
| Túi hạt | 27% lượt | 44% | 44% | -1 điểm |
| Cá đồ chơi | 78% lượt | 43% | 50% | -7 điểm |
| Hũ bánh | 5% lượt | 38% | 45% | -7 điểm |
| Vỏ chuối | 37% lượt | 27% | 54% | -27 điểm |

Quái làm thua nhiều nhất (mọi lượt ngẫu nhiên):

| Quái | % máu bị mất do nó | % lượt thua nó ra đòn cuối |
|---|---|---|
| Dơi | 76% | 49% |
| Vua (boss) | 8% | 21% |
| quái con (m) | 6% | 13% |
| Rùa | 3% | 5% |
| Slime đỏ | 2% | 2% |
| Slime xanh | 2% | 3% |
| quái con (p) | 1% | 2% |
| Heo rừng | 1% | 3% |
| Khỉ | 1% | 1% |
| Gà | 0% | 0% |
| Slime tím | 0% | 0% |
| Cục băng | 0% | 0% |

## 4. Theo túi khởi đầu (bot giỏi / ngẫu nhiên)

| Level | Túi 1 | Túi 2 | Túi 3 |
|---|---|---|---|
| 1 | Khởi đầu GD: 94% / 73% | – | – |
| 2 | Splash Start: 97% / 78% | Double Trouble: 97% / 55% | Classic: 97% / 73% |
| 3 | Pellet Party: 81% / 76% | Shell Cracker: 75% / 67% | Classic: 59% / 64% |
| 4 | Push Back: 81% / 76% | Big Bite: 34% / 22% | Classic: 41% / 37% |
| 5 | Hard Hitters: 34% / 32% | Splash Guard: 50% / 38% | Classic: 41% / 56% |
| 6 | Splash Start: 62% / 59% | Double Trouble: 59% / 43% | Classic: 62% / 45% |
| 7 | Pellet Party: 56% / 44% | Shell Cracker: 62% / 45% | Classic: 47% / 35% |
| 8 | Push Back: 78% / 63% | Big Bite: 31% / 27% | Classic: 44% / 45% |
| 9 | Hard Hitters: 53% / 41% | Splash Guard: 56% / 51% | Classic: 56% / 46% |
| 10 | Splash Start: 50% / 36% | Double Trouble: 50% / 25% | Classic: 44% / 39% |
| 11 | Pellet Party: 62% / 42% | Shell Cracker: 62% / 44% | Classic: 62% / 43% |
| 12 | Push Back: 78% / 83% | Big Bite: 31% / 18% | Classic: 44% / 44% |
| 13 | Hard Hitters: 38% / 52% | Splash Guard: 44% / 34% | Classic: 34% / 28% |
| 14 | Splash Start: 56% / 39% | Double Trouble: 56% / 53% | Classic: 53% / 35% |
| 15 | Pellet Party: 47% / 54% | Shell Cracker: 50% / 35% | Classic: 38% / 43% |
| 16 | Push Back: 75% / 67% | Big Bite: 38% / 18% | Classic: 44% / 38% |
| 17 | Hard Hitters: 28% / 41% | Splash Guard: 34% / 22% | Classic: 25% / 24% |
| 18 | Pellet Party: 50% / 42% | Shell Cracker: 50% / 30% | Classic: 41% / 27% |
| 19 | Push Back: 44% / 46% | Big Bite: 9% / 11% | Classic: 12% / 27% |
| 20 | Hard Hitters: 31% / 35% | Splash Guard: 38% / 28% | Classic: 22% / 29% |

Mọi lượt chơi: `docs/superpowers/evidence/m55-playtest-pass1.csv`.
