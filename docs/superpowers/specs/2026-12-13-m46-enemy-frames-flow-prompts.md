# M46: frame-by-frame walk and attack for the enemies (Google Flow)

User request (13/12): replace the coded M45 gaits with real frames drawn in Google Flow, the way the bat was done. Only two animations per enemy: **walk** and **attack**. The leg movement must be right. The user will name skill animations later.

## Animation rules (game-art skill: frame counts, the 12 principles)

- **Walk: 6 frames, looping.** Frames 1–3 are one step (contact, down, passing/up). Frames 4–6 are the same step with the other legs. Each frame takes the same time, about 0.1 s.
  - Two legs: the legs alternate, and each arm swings with the opposite leg.
  - Four legs: diagonal pairs move together (front-left with back-right).
- **Attack: 4 frames, played once.**
  1. Anticipation: the body pulls back, squashed and coiled.
  2. Strike: stretched forward.
  3. Impact: the furthest point, with a small effect (dust or a smack mark).
  4. Recover: halfway back to standing.
- **Same character in every frame:** the same size, outline, colours and face, only the pose changes. Full body, nothing cropped. The feet sit on the same ground line in every frame (only a hop lifts them).
- **View:** side view, facing **right** (the game mirrors it so it faces Doggo). Plain flat white background, no shadow on the ground, no text.
- **Style (every prompt starts with this):** "Cute chunky mobile game enemy sprite, thick dark brown outline, soft cel shading, bright saturated colours, glossy highlights, cartoon proportions with a big head, full body, side view facing right, plain flat white background, no ground shadow, no text."
- **Reference:** each prompt uses the enemy's existing Flow picture as an ingredient (it is in the M13 Flow project, so no upload is needed). One image per frame, 1:1.

## Prompts (each adds to the style line)

### Blue slime (B)
Look: a round sky-blue jelly blob with glossy highlights, angry white eyes with black pupils and thick brows, no mouth, no legs.
- Walk (it hops):
  1. Squashed flat and wide on the ground.
  2. Stretching up tall, leaving the ground.
  3. At the top of the hop, round, a little above the ground.
  4. Falling, a bit tall.
  5. Landing, squashed wide, with a small jelly ripple.
  6. Settling, back to a normal round shape.
- Attack:
  1. Squashes down low and leans back.
  2. Lunges forward, long and stretched toward the right.
  3. The front of the body splats flat, with a small blue splash at the front.
  4. Pulls back into a round shape.

### Red slime (R)
Look: a bright red jelly blob, an angry open mouth, little red droplets floating around it. Same frames as the blue slime; the droplets bounce with it.

### Purple slime (P)
Look: a violet jelly blob with a grumpy frown and drips running down its side. Same frames as the blue slime.

### Monkey (M)
Look: a brown cheeky monkey, cream face, tongue sticking out, a long curled tail. It runs on two legs.
- Walk (bouncy run):
  1. Right leg forward with the heel down, left arm forward.
  2. Body low, knees bent.
  3. Both feet just off the ground, tail up.
  4. Left leg forward with the heel down, right arm forward.
  5. Body low.
  6. A small hop, tail curling.
- Attack:
  1. Crouches with both arms raised behind its head.
  2. Leaps forward, arms swinging down.
  3. Both fists slap forward, with a small smack burst.
  4. Lands crouched, tongue out.

### Chicken (C)
Look: a yellow angry chicken with a red comb, orange beak and legs, and stubby wings.
- Walk (fast scurry):
  1. Right leg stepping forward, wings slightly out.
  2. Body dipping down.
  3. Right leg pushing back, head forward.
  4. Left leg stepping forward.
  5. Body dipping down.
  6. Left leg pushing back.
- Attack (peck):
  1. Head pulled back, wings raised.
  2. Neck stretched forward, beak open.
  3. Beak jabbing hard forward, with little feathers flying.
  4. Head coming back up.

### Raccoon (Q)
Look: a chubby grey raccoon with a black eye mask and a striped tail, standing on two legs, with small paws.
- Walk (sneaky waddle):
  1. Right foot forward, body leaning left.
  2. Weight down on the right foot.
  3. Passing, tail swishing up.
  4. Left foot forward, body leaning right.
  5. Weight down on the left foot.
  6. Passing, tail swishing.
- Attack (claw swipe):
  1. Right paw raised high, claws out.
  2. Paw swinging forward.
  3. Claw swipe across, with three scratch streaks.
  4. Paw coming back down.

### Boar (O)
Look: a stocky brown boar with a dark mane, white tusks, a pink snout and four short legs.
- Walk (trot):
  1. Front-left leg and back-right leg forward.
  2. Body low.
  3. Legs passing.
  4. Front-right leg and back-left leg forward.
  5. Body low.
  6. Legs passing.
- Attack (gore):
  1. Head lowered, back legs digging in.
  2. Charging forward.
  3. Tusks thrust upward, with a dust puff.
  4. Head lifting back.

### Turtle (T)
Look: a green turtle with a big shell and a grumpy face, and four stubby legs.
- Walk (slow plod):
  1. Front-left leg and back-right leg lifted.
  2. Those legs set down.
  3. Shell tipping slightly.
  4. Front-right leg and back-left leg lifted.
  5. Those legs set down.
  6. Shell tipping back.
- Attack (bite):
  1. Head pulled into the shell.
  2. Head shooting out forward, mouth open.
  3. Snapping bite, with a small bite burst.
  4. Head pulling back.

### Gorilla King (K, boss)
Look: a big dark-brown gorilla with a gold crown, a red cape and leaf vines on its arms. It knuckle-walks.
- Walk (heavy knuckle-walk):
  1. Right fist planted forward.
  2. Body swinging over the right fist.
  3. Back legs stepping.
  4. Left fist planted forward.
  5. Body swinging over the left fist.
  6. Back legs stepping.
- Attack (ground smash):
  1. Rearing up, both fists raised over its head.
  2. Fists coming down.
  3. Fists smashing the ground, with cracks and dust.
  4. Rising back to all fours.

### Fish (F)
Look: a teal grumpy fish with big lips, splashing water drops. It flops along on its tail.
- Walk (tail-flop hops):
  1. Lying curled, tail down.
  2. Tail flicking, body launching up.
  3. In the air, arched.
  4. Falling, nose down.
  5. Landing with a splash.
  6. Curling again.
- Attack (tail slap):
  1. Body twisting back.
  2. Tail swinging forward.
  3. Tail slap, with a water splash.
  4. Body straightening.

### Ice cube (I)
Look: a light-blue ice cube with cracks, an angry face and four icicle stubs underneath.
- Walk (stiff shuffle on its icicle feet):
  1. Leaning right, front icicles lifted.
  2. Front icicles set down.
  3. Upright.
  4. Leaning left, back icicles lifted.
  5. Back icicles set down.
  6. Upright, with frost sparkles.
- Attack (body slam):
  1. Tilting back.
  2. Throwing itself forward.
  3. Slamming its face forward, with ice shards bursting.
  4. Rocking back upright.

The bat (A) already has its frames (M39–M41). Its attack is the dash.

## In the game

- Walk plays while the enemy moves. A tied enemy stops on its frame; a slowed one plays slower.
- Attack plays when the enemy reaches Doggo (a leak) and on any skill hit the user names later.
- Frames are cut and cropped with one shared box for each enemy, the same way as the bat (`tools/kit/flow/process_bat.py`).
- Each frame also gets a white flash copy.
- The M45 code gaits stay only as a fallback for any enemy without frames.

## Outcome (13/12)

- 11 enemies × (walk + 4-frame attack), each frame with a white flash, cut by `tools/kit/flow/process_enemies.py` from Flow sheets (raw sheets in the gitignored `tools/kit/flow/raw/enemies/`). Flow's sparkle is removed with a map measured on flat grey renders (`watermark_alpha_2720.json`).
- After the first playtest (user: the chicken and the bat walk badly, the slimes hop too high, the monkey moves oddly, use more frames):
  - **Chicken and monkey:** 12-frame walk. Flow drew 6 poses twice, so a second sheet drawn from the first (6 in-betweens) is slotted between them: 1, 1–2, 2 … 6, 6–1.
  - **Bat:** a new 12-frame wing cycle from one sheet, with the body steady. It keeps 35% of its cell bob, so it rises a little on the downstroke. Every bat frame now uses a 384x300 box: the old wind-up and dash frames are padded evenly, so they look the same. EnemyView stretches the bat rect from −0.5 to 1.5 high, so the picture is still fitted by width.
  - **Slimes:** keep 45% of their hop height.
- Walk frame counts are set per enemy in `KitArt.FrameBoxes`. The attack plays when an enemy leaks (it reaches Doggo), then the view returns to the pool. Reduce Motion skips it.
- Evidence: `docs/superpowers/evidence/m46/enemy-frames.html` (flipbook) and `tools/kit/flow/preview-enemies.png`.
- Second playtest: the user approved the bat and the slimes. The legged walks (chicken, monkey, raccoon, boar, turtle, King) still step one leg and then repeat. They need a full stride redrawn in Flow: near leg forward, passing, far leg forward, passing; four-legged animals move diagonal pairs. `process()` already accepts a separate walk sheet (`take = {"walk", "walk_rows", "attack"}`), with the attack taken from the first sheet. This is not done yet: the browser pane lost its Flow sign-in.
- Third pass (M46b): Flow redrew the legged walks as an 8-frame full stride, 2 rows of 4, drawn from each enemy's first sheet: `chicken8`, `monkey8`, `raccoon8`, `boar8`, `turtle8`, `king8` (take a). Four-legged animals were asked for diagonal pairs. One walk loop now spans two gait steps (`FrameBox.Steps = 2`, `EnemyGait.WalkFrame(..., steps)`), so the stepping speed stays the same. The walk keeps the first sheet's walk body size; the attack frames are unchanged.
- Fourth pass (M46c, user: the chicken, the monkey and the turtle stepped too fast and jerky; the bat's pace is right): Flow drew 8 in-betweens per stride from the approved stride sheet (`chicken8ib`, `monkey8ib`, `turtle8ib`, takes a and b). `with_inbetweens` puts the better take in each gap, but only where its feet sit between the two poses; otherwise the pose holds a second slot. Chicken 8/8, monkey 6/8, turtle 3/8 (Flow moved the turtle's legs elsewhere in the others). The walks are 16 slots on a set stride (`EnemyGait.StrideSeconds`): chicken 1.0 s (was 0.63 s), monkey 1.1 s (was 0.91 s), turtle 2.6 s (was 2.2 s).
- Fifth pass (M46c, user: the two-legged ones limped; a left step then a right step, looping). Measured: Flow's poses are unevenly spaced (a near-copy next to a big jump), and the chicken's body dropped 12% of its height on the down pose. Flow drew new 16-frame left-then-right sheets (`monkey16`, `raccoon16`; for the chicken it only repeated its 8 frames). The cutter now times each walk (`even_walk`): the poses go on 24 equal slots in proportion to how far the feet move to the next one, and the body bob is eased to two even dips per stride (at most ±3% of its height). Sources: chicken 8+in-betweens, monkey `monkey16-b`, raccoon `raccoon16-a`, turtle 8+in-betweens. The raccoon also gets a 1.1 s stride.
