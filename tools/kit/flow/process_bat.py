"""
M39 (user): the bat's frame-by-frame art from Google Flow (raw/bat/*.png, 1K each, plain white background):
fly_1..6 (flight loop), windup, dash_1, dash_2 (purple wind trail behind), brake (puff in front).
Every frame: Flow sparkle removed, white cut away, then all frames cropped with ONE shared box so the body does not jump
between frames. The dash trail makes that box wider than the body: the box's body share is written to bat-frames.json
(raw/bat) so KitArt.BatBodyX0/X1 can size the picture by the body (the trail then reaches out behind it).
Writes Resources/Kit/Enemies/bat-<frame>.png and bat-<frame>-flash.png (white silhouette for the hit flash).
"""
import json
import os
from PIL import Image

from process_flow import remove_watermark, cut_bg, silhouette_white

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = os.path.join(HERE, "raw", "bat")
OUT = os.path.join(HERE, "..", "..", "..", "Assets", "_Game", "Resources", "Kit", "Enemies")
# M41 (user: smoother): 12 flight frames (the in-betweens "b" from a second Flow batch), a 3-frame wind-up, a launch
# frame and a 3-frame dash loop. The brake frames are no longer used: the bat dashes all the way into Doggo.
FLY = ["fly_1", "fly_1b", "fly_2", "fly_2b", "fly_3", "fly_3b", "fly_4", "fly_4b", "fly_5", "fly_5b", "fly_6", "fly_6b"]
FRAMES = FLY + ["windup_a", "windup", "windup_b", "dash_launch", "dash_1", "dash_full", "dash_2"]
BODY_FRAMES = FLY + ["windup_a", "windup", "windup_b"]  # not the dash frames: their trail streams out behind
WIDTH = 384  # output width of the shared box


def drop_specks(im, min_px=900):
    """Clears opaque blobs smaller than min_px (what is left of Flow's sparkle); the trail and the puff are kept."""
    a = im.getchannel("A")
    w, h = a.size
    px = a.load()
    seen = bytearray(w * h)
    out = im.copy()
    op = out.load()
    for y in range(h):
        for x in range(w):
            if px[x, y] > 24 and not seen[y * w + x]:
                stack, blob = [(x, y)], []
                seen[y * w + x] = 1
                while stack:
                    cx, cy = stack.pop()
                    blob.append((cx, cy))
                    for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                        if 0 <= nx < w and 0 <= ny < h and px[nx, ny] > 24 and not seen[ny * w + nx]:
                            seen[ny * w + nx] = 1
                            stack.append((nx, ny))
                if len(blob) < min_px:
                    for bx, by in blob:
                        r, g, b, _ = op[bx, by]
                        op[bx, by] = (r, g, b, 0)
    return out


def main():
    cut = {}
    for n in FRAMES:
        im = remove_watermark(Image.open(os.path.join(RAW, n + ".png")).convert("RGBA"))
        cut[n] = drop_specks(cut_bg(im, thresh=34))
    boxes = {n: cut[n].getchannel("A").point(lambda a: 255 if a > 24 else 0).getbbox() for n in FRAMES}
    union = [min(b[0] for b in boxes.values()), min(b[1] for b in boxes.values()),
             max(b[2] for b in boxes.values()), max(b[3] for b in boxes.values())]
    body = [min(boxes[n][0] for n in BODY_FRAMES), min(boxes[n][1] for n in BODY_FRAMES),
            max(boxes[n][2] for n in BODY_FRAMES), max(boxes[n][3] for n in BODY_FRAMES)]
    pad = 6
    union = [union[0] - pad, union[1] - pad, union[2] + pad, union[3] + pad]
    scale = WIDTH / (union[2] - union[0])
    size = (WIDTH, round((union[3] - union[1]) * scale))
    os.makedirs(OUT, exist_ok=True)
    for n in FRAMES:
        im = cut[n].crop(union).resize(size, Image.LANCZOS)
        name = "bat-" + n.replace("_", "-")
        im.save(os.path.join(OUT, name + ".png"), optimize=True)
        silhouette_white(im).save(os.path.join(OUT, name + "-flash.png"), optimize=True)
    meta = {
        "frames": ["bat-" + n.replace("_", "-") for n in FRAMES],
        "size": size,
        # The body's rect inside the shared box (0..1, y down): the view sizes the bat by this, not by the trail.
        "body": [(body[0] - union[0]) / (union[2] - union[0]), (body[1] - union[1]) / (union[3] - union[1]),
                 (body[2] - union[0]) / (union[2] - union[0]), (body[3] - union[1]) / (union[3] - union[1])],
        "boxes": {n: boxes[n] for n in FRAMES},
    }
    with open(os.path.join(RAW, "bat-frames.json"), "w") as fh:
        json.dump(meta, fh, indent=1)
    print("KitArt.BatBodyX0 = %.4f, BatBodyX1 = %.4f" % (meta["body"][0], meta["body"][2]))


if __name__ == "__main__":
    main()
