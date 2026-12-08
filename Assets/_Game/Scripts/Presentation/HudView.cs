using System;
using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>HP as number + bar (no hearts, per GD), wave x/N, coins; Pause (+ speed in dev builds) in battle.</summary>
    public sealed class HudView : MonoBehaviour
    {
        Text _hp;
        Text _coins;
        Text _wave;
        RectTransform _barFill, _barChip;
        Image _waveBadge, _wallet, _coinIcon;
        float _chipFraction = 1f, _targetFraction = 1f;
        float _barWidth;
        Button _pause;
        Text _pauseLabel;
        Button _speed;
        Text _speedLabel;
        int _shownHp = -1, _shownMaxHp = -1, _shownCoins = -1;

        public string CoinsText => _coins.text;
        public Action PauseClicked;
        public Action DevClicked;
        public Button DevButton { get; private set; }
        public Button SettingsButton { get; private set; }
        public Action SettingsClicked;
        public Action SpeedClicked;

        public static HudView Create(Transform parent)
        {
            var rt = UiFactory.Rect("Hud", parent);
            var view = rt.gameObject.AddComponent<HudView>();
            view._hp = UiFactory.Text("Hp", rt, "", 40, TextAnchor.MiddleLeft, ItemPalette.Ink);
            view._coins = UiFactory.Text("Coins", rt, "", 44, TextAnchor.MiddleRight, ItemPalette.Ink);
            view._wave = UiFactory.Text("Wave", rt, "", 36, TextAnchor.MiddleCenter, ItemPalette.Ink);
            var bar = UiFactory.Image("HpBar", rt, ItemPalette.Panel);
            view._barChip = (RectTransform)UiFactory.Image("Chip", bar.transform, new Color32(0xF5, 0xC8, 0x6A, 0xFF)).transform;
            view._barFill = (RectTransform)UiFactory.Image("Fill", bar.transform, new Color32(0xE2, 0x5B, 0x5B, 0xFF)).transform;
            view._pause = UiFactory.Button("Pause", rt, "Pause", ItemPalette.Panel, () => view.PauseClicked?.Invoke(), out view._pauseLabel);
            view._speed = UiFactory.Button("Speed", rt, "1x", ItemPalette.Panel, () => view.SpeedClicked?.Invoke(), out view._speedLabel);
            view.DevButton = UiFactory.Button("Dev", rt, "DEV", ItemPalette.Panel, () => view.DevClicked?.Invoke(), out _);
            view.DevButton.gameObject.SetActive(Debug.isDebugBuild);
            view.SettingsButton = UiFactory.Button("Settings", rt, "Settings", ItemPalette.Panel, () => view.SettingsClicked?.Invoke(), out var settingsLabel);
            settingsLabel.fontSize = 26;
            foreach (var b in new[] { view._pause, view._speed, view.DevButton, view.SettingsButton }) UiSkin.Plaque(b);
            UiSkin.Sliced(bar, KitArt.Gui(KitGui.HpTrack), 9f);
            UiSkin.Sliced(view._barFill.GetComponent<Image>(), KitArt.Gui(KitGui.HpFill), 9f);
            view._waveBadge = UiFactory.Image("WaveBadge", rt, Color.clear);
            UiSkin.Sliced(view._waveBadge, KitArt.Gui(KitGui.WaveBadge), 40f);
            view._waveBadge.enabled = view._waveBadge.sprite != null;
            view._waveBadge.transform.SetSiblingIndex(view._wave.transform.GetSiblingIndex());
            view._wallet = UiFactory.Image("Wallet", rt, Color.clear);
            UiSkin.Sliced(view._wallet, KitArt.Gui(KitGui.Wallet), 26f);
            view._wallet.enabled = view._wallet.sprite != null;
            view._wallet.transform.SetSiblingIndex(view._coins.transform.GetSiblingIndex());
            view._coinIcon = UiFactory.Image("PawCoin", rt, Color.white);
            view._coinIcon.sprite = KitArt.Gui(KitGui.PawCoin);
            view._coinIcon.preserveAspect = true;
            view._coinIcon.enabled = view._coinIcon.sprite != null;
            if (view._wallet.enabled)
            {
                // Light number on the dark wallet.
                view._coins.color = Color.white;
                var o = view._coins.gameObject.AddComponent<Outline>();
                o.effectColor = new Color32(0x4A, 0x2C, 0x14, 0xFF);
                o.effectDistance = new Vector2(2f, -2f);
            }
            view.SetBattleControls(false, false, 1f);
            return view;
        }

        public void Layout(float width)
        {
            var m = LayoutMath.Margin;
            UiFactory.Place((RectTransform)transform, 0, 0, width, LayoutMath.HudHeight);
            UiFactory.Place((RectTransform)_hp.transform, m, m, width * 0.4f, 50);
            _barWidth = width * 0.38f;
            UiFactory.Place((RectTransform)_hp.transform.parent.Find("HpBar"), m, m + 56, _barWidth, 18);
            UiFactory.Place((RectTransform)_wave.transform, width * 0.4f, m, width * 0.2f, 50);
            UiFactory.Place((RectTransform)_coins.transform, width * 0.6f, m, width * 0.4f - m - 18f, 50);
            const float walletW = 220f;
            UiFactory.Place((RectTransform)_wallet.transform, width - m - walletW, m - 2f, walletW, 54f);
            UiFactory.Place((RectTransform)_coinIcon.transform, width - m - walletW - 18f, m - 8f, 66f, 66f);
            UiFactory.Place((RectTransform)_waveBadge.transform, width * 0.4f - 18f, m - 6f, width * 0.2f + 36f, 62f);
            UiFactory.Place((RectTransform)_pause.transform, width - m - 150, m + 52, 150, 48);
            UiFactory.Place((RectTransform)_speed.transform, width - m - 150 - 8 - 90, m + 52, 90, 48);
            UiFactory.Place((RectTransform)DevButton.transform, width * 0.45f, m + 52, 90, 44);
            UiFactory.Place((RectTransform)SettingsButton.transform, width * 0.45f + 100f, m + 52, 130, 44);
            _shownHp = -1;
        }

        public void Render(RunState run)
        {
            if (run.Hp != _shownHp || run.MaxHp != _shownMaxHp)
            {
                _shownHp = run.Hp;
                _shownMaxHp = run.MaxHp;
                _hp.text = $"HP {Mathf.Max(0, run.Hp)}/{run.MaxHp}";
                _targetFraction = Mathf.Clamp01((float)run.Hp / Mathf.Max(1, run.MaxHp));
                if (_targetFraction > _chipFraction) _chipFraction = _targetFraction; // heals / new runs jump
                UiFactory.Place(_barFill, 0, 0, _barWidth * _targetFraction, 18);
                UiFactory.Place(_barChip, 0, 0, _barWidth * _chipFraction, 18);
            }
            if (run.Coins != _shownCoins)
            {
                _shownCoins = run.Coins;
                _coins.text = _coinIcon.enabled ? run.Coins.ToString() : $"Coins {run.Coins}"; // the paw coin says "coins"
            }
        }

        /// <summary>Trailing chip: the lost part of the bar lingers, then drains (prompt §10 "HP bar has a delayed trail").</summary>
        void Update()
        {
            if (_chipFraction <= _targetFraction) return;
            _chipFraction = Mathf.Max(_targetFraction, _chipFraction - Time.unscaledDeltaTime * 0.6f);
            UiFactory.Place(_barChip, 0, 0, _barWidth * _chipFraction, 18);
        }

        public void SetWave(int wave, int count) => _wave.text = $"Wave {wave}/{count}";

        public void SetBattleControls(bool visible, bool paused, float speed)
        {
            _pause.gameObject.SetActive(visible);
            _speed.gameObject.SetActive(visible && Debug.isDebugBuild);
            _pauseLabel.text = paused ? "Resume" : "Pause";
            _speedLabel.text = speed + "x";
        }
    }
}
