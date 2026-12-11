#!/usr/bin/env python3
"""
Popup art from the team's Google Flow project (tools/kit/flow/raw, 1K PNGs on white) → Assets/_Game/Resources/Kit/Popup.

- Backgrounds are removed by flood-filling the near-white (or panel-coloured) border region, with a soft 2 px edge.
- Headers (dog + ribbon/plaque + the static bone label) are cut from each finished popup: their titles never change.
- The panel body is rebuilt from the empty frame without its ribbon and bone: bottom band, a stretch of cream, and the
  bottom band mirrored on top — a clean 9-slice (borders in KitImporter).
- Dynamic parts (wave, stars, rewards, buttons, toggles) are drawn by the game from the isolated pieces.

Source: https://flow.google.com/project/9328aa1f-ed1e-4c5f-9ef6-443928fa1592 (download each image at 1K into raw/,
file names without the "Isolate_" prefix and hash suffix, lower case).

Run: python3 tools/kit/flow/process_flow.py   (writes tools/kit/flow/preview.png for a visual check)
"""
import colorsys
import os

from PIL import Image, ImageDraw, ImageFilter, ImageOps

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = os.path.join(HERE, "raw")
OUT = os.path.join(HERE, "..", "..", "..", "Assets", "_Game", "Resources", "Kit", "Popup")
MAGIC = (255, 0, 255)


def load(name):
    return remove_watermark(Image.open(os.path.join(RAW, name)).convert("RGBA"))


def remove_watermark(im):
    """
    M31 (user: the back button had a sparkle): Google Flow stamps a faint white 4-point sparkle ~127 px from the bottom-right
    corner of every 1K image (254 px at 2K). It landed inside the back button, the grey star, the paw marker, the purple slime,
    a treat jar and both meadow backgrounds. Measured on the plain meadow: white at ~32 % opacity inside the star, fading over
    its last ~18 %. The blend is undone exactly — base = (seen − a·255) / (1 − a) — so the art underneath keeps its detail.
    """
    w, h = im.size
    k = 2 if max(w, h) > 2000 else 1
    amap = _watermark_alpha()
    R = len(amap) // 2
    cx, cy = w - 127 * k, h - 127 * k
    if cx - R * k < 0 or cy - R * k < 0:
        return im
    out = im.copy()
    px = out.load()
    for dy in range(-R * k, R * k + 1):
        for dx in range(-R * k, R * k + 1):
            a = amap[dy // k + R][dx // k + R] if k == 1 else amap[int(dy / k) + R][int(dx / k) + R]
            if a <= 0.0:
                continue
            a = min(a, 0.6)
            c = px[cx + dx, cy + dy]
            if c[3] == 0:
                continue
            px[cx + dx, cy + dy] = tuple(max(0, min(255, round((c[i] - a * 255) / (1 - a)))) for i in range(3)) + (c[3],)
    return out


_WM = None


def _watermark_alpha():
    """The sparkle's measured opacity map (tools/kit/flow/watermark_alpha.json, 69x69 around its centre at 1K)."""
    global _WM
    if _WM is None:
        import json
        _WM = json.load(open(os.path.join(HERE, "watermark_alpha.json")))["alpha"]
    return _WM


def cut_bg(im, thresh=40, step=8, seed_test=None):
    """Transparent background: flood from every border pixel that looks like background."""
    rgb = im.convert("RGB")
    w, h = rgb.size
    seed_test = seed_test or (lambda p: min(p) >= 228)
    seeds = [(x, 0) for x in range(0, w, step)] + [(x, h - 1) for x in range(0, w, step)] + \
            [(0, y) for y in range(0, h, step)] + [(w - 1, y) for y in range(0, h, step)]
    for s in seeds:
        p = rgb.getpixel(s)
        if p != MAGIC and seed_test(p):
            ImageDraw.floodfill(rgb, s, MAGIC, thresh=thresh)
    mask = Image.new("L", (w, h), 255)
    mp, rp = mask.load(), rgb.load()
    for y in range(h):
        for x in range(w):
            if rp[x, y] == MAGIC:
                mp[x, y] = 0
    # Soft edge: a 2 px ring next to the background fades with its brightness (kills the white halo).
    ring = mask.filter(ImageFilter.MinFilter(5))
    src, rg = im.load(), ring.load()
    for y in range(h):
        for x in range(w):
            if mp[x, y] and not rg[x, y]:
                r, g, b, _ = src[x, y]
                light = min(r, g, b)
                if light > 200:
                    mp[x, y] = max(0, min(255, int((255 - light) * 255 / 55)))
    out = im.copy()
    out.putalpha(mask)
    return out


def cut_below(im, thresh=38):
    """Clears the frame wood / cream showing under a header's ribbon: flood from the bottom row's wood-like pixels.
    Ribbons (red, purple), the orange plaque and outlines are saturated or dark, so the flood stops at them."""
    woodish = lambda p: p[0] > 150 and p[0] >= p[1] >= p[2] - 10 and p[0] - p[2] < 140
    rgb = Image.new("RGB", im.size, MAGIC)
    rgb.paste(im.convert("RGB"), mask=im.getchannel("A"))
    w, h = rgb.size
    for x in range(0, w, 3):
        for y in (h - 1, h - 2):
            p = rgb.getpixel((x, y))
            if p != MAGIC and woodish(p):
                ImageDraw.floodfill(rgb, (x, y), MAGIC, thresh=thresh)
    a = im.getchannel("A").copy()
    ap, rp = a.load(), rgb.load()
    for y in range(h):
        for x in range(w):
            if rp[x, y] == MAGIC:
                ap[x, y] = 0
    out = im.copy()
    out.putalpha(a)
    return out


def footer_body(body, extra=47):
    """
    M34 (review: STAY/QUIT, RESUME/RESTART, TRY AGAIN… squeezed between the cream's rim and the popup's bottom edge): the popup body
    with a taller bottom wooden band — `extra` rows of the band's plain wood repeated — so a button row fits on the wood with a
    margin above and below. 9-slice borders in KitImporter (bottom = 176 + extra).
    """
    w, h = body.size
    # Stretch the band's plain wood (between the cream's rim and the bottom rim) instead of repeating one row:
    # a repeated row turns any knot in it into a dark bar (M34 review).
    lo, hi = h - 128, h - 20
    top = body.crop((0, 0, w, lo))
    mid = body.crop((0, lo, w, hi)).resize((w, hi - lo + extra), Image.LANCZOS)
    rest = body.crop((0, hi, w, h))
    out = Image.new("RGBA", (w, h + extra), (0, 0, 0, 0))
    out.paste(top, (0, 0))
    out.paste(mid, (0, lo))
    out.paste(rest, (0, hi + extra))
    return out


def blank_bone(header):
    """
    M32 (review: "SO CLOSE!" after reaching only wave 1): the defeat header with its bone label emptied, so the game writes a
    line that fits the wave reached. Each row of the label's middle is refilled from the bone's cream on either side of the
    letters (the letters are the dark pixels between them).
    """
    out = header.copy()
    px = out.load()
    w, h = out.size
    x0, x1, y0, y1 = int(w * 0.36), int(w * 0.635), int(h * 0.775), int(h * 0.91)
    for y in range(y0, y1):
        ca, cb = px[x0 - 1, y], px[x1, y] # the bone's cream just outside the letters, on this row
        for x in range(x0, x1):
            t = (x - x0 + 1) / (x1 - x0 + 1)
            px[x, y] = tuple(round(ca[i] + (cb[i] - ca[i]) * t) for i in range(3)) + (255,)
    return out


def trim(im, pad=4):
    box = im.getchannel("A").getbbox()
    if not box:
        return im
    l, t, r, b = box
    return im.crop((max(0, l - pad), max(0, t - pad), min(im.width, r + pad), min(im.height, b + pad)))


def trim_colour(im, pad=3, spread=45):
    """Crops to the saturated part (a button without the grey drop shadow the generator painted under it)."""
    px = im.load()
    xs, ys = [], []
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a > 128 and max(r, g, b) - min(r, g, b) > spread:
                xs.append(x)
                ys.append(y)
    box = (max(0, min(xs) - pad), max(0, min(ys) - pad), min(im.width, max(xs) + pad + 1), min(im.height, max(ys) + pad + 1))
    out = im.crop(box)
    # Whatever light, unsaturated shadow is left at the edges goes transparent.
    op = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = op[x, y]
            if a and max(r, g, b) - min(r, g, b) < 18 and min(r, g, b) > 200:
                op[x, y] = (r, g, b, 0)
    return out


def fit(im, longest):
    s = longest / max(im.size)
    return im if s >= 1 else im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)


def hue_shift(im, degrees, sat=1.0, val=1.0):
    px = im.load()
    out = im.copy()
    op = out.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            hh, ss, vv = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if ss > 0.15:  # keep highlights and white text as they are
                hh = (hh + degrees / 360.0) % 1.0
            rr, gg, bb = colorsys.hsv_to_rgb(hh, min(1, ss * sat), min(1, vv * val))
            op[x, y] = (int(rr * 255), int(gg * 255), int(bb * 255), a)
    return out


def grey(im, val=0.85):
    g = ImageOps.grayscale(im.convert("RGB")).convert("RGB")
    g = Image.eval(g, lambda v: int(v * val + 30))
    g.putalpha(im.getchannel("A"))
    return g


def save(im, name, longest):
    os.makedirs(OUT, exist_ok=True)
    im = fit(im, longest)
    im.save(os.path.join(OUT, name + ".png"))
    return im


def main():
    made = {}
    # Headers (static titles) cut from the finished popups.
    win = cut_bg(load("win_popup.png"))
    made["header-victory"] = save(trim(cut_below(win.crop((95, 135, 770, 507)))), "header-victory", 720)
    lose = cut_bg(load("lose_popup.png"))
    made["header-defeat"] = save(trim(cut_below(lose.crop((40, 78, 824, 472)))), "header-defeat", 720)
    made["header-defeat-blank"] = save(blank_bone(made["header-defeat"]), "header-defeat-blank", 720)
    sett = cut_bg(load("settings_popup.png"))
    made["header-settings"] = save(trim(cut_below(sett.crop((195, 148, 655, 394)))), "header-settings", 600)

    # Body: the empty frame's bottom band, a cream stretch, and the band mirrored on top (no ribbon, no bone).
    frame = cut_bg(load("empty_popup_panel_frame.png")).crop((226, 0, 798, 1024))
    bottom = frame.crop((0, 760, frame.width, 940))
    middle = frame.crop((0, 600, frame.width, 700))
    top = ImageOps.flip(bottom)
    body = Image.new("RGBA", (frame.width, top.height + middle.height + bottom.height), (0, 0, 0, 0))
    body.paste(top, (0, 0))
    body.paste(middle, (0, top.height))
    body.paste(bottom, (0, top.height + middle.height))
    made["body"] = save(trim(body, pad=0), "body", 600)
    made["body-footer"] = save(footer_body(made["body"]), "body-footer", 700)

    # Isolated pieces.
    def piece(src, name, longest):
        made[name] = save(trim(cut_bg(load(src))), name, longest)
        return made[name]

    green = save(trim_colour(trim(cut_bg(load("blank_ui_action_button.png")))), "button-green", 512)
    made["button-green"] = green
    print("button", green.size)
    made["button-orange"] = save(hue_shift(green, -72, 1.08, 1.02), "button-orange", 512)
    made["button-red"] = save(hue_shift(green, -95, 1.0, 1.0), "button-red", 512)
    star = piece("single_star_icon.png", "star", 256)
    made["star-empty"] = save(grey(star, 0.7), "star-empty", 256)
    toggle = piece("single_ui_toggle_switch.png", "toggle-on", 256)
    made["toggle-off"] = save(grey(ImageOps.mirror(toggle), 0.8), "toggle-off", 256)
    piece("single_close_button.png", "close", 192)
    piece("single_home_icon.png", "home", 256)
    piece("replay_icon_button.png", "replay", 256)
    piece("play_or_arrow_icon.png", "play", 192)
    piece("sound_or_speaker_icon.png", "sound", 160)
    piece("single_settings_gear_icon.png", "gear", 192)

    # Small icons from inside the popups (on tan/cream boxes): flood from the crop's own border colour.
    near = lambda p: True

    def icon(src_img, box, name, longest=160, thresh=34):
        raw = src_img.crop(box)
        made[name] = save(trim(cut_bg(raw, thresh=thresh, step=4, seed_test=near)), name, longest)

    win_raw = load("win_popup.png")
    icon(win_raw, (248, 718, 350, 792), "reward-coins")
    icon(win_raw, (385, 720, 475, 795), "reward-bone")
    icon(win_raw, (518, 718, 610, 790), "reward-trophy")
    sett_raw = load("settings_popup.png")
    icon(sett_raw, (198, 440, 250, 488), "icon-music", 96)
    icon(sett_raw, (198, 594, 252, 645), "icon-vibration", 96)
    icon(sett_raw, (198, 675, 252, 725), "icon-language", 96)

    # M10 wave preview (Flow "Option 2B" parts sheet, 1344x756): boxes padded around each part; the parts sit on white.
    sheet = load("wave_preview_parts.png")
    for name, box, longest in [
        ("wave-frame", (270, 40, 1075, 318), 800),
        ("wave-dog", (395, 318, 531, 478), 192),
        ("wave-plaque", (540, 318, 950, 492), 512),
        ("tag-preview", (345, 515, 535, 630), 256),
        ("enemy-slot", (555, 508, 790, 722), 256),
        ("tag-new", (845, 508, 995, 660), 192),
    ]:
        made[name] = save(trim(cut_bg(sheet.crop(box))), name, longest)
        print(name, made[name].size)

    # Contact sheet for a visual check.
    cells = list(made.items())
    cw, ch = 260, 240
    cols = 5
    sheet = Image.new("RGBA", (cols * cw, ((len(cells) + cols - 1) // cols) * ch), (60, 120, 60, 255))
    d = ImageDraw.Draw(sheet)
    for i, (name, im) in enumerate(cells):
        x, y = (i % cols) * cw, (i // cols) * ch
        t = fit(im, 200)
        sheet.alpha_composite(t, (x + (cw - t.width) // 2, y + 10 + (200 - t.height) // 2))
        d.text((x + 6, y + ch - 22), f"{name} {im.width}x{im.height}", fill=(255, 255, 255, 255))
    sheet.save(os.path.join(HERE, "preview.png"))
    print("wrote", len(made), "sprites to", os.path.normpath(OUT))



def split_enemy_slot():
    """
    M21 (user): the Flow slot's square backing is smaller than its ring (the ring and the count chip stick out above and
    below). Split it: enemy-ring = ring + cream disc + count chip without the square; enemy-slot-bg = a rounded tan
    square drawn here (9-sliced in KitImporter) that the game sizes to wrap the whole ring.
    """
    src = Image.open(os.path.join(OUT, "enemy-slot.png")).convert("RGBA")
    w, h = src.size
    px = src.load()
    cx, cy, rx, ry = 104.5, 78, 84, 76          # the ring's outer ellipse on the 209x192 art
    chip = (48, 134, 162, 190)                  # the count chip under it
    ring = src.copy()
    rp = ring.load()
    for y in range(h):
        for x in range(w):
            inside = ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.0
            on_chip = chip[0] <= x <= chip[2] and chip[1] <= y <= chip[3]
            if not inside and not on_chip:
                rp[x, y] = (0, 0, 0, 0)
    ring = trim(ring, pad=0)
    ring.save(os.path.join(OUT, "enemy-ring.png"))

    size, r, edge, ss = 128, 26, 4, 4         # drawn 4x then scaled down: smooth corners
    fill, border = (245, 222, 188, 255), (205, 168, 128, 255)
    big = Image.new("RGBA", (size * ss, size * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(big)
    d.rounded_rectangle((0, 0, size * ss - 1, size * ss - 1), radius=r * ss, fill=border)
    d.rounded_rectangle((edge * ss, edge * ss, (size - edge) * ss - 1, (size - edge) * ss - 1), radius=(r - edge) * ss, fill=fill)
    bg = big.resize((size, size), Image.LANCZOS)
    bg.save(os.path.join(OUT, "enemy-slot-bg.png"))
    print("enemy-ring", ring.size, "enemy-slot-bg", bg.size)




def white_key(im, light=232):
    """Also clears white enclosed by a part (the halo's middle), not only the white touching the sheet border."""
    out = im.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if a and min(r, g, b) >= light and max(r, g, b) - min(r, g, b) < 12:
                px[x, y] = (r, g, b, 0)
    return out


def largest_only(im):
    """Keeps the biggest opaque blob (drops stray sparkles that fall inside a crop box)."""
    a = im.getchannel("A")
    w, h = a.size
    px = a.load()
    seen = bytearray(w * h)
    best = []
    for y in range(h):
        for x in range(w):
            if px[x, y] > 40 and not seen[y * w + x]:
                stack, blob = [(x, y)], []
                seen[y * w + x] = 1
                while stack:
                    cx, cy = stack.pop()
                    blob.append((cx, cy))
                    for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                        if 0 <= nx < w and 0 <= ny < h and px[nx, ny] > 40 and not seen[ny * w + nx]:
                            seen[ny * w + nx] = 1
                            stack.append((nx, ny))
                if len(blob) > len(best):
                    best = blob
    keep = Image.new("L", (w, h), 0)
    kp = keep.load()
    for x, y in best:
        kp[x, y] = 255
    keep = keep.filter(ImageFilter.MaxFilter(5)) # keep the soft edge around it
    out = im.copy()
    out.putalpha(Image.composite(a, Image.new("L", (w, h), 0), keep))
    return out


def cut_step4_parts():
    """
    M22 (step 4 UI): parts from the Flow sheets made after the approved mockups (Home A, trail map, collection).
    raw/home_parts.png 1344x756, raw/map_parts.png 1344x756, raw/trail_bg.png 756x1344. Boxes come from the art's
    connected parts (printed by a component scan), padded a little.
    """
    made = {}
    home = cut_bg(load("home_parts.png"))
    for name, box, longest in [
        ("home-logo", (360, 67, 985, 391), 900), ("home-shiba", (51, 285, 380, 707), 520),
        ("btn-levels", (459, 525, 611, 683), 200), ("btn-collection", (629, 525, 782, 684), 200),
        ("btn-settings", (800, 525, 952, 684), 200), ("btn-home", (970, 525, 1122, 683), 200),
        ("btn-back", (1140, 525, 1293, 683), 200),
    ]:
        l, t, r, b = box
        part = home.crop((l - 6, t - 6, r + 6, b + 6))
        if name == "home-shiba":
            part = largest_only(part) # a sparkle of the logo fell inside the box (user: keep the whole dog, not a cut one)
        made[name] = save(trim(part), name, longest)
    parts = cut_bg(load("map_parts.png"))
    for name, box, longest in [
        ("map-plaque", (409, 40, 935, 265), 600), ("col-card", (797, 291, 1019, 524), 256),
        ("col-card-locked", (1048, 291, 1270, 524), 256), ("col-detail", (74, 298, 762, 507), 900),
        ("map-halo", (625, 539, 851, 702), 300), ("map-node", (91, 541, 303, 704), 240),
        ("map-node-locked", (358, 542, 574, 705), 240), ("map-lock", (908, 575, 987, 678), 112),
        ("map-star", (1027, 578, 1127, 676), 112), ("map-star-empty", (1152, 578, 1253, 676), 112),
    ]:
        l, t, r, b = box
        im = trim(parts.crop((l - 6, t - 6, r + 6, b + 6)))
        if name == "map-halo":
            im = white_key(im)
        made[name] = save(im, name, longest)
    bg = load("trail_bg.png").convert("RGB")
    bg.save(os.path.join(OUT, "map-trail.png"))
    for k, v in made.items():
        print(k, v.size)
    return made



def cut_step4_parts2():
    """M25 (user: "làm cho đúng mockup"): the pieces the first sheets lacked — Home background, screen frame, bottom bar,
    ribbon, wood tag, bone banner, cream pill, green back, play triangle, paw marker (raw/ui_parts2.png, raw/home_bg.png)."""
    made = {}
    sheet = cut_bg(load("ui_parts2.png"))
    for name, box, longest, key in [
        ("home-frame", (49, 49, 477, 707), 700, True), ("home-bar", (526, 60, 1286, 243), 900, False),
        ("ribbon", (533, 282, 968, 405), 600, False), ("wood-tag", (1041, 300, 1267, 393), 300, False),
        ("bone-banner", (520, 446, 929, 555), 700, False), ("btn-back-green", (1187, 460, 1274, 550), 160, False),
        ("cream-pill", (532, 606, 753, 691), 320, False), ("icon-play", (1044, 616, 1099, 679), 96, False),
        ("paw-marker", (1186, 605, 1263, 696), 120, False),
    ]:
        l, t, r, b = box
        im = trim(sheet.crop((l - 6, t - 6, r + 6, b + 6)))
        if key:
            im = white_key(im)
        made[name] = save(im, name, longest)
    load("home_bg.png").convert("RGB").save(os.path.join(OUT, "home-bg.png"))
    for k, v in made.items():
        print(k, v.size)
    return made


if __name__ == "__main__":
    main()
    split_enemy_slot()
    cut_step4_parts()
    cut_step4_parts2()


def silhouette_white(im):
    """M39: a white picture with the same alpha (an enemy's hit flash)."""
    white = Image.new("RGBA", im.size, (255, 255, 255, 255))
    white.putalpha(im.getchannel("A"))
    return white
