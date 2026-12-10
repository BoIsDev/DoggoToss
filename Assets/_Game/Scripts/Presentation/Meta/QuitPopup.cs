using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>M29: "QUIT GAME?" — Android back on Home asks before closing the app (STAY / QUIT), in the popups' wood style.</summary>
    public sealed class QuitPopup : MonoBehaviour
    {
        static readonly Color Ink = new Color32(0x5A, 0x34, 0x18, 0xFF);
        RectTransform _panel;
        Image _body, _plaque;
        Text _title, _line;
        float _w, _h;

        public Button StayButton { get; private set; }
        public Button QuitButton { get; private set; }
        public bool IsShown => gameObject.activeSelf;

        public static QuitPopup Create(Transform parent)
        {
            var dim = UiFactory.Image("Quit", parent, new Color(0f, 0f, 0f, 0.55f), raycast: true);
            UiFactory.Stretch(dim.rectTransform);
            DimBleed.Add(dim);
            var q = dim.gameObject.AddComponent<QuitPopup>();
            q._panel = UiFactory.Rect("Panel", dim.transform);
            q._body = UiFactory.Image("Body", q._panel, ItemPalette.Background, raycast: true);
            var bs = KitArt.Popup("body");
            if (bs != null) UiSkin.Sliced(q._body, bs, 110f);
            q._plaque = UiFactory.Image("Plaque", q._panel, Color.white);
            q._plaque.sprite = KitArt.Popup("map-plaque");
            q._plaque.preserveAspect = true;
            q._plaque.enabled = q._plaque.sprite != null;
            q._title = UiFactory.Text("Title", q._plaque.transform, "QUIT GAME?", 48, TextAnchor.MiddleCenter, Color.white);
            q._title.fontStyle = FontStyle.Bold;
            var o = q._title.gameObject.AddComponent<Outline>();
            o.effectColor = Ink;
            o.effectDistance = new Vector2(3f, -3f);
            q._line = UiFactory.Text("Line", q._panel, "Your run is saved. Come back soon!", 32, TextAnchor.MiddleCenter, Ink);
            q._line.fontStyle = FontStyle.Bold;
            q._line.horizontalOverflow = HorizontalWrapMode.Wrap;
            q.StayButton = ResultPanel.PillButton(q._panel, "Stay", "STAY", "button-green", q.Hide, out _);
            q.QuitButton = ResultPanel.PillButton(q._panel, "Quit", "QUIT", "button-red", Quit, out _);
            dim.gameObject.SetActive(false);
            return q;
        }

        static void Quit()
        {
#if UNITY_EDITOR
            Debug.Log("QUIT pressed (the editor keeps running)");
#else
            Application.Quit();
#endif
        }

        public void Layout(float width, float height)
        {
            _w = width; _h = height;
            // M32 (review): the body hugs line + buttons (an empty wood strip showed under them).
            float w = Mathf.Min(width - 2 * LayoutMath.Margin, 680f), bh = 360f, ph = 150f, lift = ph * 0.55f;
            UiFactory.Place(_panel, (width - w) / 2f, (height - bh - lift) / 2f, w, bh + lift);
            UiFactory.Place(_body.rectTransform, 0f, lift, w, bh);
            float pw = ph * 534f / 233f;
            UiFactory.Place(_plaque.rectTransform, (w - pw) / 2f, 0f, pw, ph);
            WavePreviewPanel.OnPlank(_title.rectTransform, ph);
            UiFactory.Place(_line.rectTransform, 70f, lift + 80f, w - 140f, 90f);
            float bw = (w - 3 * 50f) / 2f, by = lift + bh - 70f - 100f;
            UiFactory.Place((RectTransform)StayButton.transform, 50f, by, bw, 100f);
            UiFactory.Place((RectTransform)QuitButton.transform, 100f + bw, by, bw, 100f);
        }

        public void Show()
        {
            if (_w > 0f) Layout(_w, _h);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
