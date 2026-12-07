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
            UiFactory.Place((RectTransform)_coins.transform, width * 0.6f, m, width * 0.4f - m, 50);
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
                _coins.text = $"Coins {run.Coins}";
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
