# M27 ledger — check the UI on many devices (user: "UI có responsive k? … kiểm tra đi")
DeviceGallery (Explicit): 8 shapes × 8 screens (Home, map, collection, wave popup, prepare, battle, pause, victory) with simulated
notch / home-indicator insets (SafeAreaFitter.SimulatedInsets): iPhone SE 750x1334, small 720x1280, Android 1080x2340,
iPhone 15 1179x2556 (island + indicator), fold cover 904x2316, fold open 1812x2176, tablet 1600x2560, iPad 1536x2048.
Shots: docs/superpowers/evidence/m27/<device>/, summary all-devices-prepare-victory.png.
Found and fixed:
- bag stats overlapped on wide screens (fold open, iPad): icons scale with the slot, values shrink to fit;
- popup dims stopped at the safe area — bright bands at the island / home indicator: DimBleed strips copy the dim outside it
  (result, settings/pause, wave popup);
- "SUPPLIES" wrapped on narrow plaques: panel labels shrink to one line.
Tests: DeviceLayoutTests (stats + labels fit on the wide test window — RED seen; dims cover the notch bands).
OK as is: Home, map, collection, popups and HUD on all 8; on the open fold the bag is smaller (height-bound portrait layout).
Suites: EditMode 436/436, PlayMode see merge.

## M28 — user: "cái nút battle có đúng k??"
BATTLE was the old kit button with an orange ▶ after the word; every other main button is the Flow green pill with a white ▶
in front (Home PLAY, map PLAY). Now: ResultPanel.PillButton("button-green") + icon-play, "▶ BATTLE" centred as one group on
the pill's face; the breathing glow still uses the button's sprite. Tests: DockTests (white ▶ before the word), KitArtPlayTests
(Flow pill). Device shots re-captured (m27/*/05-prepare.png).
