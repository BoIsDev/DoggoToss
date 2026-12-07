# M4a — Look & Feel Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Procedural sprites, juice, synthesized audio and Prepare↔Battle slide so the game looks and feels like a game, verified by playtest screenshots.

**Architecture:** New Presentation sub-folders `Art/`, `Feel/`, `Audio/`; pure static math/data generators (tested in EditMode) + small pooled MonoBehaviours. Views read sim events/state only.

**Tech Stack:** Unity 6000.0.71f1, uGUI, AudioSource, NUnit.

**Spec:** `docs/superpowers/specs/2026-12-08-m4a-look-and-feel-design.md`

## Global Constraints

- Branch `m4a/look-and-feel`; commits English + `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`; repo identity `baodev183@gmail.com`.
- No new packages, no downloaded assets. All art/audio generated at runtime, cached.
- `Juice.ReduceMotion` disables shake, hit-stop, squash and slide (instant).
- No per-frame allocations in new pooled systems; `CombatSim` untouched except none.
- Close Unity Editor before tests.

## Review Focus

1. **Hit-stop during a long battle** — must not lose or add sim ticks beyond the pause itself; never stacks into a freeze. → Task 4 PlayMode `HitStop_PausesBriefly_NoStack`.
2. **Phase change mid-tween** (Battle starts while a slide/merge tween runs, or Play again) — views end at final positions, no stuck item. → Task 5 PlayMode `PhaseChange_MidTween_EndsAtTarget`.
3. **Reduce Motion on** — no shake/hit-stop/slide; still functional. → Task 4 `ReduceMotion_NoShakeNoHitStop`.
4. **Many hits in one frame** (Kibble 8 pellets) — particles/audio pools never throw or allocate. → Task 3 `AudioPool_ManyPlays_NoThrow`, Task 4 `ParticlePool_Overflow_Recycles`.
5. **Sprites requested for unknown ids/codes** — fallback sprite, no exception. → Task 2 `UnknownIds_Fallback`.

---

### Task 1: Ease, Tweener, Juice flags
Files: `Presentation/Feel/{Ease,Tweener,Juice}.cs`; Test `Tests/EditMode/Presentation/EaseTests.cs`.
Produces: `static class Ease { float OutBack(float t); float OutCubic(float t); float InOutSine(float t); float Punch(float t) }` (all f(0)=0, f(1)=1 except Punch(0)=Punch(1)=0); `Tweener` (component on Stage): `void Move(RectTransform rt, Vector2 to, float seconds, Func<float,float> ease)`, `void Scale(RectTransform rt, float from, float to, float seconds, Func<float,float> ease)`, `void Complete(RectTransform rt)` (jump to end), `void CompleteAll()`; fixed pool of 64 tweens; ReduceMotion → instant. `static class Juice { static bool ReduceMotion; }`.
- [ ] Tests: endpoints, OutBack overshoot > 1 near t≈0.7, monotonic OutCubic, Punch zeros. FAIL → implement → PASS → commit `feat(feel): easing, pooled tweener and juice flags`.

### Task 2: Procedural art
Files: `Presentation/Art/{Canvas32,ProceduralArt}.cs`; Modify `EnemyView`, `ItemView`, `BattleView`, `ShopView`; Test `Tests/EditMode/Presentation/ProceduralArtTests.cs`.
Produces: `Canvas32` (Color32[] w×h with `FillCircle/FillEllipse/FillRoundRect/FillPolygon/Stroke` anti-aliased, `ToSprite()`); `ProceduralArt.Enemy(char)`, `Item(string id)`, `Doggo(int frame /*0 idle,1 crouch,2 throw*/)`, `Shadow`, `Particle`, `Glow`; cache dictionary; unknown → neutral blob.
- [ ] Tests: sizes (enemy 128², item 128², doggo 192²), transparent corner pixel, 14 enemy sprites pairwise different pixel hashes, cache returns same instance, `UnknownIds_Fallback`. FAIL → implement → apply in views (enemy body sprite + shadow; Doggo sprite; item icon over tile colour; projectile = item icon small, spinning for frisbee/bone) → PASS → capture screenshots, look → commit `feat(art): procedural sprites for enemies, items and Doggo`.

### Task 3: Synth audio
Files: `Presentation/Audio/{Sfx,SfxSynth,AudioPlayer}.cs`; Modify `BattleView`, `DragController`, `ShopView`/`ItemDetailPanel`, `RunScreen`; Test `Tests/EditMode/Presentation/SfxSynthTests.cs`, PlayMode `AudioTests.cs`.
Produces: `enum Sfx { Pick, Drop, Invalid, Merge, Sell, Buy, Reroll, Throw, Hit, Crit, Dodge, Death, Leak, WaveStart, WaveClear, Victory, Defeat }`; `SfxSynth.Samples(Sfx, int sampleRate) → float[]`; `SfxSynth.Music(bool battle, int sampleRate) → float[]` (looping ≤ 8 s); `AudioPlayer.Play(Sfx)` (pool 8, pitch 0.95–1.05, per-Sfx cooldown 40 ms to avoid machine-gun on pellets), `AudioPlayer.PlayMusic(bool battle)`, master volume 0.6.
- [ ] Tests: length matches duration table, |sample| ≤ 1, distinct waveforms, music loops seamlessly (first/last sample near 0), `AudioPool_ManyPlays_NoThrow` (PlayMode 200 plays one frame). FAIL → implement + hook events → PASS → commit `feat(audio): synthesized sfx and music`.

### Task 4: Battle juice
Files: `Presentation/Feel/{ParticleBurst,HitStop}.cs`; Modify `BattleView`, `EnemyView`, `RunScreen`, `HudView`; Test PlayMode `BattleJuiceTests.cs`.
Produces: enemy hit flash (white overlay 70 ms), death poof (8 particles), leak: Doggo recoil + red vignette + camera shake 0.15 s (ReduceMotion off), HP bar trailing chip, crit/boss-kill hit-stop 40 ms (RunScreen accumulator paused, max one at a time), Doggo throw anim from `MotionActive/MotionTime` (crouch before 0.625, throw after), projectile trail (3 fading ghosts) and spin, wave banner ("Wave N", boss name), boss HP bar.
- [ ] Tests: `HitStop_PausesBriefly_NoStack`, `ReduceMotion_NoShakeNoHitStop`, `ParticlePool_Overflow_Recycles`. FAIL → implement → PASS → capture battle screenshot → commit `feat(feel): battle juice`.

### Task 5: Prepare juice & slide
Modify `DragController`, `ItemView`, `PrepareScreen`, `RunScreen`, `ShopView`; Test PlayMode `PrepareJuiceTests.cs`.
Produces: drag lift shadow + snap OutBack, invalid shake + return, merge squash + burst + sound, buy pop on stash slot, card SOLD flip, slide Prepare↔Battle (bag to battle position, stash/supplies/shop/battle button move off-screen bottom/top then hide) 0.25 s OutCubic.
- [ ] Tests: `PhaseChange_MidTween_EndsAtTarget` (start battle, Play again etc. during tweens → after CompleteAll positions equal layout targets), existing drag tests still green. FAIL → implement → PASS → commit `feat(feel): prepare juice and phase slide`.

### Task 6: Playtest & fix
- [ ] Run `FullRunPlaytest` and `ShopRunPlaytest`, read screenshots, fix found issues with tests, ledger each → commit `fix(feel): playtest findings`.

### Task 7: Review & handoff
- [ ] Both suites green; final review (fresh reviewer) → fix Critical/Important; ledger `docs/superpowers/evidence/m4a-execution-ledger.md`; prompt §0 + Nhật ký (next: M4b); merge to `main`, push.
