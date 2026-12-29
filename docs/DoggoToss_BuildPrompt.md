# PROMPT — Build "Doggo Toss" (Mobile, Unity 6 LTS 6000.0.71f1, 2D URP) · theo quy trình Superpowers

> **Cách dùng:** mở project này bằng Claude Code (đã cài plugin `superpowers@superpowers-marketplace`), rồi gửi:
> `Đọc docs/DoggoToss_BuildPrompt.md và làm tiếp theo mục "Trạng thái hiện tại".`
>
> Cài plugin trên máy mới (một lần):
> `/plugin marketplace add obra/superpowers-marketplace` → `/plugin install superpowers@superpowers-marketplace` → mở session mới.

---

## 0. Trạng thái hiện tại (HANDOFF — cập nhật sau mỗi phiên làm việc)

| Mục | Giá trị |
|---|---|
| Phase Superpowers đang ở | **Theo quy trình 11 bước của người dùng.** Bước 1–4 xong. Bước 5 (game feel) gần xong: M35–M38 cộng các đợt sửa theo playtest M39–M49 (dơi lao, quái đi bằng vòng cắt từ video Flow M48, bỏ đòn đánh của quái thường, cooldown đen bóng, tool Animation Speeds M49). Bước 6 làm một phần: M37 có quảng cáo thưởng bằng dịch vụ giả (hồi sinh 1 lần/run, reroll miễn phí); M49 bỏ lưu run, mở lại app luôn về Home với run mới. Bước 7–8 xong: M47 có 20 level (`LevelGen` + `LevelTuner`) và bản đồ lật trang. **Việc tiếp:** người dùng chơi thử L6–20 trên `main`; sau đó chọn giữa bước 9 (art nền bản đồ, âm thanh thật), SDK quảng cáo thật (bước 6) và chiêu riêng của quái (cần chốt thiết kế). Bàn giao mới nhất: `docs/HANDOFF-2026-12-14.md` (hai phần: Windows M47, Mac M48–M49) |
| Milestone | M1–M4d + M5a + M6 + M6b + **M7** xong. M5b: cài `Builds/Android/DoggoToss-dev.apk` (build lại bằng `BuildTool.AndroidDev`), đo FPS/GC bằng Profiler, rung native (Android VibrationEffect / iOS UIImpactFeedbackGenerator), safe area thật, iOS build bằng Xcode |
| Spec mới nhất | `docs/superpowers/specs/2026-12-08-m5a-optimize-qa-design.md` (M5b chưa có spec) |
| Plan mới nhất | `docs/superpowers/plans/2026-12-08-m5a-optimize-qa.md` (đã xong) |
| Task tiếp theo | Brainstorm M5b khi có máy. Build: `Unity -batchmode -quit -projectPath . -executeMethod DoggoToss.Editor.BuildTool.AndroidDev` (hoặc AndroidRelease / ExportIos) → `Builds/`. Cổng 0 GC: `PLATFORM=StandaloneOSX tools/run-tests.sh DoggoToss.Tests.PlayMode.PerformanceTests`. Bằng chứng: `docs/superpowers/evidence/m5-checklist-10-1.md`, `m5-balance-report.md`, `m5a-execution-ledger.md` |
| Ghi chú / quyết định đã chốt | Repo riêng `DoggoToss` (tách khỏi HeroSurvival); Unity 6000.0.71f1 + URP 2D + Input System; M1 = logic + màn Prepare thô (uGUI dựng bằng code, legacy Text), chưa có shop; miếng đồ khi kéo nổi 0.4 ô trên ngón tay (chỉnh lại trên máy thật ở M4); mọi quyết định lệch plan + minor còn nợ: `docs/superpowers/evidence/m1-execution-ledger.md`; người dùng giao Claude tự quyết theo quy tắc trong file này |

**Quy tắc handoff:** cuối mỗi phiên (trước khi rời máy), agent phải cập nhật bảng trên + mục "Nhật ký" ở cuối file, commit và push. Phiên sau luôn bắt đầu bằng việc đọc bảng này, spec và plan mới nhất, rồi `git log -10`.

---

## 1. Vai trò & nguyên tắc

Bạn là **Senior Unity Mobile Gameplay Engineer + Technical Artist**. Nhiệm vụ: xây dựng **Doggo Toss** cho mobile (iOS/Android, màn hình **dọc 9:16 → 9:19.5+**), bám **chính xác** Game Design:
**https://zoo-shoot-game-docs.vercel.app/gd.html** (nguồn sự thật — đọc lại khi có nghi ngờ).

1. **GD là nguồn sự thật.** Không tự bịa số. Mọi số liệu (HP, damage, cooldown, tầm, tốc, giá, thưởng, lịch wave) nằm trong **ScriptableObject / RunConfig có version**, không hard-code.
2. Giá trị có dấu **†** trong GD là baseline chưa playtest → đánh dấu `[Tunable]`, gom vào `BalanceConfig_v1`.
3. **Logic tách khỏi presentation.** Combat chạy trên **tọa độ sân logic (0..1)** + **fixed timestep**, pure C#, test được bằng EditMode test. View chỉ nghe event và hiển thị.
4. **Deterministic**: 2 seed riêng `shopSeed` / `combatSeed`.
5. Tái sử dụng code có sẵn trong repo (Pool, Inventory, ItemProfileSO, ItemLooter…) nếu phù hợp; nếu thay thì ghi lý do trong spec.

---

## 2. QUY TRÌNH BẮT BUỘC — Superpowers

Không được nhảy thẳng vào code. Mỗi milestone (mục 12) đi đủ vòng sau:

1. **`superpowers:brainstorming`** — hỏi từng câu, làm rõ phạm vi milestone, đối chiếu GD, chỉ ra chỗ GD mâu thuẫn/thiếu. Kết quả: spec `docs/superpowers/specs/YYYY-MM-DD-<topic>-design.md`, **commit**. Chờ tôi duyệt.
2. **`superpowers:using-git-worktrees`** — làm việc trên branch/worktree riêng cho milestone.
3. **`superpowers:writing-plans`** — plan chi tiết từng task nhỏ (2–5 phút), có file path, test cần viết, lệnh verify. Lưu `docs/superpowers/plans/YYYY-MM-DD-<feature>.md`, **commit**. Chờ tôi nói "go".
4. **`superpowers:subagent-driven-development`** (hoặc `executing-plans`) — thực thi từng task, mỗi task theo **`superpowers:test-driven-development`**: RED (viết Unity EditMode test fail) → GREEN → REFACTOR. Commit nhỏ sau mỗi task.
5. Gặp bug → **`superpowers:systematic-debugging`**, không đoán mò.
6. **`superpowers:requesting-code-review`** sau mỗi nhóm task; xử lý feedback bằng `receiving-code-review`.
7. **`superpowers:verification-before-completion`** — chạy test thật, đưa bằng chứng (output test, screenshot, profiler) trước khi nói "xong".
8. **`superpowers:finishing-a-development-branch`** — merge/PR, rồi **cập nhật mục 0 + Nhật ký, commit, push**.

Chạy test Unity headless (điều chỉnh đường dẫn Unity cho máy):
```bash
"/Applications/Unity/Hub/Editor/6000.0.71f1/Unity.app/Contents/MacOS/Unity" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults ./TestResults.xml -logFile -
```

---

## 3. Core loop

Auto-battler + backpack inventory. Doggo đứng trái, **tự ném đồ chơi**; quái đi phải → trái trên **3 lane có chiều sâu**. Người chơi chỉ quyết định **mua gì, ghép gì, đặt ở đâu**.

`Xem đợt tới → Mua & xếp đồ → Battle (tự chạy) → Nhận thưởng` × **5 đợt**.

- Start: **100/100 HP**, **18 xu**; Bag: Tennis Ball L1 + Bone Boomerang L1; Stash: Water Balloon L1.
- Quái lọt: thường −20, to −40, boss −60, slime con −10. HP ≤ 0 → **Defeat** ngay (thua ưu tiên nếu cùng tick). Hết đợt 5 còn HP → **Victory** (không bắt buộc giết boss).
- HP không tự hồi; chỉ Bone hồi khi kết liễu (cap 10 HP/đợt, max 100).

State machine: `Prepare → Battle → WaveEnd(1–4) → Prepare…` | `Wave5 clear → Victory` | `HP≤0 → Defeat`
- Prepare không giới hạn thời gian; Battle bật khi bag có ≥1 món tấn công.
- Battle khóa bag & kinh tế; chỉ Pause/Resume/xem info.
- Wave kết thúc khi đã spawn hết lịch **và** không còn quái sống (kể cả con tách/gọi). Bẫy/VFX không giữ wave.
- Mất focus → **auto Pause**, không fast-forward.

---

## 4. Inventory

- **Backpack 4×4 = 16 ô vuông**, cố định cả run. Không xoay, footprint không đổi theo cấp. Bone hình **L**: (0,0),(1,0),(0,1); ô khuyết (1,1) đặt món khác được. Anchor = ô trên-trái của bounding box.
- **Stash 5 slot** (mỗi slot 1 món bất kể size). Đồ mua vào stash, **không hoạt động**.
- Drag & drop: preview **xanh** hợp lệ / **đỏ** không hợp lệ → trả về, không đổi data. Kéo vào món **cùng loại & cấp** (<4) → **Merge** (báo trước vùng ghép). Kéo xuống **Supplies** → **Bán** (hiện giá trước khi thả). Hủy kéo / mất pointer / đổi orientation → rollback.
- Merge L1+L1→L2 … L3+L3→L4: giữ vị trí món đích, xóa nguồn, cộng giá trị đầu tư. Món đích phải ở bag.
- **Adjacency**: chỉ cạnh trên/dưới/trái/phải của ô thật (không chéo, không ô khuyết L). Một nguồn support tính 1 lần; nhiều Biscuit/Jar → lấy mạnh nhất; Biscuit + Jar cùng buff được.
- Không hiển thị sao; cấp phân biệt bằng **art**.
- Mọi thao tác inventory là **transaction** — không mất/nhân đôi item hay xu.

---

## 5. Vũ khí (12) — `WeaponSO`

`M(level) = 1 + 0.6 × (level − 1)` → 1 / 1.6 / 2.2 / 2.8. Tầm 0.68 (Kibble 0.45).

| ID | Footprint | Giá | Dmg L1 | CD (s) | Target | Kiểu |
|---|---|---|---|---|---|---|
| tennis-ball | 1×1 | 6 | 12 | 1.15 | Ground | Arc + bounce |
| bone-boomerang | L(3) | 9 | 12 | 2.8 | Ground | Pierce đi-về |
| frisbee | 2×2 | 10 | 16 | 2.4 | Ground+Air | Pierce 1 chiều |
| fish-toy | 2×1 | 7 | 22 | 1.8 | Ground | Arc single, bỏ giáp |
| water-balloon | 1×1 | 9 | 7 | 3.0 | Ground | Arc + AoE slow |
| banana-peel | 2×2 | 8 | 8/trap | 3.2 | Ground | Arc → bẫy |
| rubber-chicken | 1×2 | 8 | 8 | 2.6 | Ground | Arc + AoE knockback |
| kibble-bag | 2×2 | 10 | 6/hạt | 2.2 | Ground+Air | Fan 30° |
| mud-ball | 1×1 | 7 | 6+DoT | 2.0 | Ground | Arc + weaken + DoT |
| rope-knot | 2×1 | 9 | 10 | 3.4 | Ground | Arc + root + pull |
| bone-biscuit | 2×1 | 7 | — | — | Support | −CD kề cạnh 20/25/30/35% |
| treat-jar | 2×2 | 10 | — | — | Support | +Dmg 25/35/45/55%, +Crit 5/8/11/14 |

Skill & scaling theo cấp: **đúng bảng 4.2 GD** (Tennis 3/3/4/4 mục tiêu ×0.72/hop; Bone heal 1/2/3/4; Fish crit 15→30%; Water slow 50% 2.2→3.1 s; Banana root 1→1.6 s; Chicken push 0.04→0.07; Kibble 5→8 hạt; Mud weaken 25→40% + DoT 4 tick; Rope root 1.2→1.8 s + pull 0.03).
Crit: base 0% (Tennis 10%), cap 50%, ×2. DoT không crit.

```
Hit pipeline: canHit → dodge/immune → calc dmg → apply effects → resolve death
Raw   = base × M(lv) × (1 + jarDmg) × 0.72^hop × (crit ? 2 : 1)
Final = max(1, round( max(1, Raw − armor) × (1 + weaken) ))   // Fish: armor = 0
```
Projectile **snapshot** level/buff lúc phóng. Test bắt buộc theo ví dụ GD: Fish L2 → 35, crit → 70; hit 22 vào giáp 3 + weaken 25% → 24.

---

## 6. Combat simulation

- Sân logic: Doggo (0.16, 0.70); quái x 1.08 → 0.28 theo progress `p ∈ [0,1]`; lane y 0.53/0.68/0.83, hội tụ về y 0.70 sau p 0.55. Tốc chuẩn **0.0384 p/s**. p = 1 → leak.
- Khoảng cách Euclid trong không gian logic, không theo pixel.
- Target: quái sống, hit được, đúng Ground/Air, trong tầm, **p lớn nhất**; hòa → spawn ID sớm hơn. CD chỉ chạy khi có target.
- **Throw batch**: anim 0.9583 s, **release 0.625 s**; món ready gom chung 1 động tác; release mà mất target → giữ ready. `effectiveCD = max(0.9583, baseCD × (1 − biscuit))`. Offset đầu wave `0.3 + 0.28 × index` (sort y→x→ID).
- Projectile (6.2 GD): pierce 0.85 s/chiều, curve 0.018, **swept collision** bán kính 0.055; arc 0.48 s cao 0.13; Tennis hop 0.24 s cao 0.07; Kibble 1.4 u/s max 0.45.
- Status (6.4 GD): Slow lấy mạnh nhất; Root/Stun lấy hạn muộn nhất; Push/Pull dịch p ngay (Bat & Ice Cube miễn, boss/armored ½); Weaken 1 mức mạnh nhất; DoT refresh hạn không reset nhịp tick; boss ½ thời lượng CC.
- **Thứ tự 1 step**: timers/spawn → hits/traps/DoT theo ID → death & summons → move/jump & leak → HP Doggo/kết quả.
- Sim chạy **FixedTick 1/60 s** (accumulator), độc lập frame rate.

---

## 7. Quái (12) & 5 wave — `EnemySO`, `WaveSO`

`H(wave) = 45 + 55 × wave` → 100/155/210/265/320. HP = round(H × hệ số); Boss 1450.
Theo bảng 7.1 GD: slime-blue, slime-red (enrage <50%), monkey (né hit đầu), chicken (nhanh), raccoon (−3 xu thưởng khi lọt), bat (bay, nhóm 3, miễn push/trap), turtle (giáp 3, to), boar (charge ×2.5 ở p≥0.32), fish (nhảy mỗi 3 s, miễn hit khi nhảy), slime-purple (chết tách 2), ice-cube (miễn CC, giáp 1), gorilla boss (gọi 2 khỉ ở 60% & 30%).

```
W1 (8):  B B R B R B R B
W2 (10): B R M B M R B M R B
W3 (12): B R M C Q A A A B M R C
W4 (14): B R M T C Q O F P B M T C P
W5 (16): R M C A A A Q T O P I R M C I K
```
Spawn t=0, cách 1.5 s; AAA cách 0.25 s; boss cách 2 s. Lane luân phiên 0.53→0.68→0.83.

---

## 8. Kinh tế & Shop

- 3 thẻ, chỉ L1; mua → SOLD tới lần refresh, vào stash. Thiếu xu / stash đầy / SOLD → từ chối nguyên giao dịch.
- Shop đầu: Tennis / Biscuit / Frisbee. Reroll `2 + số lần đã reroll` (reset mỗi wave).
- Thưởng sau wave 1–4: **14/16/18/20**. Bán = `floor(75% × tổng giá trị đầu tư)`.
- Pool: W1 {Tennis, Bone, Frisbee, Fish, Water, Banana, Biscuit}; W2 +{Chicken, Kibble, Rope}; W3+ +{Mud, Jar}.
- Shop đầu W3: chưa có Frisbee/Kibble → thẻ 3 = Frisbee. Thiếu anti-air khi wave có dơi → cảnh báo cạnh Battle (không chặn).

---

## 9. VISUAL — "cute, readable, premium casual"

- Cartoon 2D, outline dày, màu bão hòa nhẹ; nền pastel ít chi tiết để quái & projectile **nổi bật**. 12 quái phân biệt được ở thumbnail 48 px.
- **2.5D giả**: lane xa scale ~0.85×, sort theo y (`SortingGroup` + Transparency Sort Axis (0,1,0)). Bóng ellipse dưới mọi actor/projectile (co lại khi projectile lên cao → đọc được arc).
- Doggo: idle thở, anticipation → throw (release đúng 0.625 s) → follow-through; giật khi bị lọt; vui khi kill streak.
- Item art đổi theo cấp L1→L4 (màu/viền/glow), không dùng sao.
- Layout (mục 2 GD): Battle chỉ hiện backpack dưới, sân rộng trên. Prepare → backpack + stash + supplies + Battle **trượt lên** (ease-out 0.25 s), dim sân. Safe area + lề ≥14 px, stash vuông, Reroll gần vuông, Battle cao 72–80 px, touch ≥44 px; màn thấp cho cuộn, không cắt nút.
- HUD: HP số + thanh (không tim), Wave x/5, xu, Pause. Nhãn: Backpack, Stash, Supplies, Reroll, Battle.

## 10. GAME FEEL / JUICE

Feedback rõ nhưng không ồn; có toggle **Reduce Motion**.
- **Drag**: nhấc item scale 1.1 + shadow, offset khỏi ngón tay; snap ease-back; xanh/đỏ + lắc nhẹ item khi sai. Haptic light khi snap.
- **Merge**: nguồn bay vào đích → squash & stretch → flash trắng + burst → đổi art → haptic medium. Viền sáng giữa support và món được buff.
- **Throw**: anticipation rõ, trail ngắn, xoay đúng kiểu (frisbee quay, xương đi-về).
- **Hit**: flash trắng 60–80 ms, knockback hình ảnh nhỏ, **hit-stop 30–50 ms chỉ khi crit/kill boss**. Damage number pop 1.3→1; crit to + màu khác + **CRIT**; né **DODGE**; gộp số nổi, không che thanh HP.
- **Status VFX**: slow giọt nước + tint xanh; root dây/vỏ chuối; mud vết bùn; stun sao quay.
- **Death**: poof bụi nhẹ; slime tím tách có pop. **Leak**: Doggo giật, viền đỏ mờ, thanh HP có trail chậm, shake rất nhẹ (tắt được).
- **Boss**: intro ngắn + thanh HP riêng; telegraph khi gọi đệ.
- **Audio**: SFX pick/drop/merge/sell/buy/throw/hit/crit/death/leak, pitch random ±5%; nhạc prepare chill, battle nhanh hơn.
- Tutorial 3 bước tại chỗ (Water vào bag → chạm shop xem giá → Battle), có Skip.

---

## 11. TỐI ƯU HIỆU NĂNG — 60 FPS trên máy yếu (Android ~3 GB RAM / iPhone 8)

- **0 B GC/frame trong Battle**: không Instantiate/Destroy, không LINQ, không string concat, không boxing/closure mỗi frame. Damage number: TMP pool + `SetText` số.
- **Object Pool** cho quái, projectile, VFX, damage number, bẫy (prewarm theo wave lớn nhất).
- **Không dùng Physics2D cho combat** — swept segment/circle tự tính trong sim.
- **1 manager Update** cho sim; state enemy/projectile dạng struct/array.
- Rendering: Sprite Atlas theo nhóm (Battle/UI/Items/VFX); ít material; tắt Raycast Target UI không tương tác; tách Canvas tĩnh/động; không Layout Group trên UI cập nhật liên tục; particle ít, không collision.
- Texture ASTC, tắt mipmap 2D/UI. Audio: SFX Decompress On Load, nhạc Streaming/Vorbis.
- `Application.targetFrameRate = 60` (tùy chọn 30 tiết kiệm pin). Kiểm overdraw.
- Build: IL2CPP, ARM64, Managed Stripping Medium.

---

## 12. Kiến trúc & Milestones

```
Assets/_Game/
  Data/          WeaponSO, EnemySO, WaveSO, ShopConfigSO, BalanceConfig_v1
  Core/          RunState, GameStateMachine, SeededRandom
  Inventory/     GridModel, StashModel, InventoryService (transaction), AdjacencyResolver
  Economy/       ShopService, EconomyService
  Combat/        CombatSim, Targeting, ThrowBatch, Projectiles, DamageCalculator, Status, Enemies, WaveSpawner
  Presentation/  BattleView, EnemyView, ProjectileView, DoggoAnimator, FeedbackFX, DamageNumberPool
  UI/            HUD, PrepareScreen, DragDropController, ItemDetailPanel, ResultScreen, PauseModal, Tutorial
  Tests/EditMode Inventory, Merge, Adjacency, DamageFormula, Status, Economy, WaveEnd, Determinism
```
Sim phát event (OnHit, OnCrit, OnDodge, OnKill, OnLeak, OnSummon…) → Presentation nghe. View không gọi ngược vào logic.

Mỗi milestone = 1 vòng Superpowers đầy đủ (mục 2):

| # | Milestone | M4 chia đôi: **M4a — Look & Feel** (branch `m4a/look-and-feel`) → M4b — Tutorial, Reduce Motion, cài đặt |
|---|---|---|
| M1 | Data & Inventory | Tất cả SO; grid 4×4 + stash + drag/drop/merge/sell + adjacency + test |
| M2 | Combat core | Sim fixed tick, 3 lane, targeting, throw batch; Tennis/Bone/Frisbee/Water; quái B/R/M; wave 1–2; win/lose |
| M3 | Full content | 12 vũ khí, 12 quái, status, boss, summons, 5 wave, shop/economy đầy đủ |
| M4 | Visual & Feel | Layout mobile, animation, VFX, damage number, haptic, audio, tutorial, Reduce Motion |
| M5 | Optimize & QA | Profiler (0 GC, 60 FPS), atlas, build Android/iOS, checklist 10.1 GD, headless sim 30 seed + report balance |

## 13. Definition of Done (checklist 10.1 GD)

- **Inventory**: chỉ đặt trong 16 ô; ô khuyết L dùng được; merge/bán/hủy kéo không mất hay nhân đôi; L4 không ghép tiếp.
- **Combat**: target đúng tầm/đất/bay; release 0.625 s; mỗi chiều hit 1 lần; giáp/crit/buff đúng công thức.
- **Status**: refresh không cộng vô hạn; miễn CC đúng; boss ½; cá nhảy không nhận hit; quái chết không lọt.
- **Kinh tế**: mua/reroll/bán/thưởng đúng; mua lỗi không trừ xu; raccoon không làm xu âm; shop seed không lệch do crit.
- **Wave**: 8/10/12/14/16; quái con tính vào điều kiện kết thúc; boss lọt −60; thua ưu tiên; Restart xóa sạch state.
- **UI**: combat chỉ hiện bag; safe area; không sao/toast; không cắt nút màn thấp; touch ≥44 px.
- **Perf**: 60 FPS, 0 B GC/frame trong battle trên thiết bị mục tiêu.

---

## 14. Nhật ký (append, mới nhất ở trên)

- **2026-12-29** — (Windows) **M62: tự chơi bản Android trên máy ảo, sửa lỗi tìm được.** Đã sửa: (1) lần bấm Back đầu tiên sau khi mở game bị mất: Android có hơn chục "bàn phím", Back đến từ cái tên "Virtual" chứ không phải `Keyboard.current` → `RunScreen.BackPressed` nghe mọi bàn phím; (2) hộp QUIT ghi "Your run is saved" (sai từ M49) và tiêu đề tràn bảng gỗ; (3) 3 sao ở bảng thắng lệch trái (ảnh có lề trống); (4) vệt nâu dưới chữ TOSS của logo; (5) dòng "New: …" hai hàng đè viền thẻ WAVE; (6) một khung hình giật dài làm mất nhịp "Wave cleared!" và khoảng chờ bảng kết quả (`BeatDelta`, tối đa 0,1 s mỗi khung). Đã chơi: màn 1 thắng 3 sao, màn 20 tới Boss (thua), bộ đồ khởi đầu, tutorial xem lại, pause, bản đồ, Collection. Quảng cáo test: +xu và hồi sinh đều nhận đúng, đóng sớm thì không có thưởng, mất mạng thì nút tự ẩn. Test mới: `M62DeviceTests`. User quyết (2026-12-29): giữ như M49, app bị Android tắt (kể cả lúc đang xem quảng cáo) là mất ván.
- **2026-12-30** — (Windows) **M64: có trẻ dưới 13 (user chọn) → hỏi năm sinh, quảng cáo theo tuổi.** Lần mở đầu tiên `AgePopup` hỏi "What year were you born?" trên Home: trung lập (không điền sẵn, không nói tuổi nào được gì), không bỏ qua được, hỏi một lần. Chỉ lưu nhóm tuổi (`dt.age`), không lưu năm sinh; năm sinh có thể ra hai tuổi thì lấy tuổi nhỏ hơn (`AgeRules`: dưới 13 Child, 13–17 Teen, còn lại Adult). Chưa biết tuổi thì AdMob không khởi động. Child/Teen: `AgeRestrictedTreatment` tương ứng, UMP `TagForUnderAgeOfConsent`, không hiện form xin quyền. Mọi người vẫn chỉ nhận quảng cáo hạng G. Sửa kèm: `PopIn` giữ sai cỡ popup nếu màn hình bố trí lại lúc popup đang bật ra. Test: EditMode 535/0 lỗi, PlayMode 309/0 lỗi, GC 4/4; máy ảo: trẻ sinh 2018 xem quảng cáo test được thưởng. **Khi phát hành:** Play Console khai đối tượng gồm cả nhóm dưới 13 và nhóm lớn hơn, chính sách quyền riêng tư phải nói về trẻ em; nếu thêm mạng quảng cáo khác thì chỉ dùng mạng đã chứng nhận Families. Các việc còn lại ở mục M63.
- **2026-12-30** — (Windows) **M63: rà quảng cáo theo chính sách Google, sửa lỗi tìm được.** Đã sửa: (1) mở game lúc mất mạng thì cả phiên không có quảng cáo → `AdMobAds` hỏi quyền lại khi có mạng; (2) quảng cáo tải sẵn quá 1 giờ là hết hạn → tải lại sau 55 phút; (3) SDK báo thưởng sau khi đóng thì mất thưởng → chờ thêm 0,5 s (`AdOutcome`); (4) tải lỗi thử lại 2 s … tối đa 5 phút, không thử khi mất mạng; (5) hàng AD PRIVACY trong Settings/Pause, chỉ hiện nơi luật yêu cầu (UMP `PrivacyOptionsRequirementStatus`); (6) chỉ nhận quảng cáo hạng G; (7) form xin quyền không che trận đang đánh; (8) nút WATCH AD tự hiện/ẩn theo quảng cáo, bỏ qua cú bấm trong 0,6 s đầu sau khi REROLL đổi thành WATCH AD; nút hồi sinh ghi rõ "(50% HP)" và mờ đi khi không có quảng cáo. Test mới: `AdRulesTests`, 2 test trong `RewardedAdTests`. APK: target API 36, thư viện căn 16 KB. **Còn lại trước khi phát hành (cần user):** ID AdMob thật (App ID + rewarded), thông báo GDPR trong AdMob, trang chính sách quyền riêng tư (link ở Play Console và trong game), chọn độ tuổi mục tiêu (có trẻ dưới 13 thì phải thêm màn hỏi tuổi và gắn thẻ trẻ em), khai Data safety + Advertising ID, app-ads.txt, khóa ký + bản AAB; iOS: ATT.
- **2026-12-29** — **M61b: build Android trên Windows.** APK build từ máy Windows bị văng khi mở ("Missing application ID"): bước chèn App ID của plugin AdMob chỉ được biên dịch khi Unity đang mở sẵn nền tảng Android. `BuildTool` giờ từ chối build Android/iOS nếu sai nền tảng → lệnh build phải có `-buildTarget Android` (hoặc `iOS`). Thêm `BuildTool.AndroidEmulator` (x86_64, `Builds/Android/DoggoToss-emulator.apk`) vì bản ARM64 văng trên máy ảo PC; bản cho điện thoại vẫn ARM64. Đã mở và vào màn 1 trên máy ảo Android 14 (`-feature -Vulkan`); SDK quảng cáo khởi động được, chưa thử xem hết một quảng cáo.
- **2026-12-25** — (Mac) **M61: quảng cáo AdMob thật (mã test).** Plugin Google Mobile Ads 11.8.0 qua OpenUPM (`Packages/manifest.json`, kéo theo External Dependency Manager). `AdMobAds` (Presentation/Ads) cắm vào `IAdService`: hỏi đồng ý UMP → `MobileAds.Initialize` → luôn giữ sẵn 1 quảng cáo có thưởng, tải lại sau mỗi lần xem, lỗi thì thử lại sau 2→64 s; chưa có quảng cáo thì nút ẩn như `FakeAds.NoFill`; thưởng trao khi quảng cáo đóng. Chỉ bản build điện thoại dùng AdMob (`AdsConfig.UseAdMob`), Editor và test vẫn dùng `FakeAds`. Mã test của Google: đơn vị quảng cáo trong `AdsConfig`, App ID trong `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset` — hai chỗ dán mã thật. Plugin nâng Android minSdk 23→24 và thêm gradle template ở `Assets/Plugins/Android`. Build APK dev thành công; APK có App ID test, SDK quảng cáo có thưởng và UMP. Còn trước phát hành: mã thật, nút "Privacy options" trong Settings (châu Âu), câu hỏi ATT trên iOS. Thiết kế: `specs/2026-12-25-m61-admob-design.md`. Test: EditMode 518/531, PlayMode 299/345 (0 lỗi).
- **2026-12-24** — (Mac) **M60: tinh chỉnh lại L2, L7, L11, L13, L14 (rồi L15, L17).** Playtest `PlaytestStats` trên `main` M59 (100 lượt ngẫu nhiên/level, `evidence/m59-playtest-stats.md`) báo 15/20 trúng mục tiêu, lệch ở L2, L7, L11, L13, L14. Nguyên nhân chính là nhiễu: 100 lượt sai số ±10 điểm. `LevelSawtoothTuner` thêm biến `TUNE_RUNS` (mặc định 100); chạy 400 lượt/bước cho 5 level trên (đổi ≤0,02: L7 0.99, L11 0.94, L13 0.87, L14 1.07, L2 giữ 1.38), kiểm 600 lượt trên seed mới: 19/20 (`evidence/m60-level-check-a.md`), L15 +7, L17 +6; chỉnh tiếp L15 1.09, L17 0.85, kiểm lại 600 lượt trên seed khác: **20/20 trong ±7, 17/20 trong ±4** (`evidence/m60-level-check-b.md`). Ảnh 28 màn hình hiện tại: `evidence/m59-screens/`. Test: EditMode 518/531, PlayMode 299/345 (0 lỗi).
- **2026-12-23** — (Windows) **M59: cân bằng bộ đồ khởi đầu L2/L4, rà toàn bộ UI.** L2: Splash Start (frisbee + bóng nước), Muddy Paws (boomerang + bùn) thay Double Trouble. L4: Push Back (chuối + gà), Slow & Steady (boomerang + bóng nước) thay Big Bite. Đo 500 seed (`KitBalance`): L2 78/76/Classic 85%, L4 52/55/Classic 52% (trước: L4 lệch 38 điểm). `UiAudit` chụp 28 màn hình × 5 cỡ máy; đã sửa: nút gạt Settings lệch hàng, SOLD xuống dòng và giá tràn trên tablet, nền không phủ dải tai thỏ, lưới COLLECTION đè viền, chỉ số Rùa xuống dòng, mũi tên BACK dính mép, ▶ PLAY chưa căn giữa, icon bộ đồ không đều cỡ, nhãn NEW lòi ra khỏi bảng.
- **2026-12-23** — (Windows) **M58: sửa lớp hiển thị của tutorial (user báo).** Tutorial luôn nằm trên huy hiệu WAVE và bảng chỉ số (trước đây huy hiệu sáng trên nền tối, bảng che mất bàn chân chỉ). Khi kéo đồ: câu nhắc nằm dưới STASH nên không bị đồ trong ba lô đè, khung vàng đứng ở ô cần thả. Bàn chân chỉ vào mép trên, không che tên món, dấu ✕, chữ BATTLE. "Lv 2!" hiện trên nền sáng, trên bảng tên BACKPACK, rồi mới tới câu nhắc cuối. Nền tối phủ cả dải tai thỏ. Test: 3 test `M58_*` trong `TutorialTests`; ảnh từng bước ở 3 cỡ màn hình: `docs/superpowers/evidence/m58-tutorial`.
- **2026-12-23** — (Windows) **M57: thêm game feel; M55 cân bằng lại L6–20 trên `main` mới.** Quái chết bị hất văng xa Doggo và xoay (Boss nổ tại chỗ); đếm combo "x3!" trên đầu Doggo; thanh máu quái có vệt trễ; món đang kéo nghiêng theo tay; món ghép được trong ba lô phập phồng; đặt đồ có bụi và rung nhẹ, ghép rung vừa và nổ to theo cấp. Tất cả theo `Juice.ReduceMotion`. Nút quảng cáo ghi "WATCH AD" + số xu. Bot ngẫu nhiên 300 trận/level: 20/20 trong ±7 điểm (`docs/superpowers/evidence/m55-balance.md`). Trang chọn hiệu ứng popup: `tools/popup-fx`. Test: `M57FeelTests`; ảnh: `docs/superpowers/evidence/m57-feel`. **Còn lỗi:** `EconomyReportTests` đỏ, bộ đồ khởi đầu lệch nhau quá 15 điểm (L2: Splash Start 89% / Double Trouble 73%; L4: Push Back 77% / Big Bite 42% / Classic 39%); chưa sửa. Các test khác: EditMode 517 đạt, PlayMode 291/0 lỗi, cổng GC 4/4.
- **2026-12-21** — (Mac) **M56: đưa các hiệu ứng người dùng chọn trên trang chọn hiệu ứng vào game.** Sao Victory đập xuống từ 3× rồi rung, bụi vàng và lắc nhẹ khi chạm (`RewardReveal`); số thưởng đếm xong đập mạnh và chớp vàng; xu cuối wave bung thành vòng rồi bị hút lần lượt vào ví (`CoinFly.PathAt`); banner đập xuống, giật ngang, cuối bay lên mờ đi (`BannerView.Pose`); nút BATTLE thở ±4 % quanh tâm khi sẵn sàng; mọi nút bấm lún quanh tâm (trước co về góc trái trên) và mặt nút lóe trắng (shader `Resources/Shaders/UIFlash`); nhãn "Lv N!" khi ghép bật ra mạnh rồi bay lên; nhãn NEW lắc nảy mỗi 1,4 s; bản đồ: ổ khóa level vừa mở rung rồi rơi (`LevelMapPanel.LockPose`). Giữ nguyên như trong game: popup Settings, mua đồ, chuyển màn, số sát thương. Trang chọn hiệu ứng thêm 6 kiểu pháo mừng và 11 kiểu mở/đóng popup cho các nhóm chưa chọn. Quay trong game: `PopupFxStrip.CapturePickedEffects` → `evidence/m55-fx-ingame-gif/`. Test: EditMode +9 bài đường cong (FeelCurveTests 13/13), PlayMode 282/319 (0 lỗi), thêm bài nút BATTLE thở; bài nhấn nút chuyển sang nút không thở. **Vòng 2:** pháo giấy Victory thành hai ống pháo ở hai góc dưới bắn chéo vào giữa màn (130 mảnh, 4 loạt; `Confetti.Launch/Advance`; sau góp ý "rải đều": tầm bắn và độ cao lấy theo dãy tỉ lệ vàng, mảnh lên cao 12–55 % màn và trải 10–90 % bề ngang, đều khắp màn); Settings đóng bằng thu lại 0,2 s (`PopOut`: popup đóng ngay về logic, một bản sao trong suốt, không nhận chạm, thu nhỏ rồi tự xoá). **Vòng 3** (người dùng: "làm hiệu ứng đóng cho các popup còn lại"): Quit, Victory/Defeat (cả khi bấm VIEW BAG) và chọn kit cũng thu lại 0,2 s bằng `PopOut`; nút PLAY AGAIN nằm ngoài panel nên được sao chép theo và thu về tâm panel cùng lúc. Popup Wave giữ kiểu thu vào huy hiệu. Test: FeelCurveTests 15/15, PlayMode 284/322 (0 lỗi; HomeTests bỏ qua bản sao đang đóng). Quay: `evidence/m56-fx-ingame-gif/`.
- **2026-12-21** — (Mac) **M55: cân bằng lại L2 và L6–20 theo báo cáo M54.** Thước đo mới là bot mua ngẫu nhiên (giống người đang học), mục tiêu răng cưa: L1–3 ≥70%, level thường 50–65%, đỉnh 5/10/15/20 30–45%. L2 hệ số máu 0.70 → 0.64 (ngẫu nhiên 42% → 51–59%, BuyerBot 82–90%). LevelGen không thêm dơi làm quái phụ nữa (M54: dơi gây 90% sát thương); dơi có sẵn trong mẫu thì giữ. `RandomTuner` (Explicit) chia đôi hệ số máu L6–20 trên bot ngẫu nhiên rồi ghi `LevelTable`. Kết quả bot ngẫu nhiên (M54 → M55): L6 27→59 · L9 36→51 · L11 18→38 · L12 28→56 · L16 19→59 · L17 22→47 · L20 14→33; L6–20 nay 26–59%, không còn level <25%. Test nới: dải BuyerBot L2 70–92%, hệ số máu 0.15–1.8 (level dựa trên L2 nhiều dơi ở gần đáy, L6 = 0.19). Báo cáo `evidence/m55-random-ladder.md`, `m55-playtest-stats.md`, `m55-playtest-runs.csv`. Kèm `PopupFxStrip` (Explicit, chụp hiệu ứng popup) và ảnh `evidence/m55-popup-fx-gif/`. Test: EditMode 519 (0 lỗi), PlayMode 281/317 (0 lỗi).
- **2026-12-18** — (Mac) **M53 (người dùng): cân bằng lại 5 level đầu.** Trước: level 1 đã có 11 loại quái + King, mọi level đều có King. Nay mỗi level thêm tối đa 2 loại: L1 slime xanh/đỏ + khỉ (wave riêng, shop/kinh tế vẫn của GD; wave 1 giữ máu 0.86 để túi khởi đầu thắng trận tutorial) · L2 + dơi · L3 + rùa, heo rừng, **King từ L3** · L4 + slime tím, gà · L5 + gấu mèo, băng. Hệ số máu {1.57, 0.70, 0.95, 0.68, 0.42}; kit L3 Shell Cracker cất bùn, L4 "Push Back" (boomerang + gà) và "Big Bite" (boomerang + cá). LevelGen: level 6–20 luôn có King ở wave 5; LevelTuner chạy lại `LevelTable`. BuyerBot (96 seed/kit): L1 86% · L2 72% · L3 59% · L4 59% · L5 47%; L6→L20 41%→11%. Công cụ: `LevelAudit` (loại quái, tỉ lệ thắng, tổ hợp đồ), `LadderSweep` (quét máu, ứng viên kit); báo cáo `evidence/m53-level-audit-{before,after}.md`. Test: EditMode 506/506, PlayMode 280 + WavePreview 11/11.
- **2026-12-18** — (Mac) **M50–M52 (người dùng): sửa theo playtest, bóng quái, nền trận, tutorial mới.** M50: dòng 12/12 FOUND căn giữa dải gỗ của Collection, viền buff neon dày, bỏ PREVIEW khỏi popup wave, NEW chỉ hiện một lần. M51: ẩn quái Cá (thay bằng slime đỏ), nền trận nhìn ngang `Kit/Map/battle-field.png`; hết "chớp chớp" (chí mạng không còn nháy trắng cả màn, flash trúng đòn nhẹ và giãn cách, vòng trạng thái đổi màu mượt); bóng dưới chân quái quay lại: hình bầu dục mềm, nằm trên mặt đất, co nhỏ và nhạt khi slime nhảy (độ nhảy đo trên thân, slime đỏ không tính giọt nhầy); tool **DoggoToss ▸ Effect Colours** chỉnh màu hiệu ứng trạng thái, flash, bóng, vòng. M52: **tutorial theo lượt** — lượt 1: mua Frisbee → bàn chân kéo mẫu vào ba lô → chạm món đồ xem chỉ số → thanh tổng chỉ số → BATTLE; trong trận một dòng giải thích; lượt 2: mua món sinh đôi (shop được đảm bảo có) → kéo chồng lên để ghép → BATTLE. Mỗi bước làm tối màn hình, chỉ vùng sáng nhận chạm, có Skip; tutorial chờ dưới popup wave (lỗi cũ: popup WAVE 1 che ba lô khi tutorial bảo kéo đồ). Sửa playtest cũ, thêm `TutorialPlaytest` (chạm thật, ảnh từng bước ở `evidence/m52`). Test: EditMode 505/505, PlayMode 281/281, playtest 3/3.
- **2026-12-14** — (Mac) **M49 (người dùng): sửa theo playtest.** Cảnh báo anti-air thành dòng đỏ trong thẻ WAVE (bỏ tag dưới BATTLE); chữ best-fit cắt dọc để thật sự co (thẻ WAVE, popup kit, tutorial, nút kết quả), banner LEVEL co cả thẻ `<size>`; cooldown thành lớp đen bóng trong suốt rút từ trên xuống (shader `UICooldown`), món chưa ném thì sáng đủ; shop bỏ tag GOOD VS, icon to và căn giữa; tool Editor **DoggoToss ▸ Animation Speeds** (hệ số tốc độ cho 14 animation, asset `Resources/Tuning/AnimationSpeeds.asset`); trong Editor mất focus không mở Settings; **thoát game là bắt đầu lại**: không lưu ván nữa, mở game vào Home với ván mới (sao, level mở, cài đặt giữ). Biên dịch sạch bằng Roslyn của Unity; **chưa chạy bộ test Unity** (Editor đang mở). Bàn giao: `docs/HANDOFF-2026-12-14.md`.
- **2026-12-14** — (Mac) **M48 (người dùng): quái đi bằng vòng cắt từ video Google Flow, duyệt trên trang review trước khi vào game.** Gà 13, khỉ 16, gấu mèo 12, heo rừng 9, rùa 14, King 16, cá 10, đá băng 8 khung; slime và dơi giữ nguyên. Nhịp ≈12 khung/s ở x2 (gà 15). Quái không còn đòn đánh khi tới Doggo (chỉ dơi giữ cú lao), ảnh attack đã xoá. Script `tools/kit/flow/process_walk_videos.py`, trang review `tools/kit/flow/review/`. Test: EditMode 495 (489 đạt, 0 lỗi), PlayMode 304 (275 đạt, 0 lỗi). Flipbook `evidence/m48/enemy-frames.html`. Chưa merge `main`.
- **2026-12-14** — (Windows, làm qua đêm theo lời người dùng "bước nào tự làm được thì cứ làm") **M47: 20 level, bước 7–8 (công cụ level + cân bằng)**, merge vào `main`. L1–L5 giữ nguyên. L6–L20 sinh tự động (`LevelGen`) từ chủ đề L2–L5 (dơi, mai cứng, chiêu trò, tổng hợp): giữ thứ tự quái của level gốc, thêm quái cùng wave, ưu tiên quái đặc trưng chủ đề, tối đa 24 quái/wave, King luôn cuối wave 5; dùng lại túi khởi đầu của level gốc. `LevelTuner` (chạy tay, ~1 giờ) dò HP từng level cho bot mua hợp lý thắng giảm đều từ ~41% xuống ~22%; bảng ghi vào `LevelTable.cs`, báo cáo `docs/superpowers/evidence/m47-level-ladder.md` (kiểm lại: L6 51% … L20 15%). Bản đồ level lật trang 5 level/trang, mũi tên xanh ◀ ▶, phụ đề "LEVELS 6-10", mở đúng trang level đang chơi, sao /60; sửa thêm lỗi cũ trên iPad: sao của đồng xu thấp nhất bị bảng tên che. Thêm ledger M33–M41, M43. Test: EditMode 502 (495 đạt, 7 bỏ qua), PlayMode 308 (276 đạt, 32 bỏ qua), cổng GC player 4/4; build Windows OK. Chưa có người chơi thử L6–L20.
- **2026-12-14** — (Mac) **M47 (người dùng): trận mặc định chạy x2, nhịp bước của quái chỉnh lại cho x2, đá băng bỏ chân và nảy như slime.** `RunScreen.Speed` mặc định 2, nút debug vòng 2x → 4x → 1x. Thời gian mô phỏng không đổi nên tỉ lệ thắng giữ nguyên. Slime và dơi giữ như cũ; `EnemyGait.Rate` của khỉ, gà, gấu mèo, heo rừng, rùa, King và cá giảm một nửa (người dùng: "bước quá nhanh"), đá băng 1.5 → 1.2. Đá băng vẽ lại bằng một lần sửa trên tấm M46 trong Flow (`ice-hop-a`), cắt bằng `process_enemies.py I` (script giờ nhận mã từng con). Spec `specs/2026-12-14-m47-default-2x-gaits-design.md`, plan `plans/2026-12-14-m47-default-2x-gaits.md`. Test trên Mac: EditMode 495 (489 đạt, 6 bỏ qua); PlayMode 304 (275 đạt, 29 bỏ qua; `Enemies_WalkInTheirOwnGait_OnTheBattleClock` xem gà gấp đôi số tick vì gà bước chậm lại). Bản chơi thử `Builds/Mac/DoggoToss.app`; người dùng chưa chơi thử.

- **2026-12-14** — (Windows) **M46b (người dùng): quái có chân đi đủ một sải trái–phải**, merge vào `main`. Gà, khỉ, gấu mèo bước chân này rồi chân kia; heo rừng, rùa, King (chống tay) đi theo cặp chân chéo. Mỗi vòng 8 khung do Flow vẽ lại từ tấm cũ của chính con đó; một vòng = 2 bước nên tốc độ bước giữ như cũ (`FrameBox.Steps`). Người dùng duyệt trong game. Test: EditMode 494 (488 đạt, 6 bỏ qua), PlayMode 303 (274 đạt, 29 bỏ qua).

- **2026-12-13** — (Windows) **M46 (người dùng): quái đi và đánh bằng từng khung hình vẽ bằng Google Flow**, merge vào `main`. 11 con có vòng đi bộ và 4 khung đánh (lấy đà, đánh, trúng, thu về). Khi tới Doggo (lọt), con quái diễn đòn đánh rồi mới biến mất; bật Reduce Motion thì bỏ qua. Sau lần chơi thử đầu: gà và khỉ đi 12 khung (Flow vẽ thêm 6 khung chen giữa); dơi có 12 khung đập cánh mới, thân đứng yên và hơi nhích lên khi cánh đập xuống; slime nhảy thấp lại, còn 45%. Script `tools/kit/flow/process_enemies.py` xoá watermark Flow bằng bản đo, cắt nền, gom mọi khung của một con vào một hộp chung. Flipbook ở `evidence/m46/enemy-frames.html`. Người dùng duyệt dơi và slime; **còn lại: vòng đi của các con có chân** (gà, khỉ, gấu mèo, heo rừng, rùa, King) mới chỉ bước một chân rồi lặp — cần Flow vẽ lại một sải đủ trái–phải (con 4 chân đi theo cặp chéo); script đã nhận tấm đi riêng (`take` dạng dict), đang chờ đăng nhập lại Flow trong khung trình duyệt của app. Test: EditMode 493 (487 đạt, 6 bỏ qua), PlayMode 303 (274 đạt, 29 bỏ qua), cổng GC player 4/4.

- **2026-12-13** — (Windows) **M45 (người dùng): animation cho các con quái còn lại**, merge vào `main`. Không có phiên Mac để vẽ khung hình bằng Flow như con dơi, nên mỗi con dùng 1 ảnh và được tạo dáng bằng code (`EnemyGait`): slime nén–giãn và nhảy, khỉ nhún, gà lạch bạch nhanh, gấu mèo rón rén, heo rừng chạy nước kiệu (nhanh hơn khi húc), rùa lê chậm, King dậm nặng, cá quẫy, cục đá trượt và rung như thạch. Đồng hồ dáng đi riêng từng con: đứng yên khi bị trói, chậm khi bị làm chậm, Reduce Motion thì đứng im. Test: EditMode 491 (485 đạt, 6 bỏ qua), PlayMode 300 (272 đạt, 28 bỏ qua), cổng GC player 4/4.

- **2026-12-13** — (Windows) **M44 túi khởi đầu + shop thông minh (L2–L5)**, merge vào `main`. Mỗi run L2–L5 bắt đầu bằng popup CHOOSE YOUR KIT (3 túi theo level, túi Classic luôn có); shop L2–L5 không trùng thẻ, đồ khắc chế wave tới ra gấp đôi kèm nhãn GOOD VS + icon quái, từ wave 3 có 15% một thẻ LV 2 giá ×1.5. L1 giữ nguyên GD (roll shop được ghim bằng test). Save v4 (kit + cấp thẻ; v1–v3 vẫn đọc, run L2–5 cũ thành Classic). Chỉnh độ khó: HP 0.86/0.62/0.87/0.90/0.50 → L1 78% · L2 65% · L3 57% · L4 51% · L5 42% (`evidence/m44-economy-report.md`). Review độc lập: 0 Critical, 1 Important (giá thẻ LV 2 trong bảng chi tiết) đã sửa cùng 4 minor. Test: EditMode 487 (481 đạt, 6 bỏ qua), PlayMode 299 (271 đạt, 28 bỏ qua), cổng GC player 4/4; sau sửa review chạy lại Core 203/203 và PlayMode liên quan 56/56. Ledger `evidence/m44-execution-ledger.md`, ảnh `evidence/m44/`.

- **2026-12-13** — (Windows) Cập nhật bảng trạng thái và viết `docs/HANDOFF-2026-12-13.md` từ lịch sử git M15–M43; không đổi code. Windows đã pull tới `c532789`, cài CodeGraph 1.6.7 và index lại repo. Test trên Windows (Unity 6000.0.71f1): EditMode 456/456, PlayMode 264/264, cổng GC player StandaloneWindows64 4/4.

- **2026-12-10** — Bước 4: Google Flow vẽ 4 mockup (Home A/B, bản đồ level, Collection), người dùng chọn Home A + bản đồ đường mòn + làm Collection luôn. M22 Home (PLAY/CONTINUE, LEVELS/COLLECTION/SETTINGS, nút HOME trong Settings/tạm dừng/kết quả), M23 bản đồ đường mòn (chọn level rồi PLAY), M24 Collection (12 loại, đã gặp có màu + thông tin, chưa gặp '???'). M18–M21: popup xem trước wave hiện đủ quái, quái chưa gặp ẩn, sửa chữ/viền theo góp ý.

- **2026-12-10** — M16: dơi và cục đá quay mặt về Doggo (người dùng chơi thử). M17: đếm quái hạ/lọt nằm trong run và được lưu (save v2), nút LEVELS trong Settings, ảnh iPad + 20:9 (`evidence/m17/`), cổng GC 4/4 ở lần 2 (lần 1 lỗi chập chờn 2/150).

- **2026-12-10** — M14 (bước 2): 5 level làm tay — L1 Backyard (GD), L2 Night Flyers (dơi sớm + gấu mèo), L3 Shell Shock (rùa/heo/đá), L4 Slippery Tricks (cá nhảy + slime tách), L5 Last Stand (80 quái). Thắng mở level kế (NEXT LEVEL, "LEVEL n UNLOCKED!"), lưu sao tốt nhất; chip LEVEL dưới xương WAVE và chạm xương WAVE mở bảng LEVELS; banner tên level + điểm mới khi vào run; dòng "New:" ngắn gọn, ưu tiên dơi/boss. Bot thắng L1 40% → L5 23%. Ảnh `docs/superpowers/evidence/m14/`.

- **2026-12-10** — M13: art Google Flow (Nano Banana 2.1, vì Nano Banana 3 hết lượt) cho Rubber Chicken/Kibble Bag/Mud Ball/Rope Knot/Treat Jar (4 cấp mỗi món) và Dơi/Gấu mèo/Heo rừng/Cá nhảy/Cục đá/Slime tím (slime con dùng chung ảnh, vẽ nhỏ hơn). Bỏ icon chữ tạm. Script `tools/kit/flow/process_sheets.py`. Ảnh `docs/superpowers/evidence/m13/`.

- **2026-12-10** — M12c: số sát thương không còn đè banner boss (đẩy xuống dưới banner khi banner hiện); popup Pause ôm sát các hàng. Ảnh `docs/superpowers/evidence/m12c/`. PlayMode 184/184.

- **2026-12-10** — M12b (6 lỗi UI từ ảnh m12, phiên Windows gửi sang): PREVIEW không che số wave; bỏ vết chữ lòi dưới khung xem trước; tên món nằm trong thẻ shop; popup pause / Defeat co theo nội dung; thanh máu boss có khung, banner boss cách xuống; phần thưởng có chú thích COINS / DEFEATED / WIN. Ảnh `docs/superpowers/evidence/m12b/`. Test: EditMode 414/414, PlayMode 182/182. Art Google Flow vẫn chờ xác nhận trực tiếp trong phiên Mac.

- **2026-12-10** — M12 (yêu cầu chuyển từ phiên Windows): Music/Sound bật lại về mức cũ; Reduce Motion có icon riêng; ẩn Replay tutorial trên màn pause; tag PREVIEW nằm trong khung. Ảnh các scene ở `docs/superpowers/evidence/m12/`. **Chưa làm: art Google Flow** (5 món × 4 cấp + tấm 6 quái) — cần người dùng xác nhận trực tiếp trong phiên Mac (chỉ dùng Google Flow, không ChatGPT). Test: EditMode 414/414, PlayMode 177/177.

- **2026-12-09** — M11 nhóm A (góp ý trên bản Mac): giá shop không xuống dòng, tên món nằm trên icon; thanh chỉ số 80; bảng thông tin tự co theo chữ; slime wave 1 hiện màu (NEW chỉ từ wave 2); khung xem trước wave mở to 2,5 s rồi thu về huy hiệu "WAVE n" góc trên trái (bấm để mở lại). Review opus: 2 Important đã sửa. Test: EditMode 412/412, PlayMode 175/175, GC 4/4. Ledger `m11-execution-ledger.md`. Còn lại: nhóm B–E trong danh sách vấn đề (art thiếu, âm lượng nhớ mức cũ, icon Reduce Motion, tag PREVIEW…), rồi level 2–5.

- **2026-12-09** — M10 (bước 2: chốt UI): thanh chỉ số to hơn (60); bảng thông tin vũ khí nằm sát trên thanh chỉ số; khung xem trước wave theo thiết kế Google Flow "Option 2B" người dùng chọn (bảng WAVE n + chó Shiba + tag PREVIEW, ô quái có chip số lượng, quái lần đầu = bóng đen + NEW!, luôn giữ ô cho quái mới và boss khi phải gộp "+k"). Flow chỉ còn 1 lượt Nano Banana 3 (hồi sau ~20 giờ) — đã dùng để tạo tấm mảnh 2B. Review opus: 3 Important đã sửa. Bài đo GC đỏ thất thường 3 lần trong ngày → đã tách nhiệm vụ điều tra. Test: EditMode 412/412, PlayMode 171/171. Ledger `m10-execution-ledger.md`.

- **2026-12-09** — M9b theo yêu cầu: bỏ bảng Pause; bấm pause trong trận (hoặc mất focus) mở popup Settings với RESUME + RESTART (RESTART hỏi lại "SURE?" một lần); màn chuẩn bị giữ CLOSE; bỏ nút "?" thừa trong trận. Review opus: 0 Critical/Important. Bài đo GC có 2 lần đỏ không tái hiện được trong ngày → đã tách nhiệm vụ điều tra riêng. Test: EditMode 411/411, PlayMode 165/165.

- **2026-12-09** — M9 (bước 2/4: chốt UI, popup): dựng lại popup Thắng / Thua / Settings theo thiết kế Google Flow của team (17 ảnh 1K, `tools/kit/flow/process_flow.py` → `Resources/Kit/Popup`). Thắng: sao theo HP còn lại, WAVE n/5 CLEAR!, thưởng (xu, quái hạ, cúp), PLAY AGAIN + VIEW BAG. Thua: REACHED WAVE n/5, quái lọt cuối, xu, TRY AGAIN + VIEW BAG. Settings: công tắc Music / Sound FX / Vibration / Reduce Motion, Language, Replay tutorial, Close + ✕. Đã chốt: **1 level = 1 run 5 wave** (người dùng xác nhận). Review opus: 0 Critical, 1 Important đã sửa. Ledger `m9-execution-ledger.md`. Test: EditMode 411/411, PlayMode 165/165.

- **2026-12-09** — Người dùng đưa quy trình 11 bước (prototype → vertical slice 5 level → hệ thống/save → UI/UX → game feel → tutorial/kinh tế/monetization → công cụ level → cân bằng → sản xuất hàng loạt → QA → release). Kiểm điểm: bước 1 xong; game feel (bước 5) và tối ưu (bước 10) làm sớm; 20 level + tuner (bước 7–8) làm sớm → dừng, cất ở `m8/levels`. M7c theo yêu cầu: chạm thẻ shop là mua (rê chuột / giữ để xem), thanh chỉ số ba lô có icon (sát thương, tốc độ ném, chí mạng, anti-air), cụm chuẩn bị đẩy lên chừa dải banner quảng cáo; review opus 4 Important đã sửa (ledger `m7c-execution-ledger.md`). Thêm `BuildTool.MacDev` (Builds/Mac/DoggoToss.app). Test: EditMode 411/411, PlayMode 159/159, GC 4/4.

- **2026-12-09** — M7 Game feel xong (Mac kiểm lại toàn bộ commit Windows: EditMode 406/406, PlayMode 136/136, GC 3/3), merge vào `main`. Làm nốt: C3 khỉ được gọi có khói + "!" trên vua, slime tím tách nổ goo; D3 trống khi boss trên sân; E1 mua → món bay từ thẻ vào stash; E2 "Lv N!" khi ghép; E3 kéo món hỗ trợ sáng các món sẽ được buff; E4 nút BATTLE thở khi sẵn sàng; E5 reroll lật 3 thẻ lần lượt; A4 vua chết → chậm 0,3× trong 0,4 s (review phát hiện chưa làm). Sửa theo ảnh chơi thử: pháo giấy không che HUD; số/chữ trong đám đông không dính và không leo lên HUD/hàng DEV. Test tắt tiếng (`MuteDuringTests`). Cổng 0 GC chạy 2 bộ đồ (thêm dây/gà/chuối, ép vua gọi khỉ), tạo sẵn glyph chữ. Test: EditMode 407/407, PlayMode 148/148, player GC 4/4, 2 bot chạy hết run. Final review (opus): 0 Critical, 2 Important đã sửa; 10 minor ghi trong ledger.

- **2026-12-09** — Đối chiếu game ↔ GDD (chữ + 4 hình): hướng nhân vật, số liệu 12 món/12 quái/5 wave, kinh tế, bố cục đều khớp. Sửa GD 2: màn Thua hiện nguyên nhân cuối ("X got through") và nút **Try again** (thắng vẫn Play again). Còn lệch chờ quyết định: điều khiển bàn phím (GD 9.2), lớp mờ phủ sân khi chuẩn bị, art còn thiếu, số sát thương chồng nhau — xem `docs/superpowers/evidence/gd-audit-2026-12-08.md`. Thêm `BuildTool.WindowsDev`; `tools/run-tests.sh` chạy được trên Windows (Git Bash). Test trên Mac ở `dd32a20`: EditMode 394/394, PlayMode 109 đạt / 0 lỗi / 3 không chạy (112), FullRunPlaytest thắng đủ 5 wave.

- **2026-12-08** — M6b (máy Windows): sửa 9 minor còn nợ của M6 trên branch `m6b/minor-fixes`. Thanh cooldown tạo sẵn khi vào trận; Settings mở lúc pause thì ẩn bảng Pause (một lớp mờ), đóng thì bảng quay lại; Settings mở trong 0,6 s chờ kết quả nằm trên màn kết quả; chớp trắng nghiêng theo heo rừng; IMMUNE đọc từ chỉ số slow/root/push, tối đa 1 chữ mỗi tick; thêm test IMMUNE âm; hết trận thì bỏ pause và ẩn đồ đang bay. Test mới: PlayMode `M6MinorTests` (10), EditMode `ControlItemTests` (2). Viết trên Windows (chưa có Unity 6000.0.71f1; `tools/run-tests.sh` mặc định đường dẫn macOS — đặt biến `UNITY`), chạy test trên Mac: EditMode, PlayMode và cổng GC đều xanh. Merge vào `main`.

- **2026-12-08** — M6 Gameplay fidelity xong, merge vào `main`. Vòng tròn văng nước/gà/bùn khi đồ chạm đất; chữ IMMUNE khi đồ khống chế trúng Ice Cube; đạn bay dùng art đúng cấp; heo rừng nghiêng người + bụi khi húc, slime đỏ nhấp nháy đỏ khi nổi điên; thanh cooldown dưới từng món trong trận (chỉ chạy khi có mục tiêu — luật GD); bảng Pause (Tiếp tục / Cài đặt / Chơi lại có xác nhận); màn kết quả mở sau 0,6 s cho bụi chết tan + nút View bag. Chơi thử bot: số sát thương còn dính khi quái chồng nhau → tách thêm theo hàng; Play again che ba lô → dời lên trên. Final review (opus): 0 Critical, 1 Important đã sửa (quái hạ cuối cùng còn đứng sau màn kết quả, có test). Test: EditMode 392/392, PlayMode 98/98, player GC 3/3. Ledger: `docs/superpowers/evidence/m6-execution-ledger.md`.

- **2026-12-08** — M5a Tối ưu & QA (không cần máy) xong, merge vào `main`. 0 B GC mỗi frame trong trận, chứng minh bằng cổng chạy trong player macOS (sim + event + hiển thị + mọi Update + uGUI rebuild; ép lọt/gấu mèo/slime tách xảy ra trong lúc đo). Atlas V2 (Items/Enemies/Doggo/Gui, ASTC 6×6), texture không còn bản CPU, silhouette dựng sẵn. Build: IL2CPP, ARM64, stripping Medium, portrait, 60 FPS; APK release 40.8 MB / dev 51.5 MB, xuất project Xcode. Báo cáo cân bằng 30 seed: không mua 0/30, mua hợp lý 11/30 (thua đều ở boss). Checklist GD 10.1 đối chiếu test (còn FPS trên máy → M5b). Sửa thêm theo yêu cầu: quái luôn quay mặt về Doggo (cá procedural trước bị lật ngược); chơi thử 4 lượt → số sát thương đậm/viền/tách nhau. Test: EditMode 392/392, PlayMode 89/89, player 3/3. Final review (opus): 0 Critical; sửa 3 Important.

- **2026-12-08** — M5a bắt đầu (branch `m5a/optimize-qa`, chưa merge). Spec/plan đã viết (người dùng duyệt cách A: tách M5a không cần máy / M5b trên máy thật). Task 1 (0 GC trong trận) đang làm: cổng đo chuẩn chạy trong player macOS (Editor có cấp phát riêng của uGUI/editor); từ 2168 lần cấp phát/180 frame còn 2/180 frame. Đã sửa: cache chuỗi số sát thương/HP/xu, tạo sẵn pool view quái, cache art không cấp phát. Mọi test khác xanh (EditMode 379/379). Tạm dừng theo yêu cầu (hết token); chi tiết bước tiếp trong `docs/superpowers/evidence/m5a-wip-ledger.md`.

- **2026-12-08** — M4d Giao diện theo demo xong (6 task, TDD), merge vào `main`. Theo mã demo của GD: nền `meadow-map` phủ cả màn hình (giữ chân trời 35% arena), sân cố định từ đỉnh tới ba lô, ánh xạ x·W / y·H, quái **lật mặt về Doggo**, đứng trên chân, to/nhỏ theo độ sâu, nhún, vẽ đè theo y; HUD viên (HP, WAVE, ví, nút vuông ?/pause); dock: BACKPACK, STASH gắn liền, SUPPLIES = shop (icon + chip giá, REROLL cam) kiêm chỗ bán, BATTLE ▶; dải "Wave N" + icon quái (+k, luôn giữ boss). Ba lô giữ **4×4** theo GD (demo là 5×4). Test: EditMode 378/378, PlayMode 86/86 (+2 bot thắng run). Final review (opus): 0 Critical; sửa 5 Important (món kéo bị che, thanh máu boss dưới HUD, icon wave tràn, nền không phủ notch, Settings khi pause) + viền buff.

- **2026-12-08** — M4c Kit Art xong (5 task, TDD), merge vào `main`. Dùng bộ asset của GD (chọn 122/≈300 file, 9.4 MB thay vì zip 48 MB): 7 đồ chơi × 4 cấp sao (ảnh theo cấp thay viền), 6 quái + silhouette chớp trắng, Doggo animation idle/ném (frame thả đúng 0.625 s của sim), GUI 9-slice (khung ba lô, ô, stash, Supplies, thẻ shop, nút xanh/plaque, HP bar, ví + paw coin, huy hiệu wave, icon đóng/reroll), nền cỏ lát. Món/quái chưa có art giữ art procedural. Test: EditMode 373/373, PlayMode 67/67 (+2 bot thắng run). Sửa khi chơi thử: icon thẻ shop đè tên/giá, panel trong mờ, số xu khó đọc. Final review (opus): 0 Critical; sửa màu preview stash bị che, tải trước art quái.

- **2026-12-07** — M4b Tutorial & Settings xong (6 task, TDD), merge vào `main`. Tutorial 3 bước tại chỗ lần chơi đầu (Water vào bag → chạm thẻ shop → Battle), không chặn thao tác, có Skip, nhớ bằng PlayerPrefs, "Replay tutorial" trong Settings. Màn Settings (nút HUD): Music/Sound 0–100% bước 10%, Reduce Motion, lưu ngay; mở giữa trận thì tạm dừng, đóng thì trả về trạng thái cũ. Haptic hoãn sang M5 (Unity chỉ có rung 400 ms). Test: EditMode 361/361, PlayMode 57/57 (+2 bot). Playtest phát hiện & sửa: khung sáng tutorial lệch nửa màn hình. Final review (opus): 0 Critical; sửa bong bóng che stash/Skip đè ô, test phụ thuộc PlayerPrefs của máy, Replay trong trận, hint Water khi đã bán.

- **2026-12-07** — M4a Look & Feel xong (7 task, TDD), merge vào `main`. Art sinh bằng code (14 quái, Doggo 3 khung, 12 icon đồ chơi), âm thanh tổng hợp (17 sfx + nhạc Prepare/Battle), juice: chớp trắng khi trúng, bụi khi chết, hit-stop crit/boss (có cooldown 0.4 s), rung + viền đỏ khi lọt, vệt trễ thanh HP, banner wave/boss, thanh máu boss, Doggo co–ném theo nhịp release, đồ bay xoay + vệt mờ; Prepare: trượt Prepare↔Battle 0.25 s, snap OutBack, pop khi mua, squash + hạt khi ghép, thẻ SOLD lật. `Juice.ReduceMotion` tắt hết (chưa có UI — M4b). Test: EditMode 353/353, PlayMode 45/45 (+2 bot). Hai bot chơi hết run → Victory. Playtest phát hiện & sửa: scale co về góc (pivot trên-trái), dòng preview wave 5 đè dòng threat, bot cũ chưa mở DEV. Final review (opus): 0 Critical; sửa 3 Important (chuỗi hit-stop liên tục khi crit dày, kéo món đang tween, thiếu test bảo toàn tick).

- **2026-12-08** — M3b Shop & kinh tế xong (7 task, TDD), merge vào `main`. Run hoàn chỉnh: 18 xu → shop 3 thẻ/reroll/pool theo wave/bảo đảm Frisbee wave 3 → xếp/ghép → 5 wave; cảnh báo thiếu anti-air, giới thiệu mối đe dọa mới, tóm tắt wave (số xu thật). Test: EditMode 333/333, PlayMode 28/28. Cân bằng với kinh tế thật (20 seed): không mua → 0 thắng (chết wave 2–3); bot mua hợp lý → 6/20 thắng, mọi lần thua ở wave 5 (boss); tổng xu trước wave 5 = 86 — khớp GD 8. Bot UI chỉ dùng shop chơi hết run → chết ở boss (khớp). Sửa sau review: HUD xu không cập nhật sau reroll; test cân bằng chặt hơn; test mở khoá wave 3.

- **2026-12-08** — M3a Combat content xong (10 task, TDD), merge vào `main`. Đủ 12 vũ khí, 12 quái + boss + quái sinh thêm, hệ hiệu ứng GD 6.4, 5 wave. Test: EditMode 287/287, PlayMode 19/19, sim 0 GC/tick, deterministic. Bot chơi thử đủ 5 wave → Victory (bag dựng qua UI); sửa: vạch vàng buff trong món nhiều ô. Cân bằng: bag mẫu L4 thắng 5/5 không lọt (có thể quá dễ); mỗi món L1 một mình thua wave 1; chỉ đồ xuyên thua wave 3 (dơi) — khớp GD 8; bag L1/L2 hỗn hợp chết ở wave 4 nếu HP thật 100 → đầu vào cho giá/thưởng M3b. Final review: 0 Critical; sửa 3 (báo tràn pool, slow không bị rút ngắn, test worst-case chứng minh tách/gọi đệ).

- **2026-12-07** — M2 Combat core xong (11 task, TDD), merge vào `main`. Test: EditMode 205/205, PlayMode 19/19, sim 0 GC/tick (đo bằng `Is.Not.AllocatingGCMemory`). Balance smoke với đồ khởi đầu: wave 1 thắng 10/10 seed (HP 100, 0 lọt); wave 2 lọt 5, thua 4/10 seed — khớp GD 8. Final review: 0 Critical; 3 lỗi đã sửa (test 0-GC vô hiệu + spawn cấp phát; test HP lỏng; kéo-thả lúc bấm Battle bán được đồ giữa trận). Quyết định [Claude] cần designer xác nhận: hội tụ lane sau p 0.55; Tennis mất mục tiêu vẫn tốn lượt bay; biên sân 0–1.12 × 0.45–0.95.

- **2026-12-07** — Sửa thêm 2 minor (panel đè ba lô trên màn thấp/tablet; Reset khi đang kéo khóa input). Test: EditMode 132/132, PlayMode 11/11. Merge `m1/data-inventory` → `main`. Cài CodeGraph (`codegraph init` đã chạy cho repo này; máy mới cần cài lại: xem README).

- **2026-12-07** — M1 thực thi xong (10 task, TDD). Test: EditMode 126/126, PlayMode 10/10 (`tools/run-tests.sh`, `PLATFORM=PlayMode tools/run-tests.sh`). Final review (reviewer độc lập): 0 Critical; 2 Important đã sửa (test không còn ghi đè asset v1; touch bị OS hủy không còn bị coi là thả); 8 Minor ghi nợ trong ledger. Chưa thử trên máy thật.
- **2026-12-07** — Tách sang repo `DoggoToss`. Brainstorm M1 xong, spec đã chốt (Approach B: logic + màn Prepare thô). Bước tiếp: plan M1.
- **2026-12-07** — Tạo prompt này; cài plugin Superpowers. Bước tiếp: `superpowers:brainstorming` cho M1.
- **2026-12-09 (2)** — Soát UI từ ảnh playtest: sửa 6 lỗi lớp/sát viền — biển BACKPACK/STASH/SUPPLIES vẽ trên lớp đồ (`PanelPlaque`), bảng chi tiết món chừa viền + nút ✕ trong khung + skill ghi bằng chữ, REROLL cách mép ≥20px, tên món nằm trên thanh hồi chiêu trong trận, ô giá Supplies cách viền dưới, số sát thương mới tự dịch lên khi đè số đang hiện. Test trên Mac ở `829fbe8`: EditMode 400/400, PlayMode 115 đạt / 0 lỗi / 3 không chạy. Cổng 0 GC (StandaloneOSX) **chưa có kết quả**: player treo 0% CPU sau khi khởi tạo URP, hết 600 s — nghi do Mac không có người ngồi (màn hình tắt/khoá); chạy lại khi có người ở Mac.
