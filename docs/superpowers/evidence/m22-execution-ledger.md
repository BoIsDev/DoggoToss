# M22 ledger — Home screen (step 4 UI/UX), from the Google Flow mockups
User: "làm bước UI… thêm home ở ngoài; nhờ gg flow tạo mockup cho các scene trước rồi mới làm"; picked Home A, trail map, collection now.
Flow (Nano Banana 3): 4 mockups (docs/superpowers/mockups/step4/) then 3 part sheets (raw/home_parts, map_parts, trail_bg) →
process_flow.py cut_step4_parts → Kit/Popup home-logo, home-shiba, btn-*, map-*, col-*.
Done: HomeScreen overlay (logo + tagline, bobbing Shiba, PLAY/CONTINUE + LEVEL n (· WAVE w) ribbon, LEVELS · SETTINGS round buttons,
stars n/15 chip; COLLECTION button waits for M24); HOME round button in Settings (prepare and pause rows) and on the result row
(HOME · NEXT LEVEL · VIEW BAG). Home mid-battle keeps it paused; CONTINUE brings the pause popup back; a finished run's PLAY starts
the next run. Bootstrap.ShowHomeOnLaunch (tests off via MuteDuringTests).
Rulings: no coin counter (no persistent currency in the GD) → stars chip; LEVELS from Home over a paused battle may start another
level (same as RESTART, which the user wanted without confirm) — cost: a mis-tap ends the run.
Tests (HomeTests 10, written first; RED: compile, then 3 real failures in the review pass) + HomeGallery 3 sizes.
Self-review of screenshots fixed: meadow cropped the sky (top-aligned now), small round buttons, a stray mark on the Shiba,
HOME on the result sitting on the VICTORY ribbon (moved into the bottom row).
Opus review: critical — focus loss on Home re-opened RESUME above Home (fight could run unseen) → no pause popup while Home shows;
important — PLAYING card from Home in battle left a frozen battle (now returns like CONTINUE), Settings from Home offered
Replay tutorial / LEVELS / HOME (hidden there now); minors: dead fields, HomeGallery TearDown.
Final: minor (deferred): battle music keeps playing under Home; no Android back-button handling (predates M22); empty middle slot
until COLLECTION arrives (M24).
Suites: EditMode 436/436, PlayMode 220/220 (+11 explicit). Scenes: docs/superpowers/evidence/m22/{1080x1920,1536x2048,1080x2400}.
