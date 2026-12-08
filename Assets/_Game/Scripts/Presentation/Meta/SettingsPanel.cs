using System;
using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>Modal options: music/SFX volume in 10% steps, Reduce Motion, replay tutorial. Every change saves at once.</summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        const float RowH = 96f, BoxW = 760f;

        RectTransform _box;
        Text _music, _sfx, _motion;
        Func<Bootstrap> _boot;
        Action _closed;

        public Button MusicDown { get; private set; }
        public Button MusicUp { get; private set; }
        public Button SfxDown { get; private set; }
        public Button SfxUp { get; private set; }
        public Button ReduceMotionButton { get; private set; }
        public Button ReplayTutorial { get; private set; }
        public Button CloseButton { get; private set; }
        public string MusicLabel => _music.text;
        public event Action ReplayTutorialRequested;

        public static SettingsPanel Create(Transform parent, Func<Bootstrap> boot)
        {
            var dim = UiFactory.Image("Settings", parent, new Color(0f, 0f, 0f, 0.45f), raycast: true);
            UiFactory.Stretch((RectTransform)dim.transform);
            var p = dim.gameObject.AddComponent<SettingsPanel>();
            p._boot = boot;
            var box = UiFactory.Image("Box", dim.transform, ItemPalette.Background, raycast: true);
            p._box = (RectTransform)box.transform;
            UiSkin.Panel(box, 30f);
            UiFactory.Text("Title", box.transform, "Settings", 52, TextAnchor.MiddleCenter, ItemPalette.Ink);
            p._music = UiFactory.Text("MusicLabel", box.transform, "", 36, TextAnchor.MiddleCenter, ItemPalette.Ink);
            p._sfx = UiFactory.Text("SfxLabel", box.transform, "", 36, TextAnchor.MiddleCenter, ItemPalette.Ink);
            p.MusicDown = UiFactory.Button("MusicDown", box.transform, "−", ItemPalette.Panel, () => p.Change(s => s.MusicVolume -= 0.1f), out _);
            p.MusicUp = UiFactory.Button("MusicUp", box.transform, "+", ItemPalette.Panel, () => p.Change(s => s.MusicVolume += 0.1f), out _);
            p.SfxDown = UiFactory.Button("SfxDown", box.transform, "−", ItemPalette.Panel, () => p.Change(s => s.SfxVolume -= 0.1f), out _);
            p.SfxUp = UiFactory.Button("SfxUp", box.transform, "+", ItemPalette.Panel, () => p.Change(s => s.SfxVolume += 0.1f), out _);
            p.ReduceMotionButton = UiFactory.Button("ReduceMotion", box.transform, "", ItemPalette.Panel, () => p.Change(s => s.ReduceMotion = !s.ReduceMotion), out p._motion);
            p.ReplayTutorial = UiFactory.Button("ReplayTutorial", box.transform, "Replay tutorial", ItemPalette.Panel, p.Replay, out _);
            p.CloseButton = UiFactory.Button("Close", box.transform, "Close", ItemPalette.Valid, p.Hide, out _);
            foreach (var b in new[] { p.MusicDown, p.MusicUp, p.SfxDown, p.SfxUp, p.ReduceMotionButton, p.ReplayTutorial }) UiSkin.Plaque(b);
            UiSkin.Primary(p.CloseButton);
            dim.gameObject.SetActive(false);
            return p;
        }

        public void Layout(float width, float height)
        {
            float w = Mathf.Min(width - 2 * LayoutMath.Margin, BoxW), pad = 24f, btn = 110f;
            float h = 120f + 5 * (RowH + 16f) + pad;
            _box.anchorMin = _box.anchorMax = new Vector2(0f, 1f);
            UiFactory.Place(_box, (width - w) / 2f, (height - h) / 2f, w, h);
            UiFactory.Place((RectTransform)_box.Find("Title"), 0, pad, w, 80);
            float y = 120f;
            void Row(Button minus, Text label, Button plus)
            {
                UiFactory.Place((RectTransform)minus.transform, pad, y, btn, RowH);
                UiFactory.Place((RectTransform)label.transform, pad + btn, y, w - 2 * (pad + btn), RowH);
                UiFactory.Place((RectTransform)plus.transform, w - pad - btn, y, btn, RowH);
                y += RowH + 16f;
            }
            Row(MusicDown, _music, MusicUp);
            Row(SfxDown, _sfx, SfxUp);
            foreach (var b in new[] { ReduceMotionButton, ReplayTutorial, CloseButton })
            {
                UiFactory.Place((RectTransform)b.transform, pad, y, w - 2 * pad, RowH);
                y += RowH + 16f;
            }
        }

        /// <param name="canReplayTutorial">Only while preparing: the hints point at Prepare-screen things.</param>
        public void Show(Action closed, bool canReplayTutorial = true)
        {
            ReplayTutorial.interactable = canReplayTutorial;
            _closed = closed;
            Render();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void Hide()
        {
            if (!gameObject.activeSelf) return;
            gameObject.SetActive(false);
            var c = _closed;
            _closed = null;
            c?.Invoke();
        }

        void Change(Action<GameSettings> edit)
        {
            var boot = _boot();
            edit(boot.Settings);
            boot.SaveSettings();
            AudioPlayer.Play(Sfx.Drop);
            Render();
        }

        void Replay()
        {
            Hide();
            ReplayTutorialRequested?.Invoke();
        }

        void Render()
        {
            var s = _boot().Settings;
            _music.text = $"Music {Mathf.RoundToInt(s.MusicVolume * 100f)}%";
            _sfx.text = $"Sound {Mathf.RoundToInt(s.SfxVolume * 100f)}%";
            _motion.text = "Reduce motion: " + (s.ReduceMotion ? "On" : "Off");
        }
    }
}
