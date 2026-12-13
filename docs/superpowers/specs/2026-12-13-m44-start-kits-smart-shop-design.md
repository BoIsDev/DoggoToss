# M44 — Start kits + smart shop (levels 2–5) · Design

- **Date:** 2026-12-13 · **Process step:** 5 (game feel), from the user's playtest of M43.
- **User:** "Hiện tại lúc nào cũng xuất hiện vũ khí như vậy khá là nhàm" (the weapons always come up the same way, which is boring). After the GD review the user chose: keep level 1 exactly the GD run; change levels 2–5 with option **B** (pick 1 of 3 start kits) + **C** (smart shop). Design approved in chat on 2026-12-13.
- **Status:** approved; next step is the plan.

## 1. Why

Every run on every level starts the same way: Bone Boomerang + Tennis Ball in the bag, Water Balloon in the stash (`RunFactory.NewRun`), and the GD's fixed first shop (Tennis / Biscuit / Frisbee). Later shops draw 3 cards uniformly from the pool, duplicates allowed, level 1 only. The GD only covers one run, so its fixed opening suits a tutorial; repeated over 5 levels it makes the first minutes of every run identical, and the shop has no variable reward and no pull toward the items that answer the coming wave.

Success: on levels 2–5 the player makes a real choice before wave 1, a replay of the same level can start differently, and a shop roll can feel lucky or helpful.

## 2. Goals / Non-goals / Anti-goals

**Goals**
- G1. On levels 2–5 a new run opens a **CHOOSE YOUR KIT** popup with 3 kits for that level. The choice fills the bag and stash. It happens once per run and is saved.
- G2. On levels 2–5 the shop: never shows the same item twice in one roll; doubles the odds of items that counter the coming wave and tags them; from the shop before wave 3 on, sometimes offers one level-2 card at a good price.
- G3. The 5-level difficulty curve holds (same bands as M37), and no kit dominates.

**Non-goals:** new items or art (any new art would go through Google Flow on the Mac), item-to-item combos, reward choices between waves (that is M45), level modifiers, changes to level 1.

**Anti-goals**
- Level 1 changes in any way: its start, its first shop, its shop rolls and its numbers stay the GD's.
- A kit that wins the run by itself, or a kit that is clearly the only good pick.
- A choice screen that can be skipped by accident, or that comes back mid-run.
- A tag that lies (it names an enemy that is not in the coming wave).

## 3. Approaches

- **A (chosen): tables in code next to the levels.** `Levels` already holds the 5 levels' waves, names and HP scales in code. Kits and shop rules go into the same place and travel on `BalanceDef`. Fast, testable headless, one source of truth.
- B — ScriptableObjects editable in the Inspector: friendlier for a designer, but the levels live in code, so the data would sit in two places.
- C — a versioned GD config (BalanceConfig v2): closest to the GD's "versioned RunConfig" note, but the heaviest and it touches level 1's data path.

## 4. Design

### 4.1 Data (Core)

- `StartKit { Id, Name, Blurb, Bag: (itemId, Cell)[], Stash: itemId[] }`. Each kit: 2 items in the bag, 1 in the stash; value about 22–26 coins (the GD start is 24). Start coins stay 18.
- `ShopRules { NoDuplicates, CounterWeight, Level2FromWave, Level2Chance, Level2PriceFactor }`.
- `BalanceDef` gains `StartKits` (null = GD start) and `ShopRules` (null = GD shop). `Levels.Build(gd, 1)` leaves both null. Levels 2–5 set them.
- `Counters`: enemy code → items that answer it, from the notes column of GD section 7:

  | Enemy | Counter items |
  |---|---|
  | R red slime | fish-toy, water-balloon |
  | M monkey | tennis-ball, kibble-bag |
  | C chicken | water-balloon, banana-peel, rope-knot |
  | A bat | frisbee, kibble-bag |
  | T turtle | fish-toy, mud-ball |
  | O boar | banana-peel, rope-knot, rubber-chicken |
  | P purple slime | bone-boomerang, frisbee, water-balloon |
  | I ice cube | fish-toy, bone-boomerang, treat-jar |
  | K Gorilla King | fish-toy, mud-ball, treat-jar |

  Blue slime, raccoon and jumping fish have no counter entry (the GD lists none that is specific).

### 4.2 Kits (starting values; the bot report tunes them)

| Level | Kit 1 | Kit 2 | Kit 3 |
|---|---|---|---|
| 2 Night Flyers | Sky Guard: Frisbee + Tennis, stash Water | Pellet Party: Kibble + Fish, stash Biscuit | Classic: the GD start |
| 3 Shell Shock | Armor Breaker: Fish + Mud, stash Water | Trapper: Banana + Rope, stash Fish | Classic |
| 4 Slippery Tricks | Splash: Water + Bone, stash Tennis | Crowd Control: Chicken + Tennis, stash Banana | Classic |
| 5 Last Stand | Heavy Hitter: Fish + Treat Jar, stash Tennis | Swarm: Tennis + Kibble, stash Biscuit | Classic |

Kit items may come from any unlock wave (a kit is not the shop). Every kit has at least one attack item in the bag. "Classic" on every level is Claude's call: a familiar pick next to two new ones.

### 4.3 Run flow (Core)

- `RunFlow` for a balance with `StartKits`: the run starts in Prepare, wave 1, with an empty bag and stash and `KitPending = true`. The shop is not opened yet.
- `RunFlow.ChooseKit(index)`: allowed once, only while pending. It places the kit, opens the wave-1 shop (a smart roll, see 4.4: levels 2–5 have no fixed first shop) and fires the usual change events. `StartBattle` is refused while pending.
- Level 1 (`StartKits == null`): exactly today's path (`RunFactory.NewRun` + GD first shop).
- `RunFlow.KitId` is kept for the save only; the result screen does not show it (Claude's call: no result-popup change in M44).
- The app builds a run at launch, before Home (`Bootstrap.Awake` → `NewRun`). On levels 2–5 that run is a pending-kit run and may be saved as such while Home shows. The kit popup appears only once the player is in the run (PLAY / CONTINUE / a level from the map), never over Home, and `PlayLevel` for the level of that pending run keeps it instead of building another.

### 4.4 Smart shop (Core, `ShopService`, only when `ShopRules` is set)

Per roll (open, reroll, free reroll):
1. Pool = items unlocked by the coming wave (unchanged).
2. Weight = `CounterWeight` (2) for an item that counters at least one enemy kind in the coming wave, else 1.
3. Draw 3 cards by weight **without replacement** (no duplicates). If the pool has fewer than 3 items, duplicates are allowed for the rest.
4. From the shop before wave `Level2FromWave` (3) on: with chance `Level2Chance` (15%) per roll, one random card of the roll becomes level 2. Price = round(`Level2PriceFactor` (1.5) × level-1 price), so Tennis 9 instead of the 12 of two copies. A bought level-2 card lands in the stash as a level-2 item with `Invested` = the price paid (sell 75% as usual) and merges like any level-2 item.
5. The anti-air guarantee before wave 3 still applies after the draw (the guaranteed Frisbee is level 1).
6. Same separate shop RNG as today; the draw order is deterministic for a seed.

**Tag:** a card whose item counters a kind in the coming wave shows a small tag **GOOD VS** + that enemy's icon. If it counters several, the tag picks: the boss first, then a kind new to this run, then the kind with the most enemies in the wave. Never-met kinds still show their icon (the wave preview already shows them as NEW). Level 1 never shows tags.

### 4.5 Presentation

- **Kit popup** (`KitPopup`, same popup frame as the others): title CHOOSE YOUR KIT, three cards side by side (portrait screens stack them if they do not fit), each with the kit name, the item icons, and the one-line blurb. Tapping a card chooses it (with the usual press feel). No close button: Android Back and the HOME button leave the run waiting at the popup; coming back shows it again.
- Order on levels 2–5: PLAY → level banner → kit popup → wave-1 preview popup → Prepare. The level banner waits for the popup like it waits for the wave popup today.
- PLAY AGAIN and TRY AGAIN on levels 2–5 start a new run and show the kit popup again.
- Shop cards: the GOOD VS tag sits on the card's top edge without hiding the name or price; a level-2 card uses the item's level-2 art and a "LV 2" mark, its price chip shows the discounted price.

### 4.6 Save

- `RunSnapshot` v4 = v3 + `kit` (−1 pending, else the kit index) + per-card level in the shop field (`id,sold,level`). v1–v3 still load (kit = Classic for levels 2–5 when missing; card level 1).
- A run saved while the kit is pending comes back to the kit popup.

### 4.7 Balance

- `EconomyReportTests` plays each kit of levels 2–5 (96 seeds each) and level 1 as today. New report file `docs/superpowers/evidence/m44-economy-report.md`.
- Targets per level: the buyer win rate over all kits (the plain average of the three kits' rates, as if players pick each kit equally; Claude's call) stays in the M37 bands (L1 70–92, L2 50–72, L3 45–68, L4 38–60, L5 30–52) and does not rise from one level to the next (±3). Every kit's own buyer win rate is within 15 points of the best kit of its level. No kit wins with the starter items alone. Never more than 40 coins unspent.
- `BuyerBot` is extended once, before tuning starts, so it plays the new shop the way a reasonable player would (Claude's call):
  - it takes a kit index;
  - a level-2 card scores like the merge it saves when the bag has a level-2 copy of that item (it merges to level 3), otherwise like an attack item that fits, valued at its level-1 price (the discount is the point of the card);
  - a counter-tagged card gets +5 over the same card untagged (players will follow the tag).
- If a target fails after that: change the kit's items first, then the level's HP scale; the bot is not changed again during tuning.

## 5. Tests

- **EditMode:**
  - level 1: no kits, GD start, GD first shop, rolls unchanged for a fixed seed (a regression pin);
  - kits: pending until chosen, ChooseKit once, places exactly the kit, StartBattle refused while pending, every kit fits the 4×4 bag and has an attack item;
  - smart shop: no duplicates when the pool has ≥ 3 items, counter weighting measured over many rolls, level-2 card only from wave 3, at most one per roll, price and invested value, anti-air guarantee still forced;
  - tag choice: boss > new kind > most numerous; never names a kind absent from the coming wave;
  - save v4 round-trip, pending kit restored, v3 still loads;
  - economy report with the targets in 4.7.
- **PlayMode:** L2 PLAY shows the kit popup, a tap fills the bag and the wave popup follows; HOME during the popup and back shows it again; L1 shows no popup; a tagged card and a level-2 card render without overlap at phone and tablet sizes.
- **Evidence:** shots of the kit popup on L2–L5, a shop with a GOOD VS tag and a level-2 card, in `docs/superpowers/evidence/m44/`. Opus review. Gated merge.

## 6. Done when

- Level 1 plays exactly as before (the regression pin passes).
- Levels 2–5 open with the kit popup and the smart shop, saved and restored correctly.
- The 4.7 targets hold, the report is committed, all suites are green, and the opus review has no open Critical or Important.
- A Windows playtest build is ready for the user.

## 7. Left to the builder

Class and file names, the popup's exact layout and animation, the tag's art (built from existing kit parts; no new Flow art), and the order of the plan's tasks.

## 8. Outcome (13/12, after build)

- Built as designed, except for what tuning (4.7) changed. Details are in `docs/superpowers/evidence/m44-execution-ledger.md`.
- **Kits:** every kit holds two attack or buff items. The bot cannot play banana or rope, and kits built on them fell far below target.
- **HP scales:** 0.86 / 0.62 / 0.87 / 0.90 / 0.50.
- **Order:** kit popup → wave preview → level banner.
- **Win rates:** L1 78% · L2 65% · L3 57% · L4 51% · L5 42%.
