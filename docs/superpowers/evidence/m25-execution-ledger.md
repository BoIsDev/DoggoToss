# M25 ledger — match the step-4 screens to the Flow mockups (user: "kiểm tra xem giống mockup chưa? làm cho đúng mockup")
Compared side by side (docs/superpowers/evidence/m25/mockup-vs-game.png) and asked Flow for the missing parts (raw/home_bg.png,
raw/ui_parts2.png → process_flow.py cut_step4_parts2: home-bg, home-frame, home-bar, ribbon, wood-tag, bone-banner, btn-back-green,
cream-pill, icon-play, paw-marker; 9-slice borders in KitImporter, col-detail/cream-pill metas set to them).
Home: the mockup meadow (fences, daisies, bones, blue sky), wooden border with bone corners, ▶ PLAY, red ribbon LEVEL n,
"TOY-TOSSING ADVENTURE!", the three round buttons on a bone-cornered bar with wooden name tags.
Bug found by the comparison: every full-screen background was tinted green (Image colour × sprite) → white.
Level map: "DOGGO TOSS / LEVEL SELECT" two-line plaque, stars chip, CURRENT tag under the current node, bone-cornered panel with
a "LEVEL n: NAME" tag, the twist line and ▶ PLAY / CONTINUE.
Collection: bone banner with gears and the Shiba on it, green back inside the board, orange bar with a paw marker, "?" and a lock
on unknown cards, MONSTER DETAIL tag, framed portrait, stats pill "HP: … | SPEED: … | DMG: …", BACK and MAIN MENU pills;
3 columns (the mockup) unless 4 give clearly bigger cards (iPad).
Rulings: no currency chips / XP bar / DOGGOS / TOYS / rarity stars (the game has none of those) — cost: the mockups show a little more.
Opus review: no critical; fixed — col-detail border never imported (metas), DetailName read a hidden field (now the tag),
ribbon font stuck small after CONTINUE, cream-pill ends stretched, lock over "???", iPad grid too narrow.
Tests: HomeTests (labels fit), LevelFlowTests (tag name), WavePreviewTests (two-line plaque), CollectionTests (DMG text, 3 columns
on a phone). Suites: EditMode 436/436, PlayMode 229/229 (+14 explicit); galleries 9/9.
