using System;
using DoggoToss.Core;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M37 (step 6): rewarded ads only, always the player's choice. <see cref="FakeAds"/> stands in until release, when the
    /// real SDK (AdMob / LevelPlay) implements this. <c>done(true)</c> only after the ad was watched to the end.
    /// </summary>
    public interface IAdService
    {
        bool IsReady { get; }
        bool Showing { get; }
        void ShowRewarded(string placement, Action<bool> done);
        /// <summary>M63: the law here gives the player a way back to their ad choices (EEA, UK …): Settings shows the row.</summary>
        bool PrivacyOptionsRequired { get; }
        void ShowPrivacyOptions();
    }

    /// <summary>The ad service the game asks (set by RunScreen).</summary>
    public static class AdService
    {
        public static IAdService Current;
        /// <summary>M64: whom ads are for (from the settings). Unknown: none are offered, and AdMob does not even start.</summary>
        public static AgeGroup Audience;
        public static bool Ready => Audience != AgeGroup.Unknown && Alive && Current.IsReady && !Current.Showing;
        public static bool PrivacyOptionsRequired => Alive && Current.PrivacyOptionsRequired;
        /// <summary>An ad is on screen (the buttons behind it keep their look).</summary>
        public static bool Showing => Alive && Current.Showing;
        /// <summary>A destroyed MonoBehaviour service (scene reload) counts as none.</summary>
        static bool Alive => Current != null && !(Current is UnityEngine.Object o && o == null);
    }
}
