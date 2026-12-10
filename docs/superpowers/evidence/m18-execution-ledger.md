# M18 ledger — wave preview popup with every enemy + "seen" enemies (user playtest request, 2026-12-10)
User: the preview showed a few slots and "+k"; wanted a big popup with every enemy; met enemies shown, never-met hidden; a collection comes later.
Rulings (user delegated): the popup stays until tapped (11 kinds take time to read) then folds into the WAVE n badge; names under slots
("???" when unknown); "met" = spawned in one of the player's battles, saved for good (`dt.seen`); Blue/Red slime count as met from the start
(user's earlier wave-1 rule); split children / called monkeys are not kinds of their own.
Done: WavePreviewPanel rewritten (dim + frame, 4-column grid up to 12, TAP TO CONTINUE, ✕), GameSettings HasSeen/MarkSeen (+ ISettingsStore
strings), RunScreen marks seen on Spawn (cached settings, no allocation), Bootstrap saves settings after each battle.
Tests first (RED: compile, then 3 real failures in the review pass): GameSettingsTests seen round trip; WavePreviewTests eleven kinds inside the
popup + dim covers the screen, seen/unseen names, met-in-battle remembered, split children not met, threat line waits for the fold;
GroupATests popup stays until tapped; LevelFlowTests banner after the fold.
Self-review of screenshots: slot tiles were offset (stretch anchors without offsets) → fixed; dim checked by pixel (grass 125,198,73 → 56,89,33).
Opus review: no critical; important fixed — level banner hidden under the popup (now shown when it folds; "Wave cleared!" raised above it);
m17 iPad/20:9 shots were taken before the tile fix (re-captured). Minors fixed: summons not marked, threat line waits for the fold, unused
Layout overload removed, conditional test assert made unconditional.
Final: minor (deferred): the popup costs one tap before BATTLE (by design); a kind spawning on the final defeat tick is saved at the next phase change.
Suites: EditMode 436/436 (+1 explicit), PlayMode 207/207 (+8 explicit), galleries + bots 6/6. Scenes: docs/superpowers/evidence/m18/, m17/ re-captured.

## M19 — user playtest: "WAVE" sat too high, "x2/x3" on the paw
- plaque text now on the plank under the bone (27%–92% of the Flow plaque) for the popup title, the corner badge and the LEVELS title (WavePreviewPanel.OnPlank);
- the count sits after the paw on the slot chip (45%–75% wide, chip middle line).
Tests first, RED seen: PlaqueTitles_SitOnThePlank_NotUnderTheBone (text centre was at 47%), CountText_SitsRightOfThePawOnTheChip.
No separate opus review: two layout constants guarded by the new tests — cost: a missed side effect elsewhere on the plaque.

## M20 — user playtest: "the ring must wrap the icon"
The enemy icon was as big as the whole ring and spilled over its rim; it now sits in the ring's cream disc (measured on enemy-slot.png:
~20%–80% wide, ~13.5%–71% tall) at 46% of the slot. Test first, RED seen: EnemyIcon_StaysInsideTheWoodenRing.

## M21 — user playtest: "the backing must cover the whole ring and icon"
The Flow slot art's square backing is smaller than its ring (ring and chip stick out top and bottom). Split by tools/kit/flow/process_flow.py
(split_enemy_slot): enemy-ring.png (ring + disc + chip, square removed) and enemy-slot-bg.png (rounded tan square, 9-sliced 32 px in
KitImporter). Each slot: backing over the whole slot, ring at 90% height inside it; icon and count placed on the ring's art.
Tests first, RED seen (compile): EnemyIcon_StaysInsideTheWoodenRing_AndTheBackingWrapsTheRing; count test moved to ring coordinates.
