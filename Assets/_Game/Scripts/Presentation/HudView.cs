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
        /// <summary>M14: the "LEVEL n" chip under the wave pill; opens the level map while preparing.</summary>
        public Button LevelButton { get; private set; }
        public Action LevelClicked;
        Text _levelLabel;
        public string LevelLabel => _levelLabel.text;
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
            v._trackImage = track;
            v._trackBase = track.color;
            // User playtest: a sliced fill squeezed to a few % turned into a blob. Each bar is now a clipping window
            // (RectMask2D) sized by the fraction, holding the art at the bar's full length — it drains smoothly, ends intact.
            v._barChip = MaskedBar(track.transform, "Chip", new Color32(0xF5, 0xC8, 0x6A, 0xFF), null, out v._chipArt);
            v._barFill = MaskedBar(track.transform, "Fill", new Color32(0xE2, 0x5B, 0x5B, 0xFF), KitArt.Gui(KitGui.HpFill), out v._fillArt);
            var fill = v._fillArt.GetComponent<Image>();
            v._fillImage = fill;
            v._fillBase = fill.color; // kit fill is white-tinted art; flat fallback is red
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
            badge.raycastTarget = true;
            var waveTap = v._wavePill.gameObject.AddComponent<Button>(); // the whole wave bone opens the map too: a big target
            waveTap.transition = Selectable.Transition.None;
            waveTap.onClick.AddListener(() => v.LevelClicked?.Invoke());
            v.LevelButton = UiFactory.Button("Level", rt, "LEVEL 1", ItemPalette.Panel, () => v.LevelClicked?.Invoke(), out v._levelLabel);
            v._levelLabel.fontSize = 22;
            v._levelLabel.fontStyle = FontStyle.Bold;
            v._levelLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiSkin.Plaque(v.LevelButton);
            var lc = v.LevelButton.colors;
            lc.disabledColor = lc.normalColor; // mid-battle it only names the level: not a greyed-out "broken" button
            v.LevelButton.colors = lc;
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
            _hpPillBase = _hpPill.anchoredPosition;
            UiFactory.Place(_wavePill, m + hpW + gap, y - 4f, waveW, PillH + 8f);
            UiFactory.Place(_walletPill, m + hpW + waveW + 2 * gap, y + 6f, walletW, PillH - 12f);
            // A tag hanging from the wave bone, inside the HUD band: clear of the summary line and the detail card.
            float chipW = Mathf.Min(waveW * 0.8f, 170f), chipH = LayoutMath.HudHeight - (y + PillH - 6f);
            UiFactory.Place((RectTransform)LevelButton.transform, m + hpW + gap + (waveW - chipW) / 2f, y + PillH - 6f, chipW, chipH);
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

        RectTransform _fillArt, _chipArt;

        static RectTransform MaskedBar(Transform parent, string name, Color color, Sprite art, out RectTransform inner)
        {
            var window = UiFactory.Rect(name, parent);
            window.gameObject.AddComponent<RectMask2D>();
            var img = UiFactory.Image("Art", window, color);
            if (art != null) UiSkin.Sliced(img, art, 22f);
            inner = img.rectTransform;
            return window;
        }

        /// <summary>Tests: the visible part of the red fill, its art's length, and the bar's full length.</summary>
        public float FillVisibleWidth => _barFill.sizeDelta.x;
        public float FillArtWidth => _fillArt.sizeDelta.x;
        public float BarWidth => _barWidth;

        void PlaceBar(RectTransform bar, float fraction)
        {
            UiFactory.Place(bar, 8f, 10f, Mathf.Max(0f, _barWidth * fraction), _barHeight);
            var art = bar == _barFill ? _fillArt : _chipArt;
            if (art != null) UiFactory.Place(art, 0f, 0f, _barWidth, _barHeight); // whole-length art, clipped by the window
        }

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
            _runCoins = run.Coins;
            ShowCoins(_coinHold >= 0 ? Mathf.Min(run.Coins, _coinHold) : run.Coins);
            LowHp = run.Hp > 0 && run.Hp <= run.MaxHp * LowHpFraction;
        }

        void ShowCoins(int value)
        {
            if (value == _shownCoins) return;
            _shownCoins = value;
            _coins.text = _coinIcon.enabled ? NumberText.Plain(value) : $"Coins {value}"; // the paw coin says "coins"
        }

        // ---- M7 A5: wave reward coins count up as they land; A6: low HP pulses ----
        int _coinHold = -1, _runCoins;
        float _coinPop, _heartClock;
        /// <summary>HP at or below this share of max pulses the bar (GD: danger must read).</summary>
        public const float LowHpFraction = 0.3f;
        public bool LowHp { get; private set; }
        /// <summary>Coins the wallet shows right now (may lag the run while reward coins fly in).</summary>
        public int ShownCoins => _shownCoins;
        public bool HoldingCoins => _coinHold >= 0;
        /// <summary>Where flying coins land (the paw coin icon).</summary>
        public RectTransform CoinTarget => (RectTransform)_coinIcon.transform;
        /// <summary>Play the heartbeat while low (only in battle — RunScreen turns it on).</summary>
        public bool Heartbeat { get; set; }

        /// <summary>Freezes the wallet at <paramref name="shown"/> until coins land (<see cref="AddCoin"/>) or release.</summary>
        public void HoldCoins(int shown)
        {
            _coinHold = shown;
            ShowCoins(Mathf.Min(_runCoins, shown));
        }

        /// <summary>One reward coin landed: the count ticks up and the paw coin pops.</summary>
        public void AddCoin(int amount)
        {
            if (_coinHold < 0) return;
            _coinHold += amount;
            ShowCoins(Mathf.Min(_runCoins, _coinHold));
            _coinPop = Juice.ReduceMotion ? 0f : 0.15f;
            AudioPlayer.Play(Sfx.Coin);
            if (_coinHold >= _runCoins) ReleaseCoins();
        }

        public void ReleaseCoins()
        {
            _coinHold = -1;
            ShowCoins(_runCoins);
        }

        /// <summary>Trailing chip: the lost part of the bar lingers, then drains (prompt §10 "HP bar has a delayed trail").</summary>
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_coinPop > 0f)
            {
                _coinPop = Mathf.Max(0f, _coinPop - dt);
                float s = 1f + 0.35f * (_coinPop / 0.15f);
                _coinIcon.rectTransform.localScale = new Vector3(s, s, 1f);
            }
            PulseLowHp(dt);
            if (_hurtLeft > 0f)
            {
                // M7 A9: the HP pill shakes and blushes when a leak lands.
                _hurtLeft = Mathf.Max(0f, _hurtLeft - dt);
                float k = _hurtLeft / HurtTime;
                _trackImage.color = Color.Lerp(_trackBase, HurtTint, k);
                float x = Juice.ReduceMotion ? 0f : Mathf.Sin(_hurtLeft * 70f) * 7f * k;
                _hpPill.anchoredPosition = _hpPillBase + new Vector2(x, 0f);
            }
            if (_chipFraction <= _targetFraction) return;
            _chipFraction = Mathf.Max(_targetFraction, _chipFraction - dt * 0.6f);
            PlaceBar(_barChip, _chipFraction);
        }

        Image _fillImage, _trackImage;
        Color _trackBase = Color.white;
        Vector2 _hpPillBase;
        float _hurtLeft;
        const float HurtTime = 0.4f;
        static readonly Color HurtTint = new Color(1f, 0.5f, 0.5f, 1f);
        public bool HpHurt => _hurtLeft > 0f;

        /// <summary>A leak landed: shake and redden the HP pill (M7 A9).</summary>
        public void Hurt() => _hurtLeft = HurtTime;
        static readonly Color LowHpGlow = new Color(1f, 0.55f, 0.55f, 1f);
        /// <summary>Low HP: the red fill throbs brighter about once a second (lub-dub sound in battle).</summary>
        void PulseLowHp(float dt)
        {
            if (_fillImage == null) _fillImage = _fillArt.GetComponent<Image>();
            if (!LowHp)
            {
                if (_fillImage.color != _fillBase) _fillImage.color = _fillBase;
                _heartClock = 0f;
                return;
            }
            _heartClock += dt;
            float beat = _heartClock % 1f; // two thumps at the start of every second
            float k = beat < 0.12f ? beat / 0.12f : beat < 0.3f ? 1f - (beat - 0.12f) / 0.18f : 0f;
            _fillImage.color = Color.Lerp(_fillBase, LowHpGlow, Juice.ReduceMotion ? 0.5f : k);
            if (Heartbeat && beat < dt) AudioPlayer.Play(Sfx.Heart);
        }
        Color _fillBase = Color.white;
        public bool LowHpGlowing => _fillImage != null && _fillImage.color != _fillBase;

        public void SetWave(int wave, int count) => _wave.text = $"WAVE {wave}/{count}";

        /// <summary>M14: names the level; the chip opens the level map only while preparing.</summary>
        public void SetLevel(int level, bool canOpen)
        {
            string text = level == 1 ? "LEVEL 1" : level == 2 ? "LEVEL 2" : level == 3 ? "LEVEL 3" : level == 4 ? "LEVEL 4" : level == 5 ? "LEVEL 5" : "LEVEL " + level;
            if (_levelLabel.text != text) _levelLabel.text = text;
            if (LevelButton.interactable != canOpen) LevelButton.interactable = canOpen;
        }

        /// <summary>Battle shows pause (and dev speed) in the square; preparing shows "?" (Settings) there.</summary>
        public void SetBattleControls(bool visible, bool paused, float speed)
        {
            _pause.gameObject.SetActive(visible);
            // In battle the pause square opens Settings (it is the pause screen), so "?" is only shown while preparing.
            SettingsButton.gameObject.SetActive(!visible);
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
