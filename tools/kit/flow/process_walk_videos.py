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
    keep = np.isin(lab, np.unique(lab[near & solid]))
    return keep, main


def process(code):
    from PIL import Image
    from process_enemies import MAX_W, cut_background

    name, take = CLIPS[code]
    frames = []
    for path in decode(take):
        rgb = np.asarray(Image.open(path).convert("RGB"), dtype=np.float32)
        alpha = cut_background(rgb)
        keep, main = body_of(alpha)
        ys, xs = np.nonzero(main)
        ay, ax = np.nonzero(keep)
        frames.append({"rgb": rgb, "alpha": np.where(keep, alpha, 0), "cx": float(xs.mean()),
                       "bottom": int(ys.max()) + 1, "box": (ax.min(), ay.min(), ax.max() + 1, ay.max() + 1)})

    # Compare the frames centred on their bodies, small and grey, so a drifting camera does not hide the loop.
    def thumb(f):
        h, w = f["alpha"].shape
        shift = int(round(w / 2 - f["cx"]))
        a = np.roll(f["alpha"], shift, axis=1)
        return np.asarray(Image.fromarray(a.astype(np.uint8)).resize((w // 8, h // 8), Image.BILINEAR), np.float32) / 255

    start, end, err = find_loop([thumb(f) for f in frames])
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
    entry = {"name": name, "take": take, "frames": len(loop), "box": list(size), "loop": [start, end],
             "loop_error": round(err, 4), "fps": FPS,
             "cx": round(left / bw, 4), "ground": round(up / bh, 4)}
    print("%s %-9s %2d frames (clip %d..%d of %d)  loop error %.4f  box %dx%d" % (
        code, name, len(loop), start, end, len(frames), err, size[0], size[1]))
    return entry


def main(codes):
    path = os.path.join(REVIEW, "manifest.json")
    manifest = json.load(open(path)) if os.path.exists(path) else {}
    for code in codes:
        if not os.path.exists(os.path.join(RAW, CLIPS[code][1] + ".mp4")):
            print("%s: no clip yet" % code)
            continue
        manifest[code] = process(code)
    os.makedirs(REVIEW, exist_ok=True)
    json.dump(manifest, open(path, "w"), indent=1, sort_keys=True)


if __name__ == "__main__":
    main(sys.argv[1:] or list(CLIPS))
