# M2 — Combat Core · Design

- **Ngày:** 2026-12-07
- **Nguồn:** `docs/DoggoToss_BuildPrompt.md` (mục 3, 4, 6, 7, 12) + GD mục 1, 2, 4, 6, 7, 8 (https://zoo-shoot-game-docs.vercel.app/gd.html)
- **Trạng thái:** Claude tự quyết theo quy tắc trong prompt (người dùng giao "auto toàn bộ"). Mọi lựa chọn không có trong GD được đánh dấu **[Claude]** kèm lý do; đều nằm trong `CombatDef` để chỉnh được.

---

## 1. Mục đích & lý do

M2 làm cho game **chạy được một vòng chơi thật**: xếp đồ → bấm Battle → Doggo tự ném → quái đi tới → nhận thưởng → quay lại xếp đồ → … → Thắng/Thua. Đây là lần đầu kiểm được vòng lặp cốt lõi của GD ("người chơi quyết định xếp gì, trận đấu tự chạy") và lần đầu có số liệu để đánh giá cân bằng.

Khi xong M2, trên máy: Prepare (M1) → **Battle** (sân phía trên, chỉ còn ba lô bị khóa ở dưới) với Doggo, quái 3 lane, đồ bay, số damage → hết wave cộng xu → Prepare wave sau → sau wave 2 hiện **Victory**, hoặc **Defeat** nếu HP về 0.

## 2. Goals / Non-goals / Anti-goals

**Goals**
1. `CombatSim` pure C# (Core, không UnityEngine), fixed tick 1/60 s, **deterministic** theo `combatSeed`, **không cấp phát bộ nhớ mỗi tick**.
2. Đúng luật GD mục 6 cho: không gian sân, chọn mục tiêu, throw batch, cooldown + buff Biscuit/Jar, công thức damage + crit, thứ tự xử lý trong một bước, điều kiện hết wave / thắng / thua.
3. 4 vũ khí: **Tennis** (nảy), **Bone** (xuyên đi-về + hồi máu), **Frisbee** (xuyên 1 chiều, đánh cả bay), **Water** (nổ vùng + làm chậm).
4. 3 quái: **Slime xanh (B)**, **Slime đỏ (R, nổi điên <50% HP)**, **Khỉ (M, né hit đầu)**. Wave 1–2 đúng lịch GD.
5. Vòng chơi: Prepare ↔ Battle ↔ WaveEnd (+thưởng 14/16) → Victory / Defeat → Play again. HP và đồ giữ qua wave.
6. Màn Battle thô (khối tròn/chữ như M1), Pause/Resume, auto-pause khi rời app, xem trước wave tới.
7. Test EditMode cho mọi luật + PlayMode cho vòng chơi; headless "balance smoke" theo mục tiêu GD.

**Non-goals (milestone sau)**
- 8 vũ khí còn lại, 9 quái còn lại, wave 3–5, boss, summon/split, giáp thật, weaken/DoT/root/push (M3).
- Shop/reroll (M3) — debug panel M1 vẫn là nguồn đồ.
- Art, animation Doggo, VFX, rung, âm thanh, tutorial, layout trượt lên/xuống (M4).
- Tối ưu GPU/atlas, build store (M5).

**Anti-goals**
- Sim phụ thuộc frame rate hoặc `Time.deltaTime` thô (kết quả khác nhau theo máy).
- Logic combat nằm trong MonoBehaviour/View.
- Cấp phát mỗi tick trong sim (vi phạm quy tắc 0 GC của prompt).
- Một trận có thể kẹt không kết thúc (quái không bao giờ chết/lọt, bẫy giữ wave…).
- Đổi số GD mà không qua `GdV1`/`CombatDef`.

## 3. Ràng buộc

- Giữ kiến trúc M1: `DoggoToss.Core` không UnityEngine; Presentation chỉ nghe event; số liệu chỉ trong `GdV1.cs` → asset qua importer.
- Bag bị khóa trong Battle (GD 2). Projectile **snapshot** level/buff lúc phóng.
- Unity 6000.0.71f1, uGUI, legacy Text (như M1).

## 4. Approaches đã cân nhắc

| | Cách | Được | Mất |
|---|---|---|---|
| A | Chỉ sim headless + test, chưa có màn Battle | Nhanh, chắc | Chưa "chơi" được; không thấy nhịp ném/bay |
| **B ✅** | Sim headless + test **+ màn Battle thô + vòng Prepare↔Battle** cho wave 1–2 | Chơi thử được vòng lặp lõi; lộ sớm vấn đề nhịp/độ dễ đọc | ~40% công hơn A |
| C | B + đủ 12 vũ khí/12 quái/5 wave | Đủ game | Quá to cho một milestone; trùng M3 |

**Chọn B** — cùng lý do M1: cảm giác "ném tự động" và độ dễ đọc trận đấu là thứ phải nhìn tận mắt sớm. Phạm vi nội dung giữ đúng prompt (4 vũ khí, 3 quái, 2 wave) để kiến trúc sim được chốt trước khi đổ nội dung ở M3.

**Sim engine:** state dạng mảng struct cấp sẵn (enemy, projectile, item runtime) + vòng lặp tay; **không** dùng Physics2D (prompt mục 11), va chạm bằng swept circle/segment tự tính. **[Claude]** không dùng ECS/DOTS: số thực thể nhỏ (≤ ~40), ECS thêm độ phức tạp không cần.

## 5. Thiết kế

### 5.1 Dữ liệu mới — `CombatDef` (trong `BalanceDef`, nhập từ GD vào `GdV1`, có SO + importer như M1)

| Hằng | Giá trị | Nguồn |
|---|---|---|
| Doggo | (0.16, 0.70) | GD 6.1 |
| Đường quái x | 1.08 → 0.28 theo p 0→1 | GD 6.1 |
| Lane y | 0.53 / 0.68 / 0.83 | GD 6.1 |
| Hội tụ | giữ lane tới p = 0.55, rồi nội suy tuyến tính về y = 0.70 tại p = 1 | GD "hội tụ về y0.70 sau p0.55" — **[Claude]** hiểu "sau" = bắt đầu sau 0.55 |
| Tốc chuẩn | 0.0384 p/s × speedFactor | GD 6.1 |
| Throw motion / release | 0.9583 s / 0.625 s | GD 6.1 |
| Offset đầu wave | 0.3 + 0.28 × index (index sắp y→x→uid) | GD 6.1 |
| CD hiệu dụng | max(0.9583, baseCD × (1 − cdReduction)) | GD 6.1 |
| Crit | base 0 (Tennis 0.10 từ M1, Fish dùng M3), + Jar, cap 0.5, ×2 | GD 4.2 |
| Arc | 0.48 s, cao 0.13 | GD 6.2 |
| Pierce | 0.85 s/chiều, độ cong 0.018, bán kính quét 0.055 | GD 6.2 |
| Tennis hop | 0.24 s, cao 0.07, bán kính tìm 0.32, ×0.72/hop | GD 4.2, 6.2 |
| Water | bán kính 0.18, slow 50% | GD 4.2 |
| Bone heal cap | 10 HP/wave (chung mọi Bone) | GD 4.2 |
| Slime đỏ | HP < 50% → tốc ×1.3 tới khi chết | GD 7.1 |
| Khỉ | né hit hợp lệ đầu tiên | GD 7.1 |
| Spawn | t = 0, cách 1.5 s, lane luân phiên theo thứ tự sinh | GD 8 |
| Biên sân (pierce dừng) | x ∈ [0, 1.12], y ∈ [0.45, 0.95] | **[Claude]** — GD nói "tới biên sân" không cho số; lấy rộng hơn đường quái một chút |
| Số wave của run | M2 = 2 (cấu hình `RunWaveCount`), M3 đổi thành 5 | **[Claude]** — wave 3 cần quái M3 |

### 5.2 Mô hình sim (`DoggoToss.Core.Combat`)

- `CombatSim(BalanceDef, RunState, int waveNumber, int combatSeed)` — chụp danh sách món tấn công trong bag + buff (AdjacencyResolver) lúc bắt đầu wave; bag khóa.
- `Tick()` = một bước 1/60 s. Thứ tự (GD 6.4): **(1)** timer/spawn → **(2)** đòn tới nơi (projectile chạm / nổ) theo id → **(3)** chết → **(4)** di chuyển & lọt → **(5)** HP Doggo/kết quả. Quái chết ở bước 3 không lọt ở bước 4. HP Doggo về 0 → `Defeat` ngay, không nhận heal sau đó.
- `Outcome`: `Running | WaveCleared | Defeat`. Wave cleared = đã sinh hết lịch **và** không còn quái sống.
- Event ring buffer cấp sẵn (`Hit{enemy, dmg, crit}`, `Dodge`, `Kill`, `Leak{dmg}`, `Heal`, `Throw{items}`, `Spawn`) — View đọc sau mỗi tick; sim không gọi View.
- **Targeting:** quái sống, đúng Ground/Air, khoảng cách Euclid tới Doggo ≤ range, chọn **p lớn nhất**, hòa → spawn id nhỏ hơn. CD chỉ chạy khi có mục tiêu hợp lệ.
- **Throw batch:** món ready gom vào một động tác 0.9583 s; tại 0.625 s mỗi món kiểm lại mục tiêu — còn thì phóng (snapshot level/buff), mất thì giữ ready (không mất lượt). Món ready sau thời điểm release chờ động tác sau. CD bắt đầu khi món được nhận vào batch.
- **Damage:** `Raw = base × M(lv) × (1 + jarDmg) × 0.72^hop × (crit ? 2 : 1)`; `Final = max(1, round(max(1, Raw − armor) × (1 + weaken)))` (armor/weaken = 0 ở M2 nhưng công thức đủ). Crit lấy mẫu độc lập mỗi hit/hop bằng RNG `combatSeed`.
- **Khỉ né:** hit hợp lệ đầu tiên bị bỏ cả damage lẫn hiệu ứng (Water slow) → event `Dodge`. Splash Water cũng tính là một hit.
- **Slow:** lấy mức mạnh nhất; cùng mức thì làm mới thời gian.
- **Bone:** mỗi quái trúng tối đa 1 lần lúc đi, 1 lần lúc về; hồi HP chỉ khi chính Bone kết liễu; tôn trọng cap 10/wave và max HP.
- **Tennis:** hit đầu (sau 0.48 s) rồi mỗi hop tìm quái **chưa trúng** gần nhất trong 0.32 tính từ điểm hiện tại; tổng mục tiêu ≤ maxTargets, hop ≤ maxBounces; mất mục tiêu hop thì tìm tiếp từ điểm cuối với ngân sách còn lại.
- **Arc mất mục tiêu:** bay tới vị trí cuối đã biết; Water vẫn nổ ở đó.

### 5.3 Vòng chơi (`RunFlow`, Core)

`Prepare(wave n)` → `Battle` → (`WaveCleared` → cộng thưởng `WaveRewards[n-1]` → nếu n = RunWaveCount → `Victory`, ngược lại `Prepare(n+1)`) | (`Defeat`). `Play again` → run mới. Pause/Resume dừng hẳn bộ đếm (không fast-forward).

### 5.4 Màn Battle thô (Presentation)

```
┌───────────────────────────┐
│ HP ███ 100  Wave 1/2  🪙18 ⏸│
│                           │
│  🐶         R    B        │  sân: 3 lane có chiều sâu,
│        •→      M    B     │  quái = vòng tròn màu + chữ,
│               B           │  thanh HP nhỏ, projectile = chấm
│                           │
│  [  ba lô 4×4 — bị khóa  ]│
└───────────────────────────┘
```
- Sân chiếm vùng giữa HUD và ba lô; quy đổi tọa độ logic → canvas tuyến tính; lane xa vẽ nhỏ hơn (~0.85×), sắp thứ tự theo y.
- Số damage nổi lên (pool), crit to hơn + "CRIT", né hiện "DODGE".
- Prepare thêm: nút **Battle** (chỉ bật khi bag có món tấn công), dòng **xem trước wave tới** (loại quái + số lượng).
- Kết quả: panel Victory/Defeat + "Play again".
- Debug panel thêm tốc độ 1×/2×/4× (chỉ dev build).
- Sim chạy bằng accumulator trong `Update` (tối đa 8 tick/frame để tránh spiral), dùng `Time.unscaledDeltaTime`.

### 5.5 Test

- **Sim (EditMode):** vị trí theo p/lane/hội tụ; targeting (tầm, p lớn nhất, hòa); throw batch (release ở 0.625 s; món ready muộn chờ động tác sau; mất mục tiêu giữ ready); CD hiệu dụng + Biscuit; công thức damage + ví dụ GD; crit tần suất ~đúng với seed cố định; Tennis số mục tiêu/hop theo cấp, không trúng lại cùng quái; Bone đi-về mỗi chiều 1 hit, heal + cap 10; Frisbee xuyên mọi quái trên đường 1 lần; Water AoE + slow mạnh nhất/làm mới; Khỉ né hit đầu kể cả splash; Slime đỏ tăng tốc dưới 50%; lọt trừ 20; quái chết không lọt; thua ưu tiên; wave clear chỉ khi hết lịch + hết quái; **determinism** (cùng seed → cùng log event); **0 GC** (đo `GC.GetAllocatedBytesForCurrentThread` qua 600 tick sau warm-up = 0).
- **Balance smoke (EditMode, headless):** run khởi đầu không mua thêm → qua wave 1 (HP > 0) — mục tiêu GD 8. Wave 2 chỉ ghi lại kết quả (GD: "thường thiếu sức"), không fail.
- **Vòng chơi (PlayMode):** Battle → wave cleared → xu +14 → Prepare wave 2; thua → Defeat → Play again về 18 xu/100 HP; Pause dừng sim; nút Battle tắt khi bag không có món tấn công.

## 6. Để lại cho người thực thi

Tên class chi tiết, cấu trúc mảng struct, cách vẽ sân (Image tròn hay sprite trắng tô màu), màu quái, font số damage, cách chia file test.

## 7. Tiêu chí xong M2

1. Chơi được trong Editor: Prepare → Battle → wave 1 → thưởng → wave 2 → Victory/Defeat → Play again.
2. Toàn bộ EditMode + PlayMode xanh; test 0 GC và determinism xanh.
3. Balance smoke: starter qua wave 1. Nếu không qua: ghi số liệu vào Nhật ký như một phát hiện cân bằng (không tự sửa số GD).
4. Cập nhật mục 0 + Nhật ký trong prompt; merge vào `main`; push.
