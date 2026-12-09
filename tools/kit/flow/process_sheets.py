#!/usr/bin/env python3
"""
M13 toy and enemy art from the team's Google Flow project (raw/toy_sheet.png, raw/enemy_sheet.png; 1K PNGs on white)
-> Assets/_Game/Resources/Kit/Items and Kit/Enemies, in the same layout as the zoo-shoot kit (tools/kit/import_kit.py).

- toy_sheet: 5 rows (rubber-chicken, kibble-bag, mud-ball, rope-knot, treat-jar) x 4 ranks; rank 1 is {id}.png,
  ranks 2-4 are {id}-star-{n}.png.
- enemy_sheet: 3 x 2 (bat, raccoon, boar / jumping fish, ice cube, purple slime); each gets a white -flash silhouette.
- Cells are found from the art itself (gaps in the alpha projection), so small spacing changes in a re-roll still cut.

Run: python3 tools/kit/flow/process_sheets.py   (writes tools/kit/flow/preview-sheets.png for a visual check)
"""
import os

from PIL import Image, ImageDraw

from process_flow import HERE, cut_bg, fit, load, trim

KIT = os.path.join(HERE, "..", "..", "..", "Assets", "_Game", "Resources", "Kit")
TOYS = ["rubber-chicken", "kibble-bag", "mud-ball", "rope-knot", "treat-jar"]
ENEMIES = [["bat", "raccoon", "boar"], ["fish", "ice-cube", "slime-purple"]]


def bands(profile, count, min_gap=2):
    """Splits a 1-D coverage profile into `count` runs of content: the widest empty gaps are the cuts."""
    gaps, start = [], None
    for i, v in enumerate(profile + [0]):
        if v == 0 and start is None:
            start = i
        elif v and start is not None:
            gaps.append((i - start, start, i))
            start = None
    inner = [g for g in gaps if g[1] > 0 and g[2] < len(profile) and g[0] >= min_gap]
    cuts = sorted(sorted(inner, reverse=True)[:count - 1], key=lambda g: g[1])
    if len(cuts) != count - 1:
        raise SystemExit(f"expected {count} bands, found {len(cuts) + 1}")
    edges = [0] + [(a + b) // 2 for _, a, b in cuts] + [len(profile)]
    return list(zip(edges, edges[1:]))


def cells(sheet, rows, cols):
    a = sheet.getchannel("A").point(lambda v: 255 if v > 24 else 0)
    w, h = a.size
    px = a.load()
    row_prof = [sum(1 for x in range(0, w, 2) if px[x, y]) for y in range(h)]
    out = []
    for top, bottom in bands(row_prof, rows):
        col_prof = [sum(1 for y in range(top, bottom, 2) if px[x, y]) for x in range(w)]
        out.append([(left, top, right, bottom) for left, right in bands(col_prof, cols)])
    return out


def silhouette(im):
    white = Image.new("RGBA", im.size, (255, 255, 255, 255))
    white.putalpha(im.getchannel("A"))
    return white


def write(im, folder, name):
    path = os.path.join(KIT, folder, name + ".png")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    im.save(path, optimize=True)


def main():
    made = []
    toys = cut_bg(load("toy_sheet.png"))
    for r, row in enumerate(cells(toys, len(TOYS), 4)):
        for c, box in enumerate(row):
            name = TOYS[r] if c == 0 else f"{TOYS[r]}-star-{c + 1}"
            im = fit(trim(toys.crop(box), pad=2), 448)
            write(im, "Items", name)
            made.append((name, im))
    foes = cut_bg(load("enemy_sheet.png"))
    for r, row in enumerate(cells(foes, 2, 3)):
        for c, box in enumerate(row):
            name = ENEMIES[r][c]
            im = fit(trim(foes.crop(box), pad=2), 256)
            write(im, "Enemies", name)
            write(silhouette(im), "Enemies", name + "-flash")
            made.append((name, im))

    cw, ch, cols = 200, 190, 6
    sheet = Image.new("RGBA", (cols * cw, ((len(made) + cols - 1) // cols) * ch), (60, 120, 60, 255))
    d = ImageDraw.Draw(sheet)
    for i, (name, im) in enumerate(made):
        x, y = (i % cols) * cw, (i // cols) * ch
        t = fit(im, 160)
        sheet.alpha_composite(t, (x + (cw - t.width) // 2, y + 4 + (160 - t.height) // 2))
        d.text((x + 4, y + ch - 18), f"{name} {im.width}x{im.height}", fill=(255, 255, 255, 255))
    sheet.save(os.path.join(HERE, "preview-sheets.png"))
    print("wrote", len(made), "sprites")


if __name__ == "__main__":
    main()
