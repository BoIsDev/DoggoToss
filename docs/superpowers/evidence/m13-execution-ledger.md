# M13 ledger — Google Flow art for the missing toys and enemies (step 2: lock the visual style)
User request (Mac session, 2026-12-10): draw the toys and enemies that still used placeholder art, Google Flow only.
Done: Flow project 9328aa1f… — two sheets on white, Nano Banana 2.1 (Nano Banana 3 had 0 images left today):
- toys 5 × 4 ranks (rubber-chicken, kibble-bag, mud-ball, rope-knot, treat-jar), downloaded at 2K (upscaled) after the review;
- enemies bat (A), raccoon (Q), boar (O), jumping fish (F), ice cube (I), purple slime (P; split child 'p' shares it, drawn 0.7×).
tools/kit/flow/process_sheets.py cuts them (cells found from alpha gaps) into Kit/Items and Kit/Enemies (+ white -flash).
KitArt.KitItemIds / EnemyFile / PrewarmEnemies extended; EnemyLook: bat and ice cube face the camera, the others face right (mirrored).
No toy shows a placeholder text icon any more.
Tests (written first, seen RED: 6 failures in KitArtTests/EnemyLookTests): KitArtTests (all 12 toys, all enemy codes, 'p' = 'P',
rope 2×1 / chicken 1×2 shapes), EnemyLookTests facing, KitArtPlayTests (kibble shows kit art, no label; prewarm covers new codes),
UiPolishTests.InBattle_FlowArtItemShowsNoPlaceholderName (replaces the label-vs-cooldown test: no item has a label now),
ProceduralArtTests no-alloc now uses '?' to keep covering the procedural fallback.
Ruling: no reference images uploaded to Flow — Flow's upload opens a native file picker the browser tool cannot drive; prompts describe the kit style instead — cost: a style drift, judged small on the contact sheet.
Ruling: ItemView.LabelBottom/CooldownTop and the label layout stay as the fallback when a kit file is missing — cost: a little unused code.
Opus review: no critical; important = low-res toys (fixed: 2K sheet, toys now 245–450 px) and stray ProjectSettings/InitTestScene files (reverted/deleted).
Final: minor (deferred): chicken rank 3/4 art is wider (≈1.6 → 1.58 ratio), draws a bit smaller in its 1×2 box.
Final: minor (deferred): process_sheets.py assumes a near-white background and widest-gap cuts; no per-cell content check.
Infra: the first player GC run timed out (player never reported back in 600 s); rerun below.
Suites: EditMode 414/414, PlayMode 184/184 (5 explicit), bots FullRun + ShopRun 2/2.
Ruling: player GC gate NOT run for M13 — four attempts hung at night: the test player stops right after creating its Metal pipeline while the Mac's display is asleep/locked (no frames, editor waits 600 s). M13 adds only sprite files and one-off Resources loads at battle prewarm, no per-frame code — cost if wrong: a GC regression found in the morning run. Rerun: PLATFORM=StandaloneOSX tools/run-tests.sh DoggoToss.Tests.PlayMode.PerformanceTests with the screen unlocked.
Scenes: docs/superpowers/evidence/m13/ (shop with chicken/jar, battles waves 3–5 with bat, raccoon, boar, slime, ice cube).
