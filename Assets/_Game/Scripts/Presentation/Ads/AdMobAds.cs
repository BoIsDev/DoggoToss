using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M61: real rewarded ads through AdMob, behind <see cref="IAdService"/>. One object for the whole app: it asks for
    /// consent (UMP, shown only where the law needs it), starts the SDK, and keeps one rewarded ad loaded — reloading
    /// after every show and retrying a failed load after 2, 4, 8 … 64 s. Not loaded yet = <see cref="IsReady"/> false,
    /// so the ad buttons hide just as with <see cref="FakeAds.NoFill"/>. The reward is handed over as the ad closes.
    /// </summary>
    public sealed class AdMobAds : MonoBehaviour, IAdService
    {
        const float FirstRetry = 2f, MaxRetry = 64f;

        static AdMobAds _instance;

        RewardedAd _ad;
        bool _started, _loading, _earned;
        float _retry = FirstRetry, _retryAt = -1f;
        Action<bool> _done;

        public bool IsReady => _ad != null && _ad.CanShowAd();
        public bool Showing { get; private set; }
        public string Placement { get; private set; }

        /// <summary>The one AdMob service (created on first call, kept across scene reloads).</summary>
        public static AdMobAds Instance
        {
            get
            {
                if (_instance != null) return _instance;
                var go = new GameObject("AdMob");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<AdMobAds>();
                _instance.Begin();
                return _instance;
            }
        }

        void Begin()
        {
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            MobileAds.SetiOSAppPauseOnBackground(true);
            ConsentInformation.Update(new ConsentRequestParameters(), updateError =>
            {
                if (updateError != null) { Debug.LogWarning("UMP update: " + updateError.Message); StartSdk(); return; }
                ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                {
                    if (formError != null) Debug.LogWarning("UMP form: " + formError.Message);
                    StartSdk();
                });
            });
        }

        void StartSdk()
        {
            if (_started || !ConsentInformation.CanRequestAds()) return; // no consent: no ads, the buttons stay hidden
            _started = true;
            MobileAds.Initialize(_ => Load());
        }

        void Load()
        {
            if (_loading || IsReady) return;
            _loading = true;
            _retryAt = -1f;
            RewardedAd.Load(AdsConfig.RewardedUnit, new AdRequest(), (ad, error) =>
            {
                _loading = false;
                if (error != null || ad == null)
                {
                    Debug.LogWarning("Rewarded load failed: " + error?.GetMessage());
                    _retryAt = Time.unscaledTime + _retry;
                    _retry = Mathf.Min(_retry * 2f, MaxRetry);
                    return;
                }
                _retry = FirstRetry;
                _ad = ad;
                _ad.OnAdFullScreenContentClosed += () => End();
                _ad.OnAdFullScreenContentFailed += e => { Debug.LogWarning("Rewarded show failed: " + e?.GetMessage()); _earned = false; End(); };
            });
        }

        public void ShowRewarded(string placement, Action<bool> done)
        {
            if (!IsReady || Showing) { done?.Invoke(false); return; }
            Placement = placement;
            _done = done;
            _earned = false;
            Showing = true;
            _ad.Show(_ => _earned = true);
        }

        void End()
        {
            if (!Showing) return;
            Showing = false;
            _ad?.Destroy();
            _ad = null;
            var d = _done;
            _done = null;
            d?.Invoke(_earned); // the reward is applied as the ad closes — never lost
            Load();
        }

        void Update()
        {
            if (_retryAt >= 0f && Time.unscaledTime >= _retryAt) Load();
        }
    }
}
