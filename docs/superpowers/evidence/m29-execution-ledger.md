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
