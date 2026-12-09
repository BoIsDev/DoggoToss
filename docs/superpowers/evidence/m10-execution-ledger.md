# M10 ledger — prepare polish: stats row, detail docking, Flow "Option 2B" wave preview (2026-12-09)
Process step: 2/4 (lock UI). User requests: bigger stats row; weapon info right above it; before each wave show the enemy icons, first-time enemies as a silhouette with NEW (designs generated in Google Flow, user picked 2B).
Flow: 2 option sheets generated (6 options); 2B parts generated as ONE sheet (Nano Banana 3 had 1 image left, ~20 h reset) → tools/kit/flow/raw/wave_preview_parts.png → 6 sprites (wave-frame 9-slice 100 px, wave-dog, wave-plaque, tag-preview, enemy-slot, tag-new).
Ruling: the GD 9.2 threat line ("New: Monkey — dodges the first hit") stays under the panel although the slot is a silhouette — the GD requires the explanation — cost: the name is not a mystery.
Ruling: strip taller (PreviewHeight 214, DetailMinHeight 300) and stats row 60 → bag cell on 1080×1920 ≈139 (was 154); layout test bound lowered to 70% of the demo cap.
Ruling: the old "counts right of icons" test removed (counts now sit on chips under the icons); WavePreviewTests replace it.
Ruling: tests for the panel were written before the code but compiled together (not seen RED individually); the detail-docking test was written after the code.
Fixes found while capturing: slot tile not stretched; right-facing icons mirrored about the left edge (holder + centred pivot).
Final: review opus — 0 Critical, 3 Important, all fixed:
- "+k" overflowed the rim on phones (wave 5) — TenKinds_TrimmedRowAndPlusK_StayInsideTheFrame RED→GREEN (needed phone width to reproduce).
- tutorial bubble hid the whole preview — FirstRunTutorial_LeavesTheWavePreviewVisible RED→GREEN (bubble now over the threat line + stats row).
- Relayout did not refit the slots — ShowPreviewIcons on Relayout while preparing (no test: width changes are not simulated).
Also: new kinds always kept when trimming — PreviewRow_Wave5_KeepsEveryNewKindAndTheBoss_WhenTrimmed RED→GREEN; silhouettes now use the white hit-flash silhouette tinted dark (flat shape).
Final: minor (deferred): NEW tag / silhouette have no text fallback if the art is missing; NewThreats computed three times per refresh; boss dropped first if boss + new kinds exceed the slots; dead WavePreview.MaxIcons + its test; PrepareJuice long-preview test now trivial; PREVIEW tag pokes 6 units above the panel; some silhouettes keep white eye holes from the flash art; tablet bag cells shrink ~13%.
GC gate: 27/150 frames once (third unexplained flake today; only prepare UI changed) — tracked by the spawned investigation task.
Suites: EditMode 412/412, PlayMode 171/171, bots pass.
