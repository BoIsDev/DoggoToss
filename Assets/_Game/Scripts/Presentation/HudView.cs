using System;
using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Demo HUD: pills floating over the sky — HP (red bar with the number inside, trailing chip), a bone with
    /// "WAVE n/5", the paw-coin wallet, and a square wooden button: "?" (Settings) while preparing, pause in battle.
    /// Dev builds add small DEV / speed buttons under it.
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        const float PillH = 84f;
        float _squareX, _squareY, _square;
        static readonly Color Outline1 = new Color32(0x4A, 0x2C, 0x14, 0xFF);

        Text _hp, _coins, _wave;
        RectTransform _hpPill, _wavePill, _walletPill, _barFill, _barChip;
        Image _coinIcon, _pauseIcon;
        float _chipFraction = 1f, _targetFraction = 1f, _barWidth, _barHeight;
        Button _pause, _speed;
        Text _pauseLabel, _speedLabel;
        int _shownHp = -1, _shownMaxHp = -1, _shownCoins = -1;

        public string CoinsText => _coins.text;
        public string HpText => _hp.text;
        public RectTransform HpPill => _hpPill;
        public RectTransform WavePill => _wavePill;
        public RectTransform WalletPill => _walletPill;
        public Button PauseButton => _pause;
        public Action PauseClicked;
        public Action DevClicked;
        public Action SpeedClicked;
        public Action SettingsClicked;
        public Button DevButton { get; private set; }
        public Button SettingsButton { get; private set; }

        static Text Bold(Text t, Color color)
        {
            t.color = color;
            t.fontStyle = FontStyle.Bold;
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = Outline1;
            o.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        static Button Square(string name, Transform parent, KitGui icon, Action click, out Image iconImage, out Text label)
        {
            var b = UiFactory.Button(name, parent, "", ItemPalette.Panel, () => click(), out label);
            var frame = KitArt.Gui(KitGui.Control);
            if (frame != null) { b.image.sprite = frame; b.image.color = Color.white; b.image.preserveAspect = true; }
            iconImage = UiFactory.Image("Icon", b.transform, Color.white);
            iconImage.sprite = KitArt.Gui(icon);
            iconImage.preserveAspect = true;
            iconImage.enabled = iconImage.sprite != null;
            UiFactory.Stretch((RectTransform)iconImage.transform, 22f);
            if (iconImage.enabled) label.text = "";
            return b;
        }

        public static HudView Create(Transform parent)
        {
            var rt = UiFactory.Rect("Hud", parent);
            var v = rt.gameObject.AddComponent<HudView>();

            var track = UiFactory.Image("HpBar", rt, new Color32(0x5A, 0x2A, 0x18, 0xFF));
            UiSkin.Sliced(track, KitArt.Gui(KitGui.HpTrack), 26f);
            v._hpPill = (RectTransform)track.transform;
            v._barChip = (RectTransform)UiFactory.Image("Chip", track.transform, new Color32(0xF5, 0xC8, 0x6A, 0xFF)).transform;
            var fill = UiFactory.Image("Fill", track.transform, new Color32(0xE2, 0x5B, 0x5B, 0xFF));
            UiSkin.Sliced(fill, KitArt.Gui(KitGui.HpFill), 22f);
            v._barFill = (RectTransform)fill.transform;
            v._hp = Bold(UiFactory.Text("Hp", track.transform, "", 34, TextAnchor.MiddleCenter, Color.white), Color.white);
            UiFactory.Stretch((RectTransform)v._hp.transform);

            var badge = UiFactory.Image("WaveBadge", rt, new Color32(0xF6, 0xE7, 0xC8, 0xFF));
            UiSkin.Sliced(badge, KitArt.Gui(KitGui.WaveBadge), 40f);
            v._wavePill = (RectTransform)badge.transform;
            v._wave = UiFactory.Text("Wave", badge.transform, "", 32, TextAnchor.MiddleCenter, new Color32(0x5A, 0x34, 0x18, 0xFF));
            v._wave.fontStyle = FontStyle.Bold;
            UiFactory.Stretch((RectTransform)v._wave.transform);

            var wallet = UiFactory.Image("Wallet", rt, new Color32(0x8A, 0x52, 0x2A, 0xFF));
            UiSkin.Sliced(wallet, KitArt.Gui(KitGui.Wallet), 30f);
            v._walletPill = (RectTransform)wallet.transform;
            v._coinIcon = UiFactory.Image("PawCoin", wallet.transform, Color.white);
            v._coinIcon.sprite = KitArt.Gui(KitGui.PawCoin);
            v._coinIcon.preserveAspect = true;
            v._coinIcon.enabled = v._coinIcon.sprite != null;
            v._coins = Bold(UiFactory.Text("Coins", wallet.transform, "", 40, TextAnchor.MiddleRight, Color.white), Color.white);

            v.SettingsButton = Square("Settings", rt, KitGui.Help, () => v.SettingsClicked?.Invoke(), out _, out _);
            v._pause = Square("Pause", rt, KitGui.Pause, () => v.PauseClicked?.Invoke(), out v._pauseIcon, out v._pauseLabel);
            v._speed = UiFactory.Button("Speed", rt, "1x", ItemPalette.Panel, () => v.SpeedClicked?.Invoke(), out v._speedLabel);
            v.DevButton = UiFactory.Button("Dev", rt, "DEV", ItemPalette.Panel, () => v.DevClicked?.Invoke(), out _);
            v.DevButton.gameObject.SetActive(Debug.isDebugBuild);
            UiSkin.Plaque(v._speed);
            UiSkin.Plaque(v.DevButton);
            v.SetBattleControls(false, false, 1f);
            return v;
        }

        public void Layout(float width)
        {
            float m = LayoutMath.Margin, gap = 12f, y = m;
            float square = PillH + 8f;
            float avail = width - 2 * m - square - 3 * gap;
            float hpW = avail * 0.38f, waveW = avail * 0.33f, walletW = avail * 0.29f;
            UiFactory.Place((RectTransform)transform, 0, 0, width, LayoutMath.HudHeight);
            UiFactory.Place(_hpPill, m, y, hpW, PillH);
            UiFactory.Place(_wavePill, m + hpW + gap, y - 4f, waveW, PillH + 8f);
            UiFactory.Place(_walletPill, m + hpW + waveW + 2 * gap, y + 6f, walletW, PillH - 12f);
            float coin = PillH;
            UiFactory.Place((RectTransform)_coinIcon.transform, -coin * 0.12f, -12f, coin, coin);
            UiFactory.Place((RectTransform)_coins.transform, coin * 0.9f, 0f, walletW - coin * 0.9f - 22f, PillH - 12f);
            float sx = width - m - square;
            _squareX = sx; _squareY = y - 4f; _square = square;
            UiFactory.Place((RectTransform)SettingsButton.transform, sx, y - 4f, square, square);
            UiFactory.Place((RectTransform)_pause.transform, sx, y - 4f, square, square);
            UiFactory.Place((RectTransform)_speed.transform, sx - 8f - 96f, y + square + 6f, 96f, 44f);
            UiFactory.Place((RectTransform)DevButton.transform, sx - 8f - 96f - 8f - 96f, y + square + 6f, 96f, 44f);
            // The red fill and its trailing chip run inside the track's rim.
            _barWidth = hpW - 16f;
            _barHeight = PillH - 20f;
            _shownHp = -1;
        }

        void PlaceBar(RectTransform bar, float fraction) =>
            UiFactory.Place(bar, 8f, 10f, Mathf.Max(0f, _barWidth * fraction), _barHeight);

        string[] _hpLabels;
        int _hpLabelsMax = -1;

        /// <summary>"HP n/max" from a table built once per max HP: a leak mid-battle builds no string.</summary>
        string HpLabel(int hp, int max)
        {
            if (max != _hpLabelsMax)
            {
                _hpLabelsMax = max;
                _hpLabels = new string[Mathf.Clamp(max + 1, 1, 2001)];
                for (int i = 0; i < _hpLabels.Length; i++) _hpLabels[i] = $"HP {i}/{max}";
            }
            return hp < _hpLabels.Length ? _hpLabels[hp] : $"HP {hp}/{max}";
        }

        public void Render(RunState run)
        {
            if (run.Hp != _shownHp || run.MaxHp != _shownMaxHp)
            {
                _shownHp = run.Hp;
                _shownMaxHp = run.MaxHp;
                _hp.text = HpLabel(Mathf.Max(0, run.Hp), run.MaxHp);
                _targetFraction = Mathf.Clamp01((float)run.Hp / Mathf.Max(1, run.MaxHp));
                if (_targetFraction > _chipFraction) _chipFraction = _targetFraction; // heals / new runs jump
                PlaceBar(_barFill, _targetFraction);
                PlaceBar(_barChip, _chipFraction);
            }
            if (run.Coins != _shownCoins)
            {
                _shownCoins = run.Coins;
                _coins.text = _coinIcon.enabled ? NumberText.Plain(run.Coins) : $"Coins {run.Coins}"; // the paw coin says "coins"
            }
        }

        /// <summary>Trailing chip: the lost part of the bar lingers, then drains (prompt §10 "HP bar has a delayed trail").</summary>
        void Update()
        {
            if (_chipFraction <= _targetFraction) return;
            _chipFraction = Mathf.Max(_targetFraction, _chipFraction - Time.unscaledDeltaTime * 0.6f);
            PlaceBar(_barChip, _chipFraction);
        }

        public void SetWave(int wave, int count) => _wave.text = $"WAVE {wave}/{count}";

        /// <summary>Battle shows pause (and dev speed) in the square; preparing shows "?" (Settings) there.</summary>
        public void SetBattleControls(bool visible, bool paused, float speed)
        {
            _pause.gameObject.SetActive(visible);
            // Paused battles can still reach Settings (mute, Reduce Motion): "?" drops in under the pause square.
            SettingsButton.gameObject.SetActive(!visible || paused);
            if (_square > 0f)
                UiFactory.Place((RectTransform)SettingsButton.transform, _squareX,
                    visible ? _squareY + _square + 60f : _squareY, _square, _square);
            _speed.gameObject.SetActive(visible && Debug.isDebugBuild);
            _pauseLabel.text = _pauseIcon.enabled ? "" : paused ? "Resume" : "Pause";
            if (_pauseIcon.enabled) _pauseIcon.sprite = KitArt.Gui(paused ? KitGui.Play : KitGui.Pause);
            _speedLabel.text = speed >= 4f ? "4x" : speed >= 2f ? "2x" : "1x";
        }
    }
}
