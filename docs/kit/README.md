# Doggo Toss art kit (provenance)

- **Source:** the team's GD site, asset kit page https://zoo-shoot-game-docs.vercel.app/asset-kit.html
  (manifest v3 "Doggo Toss · Cute prototype kit", created 2026-09-21; Doggo animation `doggo-throw-loop`).
- **Owner / rights:** the Doggo Toss team's own prototype kit, pulled in at the user's request (2026-12-08).
  The kit notes say the images are generated raster art; confirm final usage rights with the art owner before release.
- **What is in the game:** a selection of 122 files (7 toys × 4 ranks, 6 enemies, Doggo 27 idle + 46 throw frames,
  14 GUI frames/icons, meadow ground), cropped to the kit's `contentBounds` (toys, enemies) and scaled to on-screen
  size by `tools/kit/import_kit.py` into `Assets/_Game/Resources/Kit/`. `manifest.json` and `hero-animation.json`
  here are the kit's own metadata, kept so the import can be repeated.
- **Not used:** source images, archived assets, `meadow-map`, play/help/control icons.
