# M44 Start kits + smart shop Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** On levels 2–5 the player picks 1 of 3 start kits and the shop rolls without duplicates, favours (and tags) counters of the coming wave and sometimes offers a cheap level-2 card; level 1 stays the GD run.

**Architecture:** Kits, shop rules and the counter table are code tables next to `Levels`, carried on `BalanceDef` (null on level 1 = today's GD path). `RunFlow` gains a pending-kit state; `ShopService` gains a rules-driven roll. Presentation adds a `KitPopup` and a tag / level-2 look on shop cards. The save goes to v4.

**Tech Stack:** Unity 6000.0.71f1, C#, uGUI built in code, NUnit (EditMode + PlayMode), `tools/run-tests.sh`.

**Spec:** `docs/superpowers/specs/2026-12-13-m44-start-kits-smart-shop-design.md`

## Global Constraints

- Level 1 unchanged: `Levels.Build(gd, 1)` has `StartKits == null` and `ShopRules == null`; its start, first shop and rolls for a seed are byte-identical to today.
- Kits (spec 4.2): L2 Sky Guard (frisbee, tennis-ball; stash water-balloon), Pellet Party (kibble-bag, fish-toy; stash bone-biscuit), Classic (GD start). L3 Armor Breaker (fish-toy, mud-ball; stash water-balloon), Trapper (banana-peel, rope-knot; stash fish-toy), Classic. L4 Splash (water-balloon, bone-boomerang; stash tennis-ball), Crowd Control (rubber-chicken, tennis-ball; stash banana-peel), Classic. L5 Heavy Hitter (fish-toy, treat-jar; stash tennis-ball), Swarm (tennis-ball, kibble-bag; stash bone-biscuit), Classic.
- Shop rules on L2–5: NoDuplicates = true, CounterWeight = 2, Level2FromWave = 3, Level2Chance = 0.15, Level2PriceFactor = 1.5 (price = round half up).
- Counter table: verbatim from spec 4.1.
- Tag priority: boss > kind new to this run > most numerous in the wave; only kinds in the coming wave.
- Save v4: `v4|…v3 fields…|kit`, shop field entries `id,sold,level`; v1–v3 still load (kit = Classic index 2 on L2–5, card level 1).
- Balance targets (spec 4.7): average of the 3 kits in bands L1 70–92, L2 50–72, L3 45–68, L4 38–60, L5 30–52; not rising level to level (±3); each kit within 15 points of its level's best kit; no kit wins with starter items alone; ≤ 40 unspent coins. Report: `docs/superpowers/evidence/m44-economy-report.md`.
- No new art; no result-screen change.

## Review Focus

1. A pending-kit run saved at launch on L2–5 while Home shows: CONTINUE / PLAY must show the kit popup, not a Prepare with an empty bag and a dead BATTLE. → Task 6 test `PendingKitRun_FromHome_ShowsThePopup`.
2. Rerolling on a level-2 roll never yields two level-2 cards, and the anti-air guarantee never overwrites the only level-2 card silently with a level-1 duplicate of another card. → Task 3 test `Guarantee_KeepsNoDuplicates_AndTheLevel2CardElsewhere`.
3. Buying a level-2 card with a level-2 copy in the bag then merging gives level 3 with invested = both prices. → Task 3 test `Level2Card_Buy_ThenMerge_InvestedAddsUp`.
4. A save from v3 on level 3 restores with the Classic kit marked chosen (no popup mid-run). → Task 4 test `V3Save_OnLevel3_LoadsAsClassic_NotPending`.
5. PLAY AGAIN / TRY AGAIN on L2–5 shows the popup again; on L1 never. → Task 6 test `PlayAgain_OnLevel2_ShowsKitPopupAgain_Level1Never`.

---

### Task 1: Level data — kits, shop rules, counters

**Files:**
- Create: `Assets/_Game/Scripts/Core/Levels/StartKit.cs`, `Assets/_Game/Scripts/Core/Levels/ShopRules.cs`, `Assets/_Game/Scripts/Core/Levels/Counters.cs`, `Assets/_Game/Scripts/Core/Levels/LevelKits.cs`
- Modify: `Assets/_Game/Scripts/Core/Data/BalanceDef.cs`, `Assets/_Game/Scripts/Core/Levels/Levels.cs`
- Test: `Assets/_Game/Tests/EditMode/Levels/LevelKitsTests.cs`

**Interfaces:**
- Produces:
  - `sealed class StartKit { string Id; string Name; string Blurb; IReadOnlyList<(string item, Cell at)> Bag; IReadOnlyList<string> Stash; }`
  - `sealed class ShopRules { bool NoDuplicates; int CounterWeight; int Level2FromWave; float Level2Chance; float Level2PriceFactor; static ShopRules Smart { get; } }` (Smart = the Global Constraints values)
  - `static class Counters { static bool Counters(string itemId, char enemy); static IReadOnlyList<string> For(char enemy); }`
  - `static class LevelKits { static IReadOnlyList<StartKit> For(int level); }` → null for level 1; index 2 = Classic on 2–5 (Classic bag = bone-boomerang at (0,0), tennis-ball at (2,0); stash water-balloon)
  - `BalanceDef.StartKits` (`IReadOnlyList<StartKit>`, null = GD) and `BalanceDef.ShopRules` (null = GD), as optional trailing ctor params.
  - `Levels.Build(gd, level, hpScale)` passes `LevelKits.For(level)` and `level >= 2 ? ShopRules.Smart : null`.

- [ ] **Step 1: Write failing tests** in `LevelKitsTests`:
  - `Level1_HasNoKits_NoShopRules`: `Levels.Build(gd,1).StartKits == null && .ShopRules == null`.
  - `Levels2To5_HaveThreeKits_ClassicLast_SmartShop`: count 3, `[2].Id == "classic"`, `ShopRules.CounterWeight == 2`, `Level2Chance == 0.15f`.
  - `EveryKit_FitsTheBag_HasAnAttack_ValueIn22To26`: for each kit place items on a fresh `RunState` with `Bag.CanPlace`; ≥1 `ItemKind.Attack` in the bag; sum of prices 22–26 (Armor Breaker = 23, Crowd Control = 22).
  - `Counters_MatchTheSpecTable`: `Counters.For('A')` = {frisbee, kibble-bag}; `For('B')` empty; `Counters.Counters("treat-jar",'K')` true.
- [ ] **Step 2: Run** `tools/run-tests.sh DoggoToss.Tests.Levels.LevelKitsTests` — Expected: compile failure / FAIL.
- [ ] **Step 3: Implement** the four files and the `BalanceDef` / `Levels.Build` changes.
- [ ] **Step 4: Run** the same filter — Expected: PASS; then full EditMode — Expected: 456 + new, 0 failed.
- [ ] **Step 5: Commit** `M44 task 1: level kits, smart shop rules and counters on BalanceDef (level 1 untouched)`.

### Task 2: Pending kit in the run

**Files:**
- Modify: `Assets/_Game/Scripts/Core/Run/RunFlow.cs`, `Assets/_Game/Scripts/Core/Run/RunFactory.cs`
- Test: `Assets/_Game/Tests/EditMode/Core/RunKitTests.cs`

**Interfaces:**
- Consumes: `BalanceDef.StartKits`, `StartKit`.
- Produces:
  - `RunFactory.Empty(BalanceDef) -> RunState`; `RunFactory.ApplyKit(RunState, StartKit)` (places bag items, puts stash items in slots 0..).
  - `RunFlow.KitPending` (bool), `RunFlow.KitIndex` (int, −1 while pending, else index; level 1 = −1 and not pending), `RunFlow.ChooseKit(int index) -> bool`, event via the existing `Inventory.Changed` + `Shop.Changed`.
  - `CanStartBattle` is false while pending.

- [ ] **Step 1: Write failing tests** `RunKitTests`:
  - `Level1_NotPending_GdStartAndFirstShop`: `new RunFlow(Levels.Build(gd,1), 7)` → not pending, bag ids {bone-boomerang, tennis-ball}, shop ids = tennis-ball, bone-biscuit, frisbee.
  - `Level2_StartsPending_EmptyBagStashShop_BattleRefused`: bag and stash empty, `Shop.Cards` all null items, `StartBattle()` false.
  - `ChooseKit_PlacesExactlyTheKit_OpensWave1Shop_Once`: `ChooseKit(0)` true; bag = frisbee + tennis-ball; stash slot 0 water-balloon; `Shop.Cards` all non-null; `ChooseKit(1)` false; `KitIndex == 0`.
  - `ChooseKit_OutOfRange_Refused`.
- [ ] **Step 2: Run** filter `DoggoToss.Tests.Core.RunKitTests` — Expected: FAIL.
- [ ] **Step 3: Implement.** `RunFlow(balance, seed)`: if `balance.StartKits == null` keep today's path; else `RunFactory.Empty`, `KitPending = true`, do not open the shop. `ChooseKit` applies the kit, sets `KitIndex`, `KitPending = false`, `Shop.Open(1, firstShop: false)`.
- [ ] **Step 4: Run** the filter, then full EditMode — Expected: PASS, nothing else red.
- [ ] **Step 5: Commit** `M44 task 2: runs on levels 2-5 wait for a kit`.

### Task 3: Smart shop roll, level-2 cards, tags

**Files:**
- Modify: `Assets/_Game/Scripts/Core/Economy/ShopService.cs`, `Assets/_Game/Scripts/Core/Economy/ShopCard.cs`
- Test: `Assets/_Game/Tests/EditMode/Core/SmartShopTests.cs`

**Interfaces:**
- Consumes: `BalanceDef.ShopRules`, `Counters`.
- Produces:
  - `ShopCard.Level` (int, default 1) and `ShopCard.Price` (int: level 1 = `Item.Price`; level 2 = `(int)Math.Floor(Item.Price * Level2PriceFactor + 0.5f)`).
  - `ShopService.Buy` charges `card.Price` and adds an item of `card.Level` with `Invested = card.Price` (new `InventoryService.AddToStash(ItemDef def, int level, int invested)` overload).
  - `ShopService.TagFor(int card) -> char` (`'\0'` = no tag), using the coming wave (`Wave`) and the run's earlier waves (for "new to this run").
  - Rules null → `Fill` exactly as today (same RNG calls in the same order).

- [ ] **Step 1: Write failing tests** `SmartShopTests` (L2 balance, kit chosen):
  - `Level1_RollsArePinned`: for seed 12345, wave 2 open + 3 rerolls on L1 give a fixed id list (record it from the current code before changing `Fill`).
  - `NoDuplicates_WhenPoolHasThree`: 2000 rolls on L2 waves 1–5, never two equal ids in one roll.
  - `CounterItems_ComeUpAboutTwiceAsOften`: on L2 wave 2 (bats coming), over 5000 rolls the per-card frequency of frisbee ≥ 1.6 × that of fish-toy.
  - `Level2Card_OnlyFromWave3_AtMostOne_RateNear15Percent`: wave 2 → no level-2 card in 2000 rolls; wave 3–5 → never 2 in a roll, rate 0.12–0.18.
  - `Level2Card_PriceAndInvested`: tennis level-2 card price 9; buy → stash item level 2, invested 9, coins −9.
  - `Level2Card_Buy_ThenMerge_InvestedAddsUp`: with a level-2 tennis (invested 12) in the bag, buy the level-2 card and merge → level 3, invested 21.
  - `Guarantee_KeepsNoDuplicates_AndTheLevel2CardElsewhere`: wave 3 with no anti-air owned → slot 2 = frisbee level 1; no id twice; if the roll had a level-2 card in slot 2 it moves to another slot replacing a card.
  - `Tag_BossFirst_ThenNew_ThenMostNumerous_NeverAbsent`: L5 wave 5 fish-toy tag = 'K'; L2 wave 2 frisbee tag = 'A'; a tag is always a code in `CurrentWave.SpawnCodes`; L1 `TagFor` always `'\0'`.
- [ ] **Step 2: Run** filter `DoggoToss.Tests.Core.SmartShopTests` — Expected: FAIL.
- [ ] **Step 3: Implement** the weighted draw without replacement:

```
weights[i] = rules.CounterWeight if any enemy code c in wave.SpawnCodes has Counters.Counters(pool[i].Id, c) else 1
for card in 0..CardCount-1:
    if NoDuplicates and remaining pool non-empty: pick by weight from remaining, remove it
    else: pick by weight from the full pool
if Wave >= Level2FromWave and rng.NextFloat() < Level2Chance: card[rng.Next() % CardCount].Level = 2
```
then the anti-air guarantee: if `Frisbee` already in the roll, swap it into slot 2; else put Frisbee in slot 2 and, if slot 2 held the level-2 card, move that card to the first other slot.
- [ ] **Step 4: Run** filter, then full EditMode — Expected: PASS (existing `ShopServiceTests` stay green: L1 path untouched).
- [ ] **Step 5: Commit** `M44 task 3: smart shop on levels 2-5 — no duplicates, counters weighted and tagged, level-2 deals`.

### Task 4: Save v4

**Files:**
- Modify: `Assets/_Game/Scripts/Core/Run/RunSnapshot.cs`, `RunFlow.cs` (internal restore of `KitIndex` / pending), `ShopService.Restore` (levels)
- Test: `Assets/_Game/Tests/EditMode/Core/RunSnapshotTests.cs` (add cases)

**Interfaces:**
- Produces: `RunSnapshot.Capture` writes `v4` + `|kit` (−1 pending) and `id,sold,level`; a pending run captures with an empty shop field (`,0,1;,0,1;,0,1`). `ShopService.Restore(wave, rerolls, ItemDef[] items, int[] levels, bool[] sold, uint rng)`.

- [ ] **Step 1: Write failing tests:** `V4_RoundTrip_KitAndLevel2Card`; `V4_PendingKit_RestoresPending_EmptyBag`; `V3Save_OnLevel3_LoadsAsClassic_NotPending`; `V4_BadKitIndex_IsIgnored` (returns null).
- [ ] **Step 2: Run** filter `DoggoToss.Tests.Core.RunSnapshotTests` — Expected: new cases FAIL.
- [ ] **Step 3: Implement** v4 (fields = 19), keep v1–v3 parsing; v1–v3 on L2–5 set `KitIndex = 2`, not pending.
- [ ] **Step 4: Run** filter + full EditMode — Expected: PASS.
- [ ] **Step 5: Commit** `M44 task 4: run save v4 keeps the kit and level-2 cards`.

### Task 5: Bots and the balance report

**Files:**
- Modify: `Assets/_Game/Tests/EditMode/Balance/BuyerBot.cs`, `EconomySweep.cs` (`EconomyBot.Play`), `EconomyReportTests.cs`, `LevelBalanceTests.cs`; tuning in `LevelKits.cs` / `Levels.cs` (`HpScales`)
- Output: `docs/superpowers/evidence/m44-economy-report.md`

**Interfaces:**
- Consumes: `RunFlow.ChooseKit`, `ShopCard.Level/Price`, `ShopService.TagFor`.
- Produces: `BuyerBot.PlayRun(BalanceDef b, uint seed, bool buy, int kit = -1)` and `EconomyBot.Play(b, seed, buy, int kit = -1)` (−1 = level 1 / no kit).

- [ ] **Step 1: Extend the bots once** (spec 4.7): choose the kit right after construction; level-2 card scores 50 when the bag holds a level-2 copy below max, else `30 - Item.Price` if it fits; +5 when `TagFor(card) != '\0'`; price checks use `card.Price`.
- [ ] **Step 2: Rewrite `EconomyReportTests`** to report L1 as today and each kit of L2–5 (96 seeds), assert the Global Constraints targets, write the m44 report. Run: `tools/run-tests.sh DoggoToss.Tests.Balance.EconomyReportTests` — Expected: report written; failures list what to tune.
- [ ] **Step 3: Tune** kit items first, then `HpScales` for L2–5 (never L1), rerunning Step 2 until it passes. Update `LevelBalanceTests` to the per-kit rule if it measures L2–5.
- [ ] **Step 4: Run** full EditMode — Expected: PASS.
- [ ] **Step 5: Commit** `M44 task 5: bots pick kits, read tags and level-2 deals; L2-5 tuned; m44 economy report`.

### Task 6: Kit popup and the run start flow

**Files:**
- Create: `Assets/_Game/Scripts/Presentation/Meta/KitPopup.cs`
- Modify: `Assets/_Game/Scripts/Presentation/RunScreen.cs`, `Assets/_Game/Scripts/Presentation/Bootstrap.cs`
- Test: `Assets/_Game/Tests/PlayMode/KitPopupTests.cs`

**Interfaces:**
- Consumes: `RunFlow.KitPending`, `ChooseKit`, `BalanceDef.StartKits`, `KitArt.Item(id, 1)`.
- Produces: `KitPopup.Create(Transform)`, `Show(IReadOnlyList<StartKit>, Action<int> chosen)`, `Hide()`, `IsShown`, `Card(int) -> Button`, `Layout(w,h)`; `RunScreen.KitPopup`.

- [ ] **Step 1: Write failing PlayMode tests:** `Level2_Play_ShowsKitPopup_TapFillsBag_ThenWavePopup`; `Level1_NoKitPopup`; `PendingKitRun_FromHome_ShowsThePopup` (launch with Settings.Level 2 and no save → Home; PLAY → popup); `HomeDuringPopup_AndBack_ShowsItAgain`; `PlayAgain_OnLevel2_ShowsKitPopupAgain_Level1Never`; `KitPopup_FitsPhoneAndTablet` (cards inside the panel at 1080×1920 and 1536×2048, names not clipped).
- [ ] **Step 2: Run** `PLATFORM=PlayMode tools/run-tests.sh DoggoToss.Tests.PlayMode.KitPopupTests` — Expected: FAIL.
- [ ] **Step 3: Implement.** KitPopup in the shared `PopupFrame` style (plaque title "CHOOSE YOUR KIT", three cards with kit name, item icons, blurb; stacked vertically when the panel is narrower than 3 × 220). RunScreen: when bound to a pending flow and not under Home, show the popup before the wave preview; the level banner waits for it; on choose → `ChooseKit`, then the normal wave-1 preview. Bootstrap: `PlayLevel` keeps a pending run of the same level; Home → PLAY/CONTINUE on a pending run shows the popup.
- [ ] **Step 4: Run** the filter, then full PlayMode — Expected: PASS.
- [ ] **Step 5: Commit** `M44 task 6: CHOOSE YOUR KIT popup on levels 2-5`.

### Task 7: Shop card tag and level-2 look

**Files:**
- Modify: `Assets/_Game/Scripts/Presentation/ShopView.cs`, `Assets/_Game/Scripts/Presentation/ItemDetailPanel.cs` (`ShowShopCard` shows the card's level and price)
- Test: `Assets/_Game/Tests/PlayMode/SmartShopViewTests.cs`

**Interfaces:**
- Consumes: `ShopService.TagFor`, `ShopCard.Level/Price`, `KitArt.Item(id, level)`, `KitArt.Enemy(code)`.
- Produces: `ShopView.TagRect(int)`, `ShopView.LevelMark(int) -> Text`.

- [ ] **Step 1: Write failing tests:** `TaggedCard_ShowsGoodVsAndEnemyIcon_InsideTheCard_NotOverNameOrPrice`; `Level2Card_UsesLevel2Art_LV2Mark_DiscountPrice`; `Level1Shop_ShowsNoTags`; at 1080×1920 and 1536×2048.
- [ ] **Step 2: Run** filter — Expected: FAIL.
- [ ] **Step 3: Implement** the tag (cream pill from `KitArt.Popup("cream-pill")`, "GOOD VS" + enemy icon) on the card's top edge and the "LV 2" mark; price chip reads `card.Price`.
- [ ] **Step 4: Run** filter + full PlayMode — Expected: PASS.
- [ ] **Step 5: Commit** `M44 task 7: GOOD VS tags and level-2 deals on shop cards`.

### Task 8: Evidence, review, merge, build

- [ ] **Step 1:** Capture `docs/superpowers/evidence/m44/` (kit popup L2–L5, shop with a tag and a level-2 card, phone + tablet) via the review gallery pattern; strict UI check of margins and overlaps.
- [ ] **Step 2:** Full suites: EditMode, PlayMode, player GC gate (`PLATFORM=StandaloneWindows64 tools/run-tests.sh DoggoToss.Tests.PlayMode.PerformanceTests`) — all green.
- [ ] **Step 3:** Opus review of the branch; fix every Critical / Important; ledger `docs/superpowers/evidence/m44-execution-ledger.md`.
- [ ] **Step 4:** Merge `m44/start-kits` into `main` (`--no-ff`), update BuildPrompt status + log, push.
- [ ] **Step 5:** `BuildTool.WindowsDev` build and open it for the user.
