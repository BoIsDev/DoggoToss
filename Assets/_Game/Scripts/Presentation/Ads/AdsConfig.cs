namespace DoggoToss.Presentation
{
    /// <summary>
    /// M61: the AdMob rewarded ad unit for this platform. These are Google's public TEST units — they always fill and
    /// never pay, and tapping them cannot get the account banned. Before release paste the real units from the AdMob
    /// console here, and the real App IDs into Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset
    /// (Unity menu: Assets ▸ Google Mobile Ads ▸ Settings…).
    /// </summary>
    public static class AdsConfig
    {
        public const string AndroidRewardedTest = "ca-app-pub-3940256099942544/5224354917";
        public const string IosRewardedTest = "ca-app-pub-3940256099942544/1712485313";

#if UNITY_IOS
        public const string RewardedUnit = IosRewardedTest;
#else
        public const string RewardedUnit = AndroidRewardedTest;
#endif

        /// <summary>True while <see cref="RewardedUnit"/> is still a Google test unit.</summary>
        public static bool UsingTestUnits => RewardedUnit.StartsWith("ca-app-pub-3940256099942544/");

        /// <summary>Real ads only in a phone build; the Editor and every test keep <see cref="FakeAds"/>.</summary>
        public static bool UseAdMob =>
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
            true;
#else
            false;
#endif
    }
}
