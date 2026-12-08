#!/usr/bin/env python3
"""Fetch the chosen Doggo Toss kit art and scale it to in-game sizes.

Usage: tools/kit/import_kit.py [--raw DIR]   (needs Pillow)
Reads docs/kit/manifest.json + docs/kit/hero-animation.json (the kit's own metadata), downloads each chosen
PNG once into the raw cache (default ~/.cache/doggo-kit), and writes resized copies under
Assets/_Game/Resources/Kit/. Re-running gives the same files.
"""
import argparse, json, os, sys, urllib.request
from PIL import Image

BASE = "https://zoo-shoot-game-docs.vercel.app/"
OUT = "Assets/_Game/Resources/Kit"
SKIP = set()  # M4d: the demo layout uses the meadow map and the play/help/control icons too
# longest side in px, per group: sized to how big each thing is drawn on a 1080x1920 screen
MAX = {"Items": 512, "Enemies": 256, "Gui": 512, "Map": 512, "Doggo": 224}
GROUP = {"items": "Items", "enemies": "Enemies", "hero": "Doggo", "gui": "Gui", "map": "Map"}


def fetch(rel, raw):
    path = os.path.join(raw, rel)
    if not os.path.exists(path):
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with urllib.request.urlopen(BASE + rel) as r, open(path, "wb") as f:
            f.write(r.read())
    return path


def scale(src, dst, longest, crop=None):
    im = Image.open(src).convert("RGBA")
    if crop:  # the kit's contentBounds: drop the empty margin so the art's shape matches the footprint
        im = im.crop((crop["x"], crop["y"], crop["x"] + crop["width"], crop["y"] + crop["height"]))
    k = min(1.0, longest / max(im.size))
    if k < 1.0:
        im = im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    im.save(dst, optimize=True)


def silhouette(src, dst):
    """White copy with the same alpha: the enemy hit flash, made here so no texture needs a CPU copy at runtime."""
    im = Image.open(src).convert("RGBA")
    white = Image.new("RGBA", im.size, (255, 255, 255, 255))
    white.putalpha(im.getchannel("A"))
    white.save(dst, optimize=True)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--raw", default=os.path.expanduser("~/.cache/doggo-kit"))
    a = ap.parse_args()
    m = json.load(open("docs/kit/manifest.json"))
    h = json.load(open("docs/kit/hero-animation.json"))
    jobs = []
    for asset in m["assets"]:
        if asset["id"] in SKIP or asset["category"] == "hero":
            continue  # the hero still is replaced by the animation frames
        g = GROUP[asset["category"]]
        longest = 1448 if asset["id"] == "map-assets-meadow-map" else MAX[g]  # full-screen backdrop keeps its detail
        crop = asset.get("contentBounds") if g in ("Items", "Enemies") else None
        jobs.append((asset["file"], f"{g}/{os.path.basename(asset['file'])}", longest, crop))
    for clip, c in h["clips"].items():
        seen = set()
        for fr in c["frames"]:
            if fr["sourceFrame"] in seen:
                continue  # idle plays 0..26..1: keep each picture once
            seen.add(fr["sourceFrame"])
            jobs.append((fr["file"], f"Doggo/{os.path.basename(fr['file'])}", MAX["Doggo"], None))
    for rel, out, longest, crop in jobs:
        dst = os.path.join(OUT, out)
        scale(fetch(rel, a.raw), dst, longest, crop)
        if out.startswith("Enemies/"):
            silhouette(dst, dst[:-4] + "-flash.png")
    print(f"{len(jobs)} files -> {OUT}")


if __name__ == "__main__":
    sys.exit(main())
