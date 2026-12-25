# M61 — AdMob rewarded ads (test IDs)

**Why:** replace the M37 stand-in ad with real AdMob rewarded ads so the release earns from the two existing,
player-chosen placements ("coins" in the shop, "revive" on Defeat).

**Goals**
- Google Mobile Ads Unity plugin 11.8.0 (OpenUPM, `com.google.ads.mobile`) behind the existing `IAdService`.
- `AdMobAds`: one persistent object; UMP consent first, then `MobileAds.Initialize`, then keep one rewarded ad loaded;
  reload after every show and retry failed loads with backoff (2 s doubling to 64 s).
- Reward rule unchanged: `done(true)` only when the SDK granted the reward, called when the ad closes.
- Not ready (no fill, no consent, still loading) → `IsReady` false → the ad buttons hide, as with `FakeAds.NoFill`.
- Google's test App IDs and test rewarded unit IDs, gathered in `AdsConfig` (unit IDs) and
  `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset` (App IDs) — the two places to paste real IDs.

**Non-goals:** banners, interstitials (ads stay the player's choice, M37); mediation; server-side verification.

**Constraints:** the Editor and every test keep `FakeAds` (`UNITY_EDITOR` → no AdMob); only Android/iOS player builds use AdMob.

**Approaches:** (1) AdMob plugin direct — picked, the user asked for AdMob and the game has two placements.
(2) LevelPlay with AdMob as a mediated network — more fill, much more setup; later if needed. (3) Unity Ads — not what was asked.

**Left for release:** real IDs; a "Privacy options" row in Settings when UMP says it is required (EEA); iOS ATT text.
