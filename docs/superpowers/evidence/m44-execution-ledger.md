# M44 execution ledger — start kits and smart shop (levels 2–5)

Spec: `docs/superpowers/specs/2026-12-13-m44-start-kits-smart-shop-design.md`
Plan: `docs/superpowers/plans/2026-12-13-m44-start-kits-smart-shop.md`
Branch: `m44/start-kits` (Windows, Unity 6000.0.71f1), executed natively with TDD, one fresh reviewer at the end.

## Tasks

| Task | Commit | What |
|---|---|---|
| Plan | `f9483e4` | Plan written from the approved spec |
| 1 | `ec490e6` | `StartKit`, `ShopRules`, `Counters`, `LevelKits`; `BalanceDef` carries kits and rules (null on level 1) |
| 2 | `6abdc1e` | Runs on levels 2–5 start empty with `KitPending`; `ChooseKit` fills bag and stash, then opens the wave-1 shop |
| 3 | `e0d4e0d` | Smart shop: no duplicates, counters weigh ×2 and get a GOOD VS tag, a level-2 deal (15%, from wave 3, ×1.5 price); level-1 rolls pinned |
| 4 | `d46ab80` | Save v4: kit index and card level; v1–v3 still load (Classic kit on levels 2–5); a pending run saves and resumes pending |
| 5 | `23d530e` | Bots pick kits and read tags and deals; kits and HP scales retuned; `m44-economy-report.md` |
| 6–7 | `1b495f2` | CHOOSE YOUR KIT popup; GOOD VS tags and LV 2 deals on shop cards; evidence in `evidence/m44/` |
| Review | (this commit) | Fixes from the branch review, below |

## Changes from the spec (allowed by spec 4.7, tuning)

- **Kits:** the spec's first kits were far off target (L5 at 5%). The bot cannot play control kits (banana, rope), so every kit now holds two attack or buff items. The final list is in `LevelKits.cs` and the report.
- **HP scales:** `{0.86, 0.62, 0.87, 0.90, 0.50}` (L1 unchanged). The level HP scale test range is widened to 0.45–1.3.
- **Order on levels 2–5:** kit popup → wave preview → level banner. The spec put the banner first; the banner now waits for the preview, as on level 1.

## Balance (96 seeds a kit, bot buys sensibly)

L1 78% · L2 65% · L3 57% · L4 51% · L5 42%. Each level's kits fall within 15 points of each other. The starter bag never wins, and at most 26 coins go unspent.

## Review (fresh reviewer, read-only, whole branch)

- Critical: none. Level-1 RNG order, save validation and the pending-run flow were each traced and found correct.
- **Important, fixed:** the shop-card detail showed the item's level-1 price for a level-2 deal. It now shows the card price (PlayMode test checks it).
- **Minor, fixed:**
  - Reroll and free reroll are refused while the kit is pending (wave 0); EditMode test added.
  - A level-1 save with a level-2 card is rejected; test added.
  - The detail panel no longer keeps a stale card when it opens an empty card.
  - The tutorial starts after the kit is chosen; before, a first run on levels 2–5 skipped it.
- **Tests:** the `Assume` calls in `SmartShopTests` and `RunSnapshotTests` are now `Assert`, so they fail instead of going Inconclusive.
- **Left as is:** when the pool is smaller than the shop, `Guarantee` moves only the first frisbee. Every wave-3 pool holds more than 3 items, so this cannot happen.

## UI review (strict)

- Kit popup at 1080×1920 and 1536×2048:
  - The title fit on one line only after a fix: it wrapped at 44 pt and now shrinks to the plank's face.
  - Names stay on one line.
  - Cards stay inside the frame.
- Shop tags:
  - Toys on levels 2–5 stand half a tag row higher.
  - The tag text shrinks, falls back to "VS", or drops the words entirely, so it never runs into the enemy icon.
  - The LV 2 mark sits under the name.
- Dim: the same as the existing wave popup.

## Test runs

See the log entry in `docs/DoggoToss_BuildPrompt.md` (2026-12-13, M44) for the final counts.
