"""
M46 (user): frame-by-frame walk + attack art for every enemy, and the bat's flight, from Google Flow.

Source: Flow project https://flow.google.com/project/72f51beb-1f69-4796-962a-fc39c8b3cad3. One 2720x1530 sheet per
enemy, two takes each (raw/enemies/<name>-a.png, -b.png; prompts in
docs/superpowers/specs/2026-12-13-m46-enemy-frames-flow-prompts.md). Most sheets hold a 6-frame walk loop on top and
the 4-frame attack (anticipation, strike, impact, recover) below. After the first playtest (user: the chicken and the
monkey walk oddly, more frames) those two were redrawn with a 12-frame walk over two rows (6 + 6) above the attack, and
the bat's flight was redrawn as one 12-frame wing cycle (its old frames came from two Flow batches and jumped).

Per sheet:
- Flow's sparkle is undone with its opacity map measured on flat grey renders at this size (watermark_alpha_2720.json).
- The white background is cut away (near-white regions touching the border, soft 2 px edge).
- Blobs are split into rows at the widest empty bands, the large ones in a row are the bodies, and every small blob
  (splash, feathers, dust) joins the nearest body.
- Every frame of an enemy goes in ONE shared box: x by the body's centre of mass, y by the row's ground line, so the
  body does not jump between frames. Slimes keep only part of their hop height (user: they jumped too high).

Writes Resources/Kit/Enemies/<file>-walk-1..N.png, <file>-attack-1..4.png and a white -flash copy of each, prints the
C# table for KitArt, and writes tools/kit/flow/preview-enemies.png for a visual check. The bat's 12 flight frames are
written over bat-fly-*.png in the box its wind-up and dash frames already use.

Run: python tools/kit/flow/process_enemies.py
"""
import json
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = os.path.join(HERE, "raw", "enemies")
OUT = os.path.join(HERE, "..", "..", "..", "Assets", "_Game", "Resources", "Kit", "Enemies")

# code, game file, take, poses per row (walk rows first, the attack row last), share of the hop height kept
ENEMIES = [
    ("B", "slime-blue", "slime-blue-a", (6, 4), 0.45),
    ("R", "slime-red", "slime-red-a", (6, 4), 0.45),
    ("P", "slime-purple", "slime-purple-a", (6, 4), 0.45),
    ("M", "monkey", {"walk": "monkey16-b", "walk_rows": (4, 4, 4, 4), "even": 24, "attack": "monkey12-a"}, (6, 6, 4), 1.0),
    ("C", "chicken", {"walk": "chicken8-a", "walk_rows": (4, 4), "ib": ["chicken8ib-a", "chicken8ib-b"], "even": 24, "attack": "chicken12-a"}, (6, 6, 4), 1.0),
    ("Q", "raccoon", {"walk": "raccoon16-a", "walk_rows": (4, 4, 4, 4), "even": 24, "attack": "raccoon-a"}, (6, 4), 1.0),
    ("O", "boar", {"walk": "boar8-a", "walk_rows": (4, 4), "attack": "boar-a"}, (6, 4), 1.0),
    ("T", "turtle", {"walk": "turtle8-a", "walk_rows": (4, 4), "ib": ["turtle8ib-a", "turtle8ib-b"], "even": 24, "attack": "turtle-a"}, (6, 4), 1.0),
    ("K", "gorilla", {"walk": "king8-a", "walk_rows": (4, 4), "attack": "king-a"}, (6, 4), 1.0),
    ("F", "fish", "fish-a", (6, 4), 1.0),
    ("I", "ice-cube", "ice-a", (6, 4), 1.0),
]
ATTACK = 4
MAX_W = 320  # output width of the shared box

# The bat: its flight goes in the box of its other frames (process_bat.py, 384x218, flying body at x 247), made taller
# (384x300, the old frames padded evenly above and below, so they look exactly as before): the new wings beat far
# up and down, and in the old box the bat had to shrink to about 3/4 of its wind-up size. BAT_SCALE draws the body
# at the size of the wind-up frames.
BAT_TAKE = "bat12-a"
BAT_OLD_H = 218
BAT_OTHERS = ["windup-a", "windup", "windup-b", "dash-launch", "dash-1", "dash-full", "dash-2"]
BAT_FLY = ["fly-1", "fly-1b", "fly-2", "fly-2b", "fly-3", "fly-3b", "fly-4", "fly-4b", "fly-5", "fly-5b", "fly-6", "fly-6b"]
BAT_BOX, BAT_CENTRE, BAT_HOLD, BAT_SCALE = (384, 300), (247.0, 143.0), 0.35, 0.55


def remove_watermark(rgb):
    """Undo Flow's white sparkle: seen = base·(1−a) + 255·a, with a measured on flat grey at this exact size."""
    meta = json.load(open(os.path.join(HERE, "watermark_alpha_2720.json")))
    a = np.array(meta["alpha"], dtype=np.float32)
    r = meta["radius"]
    h, w, _ = rgb.shape
    cx, cy = w - meta["centre_from_right_bottom"][0], h - meta["centre_from_right_bottom"][1]
    out = rgb.copy()
    patch = out[cy - r:cy + r + 1, cx - r:cx + r + 1]
    a3 = a[..., None]
    out[cy - r:cy + r + 1, cx - r:cx + r + 1] = np.clip((patch - a3 * 255) / (1 - a3), 0, 255)
    return out


def cut_background(rgb):
    """Alpha: 0 for near-white regions that touch the border, a soft ramp on the 2 px ring next to them."""
    light = rgb.min(axis=2)
    whiteish = light >= 226
    lab, _ = ndimage.label(whiteish)
    edge = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
    bg = np.isin(lab, edge[edge > 0])
    alpha = np.where(bg, 0, 255).astype(np.float32)
    ring = (~bg) & ndimage.binary_dilation(bg, iterations=2)
    ramp = np.clip((255 - light) * 255 / 55, 0, 255)
    alpha[ring & (light > 200)] = ramp[ring & (light > 200)]
    return alpha


def row_splits(solid, rows):
    """The y of the (rows − 1) widest empty bands between the drawn rows."""
    used = solid.any(axis=1)
    ys = np.nonzero(used)[0]
    top, bottom = ys.min(), ys.max()
    bands, y = [], top
    while y <= bottom:
        if not used[y]:
            start = y
            while y <= bottom and not used[y]:
                y += 1
            bands.append((y - start, (start + y) // 2))
        y += 1
    bands.sort(reverse=True)
    if len(bands) < rows - 1:
        raise SystemExit("only %d gaps between rows, %d wanted" % (len(bands), rows - 1))
    return sorted(b[1] for b in bands[:rows - 1])


def frames_of(alpha, counts):
    """Per row: a list of {"body": [labels], "extra": [labels]} sorted left to right."""
    solid = alpha > 24
    lab, n = ndimage.label(solid, structure=np.ones((3, 3)))
    sizes = ndimage.sum(solid, lab, range(1, n + 1))
    objs = ndimage.find_objects(lab)
    cuts = [-1] + row_splits(solid, len(counts)) + [alpha.shape[0] + 1]
    rows = []
    for r, want in enumerate(counts):
        ids = [i for i in range(n) if sizes[i] >= 60 and cuts[r] < (objs[i][0].start + objs[i][0].stop) / 2 < cuts[r + 1]]
        big = max(sizes[i] for i in ids)
        bodies = sorted([i for i in ids if sizes[i] >= 0.18 * big], key=lambda i: objs[i][1].start)
        groups = [[i] for i in bodies]
        # More "bodies" than poses: a body drawn in two pieces (or a big splash) joins its nearest neighbour.
        while len(groups) > want:
            gaps = [min(objs[i][1].start for i in groups[g + 1]) - max(objs[i][1].stop for i in groups[g])
                    for g in range(len(groups) - 1)]
            g = int(np.argmin(gaps))
            groups[g] += groups.pop(g + 1)
        if len(groups) != want:
            raise SystemExit("row %d: %d poses found, %d wanted" % (r, len(groups), want))
        frames = [{"body": g, "extra": []} for g in groups]
        for e in (i for i in ids if not any(i in g for g in groups)):
            ex = (objs[e][1].start + objs[e][1].stop) / 2
            dist = [min(abs(ex - (objs[i][1].start + objs[i][1].stop) / 2) for i in f["body"]) for f in frames]
            frames[int(np.argmin(dist))]["extra"].append(e)
        rows.append(frames)
    return lab, objs, rows


def load(take):
    rgb = np.asarray(Image.open(os.path.join(RAW, take + ".png")).convert("RGB"), dtype=np.float32)
    rgb = remove_watermark(rgb)
    return rgb, cut_background(rgb)


def measure(lab, objs, rows, alpha, hop=1.0):
    """Each frame: its pixels, its anchor (body centre x, ground y) and boxes, in sheet pixels."""
    out = []
    for r, row in enumerate(rows):
        ground = max(max(objs[i][0].stop for i in f["body"]) for f in row)
        for f in row:
            body = np.isin(lab, [i + 1 for i in f["body"]])
            ys, xs = np.nonzero(body)
            bottom = ys.max() + 1
            keep = ndimage.binary_dilation(np.isin(lab, [i + 1 for i in f["body"] + f["extra"]]), iterations=3)
            ay, ax = np.nonzero(keep & (alpha > 0))
            out.append({
                "row": r, "cx": float(xs.mean()), "cy": float(ys.mean()),
                # The box's ground line goes where the body would stand if it kept only `hop` of its lift.
                "ground": bottom + (ground - bottom) * hop, "keep": keep,
                "box": (ax.min(), ay.min(), ax.max() + 1, ay.max() + 1),
                "body": (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1),
            })
    return out


def place(rgb, alpha, f, x0, y0, bw, bh):
    """The frame's pixels on a bw x bh canvas whose top-left is sheet pixel (x0, y0)."""
    h, w = alpha.shape
    layer = np.dstack([rgb, np.where(f["keep"], alpha, 0)]).astype(np.uint8)
    canvas = np.zeros((bh, bw, 4), np.uint8)
    sx0, sy0, sx1, sy1 = max(0, x0), max(0, y0), min(w, x0 + bw), min(h, y0 + bh)
    canvas[sy0 - y0:sy1 - y0, sx0 - x0:sx1 - x0] = layer[sy0:sy1, sx0:sx1]
    return Image.fromarray(canvas, "RGBA")


def save(im, name):
    im.save(os.path.join(OUT, name + ".png"), optimize=True)
    white = Image.new("RGBA", im.size, (255, 255, 255, 255))
    white.putalpha(im.getchannel("A"))
    white.save(os.path.join(OUT, name + "-flash.png"), optimize=True)


def scaled(rgb, alpha, s):
    h, w = alpha.shape
    size = (round(w * s), round(h * s))
    r = np.asarray(Image.fromarray(rgb.astype(np.uint8)).resize(size, Image.LANCZOS), dtype=np.float32)
    a = np.asarray(Image.fromarray(alpha.astype(np.uint8)).resize(size, Image.LANCZOS), dtype=np.float32)
    return r, a


def sheet_frames(take, counts, hop):
    """Measured frames of one sheet, each carrying its sheet's pixels."""
    rgb, alpha = load(take)
    lab, objs, rows = frames_of(alpha, counts)
    frames = measure(lab, objs, rows, alpha, hop)
    for f in frames:
        f["rgb"], f["alpha"] = rgb, alpha
    return frames


def body_height(frames):
    return float(np.median([f["body"][3] - f["body"][1] for f in frames]))


def sheet_frames_at(take, counts, hop, height):
    """Like sheet_frames, with the sheet scaled so the median body is `height` px tall (frames from two sheets match)."""
    first = sheet_frames(take, counts, hop)
    rgb, alpha = scaled(first[0]["rgb"], first[0]["alpha"], height / body_height(first))
    lab, objs, rows = frames_of(alpha, counts)
    frames = measure(lab, objs, rows, alpha, hop)
    for f in frames:
        f["rgb"], f["alpha"] = rgb, alpha
    return frames


def leg_mask(f, height):
    """The frame's opaque pixels in a window around its feet, aligned on its body centre and ground line."""
    solid = (f["alpha"] > 128) & f["keep"]
    cx, g = int(f["cx"]), int(f["ground"])
    h, w = int(height * 0.35), int(height * 0.9)
    win = np.zeros((h, 2 * w), bool)
    sub = solid[max(0, g - h):g, max(0, cx - w):cx + w]
    win[:sub.shape[0], :sub.shape[1]] = sub
    return win


def leg_distance(p, q):
    return 1 - (p & q).sum() / max(1, (p | q).sum())


def with_inbetweens(walk, ib_takes, rows, hop, code):
    """
    M46c (user: slower and smoother): a 16-slot stride. Between each pair of poses goes the best in-between Flow drew
    (raw/enemies/<name>8ib-a/b.png, drawn from the stride sheet): its feet must sit between the two poses, nearer to
    neither than a quarter of the way. Where no take does, the pose holds a second slot, so every slot keeps the
    same time.
    """
    height = body_height(walk)
    legs = [leg_mask(f, height) for f in walk]
    sheets = [sheet_frames_at(t, rows, hop, height) for t in ib_takes]
    out, report = [], []
    for i, f in enumerate(walk):
        j = (i + 1) % len(walk)
        span = leg_distance(legs[i], legs[j])
        best, best_score = None, None
        for s in sheets:
            m = leg_mask(s[i], height)
            near, far = leg_distance(legs[i], m), leg_distance(m, legs[j])
            if min(near, far) > span * 0.25 and max(near, far) < span * 1.1:
                score = max(near, far)
                if best is None or score < best_score:
                    best, best_score = s[i], score
        out += [f, best if best is not None else f]
        report.append("+" if best is not None else "=")
    print("%s in-betweens: %s" % (code, "".join(report)), file=sys.stderr)
    for f in out:
        f["row"] = 0
    return out


def even_walk(walk, slots, bob):
    """
    M46c (user: the two-legged ones limped). Flow's poses are not evenly spaced: a near-copy sits next to a big jump,
    and the body drops sharply on the down pose. So: (1) time the poses by how far the feet move to the next one,
    laid out on `slots` equal slots (a near-copy gets no slot, a big change holds longer), so the feet move at an even
    pace; (2) ease the body's bob to two even dips per stride, at most `bob` of its height up or down.
    """
    walk = [f for i, f in enumerate(walk) if i == 0 or f is not walk[i - 1]]
    height = body_height(walk)
    legs = [leg_mask(f, height) for f in walk]
    n = len(walk)
    step = np.array([max(1e-3, leg_distance(legs[i], legs[(i + 1) % n])) for i in range(n)])
    start = np.r_[0.0, np.cumsum(step)[:-1]] / step.sum()      # where each pose starts on the stride, 0..1
    # The bob: the body top over the ground line, fitted with two even dips per stride, the dip capped.
    lift = np.array([f["ground"] - f["body"][1] for f in walk], dtype=np.float64)
    phase = start + step / step.sum() / 2
    basis = np.c_[np.ones(n), np.cos(4 * np.pi * phase), np.sin(4 * np.pi * phase)]
    c = np.linalg.lstsq(basis, lift, rcond=None)[0]
    amp = float(np.hypot(c[1], c[2]))
    if amp > bob * height:
        c[1:] *= bob * height / amp
    target = basis @ c
    for f, have, want in zip(walk, lift, target):
        f["ground"] += want - have                            # raise or lower the whole pose onto the eased bob
    out = [walk[int(np.searchsorted(start, k / slots, side="right")) - 1] for k in range(slots)]
    print("%s walk: %d poses on %d slots, bob %.1f%% -> %.1f%% of its height" % (
        walk[0].get("code", "?"), n, slots, (lift.max() - lift.min()) / height * 100,
        (target.max() - target.min()) / height * 100), file=sys.stderr)
    return out


def process(code, file, take, counts, hop):
    if isinstance(take, dict):
        # M46 second playtest (user: the walk only stepped one leg, then repeated): a full stride from its own sheet,
        # drawn from the enemy's first sheet as reference: the near leg forward, passing, the far leg forward, passing
        # (a four-legged animal moves its diagonal pairs the same way). The attack stays the first sheet's bottom row.
        base = sheet_frames(take["attack"], counts, hop)
        attack = [f for f in base if f["row"] == len(counts) - 1]
        walk_rows = 1 if "ib" in take or "even" in take else len(take["walk_rows"])
        # Same body size as the first sheet's walk (the attack poses crouch and stretch, so they would shrink it).
        frames = sheet_frames_at(take["walk"], take["walk_rows"], hop, body_height([f for f in base if f["row"] == 0]))
        if "ib" in take:
            frames = with_inbetweens(frames, take["ib"], take["walk_rows"], hop, code)
        if "even" in take:
            for f in frames:
                f["code"] = code
            frames = even_walk(frames, take["even"], take.get("bob", 0.03))
            for f in frames:
                f["row"] = 0
        for f in attack:
            f["row"] = walk_rows
        frames += attack
    elif isinstance(take, tuple):
        # M46 playtest: Flow drew the 12-frame walk as its 6 poses twice, so the 6 in-betweens come from a second sheet
        # drawn from the first one (raw/enemies/<name>-ib-a.png, one row of 6), scaled to the same body height and
        # slotted between the poses: 1, 1-2, 2, 2-3 … 6, 6-1. The attack is the base sheet's bottom row.
        base_take, ib_take = take
        base = sheet_frames(base_take, counts, hop)
        walk = [f for f in base if f["row"] == 0]
        attack = [f for f in base if f["row"] == len(counts) - 1]
        ib = sheet_frames_at(ib_take, (6,), hop, body_height(walk))
        frames = []
        for a, b in zip(walk, ib):
            frames += [a, b]
        for f in frames:
            f["row"] = 0
        for f in attack:
            f["row"] = 1
        frames += attack
        walk_rows = 1
    else:
        frames = sheet_frames(take, counts, hop)
        walk_rows = len(counts) - 1
    left = max(f["cx"] - f["box"][0] for f in frames) + 6
    right = max(f["box"][2] - f["cx"] for f in frames) + 6
    up = max(f["ground"] - f["box"][1] for f in frames) + 6
    down = max(f["box"][3] - f["ground"] for f in frames) + 6
    bw, bh = int(round(left + right)), int(round(up + down))
    size = (MAX_W, int(round(bh * MAX_W / bw)))
    pics, walk_n = [], 0
    for f in frames:
        im = place(f["rgb"], f["alpha"], f, int(round(f["cx"] - left)), int(round(f["ground"] - up)), bw, bh).resize(size, Image.LANCZOS)
        if f["row"] < walk_rows:
            walk_n += 1
            name = "%s-walk-%d" % (file, walk_n)
        else:
            name = "%s-attack-%d" % (file, len(pics) - walk_n + 1)
        save(im, name)
        pics.append(im)
    walk = [f for f in frames if f["row"] < walk_rows]
    # A full-stride sheet loops over two steps (left, then right); the others over one.
    meta = {"code": code, "size": size, "walk": walk_n, "steps": 2 if isinstance(take, dict) else 1, "cx": left / bw, "ground": up / bh,
            "body_w": float(np.median([f["body"][2] - f["body"][0] for f in walk])) / bw,
            "body_h": float(np.median([f["body"][3] - f["body"][1] for f in walk])) / bh}
    return meta, pics


def process_bat():
    """12 flight frames into the bat's existing box: scaled to the old flight's size, each pose kept where its cell put it."""
    rgb, alpha = load(BAT_TAKE)
    lab, objs, rows = frames_of(alpha, (6, 6))
    frames = measure(lab, objs, rows, alpha)
    # Where each pose sits in its cell: its centre minus the row's straight-line fit of centres (the layout's spacing)
    # and minus the row's mean height. That keeps the wings' small lift of the body and drops the layout itself.
    for r in range(2):
        row = [f for f in frames if f["row"] == r]
        k = np.arange(len(row))
        fit = np.polyfit(k, [f["cx"] for f in row], 1)
        my = float(np.mean([f["cy"] for f in row]))
        for i, f in enumerate(row):
            # The body keeps BAT_HOLD of its place in the cell: the rest lets it rise as the wings beat down (and sink
            # as they lift), like a real downstroke, and lets the bat be drawn bigger in its box.
            f["dx"], f["dy"] = f["cx"] - np.polyval(fit, i), (f["cy"] - my) * BAT_HOLD
    W, H = BAT_BOX
    # The whole flap (wings up to wings down) spans the box height with a small margin, centred in it; the body's
    # x stays where the wind-up and dash frames put it.
    top = min(f["dy"] + f["box"][1] - f["cy"] for f in frames)
    bottom = max(f["dy"] + f["box"][3] - f["cy"] for f in frames)
    left = min(f["dx"] + f["box"][0] - f["cx"] for f in frames)
    right = max(f["dx"] + f["box"][2] - f["cx"] for f in frames)
    scale = min(BAT_SCALE, (H - 8) / (bottom - top), (BAT_CENTRE[0] - 4) / -left, (W - 4 - BAT_CENTRE[0]) / right)
    centre_y = H / 2 - (top + bottom) / 2 * scale
    # The other bat frames move into the taller box once (padded evenly, so the game draws them where it did).
    pad = (H - BAT_OLD_H) // 2
    for name in BAT_OTHERS:
        for suffix in ("", "-flash"):
            path = os.path.join(OUT, "bat-" + name + suffix + ".png")
            im = Image.open(path).convert("RGBA")
            if im.size == (W, BAT_OLD_H):
                tall = Image.new("RGBA", BAT_BOX, (0, 0, 0, 0))
                tall.paste(im, (0, pad))
                tall.save(path, optimize=True)
    pics = []
    for f, name in zip(frames, BAT_FLY):
        # Cut generously around the pose, scale it, then drop it on the box so its centre lands on target.
        x0, y0, x1, y1 = f["box"]
        crop = place(rgb, alpha, f, x0, y0, x1 - x0, y1 - y0)
        crop = crop.resize((max(1, round((x1 - x0) * scale)), max(1, round((y1 - y0) * scale))), Image.LANCZOS)
        box = Image.new("RGBA", BAT_BOX, (0, 0, 0, 0))
        px = round(BAT_CENTRE[0] + f["dx"] * scale - (f["cx"] - x0) * scale)
        py = round(centre_y + f["dy"] * scale - (f["cy"] - y0) * scale)
        box.alpha_composite(crop, (px, py))
        save(box, "bat-" + name)
        pics.append(box)
    print("bat flight: scale %.3f" % scale)
    return pics


def main():
    os.makedirs(OUT, exist_ok=True)
    metas, sheet_rows = [], []
    for code, file, take, counts, hop in ENEMIES:
        meta, pics = process(code, file, take, counts, hop)
        metas.append(meta)
        sheet_rows.append(pics)
        print("%s %-13s %2d walk  box %dx%d  centre %.3f ground %.3f  body %.3f x %.3f" % (
            code, file, meta["walk"], meta["size"][0], meta["size"][1], meta["cx"], meta["ground"], meta["body_w"], meta["body_h"]))
    sheet_rows.append(process_bat())
    cell = 110
    cols = max(len(p) for p in sheet_rows)
    prev = Image.new("RGBA", (cell * cols, cell * len(sheet_rows)), (236, 240, 228, 255))
    for r, pics in enumerate(sheet_rows):
        for c, im in enumerate(pics):
            t = im.copy()
            t.thumbnail((cell - 6, cell - 6))
            prev.alpha_composite(t, (c * cell + (cell - t.width) // 2, r * cell + (cell - t.height) // 2))
    prev.save(os.path.join(HERE, "preview-enemies.png"))
    print("\n// KitArt.FrameBoxes: code, box w/h, walk frames, steps per walk loop, body centre x, ground y (0..1, y down), body w, body h")
    for m in metas:
        print("            new FrameBox('%s', %d, %d, %d, %d, %.4ff, %.4ff, %.4ff, %.4ff)," % (
            m["code"], m["size"][0], m["size"][1], m["walk"], m["steps"], m["cx"], m["ground"], m["body_w"], m["body_h"]))


if __name__ == "__main__":
    main()
