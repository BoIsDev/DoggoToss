using System;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// GD 9.2: pause covers the field with a modal in the middle of the usable area — Resume, Settings, Restart.
    /// Restart asks first (the current run is lost).
    /// </summary>
    public sealed class PauseModal : MonoBehaviour
    {
        RectTransform _box;
        Text _title;
        GameObject _main, _confirm;

        public Button ResumeButton { get; private set; }
        public Button SettingsButton { get; private set; }
        public Button RestartButton { get; private set; }
        public Button YesButton { get; private set; }
        public Button NoButton { get; private set; }
        public bool ConfirmShown => _confirm.activeSelf;

        public static PauseModal Create(Transform parent, Action resume, Action settings, Action restart)
        {
            var dim = UiFactory.Image("Pause", parent, new Color(0f, 0f, 0f, 0.45f), raycast: true);
            UiFactory.Stretch((RectTransform)dim.transform);
            var m = dim.gameObject.AddComponent<PauseModal>();
            var box = UiFactory.Image("Box", dim.transform, ItemPalette.Background, raycast: true);
            UiSkin.Panel(box, 30f);
            m._box = (RectTransform)box.transform;
            m._title = UiFactory.Text("Title", box.transform, "Paused", 52, TextAnchor.MiddleCenter, ItemPalette.Ink);
            m._title.fontStyle = FontStyle.Bold;
            m._main = UiFactory.Rect("Main", box.transform).gameObject;
            m._confirm = UiFactory.Rect("Confirm", box.transform).gameObject;
            m.ResumeButton = UiFactory.Button("Resume", m._main.transform, "Resume", ItemPalette.Valid, () => resume(), out _);
            m.SettingsButton = UiFactory.Button("Settings", m._main.transform, "Settings", ItemPalette.Panel, () => settings(), out _);
            m.RestartButton = UiFactory.Button("Restart", m._main.transform, "Restart", ItemPalette.Panel, () => m.AskRestart(true), out _);
            UiFactory.Text("Question", m._confirm.transform, "Restart this run? Progress is lost.", 34, TextAnchor.MiddleCenter, ItemPalette.Ink);
            m.YesButton = UiFactory.Button("Yes", m._confirm.transform, "Restart", ItemPalette.Valid, () => { m.AskRestart(false); restart(); }, out _);
            m.NoButton = UiFactory.Button("No", m._confirm.transform, "Keep playing", ItemPalette.Panel, () => m.AskRestart(false), out _);
            UiSkin.Primary(m.ResumeButton);
            UiSkin.Plaque(m.SettingsButton);
            UiSkin.Plaque(m.RestartButton);
            UiSkin.Primary(m.YesButton);
            UiSkin.Plaque(m.NoButton);
            m.AskRestart(false);
            dim.gameObject.SetActive(false);
            return m;
        }

        void AskRestart(bool ask)
        {
            _main.SetActive(!ask);
            _confirm.SetActive(ask);
        }

        public void Layout(float width, float height)
        {
            float w = Mathf.Min(width - 2 * LayoutMath.Margin, 720f), h = 520f, pad = 40f, bh = 96f;
            _box.anchorMin = _box.anchorMax = new Vector2(0f, 1f);
            UiFactory.Place(_box, (width - w) / 2f, (height - h) / 2f, w, h);
            UiFactory.Place((RectTransform)_title.transform, 0, 30, w, 90);
            foreach (var go in new[] { _main, _confirm }) UiFactory.Place((RectTransform)go.transform, 0, 0, w, h);
            float y = 140f;
            foreach (var b in new[] { ResumeButton, SettingsButton, RestartButton }) { UiFactory.Place((RectTransform)b.transform, pad, y, w - 2 * pad, bh); y += bh + 22f; }
            UiFactory.Place((RectTransform)_confirm.transform.Find("Question"), pad, 140, w - 2 * pad, 110);
            UiFactory.Place((RectTransform)YesButton.transform, pad, 280, w - 2 * pad, bh);
            UiFactory.Place((RectTransform)NoButton.transform, pad, 280 + bh + 22f, w - 2 * pad, bh);
        }

        public void Show()
        {
            AskRestart(false);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void Hide()
        {
            AskRestart(false);
            gameObject.SetActive(false);
        }
    }
}
