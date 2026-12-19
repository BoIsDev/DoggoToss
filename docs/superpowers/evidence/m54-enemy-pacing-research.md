# M54 — Nhịp ra quái và giữ chân người chơi: số liệu bot + nghiên cứu game khác

Người dùng hỏi: "nghiên cứu các loại game khác nên ra quái như nào, làm gì để giữ chân người chơi lâu — ví dụ ra vài loại rồi dần dần mới ra loại mới, trong quá trình đó quái chỉ ra nhiều hơn và mạnh hơn". Số liệu bot: `m54-playtest-stats.md` (4.320 lượt, 20 level). Đây là phân tích và đề xuất, **chưa đổi gì trong game**.

## 1. Bot thấy gì trong game hiện tại

1. **Dơi quyết định thắng/thua.** 90% máu Doggo mất là do dơi; 79% lượt thua là dơi ra đòn cuối. Ba lô có đồ bắn được quái bay thắng 44%, không có thì 8%. Đĩa frisbee (đồ chống bay) là món "đáng giá" nhất (+43 điểm). Các quái khác gần như không làm mất máu → 10 loại còn lại chưa tạo ra thử thách riêng.
2. **Quái mới dồn hết vào L1–L5.** 11 loại xuất hiện trong 5 level đầu (L3 ra 3 loại, L5 ra 2 loại); **L6–L20 không có loại mới nào**, chỉ đông hơn và máu khác đi.
3. **Đường độ khó:** ngẫu nhiên thắng 65% (L1) → ~40% (L2–L5) → 20–35% (L6–L19) → 14% (L20). Từ L6 gần như mọi level đều "Khó/Rất khó", không có level nghỉ.
4. **Level 2 đã khó (42%)** — chính là level dơi xuất hiện. Người mới gặp tường ở level 2, sớm hơn nhiều so với mốc "tường đầu ~level 8–10" của các game casual.
5. **Không mua thì không bao giờ thắng** (0% mọi level) — tốt: shop luôn có ý nghĩa.
6. **Vỏ chuối kéo tỉ lệ thắng xuống (−22 điểm)**: chiếm chỗ mà không bắn được dơi.
7. Thời gian qua màn ~5–7 phút (trận đo được + ước 25 giây chuẩn bị/wave) — hợp một phiên chơi mobile.

## 2. Các game khác làm thế nào (nguồn ở cuối)

| Game | Cách ra quái mới | Nhịp | Mẹo đáng học |
|---|---|---|---|
| Kingdom Rush | Quái mới ra ở 1 level, sau đó trộn với quái cũ | L1: 2 loại; L2: +1; L3–L11: +2–3/level; **level cuối không có quái mới** | Mỗi level xoay quanh 1 ý; quái bay đợi tới L6; quái mới sau thường là "biến thể" của quái cũ; chế độ thử thách chơi lại level cũ |
| Plants vs. Zombies | Gần như mỗi level 1 cây mới, zombie mới thường xuyên (không phải mọi level) | 50 level / 5 khu | Dạy rất chậm (tiền chỉ quan trọng sau ~10 level); thẻ "zombie mới"; sổ Almanac; level 10 mỗi khu là màn đổi gió |
| Bloons TD 6 | Ít loại mới; chủ yếu **thêm thuộc tính** cho loại cũ (tàng hình, hồi máu, giáp) | Camo vòng 24, Ceramic 38, MOAB 40 | "Bản elite" = quái cũ + 1 đặc tính → nhiều biến thể mà không cần art mới |
| Archero | Nhóm phòng lặp lại: 4 phòng → phòng nghỉ (hồi máu/kỹ năng) → 4 phòng → boss | Boss mỗi ~10 phòng | Nhịp đoán được, có chỗ nghỉ |
| Vampire Survivors / Rush Royale | Dòng thời gian cố định, boss mỗi N wave, sau đó lặp và mạnh dần | — | Chế độ vô tận sau khi hết nội dung |
| Arknights | Bảng giới thiệu khi gặp quái lần đầu + sổ tay quái | Mỗi stage | Dạy ngay trong trận |

Nguyên tắc chung có nguồn:
- **Giới thiệu từng thứ một, cho gặp riêng trước, rồi mới trộn** (Kingdom Rush, devlog Def, Nintendo "kishōtenketsu": giới thiệu → phát triển → bẻ lái → kết).
- **Độ khó hình răng cưa**, không phải đường thẳng: level khó → level nhẹ hơn để người chơi "thấy mình mạnh"; mỗi cơ chế mới "đặt lại" độ khó cục bộ.
- Match-3: khoảng **1 level khó mỗi 5 level**; King đặt **level khó đầu tiên khoảng level 10**.
- Game giải đố: level thường ~1 thắng / 2 lần thử; level khó 1 / 8–10 (mức đó để bán hàng, quá gắt cho game này).
- Thử nghiệm ngẫu nhiên trên một game mobile: giảm độ khó cho người đang gặp khó **tăng giữ chân và doanh thu dài hạn**.
- Chuẩn giữ chân mobile (GameAnalytics): nhóm tốt D1 ~27%, D7 ~7–8%; trung vị D7 ~4%. (Không có số riêng cho thể loại TD.)

## 3. Đề xuất cho Doggo Toss (20 level × 5 wave, 11 loại quái + boss)

Đúng như ý bạn: **ra vài loại, dần dần thêm loại mới; giữa các lần ra loại mới thì quái chỉ đông hơn / mạnh hơn.**

**A. Trải 11 loại ra L1–L15, mỗi level tối đa 1 loại mới, L16–20 không thêm loại mới.** Gợi ý lịch (đồ chống bay phải có trong shop trước khi dơi ra):

| Level | Loại mới | Vì sao ở đây |
|---|---|---|
| 1 | Slime xanh, slime đỏ | học bắn, mua, ghép |
| 2 | Khỉ | quái đất thứ 3, chưa có luật lạ |
| 3 | Rùa (giáp) | dạy "cần đồ đánh mạnh" |
| 4 | **Dơi** (bay) | dạy "cần đồ chống bay"; nên cho một túi khởi đầu có đồ chống bay |
| 5 | **Boss Vua** (màn boss đầu tiên) | đỉnh răng cưa 1 |
| 6 | Heo rừng (lao nhanh) | level nghỉ hơn L5 |
| 7 | Slime tím (tách đôi) | |
| 8 | Gà | |
| 9 | Gấu mèo (trộm xu) | luật lạ để muộn |
| 10 | Boss Vua mạnh hơn / dơi lao | đỉnh răng cưa 2 — "tường" đầu tiên ~L10 |
| 11 | Cục băng (miễn khống chế) | luật lạ để muộn |
| 12 | Khỉ đột (nếu dùng) | |
| 13–14 | **Bản elite** (xem C) | |
| 15 | Boss | đỉnh răng cưa 3 |
| 16–19 | Không loại mới: trộn lại, elite, đông hơn | |
| 20 | Boss cuối | đỉnh 4 |

**B. Chỗ cố định cho quái mới trong level:** wave 1 chỉ quái cũ → wave 2 quái mới **đi một mình, ít con**, kèm thẻ "QUÁI MỚI" ≤ 8 chữ (game đã có popup xem trước wave + NEW) → wave 3–4 trộn → wave 5 cao trào.

**C. Bản elite thay cho loài mới ở cuối game:** quái cũ đổi màu + 1 đặc tính (slime giáp, rùa hồi máu, khỉ nhanh, dơi lao 2 lần). Rẻ hơn làm art loài mới, nhân đôi sự đa dạng. Ra từ L13.

**D. Răng cưa:** level khó ở 5, 10, 15, 20 (≈1 trên 5 như match-3), level ngay sau dễ hơn và dùng lại quái mới. Mục tiêu tỉ lệ thắng (lượt ngẫu nhiên — người chơi chưa giỏi):
- L1–3: ≥ 70% (gần như ai cũng qua lần đầu)
- level thường: 50–65%
- level đỉnh (5/10/15/20): 30–45%
Hiện tại: L2 42%, L6–19 phần lớn 18–35% → **quá khó quá sớm và không có chỗ nghỉ**.

**E. Giữa các lần ra loại mới: tăng một thứ mỗi lần** — trước là số lượng, sau đó máu/tốc độ; đừng tăng cả hai cùng lúc.

**F. Sửa "chỉ dơi là nguy hiểm":** mỗi loại phải có lúc là mối đe dọa chính của một level (rùa bắt cần đồ mạnh, heo bắt cần khống chế, gấu mèo trộm xu…). Bot cho thấy hiện 10 loại kia gần như không lấy máu. Có thể: giảm sát thương lọt của dơi hoặc tách dơi ra ít level hơn, và tăng sát thương lọt của rùa/heo/vua.

**G. Giữ chân dài hạn (đã có một phần):** sổ sưu tập quái (có), xem trước wave (có), 3 sao mỗi level (có) → thêm: chế độ thử thách chơi lại level cũ ít xu hơn (Kingdom Rush), chế độ vô tận sau L20 với boss mỗi N wave.

## 4. Bước tiếp nếu bạn đồng ý

1. Chốt lịch ra quái (bảng A) và mục tiêu tỉ lệ thắng (D).
2. Viết lại wave L1–L5 + luật sinh L6–20 theo lịch đó (`Levels`, `LevelGen`), thêm bản elite.
3. Chạy lại `PlaytestStats` + tuner cho tới khi đường thắng/thua khớp mục tiêu răng cưa.

## Nguồn
- Kingdom Rush campaign design — https://www.gamedeveloper.com/design/kingdom-rush---the-wonderful-campaign-level-design
- George Fan, 10 tutorial tips (GDC 2012) — https://gamedeveloper.com/design/gdc-2012-10-tutorial-tips-from-i-plants-vs-zombies-i-creator-george-fan
- PvZ balance ramping — https://www.gamedeveloper.com/design/an-analysis-of-game-balance-ramping-in-a-video-game-plants-vs-zombies
- Nintendo four-step / Hayashida — https://en.wikipedia.org/wiki/Koichi_Hayashida , https://www.mcvuk.com/development/video-nintendos-level-design-secrets-in-four-steps
- Def devlog (giới thiệu riêng rồi trộn) — https://www.moddb.com/news/designing-levels-for-def-no-build-zones
- Difficulty curves (sawtooth) — https://bugnet.io/blog/difficulty-curves-how-to-get-them-right ; https://www.gamedeveloper.com/game-platforms/reflections-on-difficulty-pacing-in-i-puzzledorf-i-
- Dynamic difficulty RCT (Ascarza, Netzer, Runge) — https://business.columbia.edu/sites/default/files-efs/citation_file_upload/Personalized_games.pdf
- Match-3 hard-level frequency — https://wnhub.io/news/game-design/item-14053
- Tile games attempts per level — https://gamedeveloper.com/design/tile-games-level-design-best-practices-for-testing-like-a-pro
- SayGames difficulty — https://blog.say.games/posts/how-to-work-with-difficulty-in-hybrid-puzzles-so-players-dont-leave--but-stay-and-pay
- GameAnalytics benchmarks — https://gamedevreports.substack.com/p/gameanalytics-mobile-gaming-benchmarks
- Bloons TD 6 rounds — https://www.bloonswiki.com/Rounds_(BTD6)
- Archero structure — https://gamedeveloper.com/design/finding-the-fun-archero-part-1---gameplay
- Arknights first-encounter — https://arknights.wiki.gg/wiki/Revive
- Vampire Survivors stages — https://vampire-survivors.fandom.com/wiki/Stages
- Rush Royale bosses — https://lucasrendon.github.io/rush/bosses.html

Chi tiết PvZ từng level một phần dựa vào trí nhớ (wiki chặn truy cập); các số khác có nguồn như trên.
