using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>Victory / Defeat overlay with Play again (GD 2: results only offer replay).</summary>
    public sealed class ResultPanel : MonoBehaviour
    {
        Text _title;
        RectTransform _box;
        public Button PlayAgain { get; private set; }
        public string Title => _title.text;
        public FontStyle TitleStyle => _title.fontStyle;

        public static ResultPanel Create(Transform parent, UnityEngine.Events.UnityAction onPlayAgain)
        {
            var dim = UiFactory.Image("Result", parent, new Color(0f, 0f, 0f, 0.45f), raycast: true);
            UiFactory.Stretch((RectTransform)dim.transform);
            var panel = dim.gameObject.AddComponent<ResultPanel>();
            var box = UiFactory.Image("Box", dim.transform, ItemPalette.Background);
            panel._box = (RectTransform)box.transform;
            UiSkin.Panel(box, 30f);
            panel._title = UiFactory.Text("Title", box.transform, "", 64, TextAnchor.MiddleCenter, ItemPalette.Ink);
            panel._title.fontStyle = FontStyle.Bold; // a headline, not body text (Mac playtest at e0b02bc)
            var outline = panel._title.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.97f, 0.9f, 1f);
            outline.effectDistance = new Vector2(3f, -3f);
            // Play again lives on the panel root so it stays when "View bag" hides the box (GD 9.2).
            panel.PlayAgain = UiFactory.Button("PlayAgain", dim.transform, "Play again", ItemPalette.Valid, onPlayAgain, out panel._playLabel);
            UiSkin.Primary(panel.PlayAgain);
            panel.ViewBag = UiFactory.Button("ViewBag", box.transform, "View bag", ItemPalette.Panel, panel.ShowBag, out _);
            UiSkin.Plaque(panel.ViewBag);
            panel._dim = dim;
            panel._confetti = Confetti.Create(dim.transform); // over the box: celebration (M7 A10)
            // ...but under the HUD band, so HP/wave/coins stay readable (Mac playtest).
            var crt = (RectTransform)panel._confetti.transform;
            crt.offsetMax = new Vector2(0f, -LayoutMath.HudHeight);
            panel._confetti.gameObject.AddComponent<RectMask2D>();
            dim.gameObject.SetActive(false);
            return panel;
        }

        public Button ViewBag { get; private set; }
        Text _playLabel;
        /// <summary>GD 2: "Play again" after Victory, "Try again" after Defeat.</summary>
        public string PlayAgainLabel => _playLabel.text;
        public string PlayLabel => _playLabel.text;
        public bool BoxShown => _box.gameObject.activeSelf;
        Image _dim;
        Confetti _confetti;
        public bool Celebrating => _confetti.Playing;
        float _w, _h, _bagViewY = -1f;

        public void Layout(float width, float height, float bagViewY = -1f)
        {
            _w = width; _h = height; _bagViewY = bagViewY;
            float w = Mathf.Min(width - 2 * LayoutMath.Margin, 800f), h = 460f;
            _box.anchorMin = _box.anchorMax = new Vector2(0f, 1f);
            UiFactory.Place(_box, (width - w) / 2f, (height - h) / 2f, w, h);
            UiFactory.Place((RectTransform)_title.transform, 0, 40, w, 120);
            UiFactory.Place((RectTransform)ViewBag.transform, (w - 420f) / 2f, 330, 420, 80);
            PlacePlayAgain();
        }

        void PlacePlayAgain()
        {
            float w = Mathf.Min(_w - 2 * LayoutMath.Margin, 800f);
            float y = BoxShown ? (_h - 460f) / 2f + 210f : (_bagViewY >= 0f ? _bagViewY : _h - LayoutMath.Margin - 120f); // viewing the bag: clear of it
            UiFactory.Place((RectTransform)PlayAgain.transform, (_w - 420f) / 2f, y, 420, 96);
        }

        /// <param name="next">M8: a win with a level after this one — the button plays it.</param>
        public void Show(string title, bool defeat = false, bool next = false)
        {
            _title.text = title;
            _playLabel.text = defeat ? "Try again" : next ? "Next level" : "Play again";
            _box.gameObject.SetActive(true);
            _dim.color = new Color(0f, 0f, 0f, 0.45f);
            _dim.raycastTarget = true;
            PlacePlayAgain();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (defeat) _confetti.Stop(); else _confetti.Play(_w, _h - LayoutMath.HudHeight);
        }

        /// <summary>GD 9.2: look at the final bag — the box goes, the field shows, Play again stays.</summary>
        void ShowBag()
        {
            _box.gameObject.SetActive(false);
            _dim.color = Color.clear;
            _dim.raycastTarget = false;
            PlacePlayAgain();
        }

        public void Hide()
        {
            if (_confetti != null) _confetti.Stop();
            gameObject.SetActive(false);
        }
    }
}
