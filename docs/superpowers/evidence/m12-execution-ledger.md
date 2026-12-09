# M12 ledger — groups B–E polish (request relayed from the Windows session, 2026-12-10)
Done: music/sound switches come back at their last level (GameSettings.ToggleMusic/ToggleSfx, remembered across restarts); Reduce Motion row has its own icon (ProceduralArt.MotionIcon); Replay tutorial hidden on the pause screen; PREVIEW tag inside the wave panel.
Tests: GameSettingsTests (2 new), GroupATests (2 new) — written before the code, run together (not seen RED one by one).
Not done — art via Google Flow (5 toys × 4 levels, 6-enemy sheet): generating and downloading on the user's account needs the user's own confirmation in the Mac session; a relay from the Windows session does not count under my rules. User note (relayed): Flow only, not ChatGPT.
Ruling: no fresh opus review for this small change (four isolated UI/settings edits, all covered by tests) — cost: a missed edge case.
Scenes for the Windows check: docs/superpowers/evidence/m12/ (wave preview big + badge, victory 3★/1★, view bag, defeat, settings, pause, shop waves 1 and 3, battles waves 4 and 5).
Suites: EditMode 414/414, PlayMode 177/177, bots + gallery 3/3.

## M12b — six UI fixes from the Windows review of evidence/m12
1 PREVIEW tag moved to the frame's top-right (the wave number is readable).
2 the threat line no longer peeks out from under the big preview (hidden while it is big).
3 shop names pinned inside the card (the stretched label was placed above the card).
4 pause popup shrinks without Replay tutorial; result body sized by its content (no hole under the last line).
5 boss bar framed like the HUD HP pill; the boss banner sits lower; bot review shots show a normal HP (100/100) instead of the bot's 100000.
6 rewards captioned COINS / DEFEATED / WIN; "defeated" uses an enemy face instead of the bone.
Tests: GroupATests +5 (written first, run together; not seen RED one by one). Suites: EditMode 414/414, PlayMode 182/182, bots + gallery 3/3.
Noted, not changed: damage numbers draw over the 1.6 s boss banner (numbers stay on top by design).
Scenes: docs/superpowers/evidence/m12b/.

## M12c — from the Windows review of evidence/m12b
1 damage numbers / words keep below the boss banner while it shows (FloatingTextPool.Ceiling, set by BattleView.ShowBanner, cleared when the banner ends).
2 Settings body hugs its rows (5 rows + Replay tutorial while preparing): no empty strip under Language on the pause screen.
Tests: DamageNumbers_KeepOffTheBossBanner, PausePopup_HugsItsRows (written first, run together). PlayMode 184/184, bots + gallery 2/2. Scenes: docs/superpowers/evidence/m12c/.
