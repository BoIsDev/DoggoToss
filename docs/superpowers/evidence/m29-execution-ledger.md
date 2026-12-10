# M29 ledger — last step-4 items (user: "làm từ bước 4, bỏ qua phần nhạc… tập trung vào gameplay và feeling")
Scope ruling: music skipped (user will find tracks); splash skipped (not gameplay) — both left for later.
Done:
- Android back (Escape via the Input System): closes the top layer first (quit question, collection, map, settings/pause —
  which resumes a battle — the wave popup), then Home asks "QUIT GAME?" (new QuitPopup: STAY / QUIT, wood style, run is saved),
  preparing goes Home, a battle pauses.
- Level map on iPad / open fold: the coins sat off the path when squeezed vertically. The dirt's centre is measured per height
  on map-trail.png (PathX table); each coin takes the path's x at its own height, and on screens with room the art slides up so
  the coins sit at their spots exactly.
Tests first (Step4FinishTests): Back_ClosesTheTopLayer_ThenAsksToQuit (RED: compile), Map_WideScreen_NodesStayOnThePathArt
(RED: 0.36 off). Device shots re-captured (m27/*/…-map.png).
Suites: EditMode 436/436, PlayMode see merge. Step 4 is code-complete; next: step 5 (gameplay feel).

## M30 — user playtest of the map: "the current level can't show its stars? the dog covers level 5"
- CURRENT label removed: the Shiba + glow mark the current level, and its stars now show like every other opened level.
- The Shiba sits beside its coin (on the side with room, facing it) instead of on top — it no longer covers the next coin or its stars.
Test first: Playtest_CurrentLevelShowsItsStars_ShibaCoversNoOtherCoin (RED: compile). DeviceGallery now captures the user's case
(level 4 played) and the Mac window size 540x960.
BATTLE ▶: checked at rest on the Mac window — icon and word aligned; the user's shot was most likely mid slide-in.

## M31 — user playtest: "aura wrong, the dog doesn't sit on it, still a watermark — check every image"
- Google Flow watermark: a faint white 4-point sparkle ~127 px from the bottom-right of every 1K image. Found in 7 shipped
  sprites (back button, grey map star, paw marker, purple slime, treat jar L4, Home meadow, trail map). process_flow.load()
  now undoes it: its opacity map was measured on the plain meadows (tools/kit/flow/watermark_alpha.json, ~32 % inside a soft
  rim) and each pixel is un-blended, base = (seen − a·255)/(1 − a), so the art under it keeps its detail. All parts regenerated.
- Map: coins now sit exactly on their spots of the path art (heights re-picked where the zig-zag puts each coin well beside the
  next); the art covers the screen when the path fits, otherwise it scales to fit with mirrored copies at the sides and sky
  above. Coins (and their numbers) size to the gap between spots.
- The Shiba sits ON the current coin again (mockup), centred; the spot is chosen to cover no other coin or its stars.
- The halo is a glow on the ground at the coin's foot (it floated above it).
Tests: LevelFlowTests (Shiba on and centred on its coin, covers no other coin/stars), Step4FinishTests (coins on the path).
