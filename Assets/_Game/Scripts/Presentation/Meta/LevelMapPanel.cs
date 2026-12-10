using System;
using System.Collections.Generic;
using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M14 level map: the five levels as big wooden cards on the Flow popup body — number medallion, name, the level's
    /// twist, best stars; locked cards are greyed with "LOCKED"; the level being played says "PLAYING". Tapping an opened
    /// card starts it at once (like RESTART: no confirm step).
    /// </summary>
    public sealed class LevelMapPanel : MonoBehaviour
    {
        static readonly Color Ink = new Color32(0x5A, 0x34, 0x18, 0xFF);
        static readonly Color Open = Color.white;
        static readonly Color Current = new Color32(0xC8, 0xF0, 0xA8, 0xFF);
        static readonly Color Locked = new Color32(0x9A, 0x92, 0x88, 0xFF);
        const float BoxW = 720f, Edge = 150f, CardH = 150f, CardGap = 14f, TitleH = 120f;

        sealed class CardView
        {
            public Button Button;
            public Image Medal;
            public Text Number, Name, Twist, Tag;
            public Image[] Stars;
            public bool Locked, Current;
            public int Lit;
        }

        readonly List<CardView> _cards = new List<CardView>();
        RectTransform _panel, _content;
        Image _body, _plaque, _dog;
        Text _title;
        Func<Bootstrap> _boot;
        float _lw, _lh;

        public Button CloseX { get; private set; }
        public RectTransform Panel => _panel;
        public RectTransform TitleRect => _title.rectTransform;
        public int CardCount => _cards.Count;
        public Button Card(int level) => _cards[level - 1].Button;
        public bool IsLocked(int level) => _cards[level - 1].Locked;
        public bool IsCurrent(int level) => _cards[level - 1].Current;
        public int StarsLit(int level) => _cards[level - 1].Lit;

        /// <summary>The texts on a card (tests check that each one fits its box).</summary>
        public Text[] Texts(int level)
        {
            var c = _cards[level - 1];
            return new[] { c.Number, c.Name, c.Twist, c.Tag };
        }

        /// <summary>A level was picked (an opened one).</summary>
        public event Action<int> LevelChosen;
        /// <summary>The PLAYING card was tapped: carry on with the run (M22: closes Home too).</summary>
        public event Action CurrentChosen;

        public static LevelMapPanel Create(Transform parent, Func<Bootstrap> boot)
        {
            var dim = UiFactory.Image("LevelMap", parent, new Color(0f, 0f, 0f, 0.55f), raycast: true);
            UiFactory.Stretch((RectTransform)dim.transform);
            var p = dim.gameObject.AddComponent<LevelMapPanel>();
            p._boot = boot;
            p._panel = UiFactory.Rect("Panel", dim.transform);
            p._body = UiFactory.Image("Body", p._panel, ItemPalette.Background, raycast: true);
            UiSkin.Sliced(p._body, KitArt.Popup("body"), Edge);
            p._content = UiFactory.Rect("Content", p._panel);
            for (int level = 1; level <= Levels.Count; level++) p._cards.Add(p.MakeCard(level));

            p._plaque = UiFactory.Image("Plaque", p._panel, new Color32(0xF0, 0x8A, 0x2E, 0xFF));
            p._plaque.sprite = KitArt.Popup("wave-plaque");
            p._plaque.raycastTarget = false;
            p._dog = UiFactory.Image("Dog", p._panel, Color.white);
            p._dog.sprite = KitArt.Popup("wave-dog");
            p._dog.preserveAspect = true;
            p._dog.enabled = p._dog.sprite != null;
            p._dog.raycastTarget = false;
            p._title = UiFactory.Text("Title", p._plaque.transform, "LEVELS", 56, TextAnchor.MiddleCenter, Color.white);
            p._title.fontStyle = FontStyle.Bold;
            p._title.raycastTarget = false;
            var o = p._title.gameObject.AddComponent<Outline>();
            o.effectColor = Ink;
            o.effectDistance = new Vector2(3f, -3f);
            UiFactory.Stretch(p._title.rectTransform);

            p.CloseX = UiFactory.Button("CloseX", p._panel, "", Color.white, p.Hide, out var xl);
            xl.text = "";
            var xs = KitArt.Popup("close");
            if (xs != null) { p.CloseX.image.sprite = xs; p.CloseX.image.preserveAspect = true; }
            else xl.text = "X";
            dim.gameObject.SetActive(false);
            return p;
        }

        static Text Label(Transform parent, string name, int size, TextAnchor align)
        {
            var t = UiFactory.Text(name, parent, "", size, align, Ink);
            t.fontStyle = FontStyle.Bold;
            t.raycastTarget = false;
            return t;
        }

        CardView MakeCard(int level)
        {
            var c = new CardView();
            c.Button = UiFactory.Button("Level" + level, _content, "", Open, () => Choose(level), out var bl);
            bl.text = "";
            UiSkin.Sliced(c.Button.image, KitArt.Gui(KitGui.Plaque), 28f);
            var t = c.Button.transform;
            c.Medal = UiFactory.Image("Medal", t, new Color32(0xF0, 0x8A, 0x2E, 0xFF));
            c.Medal.sprite = UiFactory.Circle;
            c.Medal.raycastTarget = false;
            c.Number = Label(c.Medal.transform, "Number", 52, TextAnchor.MiddleCenter);
            c.Number.color = Color.white;
            c.Number.text = level.ToString();
            var no = c.Number.gameObject.AddComponent<Outline>();
            no.effectColor = Ink;
            no.effectDistance = new Vector2(2f, -2f);
            c.Name = Label(t, "Name", 34, TextAnchor.MiddleLeft);
            c.Name.horizontalOverflow = HorizontalWrapMode.Overflow; // one line; LevelFlowTests checks it fits
            c.Name.text = Levels.Name(level);
            c.Twist = Label(t, "Twist", 23, TextAnchor.UpperLeft);
            c.Twist.fontStyle = FontStyle.Normal;
            c.Twist.horizontalOverflow = HorizontalWrapMode.Wrap;
            c.Twist.text = Levels.Twist(level);
            c.Stars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                c.Stars[i] = UiFactory.Image("Star" + i, t, Color.white);
                c.Stars[i].preserveAspect = true;
                c.Stars[i].raycastTarget = false;
            }
            c.Tag = Label(t, "Tag", 24, TextAnchor.MiddleCenter);
            return c;
        }

        public float BodyHeight => 2 * Edge + 20f + Levels.Count * CardH + (Levels.Count - 1) * CardGap;

        public void Layout(float width, float height)
        {
            _lw = width; _lh = height;
            float bodyH = BodyHeight;
            float w = Mathf.Min(width - 2 * LayoutMath.Margin, BoxW);
            float lift = TitleH * 0.6f, total = lift + bodyH;
            float scale = Mathf.Min(1f, (height - 2 * LayoutMath.Margin) / total);
            _panel.localScale = new Vector3(scale, scale, 1f);
            UiFactory.Place(_panel, (width - w * scale) / 2f, Mathf.Max(LayoutMath.Margin, (height - total * scale) / 2f), w, total);
            UiFactory.Place(_body.rectTransform, 0f, lift, w, bodyH);
            float pw = w * 0.56f;
            UiFactory.Place(_plaque.rectTransform, (w - pw) / 2f, 0f, pw, TitleH);
            WavePreviewPanel.OnPlank(_title.rectTransform, TitleH); // under the bone, on the plank
            UiFactory.Place(_dog.rectTransform, (w - pw) / 2f - 70f, 4f, 112f, 112f);
            UiFactory.Place((RectTransform)CloseX.transform, w - 96f, lift - 40f, 104f, 104f);

            float cw = w - 96f, y = 0f;
            UiFactory.Place(_content, 48f, lift + Edge + 10f, cw, bodyH - 2 * Edge - 20f);
            const float starsW = 156f, medal = 100f, textX = 24f + medal + 18f;
            float textW = cw - textX - starsW - 20f;
            foreach (var c in _cards)
            {
                UiFactory.Place((RectTransform)c.Button.transform, 0f, y, cw, CardH);
                UiFactory.Place(c.Medal.rectTransform, 24f, (CardH - medal) / 2f, medal, medal);
                UiFactory.Stretch(c.Number.rectTransform);
                UiFactory.Place(c.Name.rectTransform, textX, 16f, textW, 48f);
                UiFactory.Place(c.Twist.rectTransform, textX, 66f, textW, CardH - 66f - 12f);
                float sx = cw - starsW - 14f;
                for (int i = 0; i < 3; i++) UiFactory.Place(c.Stars[i].rectTransform, sx + i * 52f, 28f, 48f, 48f);
                UiFactory.Place(c.Tag.rectTransform, sx - 6f, 84f, starsW + 12f, 40f);
                y += CardH + CardGap;
            }
        }

        public void Show()
        {
            Render();
            if (_lw > 0f) Layout(_lw, _lh);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void Hide() => gameObject.SetActive(false);

        void Render()
        {
            var boot = _boot();
            var s = boot.Settings;
            for (int level = 1; level <= _cards.Count; level++)
            {
                var c = _cards[level - 1];
                c.Locked = level > s.UnlockedLevel;
                c.Current = !c.Locked && level == boot.Level;
                c.Lit = c.Locked ? 0 : s.BestStars(level);
                c.Button.image.color = c.Locked ? Locked : c.Current ? Current : Open;
                c.Medal.color = c.Locked ? new Color32(0x8A, 0x80, 0x76, 0xFF) : new Color32(0xF0, 0x8A, 0x2E, 0xFF);
                for (int i = 0; i < 3; i++)
                {
                    c.Stars[i].sprite = KitArt.Popup(i < c.Lit ? "star" : "star-empty");
                    c.Stars[i].enabled = !c.Locked && c.Stars[i].sprite != null;
                }
                c.Tag.text = c.Locked ? "LOCKED" : c.Current ? "PLAYING" : c.Lit > 0 ? "" : "NEW!";
                c.Tag.color = c.Current ? new Color32(0x2E, 0x8B, 0x2E, 0xFF) : Ink;
                c.Twist.text = c.Locked ? $"Win level {level - 1} to open" : Levels.Twist(level);
            }
        }

        void Choose(int level)
        {
            if (_cards[level - 1].Locked)
            {
                AudioPlayer.Play(Sfx.Invalid);
                var tweens = GetComponentInParent<Tweener>();
                if (tweens != null && !Juice.ReduceMotion) // a little "no" bump
                    tweens.Scale((RectTransform)_cards[level - 1].Button.transform, 0.94f, 1f, 0.22f, Ease.OutBack, centered: true);
                return;
            }
            AudioPlayer.Play(Sfx.Drop);
            Hide();
            if (!_cards[level - 1].Current) LevelChosen?.Invoke(level); // the PLAYING card just closes the map
            else CurrentChosen?.Invoke();
        }
    }
}
