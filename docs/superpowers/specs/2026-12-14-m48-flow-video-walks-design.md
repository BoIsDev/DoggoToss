# M48: enemy walks cut from Google Flow videos, approved on a review page first

User request (14/12, after the M47 build): "Chưa được." Ask Google Flow for a short clip of each enemy moving, cut it
frame by frame into the walk animation, and make a website to check the animations before they go into the game. Only
after the user approves on the page are they added to the game and tested. The user approved this design ("Đúng rồi, làm đi").

## Why

The M46/M46b walks are separate poses drawn on one sheet: they step, but they read as a few poses stitched together.
A video moves continuously, so frames cut from it should flow. Reviewing in a browser avoids a Unity build per try.

## Scope

- **Redone:** monkey (M), chicken (C), raccoon (Q), boar (O), turtle (T), King (K), fish (F), ice cube (I).
- **Unchanged:** the slimes and the bat (approved earlier). Every attack keeps its current 4 frames.
- M47 stays: battles start at 2x; the gait rates are retuned only if a new loop needs it.

## How (approved)

1. **Flow video per enemy:** from the enemy's current picture, a few seconds of it walking in place, camera still,
   side view facing right, plain white background. The fish wiggles along, the ice cube hops like the slime (no legs).
2. **Cut frames:** decode at about 12 frames per second, find the most alike pair of frames to close the loop
   (usually 8–16 frames), then the existing pipeline: remove the white background and put every frame in one shared box.
3. **Review page** (opened in the app's Browser pane, served locally). One card per enemy:
   - old and new animations side by side, at in-game speed at 2x, with a 1x button and frame-by-frame stepping;
   - a strip of the frames underneath;
   - **Duyệt** / **Làm lại** buttons and a note box. Claude reads the choices and redoes the ones sent back.
4. **After approval only:** copy the frames into `Resources/Kit/Enemies`, set the walk frame counts in
   `KitArt.FrameBoxes`, run the full EditMode and PlayMode suites, and build the Mac app for a playtest.

## Approaches

- **Video, cut into frames (chosen by the user):** continuous motion. Risks: Flow may drift the camera or the
  background, and a loop point has to be found. A per-frame body centre and ground line already exist in the pipeline.
- **More sheets of separate poses (M46/M46b):** rejected by the playtest. The poses don't flow.
- **Coded motion on one picture (M45):** replaced in M46. It looks stiff.

## Left to the builder

- How the clip is decoded: AVFoundation through a Swift script on the Mac, with no extra install.
- How many frames each loop keeps, and whether one Flow take or several per enemy.
- The page layout beyond the parts listed above.
