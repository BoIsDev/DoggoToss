# SDD ledger — plan: /Users/bao.nguyen/Documents/GitHub/DoggoToss/docs/superpowers/plans/2026-12-08-m4a-look-and-feel.md

Pre-flight: T1 Ease/Tweener/Juice → T4,T5; T2 ProceduralArt → T4 (sprites); T3 AudioPlayer → T4,T5 hooks — consistent. Autonomous overnight run per user ("tự test tự chơi tự làm mà k cần hỏi").
Task 1: complete (commits 5548567..02844b2, tests: tools/run-tests.sh → total="338" passed="338" failed="0" )
Task 2: Ruling: item icons generated at 256 px (design space 128 × scale 2) — 128 px icons blurred on 2×2 tiles; enemies stay 128 px (small on screen) — ~3 MB textures — none
Task 2: Ruling: tiles use a pastel (55% lightened) item colour behind the icon; names moved to the bottom-left corner of the piece; letters on enemies removed (art replaces them) — readability — none
Task 2: art sheet docs/superpowers/evidence/m4a-art-sheet.png checked by eye: every enemy/toy recognisable
Task 2: complete (commits 02844b2..79c6619, tests: tools/run-tests.sh → total="346" passed="346" failed="0" )
Task 3: Ruling: sfx volume 0.7, music 0.25, music sample rate 22050 (sfx 44100), 40 ms per-sound cooldown — keeps Kibble volleys from machine-gunning, low memory — volumes not yet user-adjustable (M4b settings)
Task 3: Ruling: scene builder also adds AudioListener to the camera and Tweener on the Stage (needed by Task 4/5) — none
Task 3: complete (commits 79c6619..732b555, tests: tools/run-tests.sh → total="353" passed="353" failed="0" )
Task 4: complete (commits 732b555..5b49803, tests: bash -c 'tools/run-tests.sh && PLATFORM=PlayMode tools/run-tests.sh' → total="35" passed="33" failed="0" )
Task 5: complete (commits 5b49803..cc46c86, tests: bash -c 'tools/run-tests.sh && PLATFORM=PlayMode tools/run-tests.sh' → total="42" passed="40" failed="0" )
Task 6: Ruling: FullRunPlaytest relied on the debug panel being open, closed by default since M3b — bot now taps DEV first — test-only change; costs nothing if wrong.
Task 6: Ruling: bots wait for the 0.25 s Prepare slide before tapping Battle (a bot tapping mid-slide hit nothing) — buttons stay tappable while sliding, a human cannot aim that fast — if wrong, a very fast tap after a wave misses once.
Task 6: finding fixed: centred scale for pop/squash/flip — Pop_ScalesAroundCenter RED→GREEN.
Task 6: finding fixed: wave 5 preview overflowed onto threats at 1080 wide — LongWavePreview_FitsItsBox RED→GREEN.
Task 6: complete (commits cc46c86..1786a73, tests: bash -c 'tools/run-tests.sh && PLATFORM=PlayMode tools/run-tests.sh' → total="44" passed="42" failed="0" )
Final review: opus reviewer, no Critical, 3 Important.
Final: fixed chained hit-stops on frequent crits — HitStop_Cooldown_SpacesBackToBackRequests RED→GREEN, suite 353/353 + 45/45 PlayMode.
Final: fixed drag start fighting a running tween — DragDuringPop_FollowsFinger RED→GREEN, suite green.
Final: fixed missing tick-conservation coverage — HitStop_ConservesTicks added (passes: logic was already correct; guard test).
Final: fixed (with cooldown change) leftover hit-stop carried into next battle — reset on Battle begin.
Final: minor (deferred): hit-stop lands a few ticks after the crit within a multi-tick frame.
Final: minor (deferred): small allocations per projectile spawn (new[] in BattleView) and string cache keys in ProceduralArt.
Final: minor (deferred): textures kept CPU-readable (~2× memory), no atlas — M5 performance.
Final: minor (deferred): leak shake and field drop-in both write the field position in the first 0.25 s.
Final: minor (deferred): drag lift shadow, Doggo recoil on leak and enemy knockback on hit not implemented.
Final: minor (deferred): invalid-drop wobble scales from the top-left corner (centred scale would fight the return lerp).
