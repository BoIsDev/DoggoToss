# M3b — Shop & Economy Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Shop 3 thẻ + reroll + pool theo wave + bảo đảm/cảnh báo anti-air + xem trước mối đe dọa + tóm tắt wave, gắn vào RunFlow và màn Prepare; balance harness với bot mua đồ; bot UI chơi hết run chỉ bằng shop.

**Architecture:** `ShopDef` (data, GdV1 + SO), `ShopService` (Core, RNG riêng) do `RunFlow` mở mỗi Prepare; `RunFlow` thêm cảnh báo/mối đe dọa/tóm tắt. Presentation thêm `ShopView` trong vùng trên ba lô, `ItemDetailPanel` có nút Buy, nút DEV thu gọn debug panel.

**Tech Stack:** Unity 6000.0.71f1, C# Core noEngineReferences, uGUI legacy Text, NUnit.

**Spec:** `docs/superpowers/specs/2026-12-08-m3b-shop-economy-design.md`

## Global Constraints

- Branch `m3b/shop-economy`, commit tiếng Anh + `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`, danh tính repo `baodev183@gmail.com`.
- Số GD chỉ trong `GdV1.cs`. Shop đầu `[tennis-ball, bone-biscuit, frisbee]`; unlock: wave 1 {tennis-ball, bone-boomerang, frisbee, fish-toy, water-balloon, banana-peel, bone-biscuit}, wave 2 {rubber-chicken, kibble-bag, rope-knot}, wave 3 {mud-ball, treat-jar}; 3 thẻ; reroll `2 + count`, reset mỗi wave; bảo đảm Frisbee ở thẻ index 2 khi mở shop wave 3 nếu bag+stash không có Frisbee/Kibble.
- Mua lỗi không bao giờ trừ xu; RNG shop `XorShift(runSeed ^ 0x53484F50)` riêng.
- Đóng Unity Editor trước khi chạy test.

## Review Focus

1. **Bấm Buy liên tục / bấm khi đã SOLD** — chỉ mua một lần, không trừ xu lần hai. → Task 2 `Buy_SoldCard_Rejected_NoCharge`, Task 5 PlayMode `DoubleBuy_ChargesOnce`.
2. **Reroll khi không đủ xu** — không đổi thẻ, không trừ xu, không tăng phí. → Task 2 `Reroll_NotEnoughCoins_NoChange`.
3. **Stash đầy khi mua** — từ chối, xu giữ nguyên, thẻ không SOLD. → Task 2 `Buy_StashFull_Rejected`.
4. **Cảnh báo anti-air khi Kibble chỉ nằm ở stash** — vẫn cảnh báo (chỉ bag tính); đặt vào bag thì tắt. → Task 3 `AntiAirWarning_OnlyBagCounts`, Task 5 PlayMode `Warning_ClearsWhenKibblePlaced`.
5. **Phạt gấu mèo lớn hơn thưởng** — tóm tắt hiển thị số xu thật bị trừ, không âm. → Task 3 `Summary_PenaltyIsActualCoinsLost`.

---

### Task 1: Shop data

**Files:** Create `Core/Data/ShopDef.cs`, `Data/ShopSO.cs`; Modify `Core/Data/{BalanceDef,GdV1}.cs`, `Data/BalanceConfigSO.cs`, `Editor/DataImporter.cs`, `Tests/EditMode/Data/DataImporterTests.cs`; Test `Tests/EditMode/Core/ShopDefTests.cs`

**Interfaces — Produces:** `sealed class ShopDef { IReadOnlyList<string> FirstShop; IReadOnlyDictionary<string,int> UnlockWave; int CardCount; int AntiAirGuaranteeWave; string AntiAirGuaranteeItem; int AntiAirGuaranteeSlot; }` (ctor đủ tham số); `BalanceDef.Shop` (ctor tham số cuối); `ShopSO { string[] firstShop; List<Unlock{string id; int wave}> unlocks; int cardCount, antiAirGuaranteeWave, antiAirGuaranteeSlot; string antiAirGuaranteeItem; FromDef/ToDef }`; `BalanceConfigSO.shop`.

- [ ] **Step 1:** Tests `Shop_FirstShop`, `Shop_UnlockWaves` (mỗi id đúng wave; đủ 12 món), `Shop_Guarantee` (3, frisbee, 2), `Shop_CardCount3`; DataImporter round-trip so thêm Shop.
- [ ] **Step 2–4:** FAIL → implement + `RebuildV1` → PASS.
- [ ] **Step 5:** Commit `feat(data): shop definition from GD`.

---

### Task 2: ShopService

**Files:** Create `Core/Economy/{ShopCard,ShopResult,ShopService}.cs`; Test `Tests/EditMode/Core/ShopServiceTests.cs`

**Interfaces — Produces:** `struct ShopCard { ItemDef Item; bool Sold; }`; `enum ShopResult { Ok, NotEnoughCoins, StashFull, AlreadySold, InvalidCard }`; `sealed class ShopService { ShopService(BalanceDef balance, RunState run, InventoryService inventory, uint runSeed); IReadOnlyList<ShopCard> Cards; int RerollCount; int RerollCost; int Wave; event Action Changed; IReadOnlyList<ItemDef> PoolFor(int wave); void Open(int wave, bool firstShop); ShopResult Buy(int card); bool Reroll(); }` — Buy: validate (index, sold, coins ≥ price, stash có chỗ) → trừ xu → `inventory.AddToStash(item)` → Sold. Reroll: coins ≥ cost → trừ, `RerollCount++`, 3 thẻ ngẫu nhiên mới (không bảo đảm). Open: `RerollCount = 0`; firstShop → FirstShop; else ngẫu nhiên `rng.Next() % pool.Count`; bảo đảm anti-air (wave == AntiAirGuaranteeWave, bag+stash không có món `GroundAndAir`) → thẻ `AntiAirGuaranteeSlot` = item bảo đảm.

- [ ] **Step 1:** Tests: `FirstShop_IsTennisBiscuitFrisbee`; `Pool_Wave1_HasNoChickenKibbleRopeMudJar` (1000 lần Open(1,false) → mọi thẻ ⊂ pool wave 1); `Pool_Wave2_AddsChickenKibbleRope_NoMudJar`; `Pool_Wave3_All12`; `Cards_MayRepeat` (tồn tại seed/lần mở có 2 thẻ trùng trong 200 lần); `Buy_Ok_ChargesPrice_ToStash_MarksSold` (18 − 6 = 12, stash có Tennis); `Buy_NotEnoughCoins_NoCharge`; `Buy_StashFull_Rejected` (stash 5 món → StashFull, xu không đổi, thẻ không Sold); `Buy_SoldCard_Rejected_NoCharge`; `Reroll_Costs2Then3Then4_ResetsOnOpen`; `Reroll_NotEnoughCoins_NoChange` (coins 1: false, thẻ y nguyên, RerollCount 0); `Reroll_ClearsSold`; `AntiAirGuarantee_Wave3_NoAntiAir_ThirdIsFrisbee` (100 seed); `AntiAirGuarantee_NotWhenKibbleInStash`; `AntiAirGuarantee_NotOnReroll` (có seed mà reroll ra thẻ 3 ≠ frisbee); `ShopSeed_IndependentOfCombat` (2 ShopService cùng runSeed cho cùng thẻ sau Open(2) bất kể đã chạy CombatSim khác seed giữa chừng).
- [ ] **Step 2–4:** FAIL → implement → PASS.
- [ ] **Step 5:** Commit `feat(economy): shop service with reroll, wave pools and anti-air guarantee`.

---

### Task 3: RunFlow integration — shop, warning, threats, summary

**Files:** Modify `Core/Run/RunFlow.cs`; Create `Core/Run/WaveSummary.cs`; Test `Tests/EditMode/Core/RunFlowShopTests.cs`, Modify `RunFlowTests.cs` (LastPenalty thật)

**Interfaces — Produces:** `RunFlow.Shop` (mở `Open(1, true)` khi tạo run; sau WaveCleared → Prepare → `Open(Wave, false)`); `bool NeedsAntiAirWarning` (Prepare, wave tới có `Flying`, bag không có món tấn công `GroundAndAir`); `IReadOnlyList<EnemyDef> NewThreats` (loại quái không-summon trong wave tới chưa xuất hiện ở wave nào trước đó của run, theo thứ tự xuất hiện); `readonly struct WaveSummary { int Wave; int Reward; int Penalty; }` (`Penalty` = xu **thật** bị trừ = baseReward − Reward); `WaveSummary? LastSummary`; `LastPenalty` đổi thành số thật **[ruling: trả nợ M3a]**.

- [ ] **Step 1:** Tests: `NewRun_OpensFirstShop`; `AfterWave_ShopReopens_RerollReset`; `AntiAirWarning_Wave3_WithoutAntiAir`; `AntiAirWarning_OnlyBagCounts` (Kibble ở stash → vẫn true; đặt vào bag → false); `NoWarning_WhenNoFlyers` (wave 1, 2); `NewThreats_Wave1_BlueRed`, `NewThreats_Wave2_Monkey`, `NewThreats_Wave3_ChickenRaccoonBat`, `NewThreats_Wave5_IceGorilla`; `Summary_AfterWave1_Reward14`; `Summary_PenaltyIsActualCoinsLost` (6 gấu mèo wave 1: Reward 0, Penalty 14); sửa `Raccoon_Leak_ReducesReward_NotBelowZero` case 6 → penalty 14.
- [ ] **Step 2–4:** FAIL → implement → PASS.
- [ ] **Step 5:** Commit `feat(run): shop lifecycle, anti-air warning, new threats and wave summary`.

---

### Task 4: Balance harness

**Files:** Create `Tests/EditMode/Balance/{BuyerBot,EconomyBalanceTests}.cs`

**Interfaces — Produces (test-only):** `static class BuyerBot { static void Prepare(RunFlow flow); static (bool won, int wavesCleared, string log) PlayRun(BalanceDef b, uint seed, bool buy); }`. Chính sách (deterministic, đơn giản): lặp tới khi không mua được: (1) nếu wave tới có bay và bag thiếu anti-air → ưu tiên thẻ Frisbee/Kibble; (2) thẻ ghép được với món cùng id cấp 1 trong bag; (3) món tấn công rẻ nhất đặt vừa; (4) support (Biscuit/Jar) nếu vừa. Sau mua: thử `MoveToBag` tại anchor trống đầu tiên (quét y rồi x); không vừa → thử `Merge` với món cùng id/cấp trong bag; vẫn không → để stash. Reroll tối đa 1 lần/Prepare nếu không mua được gì và coins ≥ cost + 6. Rồi `StartBattle` + tick tới hết.

- [ ] **Step 1:** Tests: `NoBuying_Starter_Wins0Of20`; `ReasonableBuyer_WinsAtLeast1Of20` (TestContext log tỉ lệ thắng + HP/wave); `CashBeforeWave5_Is86` (cash flow lý thuyết: 18 + 14 + 16 + 18 + 20 = 86 với Hp cao, không mua, không gấu mèo lọt — dùng bag mạnh qua `CreateItem`); `Report_WinRateByWave` (`Assert.Pass` với phân bố wave thua).
- [ ] **Step 2:** Run. Fail ở 2 kiểm cân bằng = phát hiện GD → `[Ignore("GD balance finding: …")]` + ledger, **không sửa số GD**; fail do bug → `systematic-debugging`.
- [ ] **Step 3:** Commit `test(balance): buyer bot economy harness`.

---

### Task 5: Shop UI

**Files:** Create `Presentation/{ShopView,EnemyHints}.cs`; Modify `Presentation/{LayoutMath,PrepareScreen,RunScreen,ItemDetailPanel,HudView,DebugPanel}.cs`; Test `Tests/EditMode/Presentation/{PrepareLayoutTests,EnemyHintsTests}.cs`, `Tests/PlayMode/ShopTests.cs`

**Interfaces — Produces:** `LayoutMath.Compute` thêm `SummaryY`, `ShopY`, `ShopCardSize` (= min((w − 2m − 3·Spacing)/4, 180)), `ThreatY`; `PreviewY` giữ; fieldMin gồm summary 40 + shop + preview 44 + threat 40 + gaps; debug panel **không** chiếm chỗ (phủ lên khi mở). `ShopView { void Bind(ShopService shop, PrepareScreen screen); Button Reroll; RectTransform Card(int i); }` — thẻ: màu `ItemPalette.For`, tên ngắn, giá (đỏ nếu thiếu xu), "SOLD"; Reroll hiện "↻ N". Chạm thẻ → `ItemDetailPanel.ShowShopCard(ShopService, int card)` với nút `Buy N` (lỗi → dòng đỏ tại panel: "Not enough coins" / "Stash full" / "Sold"). `EnemyHints.For(char code) → string` (câu spec 5.3). RunScreen: dòng tóm tắt (`"Wave 1 cleared: +14"` / `"+11 (−3 raccoon)"`), dòng mối đe dọa (`"New: Monkey — dodges the first hit"`, nhiều loại nối `"; "`), nhãn cảnh báo `"No anti-air!"` trên nút Battle khi `NeedsAntiAirWarning`. HUD nút `DEV` (dev build) bật/tắt debug panel, mặc định tắt. Raccoon "-3 coins" trong BattleView đổi thành `-{RaccoonPenalty}` chỉ khi wave còn thưởng **[trả nợ M3a]**.

- [ ] **Step 1:** Tests EditMode: layout 5 kích thước không chồng (summary, shop, preview, threat, bag; shop card ≥ 44); `EnemyHints_AllScheduleEnemiesHaveHints`. PlayMode `ShopTests`: `TapCard_ShowsDetailWithBuy`; `Buy_PutsItemInStash_CardSold_CoinsDrop`; `DoubleBuy_ChargesOnce`; `Reroll_ChangesCost`; `Warning_ClearsWhenKibblePlaced` (qua debug add + drag thật); `DevButton_TogglesDebugPanel`.
- [ ] **Step 2–4:** FAIL → implement (+ `PrepareSceneBuilder.Build` nếu scene đổi) → PASS; chụp `m3b-prepare-1080x1920.png`, `m3b-prepare-tablet.png`, xem ảnh không chồng lấn.
- [ ] **Step 5:** Commit `feat(ui): shop row, buy/reroll, anti-air warning, threats and wave summary`.

---

### Task 6: Shop-only UI playtest

**Files:** Create `Tests/PlayMode/Playtest/ShopRunPlaytest.cs` (Explicit, Category Playtest)

Bot UI: mỗi Prepare chụp ảnh; chạm thẻ → Buy theo cùng chính sách `BuyerBot` (đơn giản hoá: ưu tiên anti-air khi có cảnh báo, rồi món đặt vừa), kéo-thả thật từ stash vào ô trống / lên món cùng loại để ghép; Battle 4×; lặp tới Victory/Defeat; **không** debug panel, **không** đổi HP. Ghi log + ảnh `docs/superpowers/evidence/playtest-shop/`. Xem ảnh; lỗi tìm thấy → test + sửa (ledger).

- [ ] **Step 1:** Viết bot, chạy, đọc log/ảnh. **Step 2:** sửa lỗi (TDD). **Step 3:** Commit `test(playtest): shop-only full run`.

---

### Task 7: Verification & handoff

- [ ] Hai suite xanh; importer idempotent; final review (reviewer độc lập) → sửa Critical/Important (TDD); ledger `docs/superpowers/evidence/m3b-execution-ledger.md`; mục 0 + Nhật ký (bước kế: brainstorming M4 — Visual & Feel); merge `m3b/shop-economy` → `main`, push.
