using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M61: real rewarded ads through AdMob, behind <see cref="IAdService"/>. One object for the whole app: it asks for
    /// consent (UMP, shown only where the law needs it), starts the SDK, and keeps one rewarded ad loaded. Not loaded yet =
    /// <see cref="IsReady"/> false, so the ad buttons hide just as with <see cref="FakeAds.NoFill"/>. The reward is handed
    /// over as the ad closes.
    /// M63: callbacks only set flags and <see cref="Update"/> does the work. Launched offline, consent is asked for once the
    /// phone is online; an ad older than an hour is replaced; failed loads wait 2 s … 5 min; ads are rated G.
    /// </summary>
    public sealed class AdMobAds : MonoBehaviour, IAdService
    {
        enum Step { AskConsent, Asking, FormDue, FormOpen, Settle, Running }

        static AdMobAds _instance;

        /// <summary>False during a battle: the consent form must not cover a running fight.</summary>
        public static Func<bool> CanInterrupt;

        volatile Step _step = Step.AskConsent;
        volatile bool _sdkUp, _stale;
        RewardedAd _ad;
        DateTime _loadedAt;
        bool _loading, _online, _consentKnown;
        float _nextTry;
        readonly AdRetry _retry = new AdRetry();
        readonly AdOutcome _outcome = new AdOutcome();
        Action<bool> _done;

        public bool IsReady => _ad != null && !_stale && !AdAge.Expired(_loadedAt, DateTime.UtcNow) && _ad.CanShowAd();
        public bool Showing { get; private set; }
        public string Placement { get; private set; }

        public bool PrivacyOptionsRequired =>
            _consentKnown && ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        /// <summary>The one AdMob service (created on first call, kept across scene reloads).</summary>
        public static AdMobAds Instance
        {
            get
            {
                if (_instance != null) return _instance;
                var go = new GameObject("AdMob");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<AdMobAds>();
                MobileAds.RaiseAdEventsOnUnityMainThread = true;
                MobileAds.SetiOSAppPauseOnBackground(true);
                return _instance;
            }
        }

        public void ShowPrivacyOptions()
        {
            ConsentForm.ShowPrivacyOptionsForm(error =>
            {
                if (error != null) Debug.LogWarning("UMP options: " + error.Message);
                _stale = true; // the loaded ad was asked for under the old choice
            });
        }

        public void ShowRewarded(string placement, Action<bool> done)
        {
            if (!IsReady || Showing) { done?.Invoke(false); return; }
            Placement = placement;
            _done = done;
            _outcome.Begin();
            Showing = true;
            _ad.Show(_ => _outcome.Earned());
        }

        void Update()
        {
            if (Showing)
            {
                if (_outcome.Over(Time.unscaledDeltaTime, out bool rewarded)) End(rewarded);
                return;
            }
            bool online = Application.internetReachability != NetworkReachability.NotReachable;
            if (online && !_online) { _retry.Reset(); _nextTry = 0f; } // back online: try at once
            _online = online;
            if (_step == Step.Running) KeepLoaded();
            else Consent();
        }

        void Consent()
        {
            switch (_step)
            {
                case Step.AskConsent:
                    if (!_online || Time.unscaledTime < _nextTry) return;
                    _step = Step.Asking;
                    ConsentInformation.Update(new ConsentRequestParameters(), error =>
                    {
                        if (error != null) Debug.LogWarning("UMP update: " + error.Message);
                        _step = error == null ? Step.FormDue : Step.Settle;
                    });
                    return;
                case Step.FormDue:
                    _consentKnown = true;
                    if (CanInterrupt != null && !CanInterrupt()) return;
                    _step = Step.FormOpen;
                    ConsentForm.LoadAndShowConsentFormIfRequired(error =>
                    {
                        if (error != null) Debug.LogWarning("UMP form: " + error.Message);
                        _step = Step.Settle;
                    });
                    return;
                case Step.Settle:
                    if (!ConsentInformation.CanRequestAds()) // no consent: no ads, the buttons stay hidden
                    {
                        _nextTry = Time.unscaledTime + _retry.Next();
                        _step = Step.AskConsent;
                        return;
                    }
                    _retry.Reset();
                    _step = Step.Running;
                    // A cartoon game children may pick up: only ads fit for everyone.
                    MobileAds.SetRequestConfiguration(new RequestConfiguration { MaxAdContentRating = MaxAdContentRating.G });
                    MobileAds.Initialize(_ => _sdkUp = true);
                    return;
            }
        }

        void KeepLoaded()
        {
            if (_ad != null && (_stale || AdAge.Expired(_loadedAt, DateTime.UtcNow))) Drop();
            if (_ad != null || _loading || !_sdkUp || !_online || Time.unscaledTime < _nextTry) return;
            _stale = false;
            if (!ConsentInformation.CanRequestAds()) { _nextTry = Time.unscaledTime + _retry.Next(); return; }
            _loading = true;
            RewardedAd.Load(AdsConfig.RewardedUnit, new AdRequest(), (ad, error) =>
            {
                _loading = false;
                if (error != null || ad == null)
                {
                    Debug.LogWarning("Rewarded load failed: " + error?.GetMessage());
                    _nextTry = Time.unscaledTime + _retry.Next();
                    return;
                }
                _retry.Reset();
                _ad = ad;
                _loadedAt = DateTime.UtcNow;
                ad.OnAdFullScreenContentClosed += () => _outcome.Closed();
                ad.OnAdFullScreenContentFailed += e => { Debug.LogWarning("Rewarded show failed: " + e?.GetMessage()); _outcome.Failed(); };
            });
        }

        void Drop()
        {
            _ad?.Destroy();
            _ad = null;
        }

        void End(bool rewarded)
        {
            Showing = false;
            Drop();
            var d = _done;
            _done = null;
            d?.Invoke(rewarded); // the reward is applied as the ad closes — never lost
        }
    }
}
