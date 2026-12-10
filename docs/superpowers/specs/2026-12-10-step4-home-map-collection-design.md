# Step 4 — Home, trail level map, enemy collection · Design + Plan

- **Date:** 2026-12-10. **Process step 4** (UI/UX screens & popups). User: "làm bước UI, thêm home ở ngoài; nhờ gg flow tạo mockup
  trước rồi mới làm"; picked **Home option A**, the **trail map**, and **the collection now**.
- Mockups: docs/superpowers/mockups/step4/ (home-a, home-b, level-select, collection). Parts cut from Flow sheets made after the
  mockups (tools/kit/flow/process_flow.py cut_step4_parts → Resources/Kit/Popup: home-*, btn-*, map-*, col-*).
- Mockup items the game does not have are left out or replaced by real data (**[Claude]**): no coin counter (no persistent currency
  in the GD) → total stars "★ n/15"; no DOGGOS/TOYS buttons; collection stats come from EnemyDef (HP, speed, damage to Doggo).

## Milestones (each: TDD, suites, screenshots, review, merge, push)
**M22 Home** — the app opens on Home: logo, Shiba (gentle bob), big PLAY (CONTINUE when a run is saved/in progress) with a
"LEVEL n" ribbon (+ "· WAVE w" when continuing), round buttons LEVELS · COLLECTION · SETTINGS, stars chip top-right.
Home is an overlay above the run (no new scene): PLAY hides it; a finished run (win/lose) starts the next run as the result
button would. HOME round buttons: in the Settings popup (prepare and pause) and on the result popup. Going home mid-battle keeps
the battle paused; CONTINUE returns to it. Tests can skip Home (static switch set by the PlayMode SetUpFixture).
**M23 Trail map** — the level map becomes a full screen: Flow meadow path background, 5 gold coins along the path (stone + padlock
when locked), stars under cleared levels, the current one glowing with the Shiba head, back button, plaque title "LEVELS", level
name + twist of the selected node and PLAY. Opened from Home, the HUD chip and Settings.
**M24 Collection** — full screen: plaque "COLLECTION", "n/11 found" bar, 3-column grid of the 11 enemy kinds (summons excluded):
met = colour + name in the card frame, unknown = dark card + silhouette + "???"; tapping a met card fills the detail panel (big
picture, name, what it does, HP / speed / damage); back button. Data: GameSettings.HasSeen (M18).
