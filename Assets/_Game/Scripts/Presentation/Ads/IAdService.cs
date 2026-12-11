using System;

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
    }

    /// <summary>The ad service the game asks (set by RunScreen).</summary>
    public static class AdService
    {
        public static IAdService Current;
        public static bool Ready => Alive && Current.IsReady && !Current.Showing;
        /// <summary>A destroyed MonoBehaviour service (scene reload) counts as none.</summary>
        static bool Alive => Current != null && !(Current is UnityEngine.Object o && o == null);
    }
}
