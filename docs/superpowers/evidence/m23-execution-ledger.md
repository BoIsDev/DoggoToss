# M23 ledger — trail level map (step 4, Flow "level select" mockup)
Done: LevelMapPanel rewritten full screen — Flow trail art (cover-fit, top-aligned), five gold coins on the dirt path (stone + padlock
when locked), stars under each opened level, a breathing halo + the Shiba on the current level, LEVELS plaque, back arrow, bottom
wooden panel with name + twist + PLAY/CONTINUE. A tap selects (locked: "no" bump + sound); PLAY starts it.
Ruling: tap-to-select + PLAY (the mockup's PLAY button) instead of M14's tap-to-start — cost: one more tap; the panel explains the level first.
Ruling: on squeezed screens the nodes keep their order between the title and the panel (no longer exactly on the path).
Tests first: LevelFlowTests updated for select → PLAY, TrailMap_NodesSitOnThePath_InOrderUpTheScreen_ClearOfThePanel (+ nodes never
cover each other), HomeTests updated. RED seen (640x480: L1/L2 at the same height; then compile for PlayLabel).
Self-review: panel text touched the wooden rim (padding 66). Opus review: important — after a win the map offered CONTINUE on the old
level but started the next one (now: the Shiba stands on the next level and the button says PLAY); landscape/short screens could
stack nodes (band widened, nodes shrink). Minors fixed: halo pulses about its centre; halos drawn under every node.
Final: minor (deferred): on iPad the nodes sit a little off the path (cover-fit crop); the Shiba can sit over a neighbour on very short screens.
Suites: PlayMode 222/222 (+11 explicit). Scenes: docs/superpowers/evidence/m23/.
