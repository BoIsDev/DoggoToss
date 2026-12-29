using System;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M37: a stand-in rewarded ad — a dim, an "AD" card and a 2 s bar. Watched to the end: rewarded. Closed with X
    /// before that: nothing. <see cref="NoFill"/> plays "no ad available" (the buttons hide).
    /// </summary>
    public sealed class FakeAds : MonoBehaviour, IAdService
    {
        public const float Seconds = 2f;
        public static bool NoFill;
        /// <summary>M63: plays a country where the ad choices must stay reachable.</summary>
        public static bool PrivacyRequired;
        public bool PrivacyOptionsRequired => PrivacyRequired;
        public int PrivacyOpened { get; private set; }
        public void ShowPrivacyOptions() => PrivacyOpened++;

        Image _bar;
        RectTransform _card;
        Action<bool> _done;
        float _t;

        public bool IsReady => !NoFill;
        public bool Showing => gameObject.activeSelf;
        public Button CloseButton { get; private set; }
        public string Placement { get; private set; }

        public static FakeAds Create(Transform parent)
        {
            var dim = UiFactory.Image("Ad", parent, new Color(0f, 0f, 0f, 0.85f), raycast: true);
            UiFactory.Stretch(dim.rectTransform);
            DimBleed.Add(dim);
            var a = dim.gameObject.AddComponent<FakeAds>();
            a._card = UiFactory.Rect("Card", dim.transform);
            var bg = UiFactory.Image("Bg", a._card, new Color32(0x2B, 0x2B, 0x33, 0xFF));
            UiFactory.Stretch(bg.rectTransform);
            var title = UiFactory.Text("Title", a._card, "AD", 96, TextAnchor.MiddleCenter, Color.white);
            title.fontStyle = FontStyle.Bold;
            UiFactory.Place(title.rectTransform, 0f, 60f, 600f, 140f);
            var line = UiFactory.Text("Line", a._card, "Your reward is on its way…", 34, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.8f));
            UiFactory.Place(line.rectTransform, 0f, 210f, 600f, 60f);
            var track = UiFactory.Image("Track", a._card, new Color(1f, 1f, 1f, 0.15f));
            UiFactory.Place(track.rectTransform, 60f, 320f, 480f, 16f);
            a._bar = UiFactory.Image("Bar", track.transform, new Color32(0x7C, 0xE8, 0x6A, 0xFF));
            a._bar.rectTransform.anchorMin = Vector2.zero;
            a._bar.rectTransform.anchorMax = new Vector2(0f, 1f);
            a._bar.rectTransform.offsetMin = a._bar.rectTransform.offsetMax = Vector2.zero;
            a.CloseButton = UiFactory.Button("Close", a._card, "X", new Color(1f, 1f, 1f, 0.2f), a.CloseEarly, out var x);
            x.color = Color.white;
            UiFactory.Place((RectTransform)a.CloseButton.transform, 520f, 16f, 64f, 64f);
            dim.gameObject.SetActive(false);
            return a;
        }

        public void Layout(float width, float height)
        {
            UiFactory.Place(_card, (width - 600f) / 2f, (height - 400f) / 2f, 600f, 400f);
        }

        public void ShowRewarded(string placement, Action<bool> done)
        {
            if (!IsReady || Showing) { done?.Invoke(false); return; }
            Placement = placement;
            _done = done;
            _t = 0f;
            SetBar(0f);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        void CloseEarly() => End(false);

        void End(bool watched)
        {
            if (!Showing) return;
            gameObject.SetActive(false);
            var d = _done;
            _done = null;
            d?.Invoke(watched); // the reward is applied as the ad closes — never lost
        }

        void SetBar(float k) => _bar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(k), 1f);

        void Update()
        {
            if (transform.GetSiblingIndex() != transform.parent.childCount - 1) transform.SetAsLastSibling(); // nothing opens over the ad
            _t += Time.unscaledDeltaTime;
            SetBar(_t / Seconds);
            if (_t >= Seconds) End(true);
        }
    }
}
