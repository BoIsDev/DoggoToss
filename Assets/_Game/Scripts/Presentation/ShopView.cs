using DoggoToss.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Demo shop inside the Supplies panel: three level-1 offers (toy + coin price, tap → detail with Buy) and an
    /// orange REROLL button with its cost (GD 2, 5.1). Dropping an item on any of it sells (Supplies zone).
    /// </summary>
    public sealed class ShopView : MonoBehaviour
    {
        RunFlow _flow;
        PrepareScreen _screen;
        readonly Button[] _cards = new Button[3];
        readonly Text[] _names = new Text[3];
        readonly Image[] _icons = new Image[3];
        readonly Text[] _prices = new Text[3];
        readonly RectTransform[] _chips = new RectTransform[3];
        readonly GameObject[] _sold = new GameObject[3];
        Text _rerollLabel, _rerollTitle;
        readonly float[] _cardX = new float[3];
        float _cardW, _cardH, _flipT = FlipEnd;
        const float FlipStagger = 0.09f, FlipTime = 0.3f, FlipEnd = 2f * FlipStagger + FlipTime;
        RectTransform _rerollChip, _rerollIcon;
        Image _rerollCoin;

        public Button RerollButton { get; private set; }
        /// <summary>M37: the reroll is offered for a rewarded ad (broke, not used this wave, an ad ready).</summary>
        public bool RerollAd { get; private set; }
        /// <summary>M7c: holding a card this long shows its info (touch has no hover) and that press never buys.</summary>
        public const float HoldSeconds = 0.4f;
        const float MessageLife = 1.4f;
        Text _message;
        float _messageAge = MessageLife;
        readonly float[] _held = { -1f, -1f, -1f };
        readonly bool[] _peeked = new bool[3];
        public string Message => _message.text;
        public bool MessageVisible => _message.gameObject.activeSelf;
        public string RerollLabel => _rerollLabel.text;
        public Button CardButton(int i) => _cards[i];
        public bool IsShownSold(int i) => _sold[i].activeSelf;
        public RectTransform PriceChip(int i) => _chips[i];
        public Text PriceText(int i) => _prices[i];
        public Text NameText(int i) => _names[i];
        // M44: "GOOD VS <enemy>" on offers that answer the coming wave, and the LV 2 mark of a level-2 deal.
        readonly Image[] _tags = new Image[3], _tagIcons = new Image[3];
        readonly Text[] _tagTexts = new Text[3], _levelMarks = new Text[3];
        static readonly Color TagInk = new Color32(0x2E, 0x6B, 0x1E, 0xFF);
        public RectTransform TagRect(int i) => _tags[i].rectTransform;
        public bool TagShown(int i) => _tags[i].gameObject.activeSelf;
        public Image TagIcon(int i) => _tagIcons[i];
        public Text TagText(int i) => _tagTexts[i];
        public Text LevelMark(int i) => _levelMarks[i];
        public Image Icon(int i) => _icons[i];
        public RectTransform IconRect(int i) => (RectTransform)_icons[i].transform;
        float _iconW, _iconH, _slotW, _tagRow;

        public static ShopView Create(Transform parent, PrepareScreen screen)
        {
            var rt = UiFactory.Rect("Shop", parent);
            var v = rt.gameObject.AddComponent<ShopView>();
            v._screen = screen;
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                v._cards[i] = UiFactory.Button($"Card{i}", rt, "", new Color(1f, 1f, 1f, 0f), () => v.Tap(index), out var name);
                v._names[i] = name; // only shown for toys without kit art
                name.alignment = TextAnchor.UpperCenter;
                var icon = UiFactory.Image("Icon", v._cards[i].transform, Color.white);
                icon.preserveAspect = true;
                v._icons[i] = icon;
                v._prices[i] = UiSkin.CoinChip(v._cards[i].transform, "PriceChip", out v._chips[i], out _);
                var sold = UiFactory.Image("Sold", v._cards[i].transform, new Color(0.2f, 0.12f, 0.06f, 0.6f));
                UiFactory.Stretch((RectTransform)sold.transform);
                var soldText = UiFactory.Text("Label", sold.transform, "SOLD", 34, TextAnchor.MiddleCenter, Color.white);
                soldText.fontStyle = FontStyle.Bold;
                UiFactory.Stretch((RectTransform)soldText.transform);
                v._sold[i] = sold.gameObject;
                var tag = UiFactory.Image("Tag", v._cards[i].transform, new Color32(0xF6, 0xE7, 0xC8, 0xFF));
                var pill = KitArt.Popup("cream-pill");
                if (pill != null) UiSkin.Sliced(tag, pill, 20f);
                var tagText = UiFactory.Text("Good", tag.transform, "GOOD VS", 18, TextAnchor.MiddleLeft, TagInk);
                tagText.fontStyle = FontStyle.Bold;
                tagText.horizontalOverflow = HorizontalWrapMode.Overflow;
                var tagIcon = UiFactory.Image("Enemy", tag.transform, Color.white);
                tagIcon.preserveAspect = true;
                v._tags[i] = tag;
                v._tagTexts[i] = tagText;
                v._tagIcons[i] = tagIcon;
                tag.gameObject.SetActive(false);
                var mark = UiFactory.Text("Level", v._cards[i].transform, "LV 2", 22, TextAnchor.MiddleRight, new Color32(0xFF, 0xD8, 0x4A, 0xFF));
                mark.fontStyle = FontStyle.Bold;
                mark.horizontalOverflow = HorizontalWrapMode.Overflow;
                var mo2 = mark.gameObject.AddComponent<Outline>();
                mo2.effectColor = new Color32(0x6A, 0x3A, 0x08, 0xFF);
                mo2.effectDistance = new Vector2(2f, -2f);
                v._levelMarks[i] = mark;
                mark.gameObject.SetActive(false);
                sold.transform.SetAsLastSibling(); // SOLD covers the tag and the mark too
                var relay = v._cards[i].gameObject.AddComponent<PointerRelay>();
                relay.Enter = touch => v.PointerEnter(index, touch);
                relay.Exit = touch => { if (!touch) v.Hover(index, false); };
                relay.Down = () => { v._held[index] = 0f; v._peeked[index] = false; }; // a new press starts clean
                relay.Up = () => v.Release(index);
            }
            v._message = UiFactory.Text("Message", rt, "", 30, TextAnchor.MiddleCenter, new Color32(0xFF, 0xE8, 0xD8, 0xFF));
            v._message.fontStyle = FontStyle.Bold;
            v._message.raycastTarget = false;
            var mo = v._message.gameObject.AddComponent<Outline>();
            mo.effectColor = new Color32(0x7A, 0x1E, 0x10, 0xFF);
            mo.effectDistance = new Vector2(2.5f, -2.5f);
            v._message.gameObject.SetActive(false);
            v.RerollButton = UiFactory.Button("Reroll", rt, "", new Color32(0xF0, 0x7A, 0x2E, 0xFF), () =>
            {
                if (v._flow == null) return;
                if (v.RerollAd)
                {
                    // M37: broke — a rewarded ad pays for this wave's reroll.
                    var shop = v._flow.Shop;
                    AdService.Current.ShowRewarded("reroll", watched =>
                    {
                        if (!watched || !shop.FreeReroll()) return;
                        AudioPlayer.Play(Sfx.Reroll);
                        if (!Juice.ReduceMotion) v._flipT = 0f;
                    });
                    return;
                }
                bool ok = v._flow.Shop.Reroll();
                AudioPlayer.Play(ok ? Sfx.Reroll : Sfx.Invalid);
                if (ok && !Juice.ReduceMotion) v._flipT = 0f; // M7 E5: the new offers turn over one by one
            }, out v._rerollTitle);
            UiSkin.Sliced(v.RerollButton.image, KitArt.Gui(KitGui.ButtonSecondary), 30f);
            v._rerollTitle.text = "REROLL";
            v._rerollTitle.color = Color.white;
            v._rerollTitle.fontStyle = FontStyle.Bold;
            v._rerollTitle.alignment = TextAnchor.UpperRight;
            var ro = v._rerollTitle.gameObject.AddComponent<Outline>();
            ro.effectColor = new Color32(0x9A, 0x3A, 0x10, 0xFF);
            ro.effectDistance = new Vector2(2f, -2f);
            var rIcon = UiFactory.Image("RerollIcon", v.RerollButton.transform, Color.white);
            rIcon.sprite = KitArt.Gui(KitGui.Reroll);
            rIcon.preserveAspect = true;
            v._rerollIcon = (RectTransform)rIcon.transform;
            v._rerollLabel = UiSkin.CoinChip(v.RerollButton.transform, "CostChip", out v._rerollChip, out v._rerollCoin);
            return v;
        }

        public void Bind(RunFlow flow)
        {
            if (_flow != null) { _flow.Shop.Changed -= Refresh; _flow.Inventory.Changed -= Refresh; }
            _flow = flow;
            _flow.Shop.Changed += Refresh;
            _flow.Inventory.Changed += Refresh;
            Refresh();
        }

        /// <summary>Minimum gap between the REROLL word and the button's right edge.</summary>
        public const float RerollRim = 20f;
        public RectTransform RerollTitle => (RectTransform)_rerollTitle.transform;
        public float RerollTitleWidth => _rerollTitle.preferredWidth;

        public void Layout(float x, float y, float width, float card)
        {
            UiFactory.Place((RectTransform)transform, x, y, width, card);
            float rerollW = Mathf.Min(card * 1.05f, width * 0.27f);
            float offersW = width - rerollW - LayoutMath.Spacing;
            float slot = offersW / 3f;
            _cardW = slot - LayoutMath.Spacing;
            _cardH = card;
            EndFlip();
            float chipH = Mathf.Clamp(card * 0.24f, 30f, 56f);
            float tagH = Mathf.Clamp(chipH * 0.72f, 24f, 40f);
            _tagRow = tagH + chipH * 0.15f + 3f; // M44: smart-shop toys stand above their tag row
            for (int i = 0; i < 3; i++)
            {
                UiFactory.Place((RectTransform)_cards[i].transform, i * slot, 0, slot - LayoutMath.Spacing, card);
                _cardX[i] = i * slot;
                _slotW = slot - LayoutMath.Spacing;
                _iconH = card - chipH - 8f;
                _iconW = Mathf.Min(_slotW, _iconH);
                float cw = Mathf.Min(slot * 0.62f, chipH * 2.6f);
                UiSkin.PlaceChip(_chips[i], (slot - LayoutMath.Spacing - cw) / 2f + chipH * 0.3f, card - chipH, cw, chipH);
                _names[i].fontSize = Mathf.Clamp(Mathf.RoundToInt(card * 0.15f), 14, 28);
                var nr = (RectTransform)_names[i].transform;
                nr.anchorMin = nr.anchorMax = new Vector2(0f, 1f); // the button label was stretched: pin it to the card's top
                nr.pivot = new Vector2(0f, 1f);
                UiFactory.Place(nr, 0f, 2f, _slotW, _names[i].fontSize + 6f); // a name band on top: the icon sits below it
                _names[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                FitName(i);
                PlaceIcon(i); // after the name's font size: the name band depends on it
                // M44: the tag sits on the bottom of the toy, just above the price; LV 2 at the toy's top right.
                float tagW = Mathf.Min(_slotW - 8f, tagH * 4.8f);
                UiFactory.Place(_tags[i].rectTransform, (_slotW - tagW) / 2f, card - chipH * 1.15f - tagH - 3f, tagW, tagH); // clear of the coin, which rides 15% above the chip
                float iconS = tagH - 6f, textW = Mathf.Max(0f, tagW - iconS - tagH * 0.35f - tagH * 0.25f - 4f);
                UiFactory.Place(_tagTexts[i].rectTransform, tagH * 0.35f, 0f, textW, tagH);
                // The words never run into the enemy: shrink them, and on narrow cards say just "VS".
                var tagText = _tagTexts[i];
                tagText.text = "GOOD VS";
                tagText.fontSize = Mathf.Clamp(Mathf.RoundToInt(tagH * 0.58f), 12, 22);
                while (tagText.fontSize > 12 && tagText.preferredWidth > textW) tagText.fontSize -= 1;
                if (tagText.preferredWidth > textW)
                {
                    tagText.text = "VS";
                    tagText.fontSize = Mathf.Clamp(Mathf.RoundToInt(tagH * 0.58f), 12, 22);
                    while (tagText.fontSize > 10 && tagText.preferredWidth > textW) tagText.fontSize -= 1;
                    if (tagText.preferredWidth > textW) tagText.text = ""; // no room for words: the enemy alone
                }
                UiFactory.Place(_tagIcons[i].rectTransform, tagW - iconS - tagH * 0.25f, 3f, iconS, iconS);
                _levelMarks[i].fontSize = Mathf.Clamp(Mathf.RoundToInt(card * 0.15f), 16, 30);
                UiFactory.Place(_levelMarks[i].rectTransform, 4f, _names[i].fontSize + 8f, _slotW - 10f, _levelMarks[i].fontSize + 6f);
            }
            var rr = (RectTransform)RerollButton.transform;
            UiFactory.Place(rr, width - rerollW, 0, rerollW, card);
            UiFactory.Place((RectTransform)_message.transform, 0, -card * 0.55f, offersW, 44f); // over the offers
            UiFactory.Place(_rerollIcon, rerollW * 0.08f, card * 0.08f, rerollW * 0.34f, rerollW * 0.34f);
            var title = (RectTransform)_rerollTitle.transform;
            // Right inset clears the button's painted rim (it was 5%: the word touched the edge).
            float inset = Mathf.Max(RerollRim, rerollW * 0.12f);
            title.offsetMin = new Vector2(rerollW * 0.40f, 0f);
            title.offsetMax = new Vector2(-inset, -card * 0.16f);
            _rerollTitle.horizontalOverflow = HorizontalWrapMode.Overflow; // one word, never wrapped
            float room = rerollW * 0.60f - inset; // "REROLL" in bold is about 4.6 em wide
            _rerollTitle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(rerollW * 0.105f, room / 4.6f)), 10, 28);
            // Too narrow for the word (short screens leave a slim Supplies bar): the reroll icon and cost say it.
            _rerollTitle.text = room / 4.6f >= 12f ? "REROLL" : "";
            float rcw = rerollW * 0.6f, rch = Mathf.Min(chipH, card * 0.3f);
            UiSkin.PlaceChip(_rerollChip, (rerollW - rcw) / 2f + rch * 0.3f, card * 0.56f, rcw, rch);
        }

        /// <summary>The icon fills the card above the price chip, below the name band when the toy shows its name.</summary>
        void PlaceIcon(int i)
        {
            if (_iconH <= 0f) return;
            float band = _names[i].text.Length > 0 ? _names[i].fontSize + 8f : 0f;
            // M44: on smart-shop levels the toy stands half a row higher: the GOOD VS tag only tucks under its lower edge.
            float below = _flow != null && _flow.Balance.ShopRules != null ? _tagRow * 0.5f : 0f;
            float h = _iconH - band - below, w = Mathf.Min(_iconW, h);
            UiFactory.Place((RectTransform)_icons[i].transform, (_slotW - w) / 2f, band, w, h);
        }

        void FitName(int i)
        {
            var t = _names[i];
            if (_cardH <= 0f) return;
            t.fontSize = Mathf.Clamp(Mathf.RoundToInt(_cardH * 0.15f), 14, 28);
            float room = _slotW - 8f;
            while (t.fontSize > 10 && t.preferredWidth > room) t.fontSize -= 1;
            var nr = t.rectTransform;
            nr.sizeDelta = new Vector2(nr.sizeDelta.x, t.fontSize + 6f); // the band follows the size: the icon starts under it
        }

        public void Refresh()
        {
            if (_flow == null) return;
            var shop = _flow.Shop;
            for (int i = 0; i < 3; i++)
            {
                var card = shop.Cards[i];
                bool open = card.Item != null; // M44: no offers while the start kit is being chosen
                _cards[i].gameObject.SetActive(open);
                if (!open) continue;
                _icons[i].sprite = GameArt.Item(card.Item.Id, card.Level);
                _names[i].text = ItemPalette.ShortName(card.Item); // M32 (review): every offer says what it is
                FitName(i);
                PlaceIcon(i);
                _prices[i].text = card.Price.ToString();
                _prices[i].color = card.Price > _flow.Run.Coins ? new Color32(0xFF, 0x9A, 0x8A, 0xFF) : (Color)Color.white;
                char vs = shop.TagFor(i);
                var enemy = vs != '\0' ? KitArt.Enemy(vs) : null;
                _tags[i].gameObject.SetActive(vs != '\0');
                _tagIcons[i].sprite = enemy;
                _tagIcons[i].enabled = enemy != null;
                _levelMarks[i].gameObject.SetActive(card.Level >= 2);
                _levelMarks[i].text = $"LV {card.Level}";
                if (card.Sold && !_sold[i].activeSelf)
                {
                    EndFlip(); // the pop starts from the card's flat resting place, not a mid-flip offset
                    // Flip-in: the offer squeezes and springs back as SOLD lands on it.
                    var tweens = GetComponentInParent<Tweener>();
                    if (tweens != null) tweens.Scale((RectTransform)_cards[i].transform, 0.6f, 1f, 0.3f, Ease.OutBack, centered: true);
                }
                _sold[i].SetActive(card.Sold);
            }
            RerollAd = shop.CanFreeReroll && AdService.Ready;
            _rerollLabel.text = RerollAd ? "AD" : shop.RerollCost.ToString();
            _rerollLabel.color = RerollAd ? Color.white : shop.RerollCost > _flow.Run.Coins ? new Color32(0xFF, 0x9A, 0x8A, 0xFF) : (Color)Color.white;
            if (_rerollCoin != null) _rerollCoin.gameObject.SetActive(!RerollAd);
        }

        /// <summary>Lays every card flat at its resting place (a reroll flip cut short).</summary>
        void EndFlip()
        {
            if (_flipT >= FlipEnd) return;
            _flipT = FlipEnd;
            for (int i = 0; i < 3; i++)
            {
                var rt = (RectTransform)_cards[i].transform;
                rt.localScale = Vector3.one;
                UiFactory.Place(rt, _cardX[i], 0, _cardW, _cardH);
            }
        }

        void OnDisable()
        {
            EndFlip();
            for (int i = 0; i < 3; i++) { _held[i] = -1f; _peeked[i] = false; } // a press cut off by Battle starting
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < 3; i++)
            {
                if (_held[i] < 0f) continue;
                bool was = _held[i] >= HoldSeconds;
                _held[i] += dt;
                if (!was && _held[i] >= HoldSeconds) Hover(i, true);
            }
            if (_messageAge < MessageLife)
            {
                _messageAge += dt;
                var c = _message.color; c.a = Mathf.Clamp01((MessageLife - _messageAge) / 0.4f); _message.color = c;
                if (_messageAge >= MessageLife) _message.gameObject.SetActive(false);
            }
            if (_flipT >= FlipEnd) return;
            _flipT += Time.unscaledDeltaTime;
            for (int i = 0; i < 3; i++)
            {
                float u = Mathf.Clamp01((_flipT - FlipStagger * i) / FlipTime);
                float s = _flipT >= FlipEnd ? 1f : Mathf.Abs(Mathf.Cos(Mathf.PI * u)); // edge-on at the midpoint
                var rt = (RectTransform)_cards[i].transform;
                rt.localScale = new Vector3(s, 1f, 1f);
                UiFactory.Place(rt, _cardX[i] + _cardW * (1f - s) / 2f, 0, _cardW, _cardH);
            }
        }

        /// <summary>M7c: a tap buys at once (no second Buy press); the reason shows over the offers when it can't.</summary>
        void Tap(int i)
        {
            if (_flow == null || _screen.Locked) return;
            if (_peeked[i]) { _peeked[i] = false; return; } // the click ending a long press only peeked
            if (_screen.Detail.gameObject.activeSelf && _screen.Detail.ShownShopCard == i) _screen.Detail.Hide();
            var card = (RectTransform)_cards[i].transform;
            _screen.FlyFrom(i, card.TransformPoint(card.rect.center)); // the bought toy flies from here (E1)
            var result = _flow.Shop.Buy(i);
            _screen.FlyFrom(-1, default); // consumed by the refresh inside Buy, or not needed
            AudioPlayer.Play(result == ShopResult.Ok ? Sfx.Buy : Sfx.Invalid);
            if (result == ShopResult.Ok) return;
            ShowMessage(result switch
            {
                ShopResult.NotEnoughCoins => "Not enough coins",
                ShopResult.StashFull => "Stash full",
                ShopResult.AlreadySold => "Sold",
                _ => "",
            });
            var tweens = GetComponentInParent<Tweener>();
            if (tweens != null) tweens.Scale(card, 0.9f, 1f, 0.2f, Ease.OutBack, centered: true);
        }

        void ShowMessage(string text)
        {
            _message.text = text;
            _message.gameObject.SetActive(true);
            _message.transform.SetAsLastSibling();
            _messageAge = 0f;
        }

        /// <summary>Hover (mouse) or a long press (touch) shows what a card does, without a Buy button.</summary>
        public void Hover(int i, bool on)
        {
            if (_flow == null) return;
            var detail = _screen.Detail;
            if (on) { if (!_screen.Locked) detail.ShowShopCard(_flow.Shop, i); }
            else if (detail.gameObject.activeSelf && detail.ShownShopCard == i) detail.Hide();
        }

        /// <summary>Mouse hover shows the info; a finger's touch-down is not a hover (it waits for the long press).</summary>
        public void PointerEnter(int i, bool touch) { if (!touch) Hover(i, true); }

        void Release(int i)
        {
            if (_held[i] >= HoldSeconds) { _peeked[i] = true; Hover(i, false); }
            _held[i] = -1f;
        }
    }
}
