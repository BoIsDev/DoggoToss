"""
M43 (user: "toy-tossing thì bỏ luôn"): the Home logo without the blank ribbon under the bone.
The ribbon's top edge is the TOSS plaque's bottom outline, so per column everything from the ribbon's highest cream pixel
down is cleared (the outline above it stays); a small dilation takes the ribbon's own outline and tails; specks go.
raw/home-logo-with-ribbon.png -> Resources/Kit/Popup/home-logo.png
"""
import os
from PIL import Image, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "raw", "home-logo-with-ribbon.png")
OUT = os.path.join(HERE, "..", "..", "..", "Assets", "_Game", "Resources", "Kit", "Popup", "home-logo.png")


def drop_low_blobs(im, y0):
    """Clears every opaque blob lying wholly below y0 (the ribbon's tails); sparkles and the bone stay."""
    a = im.getchannel("A")
    w, h = a.size
    ap = a.load()
    seen = bytearray(w * h)
    out = im.copy()
    op = out.load()
    for sy in range(h):
        for sx in range(w):
            if ap[sx, sy] > 24 and not seen[sy * w + sx]:
                stack, blob = [(sx, sy)], []
                seen[sy * w + sx] = 1
                while stack:
                    x, y = stack.pop()
                    blob.append((x, y))
                    for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                        if 0 <= nx < w and 0 <= ny < h and ap[nx, ny] > 24 and not seen[ny * w + nx]:
                            seen[ny * w + nx] = 1
                            stack.append((nx, ny))
                if min(y for _, y in blob) >= y0:
                    for x, y in blob:
                        op[x, y] = (0, 0, 0, 0)
    return out


def main():
    im = Image.open(SRC).convert("RGBA")
    w, h = im.size
    px = im.load()
    cream = lambda p: p[3] > 40 and p[0] > 200 and p[1] > 180 and p[2] > 140
    stack = [s for s in [(316, 285), (316, 300), (200, 290), (430, 290)] if cream(px[s])]
    region = set()
    while stack:
        x, y = stack.pop()
        if (x, y) in region:
            continue
        region.add((x, y))
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < w and 238 <= ny < h and (nx, ny) not in region and cream(px[nx, ny]):
                stack.append((nx, ny))
    top = {}
    for x, y in region:
        top[x] = min(top.get(x, h), y)
    mask = Image.new("L", (w, h), 0)
    mp = mask.load()
    for x, y in region:
        mp[x, y] = 255
    mask = mask.filter(ImageFilter.MaxFilter(11))
    mp = mask.load()
    out = im.copy()
    op = out.load()
    for x in range(w):
        # columns the ribbon spans: clear from its top down; outside it (the dilated outline / tails) clear the mask
        t = min([top[c] for c in range(max(0, x - 5), min(w, x + 6)) if c in top] or [h])
        if t < h and (x < 178 or x > 452):
            t -= 5  # beside the TOSS plaque the line above the cream is the ribbon's own outline
        for y in range(h):
            if mp[x, y] and y >= t:
                op[x, y] = (0, 0, 0, 0)
    out = drop_low_blobs(out, 262)
    out = out.crop(out.getchannel("A").getbbox())
    out.save(OUT, optimize=True)
    print(out.size)


if __name__ == "__main__":
    main()
