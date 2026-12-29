using System;
using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M64: asks the birth year once, over Home at the first launch. Google Play wants this question neutral when children
    /// and adults both play: nothing is filled in, and nothing says which age gives what. It cannot be skipped or answered
    /// again. An own keypad (no phone keyboard over the popup).
    /// </summary>
    public sealed class AgePopup : MonoBehaviour
    {
        static readonly Color Ink = new Color32(0x5A, 0x34, 0x18, 0xFF);
        static readonly Color Warn = new Color32(0xB0, 0x22, 0x18, 0xFF);
        const int Digits = 4;
        const float LineH = 84f, BoxW = 104f, BoxH = 116f, KeyW = 160f, KeyH = 92f, Gap = 16f, Block = 28f;
        const string Question = "What year were you born?";

        RectTransform _panel;
        Image _body, _plaque;
        Text _title, _line;
        readonly Image[] _boxes = new Image[Digits];
        readonly Text[] _digits = new Text[Digits];
        readonly Button[] _keys = new Button[10];
        string _typed = "";
        float _w, _h;
        Action<AgeGroup> _answered;

        /// <summary>Tests: the current year.</summary>
        public static Func<int> NowYear = () => DateTime.Now.Year;

        public Button OkButton { get; private set; }
        public Button DeleteButton { get; private set; }
        public Button Key(int digit) => _keys[digit];
        public bool IsShown => gameObject.activeSelf;
        public string Typed => _typed;
        public string Line => _line.text;
        public float PanelScale => _panel.localScale.x;

        public static AgePopup Create(Transform parent)
        {
            var dim = UiFactory.Image("AgePopup", parent, new Color(0f, 0f, 0f, 0.55f), raycast: true);
            UiFactory.Stretch(dim.rectTransform);
            DimBleed.Add(dim);
            var a = dim.gameObject.AddComponent<AgePopup>();
            a._panel = UiFactory.Rect("Panel", dim.transform);
            a._body = UiFactory.Image("Body", a._panel, ItemPalette.Background, raycast: true);
            PopupFrame.Skin(a._body);
            a._plaque = UiFactory.Image("Plaque", a._panel, Color.white);
            a._plaque.sprite = KitArt.Popup("map-plaque");
            a._plaque.preserveAspect = true;
            a._plaque.enabled = a._plaque.sprite != null;
            a._title = UiFactory.Text("Title", a._plaque.transform, "HELLO!", 48, TextAnchor.MiddleCenter, Color.white);
            a._title.fontStyle = FontStyle.Bold;
            var o = a._title.gameObject.AddComponent<Outline>();
            o.effectColor = Ink;
            o.effectDistance = new Vector2(3f, -3f);
            a._line = UiFactory.Text("Line", a._panel, Question, 36, TextAnchor.MiddleCenter, Ink);
            a._line.fontStyle = FontStyle.Bold;
            for (int i = 0; i < Digits; i++)
            {
                a._boxes[i] = UiFactory.Image("Box" + i, a._panel, Color.white);
                var tile = KitArt.Popup("enemy-slot-bg");
                if (tile != null) UiSkin.Sliced(a._boxes[i], tile, 26f);
                a._digits[i] = UiFactory.Text("Digit", a._boxes[i].transform, "", 60, TextAnchor.MiddleCenter, Ink);
                a._digits[i].fontStyle = FontStyle.Bold;
                UiFactory.Stretch(a._digits[i].rectTransform);
            }
            for (int d = 0; d < 10; d++)
            {
                int digit = d;
                a._keys[d] = ResultPanel.PillButton(a._panel, "Key" + d, d.ToString(), "button-orange", () => a.Type(digit), out _);
            }
            a.DeleteButton = ResultPanel.PillButton(a._panel, "Delete", "DEL", "button-red", a.Delete, out _);
            a.OkButton = ResultPanel.PillButton(a._panel, "Ok", "OK", "button-green", a.Ok, out _);
            dim.gameObject.SetActive(false);
            return a;
        }

        public void Layout(float width, float height)
        {
            _w = width; _h = height;
            const float ph = 150f, lift = ph * 0.55f;
            float w = Mathf.Min(width - 2 * LayoutMath.Margin, 680f);
            float keys = 4 * KeyH + 3 * Gap;
            float bh = PopupFrame.BodyHeight(LineH + BoxH + Block + keys + Block), total = bh + lift;
            float scale = Mathf.Min(1f, (height - 2 * LayoutMath.Margin) / total); // short screens: the whole popup fits
            _panel.localScale = new Vector3(scale, scale, 1f);
            UiFactory.Place(_panel, (width - w * scale) / 2f, (height - total * scale) / 2f, w, total);
            UiFactory.Place(_body.rectTransform, 0f, lift, w, bh);
            float pw = ph * 534f / 233f;
            UiFactory.Place(_plaque.rectTransform, (w - pw) / 2f, 0f, pw, ph);
            WavePreviewPanel.OnPlank(_title.rectTransform, ph);
            float y = lift + PopupFrame.Top;
            UiFactory.Place(_line.rectTransform, 60f, y, w - 120f, LineH);
            y += LineH;
            float x = (w - Digits * BoxW - (Digits - 1) * Gap) / 2f;
            for (int i = 0; i < Digits; i++) UiFactory.Place(_boxes[i].rectTransform, x + i * (BoxW + Gap), y, BoxW, BoxH);
            y += BoxH + Block;
            x = (w - 3 * KeyW - 2 * Gap) / 2f;
            for (int d = 1; d <= 9; d++)
                UiFactory.Place((RectTransform)_keys[d].transform, x + (d - 1) % 3 * (KeyW + Gap), y + (d - 1) / 3 * (KeyH + Gap), KeyW, KeyH);
            float last = y + 3 * (KeyH + Gap);
            UiFactory.Place((RectTransform)_keys[0].transform, x + KeyW + Gap, last, KeyW, KeyH);
            UiFactory.Place((RectTransform)DeleteButton.transform, x + 2 * (KeyW + Gap), last, KeyW, KeyH);
            UiFactory.Place((RectTransform)OkButton.transform, (w - 300f) / 2f, PopupFrame.ButtonY(lift, bh), 300f, PopupFrame.ButtonH);
        }

        public void Show(Action<AgeGroup> answered)
        {
            _answered = answered;
            _typed = "";
            Render();
            if (_w > 0f) Layout(_w, _h);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            PopIn.Play(_panel, GetComponent<Image>(), 0.55f);
        }

        void Type(int digit)
        {
            if (_typed.Length >= Digits) return;
            _typed += digit;
            Render();
        }

        void Delete()
        {
            if (_typed.Length > 0) _typed = _typed.Substring(0, _typed.Length - 1);
            Render();
        }

        void Ok()
        {
            if (!IsShown || _typed.Length < Digits) return;
            var group = AgeRules.GroupOf(int.Parse(_typed), NowYear());
            if (group == AgeGroup.Unknown) // a year nobody was born in: says so, never which years are fine
            {
                _typed = "";
                Render();
                _line.text = "Please check the year.";
                _line.color = Warn;
                return;
            }
            PopOut.Play((RectTransform)transform, _panel, 0.55f);
            gameObject.SetActive(false);
            var a = _answered;
            _answered = null;
            a?.Invoke(group);
        }

        void Render()
        {
            _line.text = Question;
            _line.color = Ink;
            for (int i = 0; i < Digits; i++) _digits[i].text = i < _typed.Length ? _typed[i].ToString() : "";
            OkButton.interactable = _typed.Length == Digits;
        }
    }
}
