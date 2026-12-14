"""
M48 (user): enemy walks cut from Google Flow videos, checked on a review page before they go into the game.

Each clip (raw/enemies/<take>.mp4, gitignored) is a few seconds of one enemy walking in place on white, made in Flow
with the same picture as its first and last frame (so it loops). Per clip:
- video_frames.swift decodes it at FPS frames per second (AVFoundation, nothing to install);
- the white background is cut away like the sheets (process_enemies.cut_background), the body is the largest blob plus
  the blobs touching it (dust, feathers), and Flow's corner sparkle is dropped;
- find_loop picks the most alike pair of frames, MIN_LEN..MAX_LEN apart, so the loop closes without a jump;
- every frame goes in one shared box: x by the body's centre of mass, y by the clip's floor line (the lowest foot over
  the loop), at the width the game uses (process_enemies.MAX_W).

Writes review/candidates/<code>/walk-<n>.png and review/manifest.json for review/index.html. Nothing goes into the
game here: approved enemies are copied in afterwards.

M48 (user: videos cost credits, images do not): an enemy may instead come from a 4x4 sheet, raw/enemies/<take with
"grid" for "walkvid">.png, drawn by Flow over the approved monkey's 16 frames (same frame count, same leg and arm
timing). Its 16 cells are the loop, in reading order. A clip wins over a sheet (user: videos, like the monkey and
chicken).

Run: <venv>/bin/python tools/kit/flow/process_walk_videos.py [codes...]
"""
import json
import os
import shutil
import subprocess
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = os.path.join(HERE, "raw", "enemies")
REVIEW = os.path.join(HERE, "review")
FPS = 12
MIN_LEN, MAX_LEN = 8, 16

# code: game file name, clip take
CLIPS = {
    "M": ("monkey", "monkey-walkvid-a"),
    "C": ("chicken", "chicken-walkvid-a"),
    "Q": ("raccoon", "raccoon-walkvid-a"),
    "O": ("boar", "boar-walkvid-a"),
    "T": ("turtle", "turtle-walkvid-a"),
    "K": ("gorilla", "king-walkvid-a"),
    "F": ("fish", "fish-walkvid-a"),
    "I": ("ice-cube", "ice-walkvid-a"),
}


def find_loop(frames, min_len=MIN_LEN, max_len=MAX_LEN):
    """(start, end, error): frames[start:end] loops best, error = mean |frames[start] − frames[end]|."""
    best = (0, min(min_len, len(frames) - 1), float("inf"))
    for s in range(len(frames)):
        for length in range(min_len, max_len + 1):
            e = s + length
            if e >= len(frames):
                break
            err = float(np.mean(np.abs(frames[s] - frames[e])))
            if err < best[2] - 1e-12:
                best = (s, e, err)
    return best


def decode(take):
    clip = os.path.join(RAW, take + ".mp4")
    out = os.path.join(RAW, take + "-frames")
    shutil.rmtree(out, ignore_errors=True)
    subprocess.run(["swift", os.path.join(HERE, "video_frames.swift"), clip, out, str(FPS)], check=True)
    return [os.path.join(out, f) for f in sorted(os.listdir(out)) if f.endswith(".png")]


def split_grid(sheet, rows, cols):
    """The cells of a rows x cols sheet (an H x W x C array), left to right, top to bottom."""
    h, w = sheet.shape[:2]
    return [sheet[r * h // rows:(r + 1) * h // rows, c * w // cols:(c + 1) * w // cols]
            for r in range(rows) for c in range(cols)]


def grid_path(take):
    return os.path.join(RAW, take.replace("walkvid", "grid") + ".png")


def sources(take):
    """RGB frames (float arrays): the 16 cells of the take's sheet if there is one, else the decoded clip."""
    from PIL import Image
    grid = grid_path(take)
    if os.path.exists(grid) and not os.path.exists(os.path.join(RAW, take + ".mp4")):
        sheet = np.array(Image.open(grid).convert("RGB"), dtype=np.float32)
        sheet[-72:, -72:] = 255  # Flow's sparkle mark sits in the sheet's bottom-right corner, inside the last cell
        return [np.pad(c, ((16, 16), (16, 16), (0, 0)), constant_values=255) for c in split_grid(sheet, 4, 4)], True
    return [np.asarray(Image.open(p).convert("RGB"), dtype=np.float32) for p in decode(take)], False


def body_of(alpha):
    """The largest blob and every blob touching it (a few px apart), as a mask."""
    from scipy import ndimage
    solid = alpha > 24
    lab, n = ndimage.label(solid, structure=np.ones((3, 3)))
    if n == 0:
        raise SystemExit("an empty frame")
    sizes = ndimage.sum(solid, lab, range(1, n + 1))
    main = lab == (int(np.argmax(sizes)) + 1)
    near = ndimage.binary_dilation(main, iterations=12)
    ids = [i for i in np.unique(lab[near & solid]) if i]
    # Thin straight strokes (a cell edge carried into a start frame) are not part of the body.
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        if i in ids and i != int(np.argmax(sizes)) + 1:
            h, w = sl[0].stop - sl[0].start, sl[1].stop - sl[1].start
            if max(h, w) > 8 * min(h, w):
                ids.remove(i)
    keep = np.isin(lab, ids)
    return keep, main


def process(code):
    from PIL import Image
    from process_enemies import MAX_W, cut_background

    name, take = CLIPS[code]
    frames = []
    rgbs, from_grid = sources(take)
    for rgb in rgbs:
        alpha = cut_background(rgb)
        keep, main = body_of(alpha)
        ys, xs = np.nonzero(main)
        ay, ax = np.nonzero(keep)
        frames.append({"rgb": rgb, "alpha": np.where(keep, alpha, 0), "cx": float(xs.mean()),
                       "bottom": int(ys.max()) + 1, "box": (ax.min(), ay.min(), ax.max() + 1, ay.max() + 1),
                       "body": (xs.max() + 1 - xs.min(), ys.max() + 1 - ys.min())})

    # Compare the frames centred on their bodies, small and grey, so a drifting camera does not hide the loop.
    def thumb(f):
        h, w = f["alpha"].shape
        shift = int(round(w / 2 - f["cx"]))
        a = np.roll(f["alpha"], shift, axis=1)
        return np.asarray(Image.fromarray(a.astype(np.uint8)).resize((w // 8, h // 8), Image.BILINEAR), np.float32) / 255

    start, end, err = (0, len(frames), 0.0) if from_grid else find_loop([thumb(f) for f in frames])
    loop = frames[start:end]
    floor = max(f["bottom"] for f in loop)
    left = max(f["cx"] - f["box"][0] for f in loop) + 6
    right = max(f["box"][2] - f["cx"] for f in loop) + 6
    up = max(floor - f["box"][1] for f in loop) + 6
    down = max(f["box"][3] - floor for f in loop) + 6
    bw, bh = int(round(left + right)), int(round(up + down))
    size = (MAX_W, int(round(bh * MAX_W / bw)))

    out = os.path.join(REVIEW, "candidates", code)
    shutil.rmtree(out, ignore_errors=True)
    os.makedirs(out)
    for i, f in enumerate(loop):
        x0, y0 = int(round(f["cx"] - left)), int(round(floor - up))
        h, w = f["alpha"].shape
        layer = np.dstack([f["rgb"], f["alpha"]]).astype(np.uint8)
        canvas = np.zeros((bh, bw, 4), np.uint8)
        sx0, sy0, sx1, sy1 = max(0, x0), max(0, y0), min(w, x0 + bw), min(h, y0 + bh)
        canvas[sy0 - y0:sy1 - y0, sx0 - x0:sx1 - x0] = layer[sy0:sy1, sx0:sx1]
        Image.fromarray(canvas).resize(size, Image.LANCZOS).save(os.path.join(out, "walk-%d.png" % (i + 1)), optimize=True)
    entry = {"name": name, "take": take.replace("walkvid", "grid") if from_grid else take, "frames": len(loop), "box": list(size), "loop": [start, end],
             "loop_error": round(err, 4), "fps": FPS,
             "cx": round(left / bw, 4), "ground": round(up / bh, 4),
             "body_w": round(float(np.median([f["body"][0] for f in loop])) / bw, 4),
             "body_h": round(float(np.median([f["body"][1] for f in loop])) / bh, 4)}
    print("%s %-9s %2d frames (clip %d..%d of %d)  loop error %.4f  box %dx%d" % (
        code, name, len(loop), start, end, len(frames), err, size[0], size[1]))
    return entry




def install(code, speed):
    """Copy an approved candidate into the game (walk + white flash) and print the KitArt line and the EnemyGait rate
    that plays the loop at the reviewed speed in a 2x battle. M48 (user): walkers no longer attack, so only the walk
    goes in; any old attack frames of this enemy are removed."""
    from PIL import Image
    from process_enemies import OUT, save

    m = json.load(open(os.path.join(REVIEW, "manifest.json")))[code]
    name, (w, h) = m["name"], m["box"]
    for f in os.listdir(OUT):
        if f.startswith((name + "-walk-", name + "-attack-")) and (f.endswith(".png") or f.endswith(".png.meta")):
            os.remove(os.path.join(OUT, f))
    for i in range(m["frames"]):
        save(Image.open(os.path.join(REVIEW, "candidates", code, "walk-%d.png" % (i + 1))).convert("RGBA"),
             "%s-walk-%d" % (name, i + 1))
    # Real frames/s at 2x = 2 * Rate * frames / steps (steps 1) = video fps * speed.
    rate = m["fps"] * speed / (2 * m["frames"])
    print("            new FrameBox('%s', %d, %d, %d, 1, %.4ff, %.4ff, %.4ff, %.4ff)," % (
        code, w, h, m["frames"], m["cx"], m["ground"], m["body_w"], m["body_h"]))
    print("EnemyGait rate for %s: %.4f" % (code, rate))


def main(codes):
    path = os.path.join(REVIEW, "manifest.json")
    manifest = json.load(open(path)) if os.path.exists(path) else {}
    for code in codes:
        take = CLIPS[code][1]
        if not os.path.exists(os.path.join(RAW, take + ".mp4")) and not os.path.exists(grid_path(take)):
            print("%s: no clip yet" % code)
            continue
        manifest[code] = process(code)
    os.makedirs(REVIEW, exist_ok=True)
    json.dump(manifest, open(path, "w"), indent=1, sort_keys=True)


if __name__ == "__main__":
    if sys.argv[1:2] == ["--install"]:
        approvals = json.load(open(os.path.join(REVIEW, "approvals.json")))
        for c in sys.argv[2:]:
            if approvals.get(c, {}).get("status") != "approved":
                raise SystemExit("%s is not approved on the review page" % c)
            install(c, approvals[c].get("speed", 1))
    else:
        main(sys.argv[1:] or list(CLIPS))
