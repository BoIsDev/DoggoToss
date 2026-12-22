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
| 1 Backyard | **Dễ** | **75** | 72% | +3 | 76% (87) | w3: 2%, w4: 10%, w5: 13% | 91% | 0% | 5:21 | 4:40 | 81 | 1.3 |
| 2 Night Flyers | **Vừa** | **58** | 66% | -8 | 63% (67) | w2: 3%, w3: 5%, w4: 13%, w5: 21% | 85% | 0% | 5:35 | 4:37 | 36 | 1.7 |
| 3 Shell Shock | **Vừa** | **59** | 60% | -1 | 59% (59) | w1: 2%, w2: 1%, w3: 3%, w4: 4%, w5: 31% | 70% | 0% | 6:23 | 5:36 | 59 | 1.7 |
| 4 Slippery Tricks | **Vừa** | **50** | 54% | -4 | 51% (75) | w4: 3%, w5: 47% | 48% | 0% | 5:47 | 5:43 | 55 | 2.0 |
| 5 Last Stand | **Khó** | **42** | 40% | +2 | 45% (58) | w3: 1%, w4: 2%, w5: 55% | 53% | 0% | 5:49 | 5:44 | 43 | 2.4 |
| 6 Bat Cave | **Vừa** | **53** | 58% | -5 | 52% (63) | w3: 3%, w5: 44% | 52% | 0% | 5:34 | 5:27 | 21 | 1.9 |
| 7 Hard Shells | **Vừa** | **59** | 52% | +7 | 60% (70) | w2: 4%, w3: 2%, w4: 6%, w5: 29% | 69% | 0% | 6:33 | 5:43 | 64 | 1.7 |
| 8 Sticky Business | **Vừa** | **66** | 48% | +18 | 63% (65) | w4: 3%, w5: 31% | 62% | 0% | 5:56 | 5:50 | 63 | 1.5 |
| 9 Stampede | **Khó** | **47** | 44% | +3 | 41% (54) | w3: 1%, w4: 4%, w5: 48% | 49% | 0% | 6:01 | 5:53 | 36 | 2.1 |
| 10 Moonlit Wings | **Khó** | **37** | 34% | +3 | 39% (66) | w3: 1%, w5: 62% | 44% | 0% | 5:29 | 5:01 | 18 | 2.7 |
| 11 Iron Shells | **Dễ** | **70** | 50% | +20 | 75% (71) | w1: 5%, w2: 1%, w3: 1%, w4: 2%, w5: 21% | 76% | 0% | 6:29 | 5:20 | 68 | 1.4 |
| 12 Splash Zone | **Vừa** | **51** | 46% | +5 | 53% (55) | w4: 8%, w5: 41% | 53% | 0% | 6:12 | 5:59 | 63 | 2.0 |
| 13 King's Guard | **Khó** | **42** | 42% | +0 | 32% (60) | w3: 1%, w4: 4%, w5: 53% | 42% | 0% | 6:14 | 5:59 | 31 | 2.4 |
| 14 Bat Storm | **Khó** | **42** | 38% | +4 | 58% (67) | w5: 58% | 51% | 0% | 5:22 | 4:50 | 17 | 2.4 |
| 15 Rock Wall | **Rất khó** | **22** | 30% | -8 | 25% (60) | w1: 9%, w2: 4%, w3: 8%, w4: 14%, w5: 43% | 31% | 0% | 7:10 | 5:27 | 60 | 4.5 |
| 16 Slime Party | **Khó** | **38** | 44% | -6 | 42% (60) | w3: 2%, w4: 5%, w5: 55% | 51% | 0% | 6:25 | 6:08 | 59 | 2.6 |
| 17 Royal Rumble | **Khó** | **42** | 40% | +2 | 55% (60) | w4: 2%, w5: 56% | 28% | 0% | 5:56 | 5:20 | 27 | 2.4 |
| 18 Fortress | **Khó** | **32** | 36% | -4 | 33% (70) | w1: 3%, w2: 4%, w3: 4%, w4: 5%, w5: 52% | 50% | 0% | 6:50 | 6:05 | 44 | 3.1 |
| 19 Trick Shot | **Khó** | **42** | 32% | +10 | 43% (63) | w3: 1%, w4: 4%, w5: 53% | 43% | 0% | 6:27 | 6:12 | 55 | 2.4 |
| 20 Final Showdown | **Rất khó** | **26** | 25% | +1 | 28% (61) | w3: 2%, w4: 8%, w5: 64% | 27% | 0% | 6:19 | 5:50 | 15 | 3.8 |

Số lần thử TB để thắng = 1 ÷ tỉ lệ thắng ngẫu nhiên. HP tối đa của Doggo: 100.
\* Build đúng = lượt ngẫu nhiên mà ba lô trận cuối có đồ bắn được quái bay và ít nhất một đồ đã ghép lên cấp 2 (số trong ngoặc: bao nhiêu lượt như vậy).

**Trúng mục tiêu (±7 điểm): 15/20 level.**

## 2. Quái theo level

| Level | Số quái w1→w5 | Số loại | Loại mới | Quái gây mất máu nhiều nhất (lượt ngẫu nhiên) |
|---|---|---|---|---|
| 1 | 8→10→12→14→16 | 3 | Slime xanh, Slime đỏ, Khỉ | Slime đỏ 55%, Slime xanh 26%, Khỉ 18% |
| 2 | 10→12→14→16→18 | 4 | Dơi | Dơi 71%, Slime đỏ 11%, Slime xanh 9% |
| 3 | 11→12→14→16→18 | 7 | Rùa, Heo rừng, Vua (boss) | Dơi 37%, Vua (boss) 29%, quái con (m) 13% |
| 4 | 11→13→14→16→18 | 9 | Slime tím, Gà | Dơi 46%, Vua (boss) 33%, quái con (m) 13% |
| 5 | 11→14→16→18→21 | 11 | Gấu mèo, Cục băng | Dơi 66%, Vua (boss) 14%, quái con (m) 11% |
| 6 | 11→13→15→18→21 | 5 | – | Dơi 81%, quái con (m) 10%, Vua (boss) 6% |
| 7 | 12→13→15→18→20 | 7 | – | Dơi 37%, Vua (boss) 25%, quái con (m) 14% |
| 8 | 12→14→15→18→20 | 9 | – | Dơi 52%, Vua (boss) 28%, quái con (m) 13% |
| 9 | 12→15→17→20→23 | 11 | – | Dơi 72%, Vua (boss) 12%, quái con (m) 9% |
| 10 | 12→14→17→19→23 | 5 | – | Dơi 98%, quái con (m) 1%, Vua (boss) 1% |
| 11 | 13→14→17→19→22 | 7 | – | Dơi 44%, Vua (boss) 20%, quái con (m) 16% |
| 12 | 13→15→17→19→22 | 9 | – | Dơi 47%, Vua (boss) 25%, quái con (m) 13% |
| 13 | 13→16→19→21→24 | 11 | – | Dơi 74%, quái con (m) 11%, Vua (boss) 7% |
| 14 | 12→15→18→21→24 | 5 | – | Dơi 100%, quái con (m) 0% |
| 15 | 13→15→18→21→23 | 7 | – | Dơi 28%, Rùa 19%, Vua (boss) 15% |
| 16 | 13→16→18→21→23 | 9 | – | Dơi 47%, Vua (boss) 18%, quái con (m) 14% |
| 17 | 13→17→20→23→24 | 11 | – | Dơi 97%, quái con (p) 1%, quái con (m) 1% |
| 18 | 14→16→19→22→24 | 7 | – | Dơi 50%, Vua (boss) 16%, quái con (m) 14% |
| 19 | 14→17→19→22→24 | 9 | – | Dơi 53%, Vua (boss) 20%, quái con (m) 14% |
| 20 | 14→18→21→24→24 | 11 | – | Dơi 87%, quái con (m) 5%, Vua (boss) 2% |

## 3. Yếu tố dễ thắng / dễ thua (mọi lượt ngẫu nhiên, 20 level)

So tỉ lệ thắng của các lượt có / không có yếu tố đó (ba lô lúc vào trận cuối). Chênh lệch dương = giúp thắng.

| Yếu tố | Có | Thắng khi có | Thắng khi không | Chênh lệch |
|---|---|---|---|---|
| Có đồ bắn được quái bay | 65% lượt | 50% | 43% | +6 điểm |
| Cấp đồ TB ≥ 2 (đã ghép nhiều) | 3% lượt | 50% | 48% | +2 điểm |
| Từ 4 đồ tấn công trở lên | 99% lượt | 48% | 0% | +48 điểm |
| Tiêu nhiều xu (≥ 67, trung vị) | 52% lượt | 66% | 29% | +37 điểm |

Từng món đồ (có trong ba lô trận cuối):

| Món | Có trong | Thắng khi có | Thắng khi không | Chênh lệch |
|---|---|---|---|---|
| Bóng nước | 84% lượt | 53% | 18% | +35 điểm |
| Gà cao su | 45% lượt | 63% | 35% | +27 điểm |
| Bóng tennis | 97% lượt | 49% | 23% | +25 điểm |
| Đĩa frisbee | 47% lượt | 54% | 41% | +13 điểm |
| Bánh xương | 45% lượt | 54% | 42% | +12 điểm |
| Boomerang xương | 87% lượt | 49% | 40% | +9 điểm |
| Dây thừng | 43% lượt | 51% | 45% | +5 điểm |
| Bóng bùn | 46% lượt | 50% | 45% | +5 điểm |
| Hũ bánh | 5% lượt | 42% | 48% | -6 điểm |
| Cá đồ chơi | 77% lượt | 46% | 53% | -7 điểm |
| Túi hạt | 25% lượt | 40% | 50% | -10 điểm |
| Vỏ chuối | 36% lượt | 33% | 56% | -24 điểm |

Quái làm thua nhiều nhất (mọi lượt ngẫu nhiên):

| Quái | % máu bị mất do nó | % lượt thua nó ra đòn cuối |
|---|---|---|
| Dơi | 63% | 24% |
| Vua (boss) | 13% | 34% |
| quái con (m) | 9% | 16% |
| Rùa | 3% | 6% |
| Slime đỏ | 3% | 2% |
| quái con (p) | 3% | 3% |
| Heo rừng | 2% | 5% |
| Slime xanh | 2% | 4% |
| Khỉ | 1% | 3% |
| Cục băng | 0% | 1% |
| Gà | 0% | 1% |
| Slime tím | 0% | 1% |

## 4. Theo túi khởi đầu (bot giỏi / ngẫu nhiên)

| Level | Túi 1 | Túi 2 | Túi 3 |
|---|---|---|---|
| 1 | Khởi đầu GD: 91% / 75% | – | – |
| 2 | Splash Start: 91% / 64% | Double Trouble: 75% / 39% | Classic: 91% / 77% |
| 3 | Pellet Party: 72% / 65% | Shell Cracker: 72% / 47% | Classic: 66% / 64% |
| 4 | Push Back: 75% / 65% | Big Bite: 19% / 36% | Classic: 50% / 48% |
| 5 | Hard Hitters: 34% / 38% | Splash Guard: 62% / 32% | Classic: 62% / 56% |
| 6 | Splash Start: 59% / 50% | Double Trouble: 44% / 40% | Classic: 53% / 71% |
| 7 | Pellet Party: 75% / 62% | Shell Cracker: 69% / 55% | Classic: 62% / 62% |
| 8 | Push Back: 75% / 83% | Big Bite: 59% / 57% | Classic: 53% / 61% |
| 9 | Hard Hitters: 28% / 36% | Splash Guard: 66% / 49% | Classic: 53% / 62% |
| 10 | Splash Start: 53% / 27% | Double Trouble: 28% / 36% | Classic: 50% / 48% |
| 11 | Pellet Party: 75% / 67% | Shell Cracker: 78% / 62% | Classic: 75% / 86% |
| 12 | Push Back: 72% / 71% | Big Bite: 41% / 39% | Classic: 47% / 41% |
| 13 | Hard Hitters: 28% / 34% | Splash Guard: 53% / 40% | Classic: 44% / 50% |
| 14 | Splash Start: 56% / 39% | Double Trouble: 44% / 50% | Classic: 53% / 35% |
| 15 | Pellet Party: 44% / 18% | Shell Cracker: 22% / 22% | Classic: 28% / 26% |
| 16 | Push Back: 72% / 60% | Big Bite: 34% / 36% | Classic: 47% / 22% |
| 17 | Hard Hitters: 25% / 32% | Splash Guard: 34% / 50% | Classic: 25% / 44% |
| 18 | Pellet Party: 53% / 23% | Shell Cracker: 53% / 26% | Classic: 44% / 50% |
| 19 | Push Back: 69% / 71% | Big Bite: 22% / 11% | Classic: 38% / 43% |
| 20 | Hard Hitters: 12% / 12% | Splash Guard: 38% / 35% | Classic: 31% / 25% |

Mọi lượt chơi: `docs/superpowers/evidence/m55-playtest-pass4-fresh.csv`.
