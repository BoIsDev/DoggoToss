using DoggoToss.Core;
using UnityEngine;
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

        public Button RerollButton { get; private set; }
        public string RerollLabel => _rerollLabel.text;
        public Button CardButton(int i) => _cards[i];
        public bool IsShownSold(int i) => _sold[i].activeSelf;
        public RectTransform PriceChip(int i) => _chips[i];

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
            }
            v.RerollButton = UiFactory.Button("Reroll", rt, "", new Color32(0xF0, 0x7A, 0x2E, 0xFF), () =>
            {
                if (v._flow == null) return;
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
            v._rerollLabel = UiSkin.CoinChip(v.RerollButton.transform, "CostChip", out v._rerollChip, out _);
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
            for (int i = 0; i < 3; i++)
            {
                UiFactory.Place((RectTransform)_cards[i].transform, i * slot, 0, slot - LayoutMath.Spacing, card);
                _cardX[i] = i * slot;
                float iw = Mathf.Min(slot - LayoutMath.Spacing, card - chipH - 8f);
                UiFactory.Place((RectTransform)_icons[i].transform, (slot - LayoutMath.Spacing - iw) / 2f, 0f, iw, card - chipH - 8f);
                float cw = Mathf.Min(slot * 0.62f, chipH * 2.6f);
                UiSkin.PlaceChip(_chips[i], (slot - LayoutMath.Spacing - cw) / 2f + chipH * 0.3f, card - chipH, cw, chipH);
                _names[i].fontSize = Mathf.Clamp(Mathf.RoundToInt(card * 0.15f), 14, 28);
            }
            var rr = (RectTransform)RerollButton.transform;
            UiFactory.Place(rr, width - rerollW, 0, rerollW, card);
            UiFactory.Place(_rerollIcon, rerollW * 0.08f, card * 0.08f, rerollW * 0.34f, rerollW * 0.34f);
            var title = (RectTransform)_rerollTitle.transform;
            // Right inset clears the button's painted rim (it was 5%: the word touched the edge).
            float inset = Mathf.Max(RerollRim, rerollW * 0.12f);
            title.offsetMin = new Vector2(rerollW * 0.40f, 0f);
            title.offsetMax = new Vector2(-inset, -card * 0.16f);
            _rerollTitle.horizontalOverflow = HorizontalWrapMode.Overflow; // one word, never wrapped
            float room = rerollW * 0.60f - inset; // "REROLL" in bold is about 4.6 em wide
            _rerollTitle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(rerollW * 0.105f, room / 4.6f)), 10, 28);
            float rcw = rerollW * 0.6f, rch = Mathf.Min(chipH, card * 0.3f);
            UiSkin.PlaceChip(_rerollChip, (rerollW - rcw) / 2f + rch * 0.3f, card * 0.56f, rcw, rch);
        }

        public void Refresh()
        {
            if (_flow == null) return;
            var shop = _flow.Shop;
            for (int i = 0; i < 3; i++)
            {
                var card = shop.Cards[i];
                bool kit = GameArt.HasKitItem(card.Item.Id);
                _icons[i].sprite = GameArt.Item(card.Item.Id, 1);
                _names[i].text = kit ? "" : ItemPalette.ShortName(card.Item);
                _prices[i].text = card.Item.Price.ToString();
                _prices[i].color = card.Item.Price > _flow.Run.Coins ? new Color32(0xFF, 0x9A, 0x8A, 0xFF) : (Color)Color.white;
                if (card.Sold && !_sold[i].activeSelf)
                {
                    EndFlip(); // the pop starts from the card's flat resting place, not a mid-flip offset
                    // Flip-in: the offer squeezes and springs back as SOLD lands on it.
                    var tweens = GetComponentInParent<Tweener>();
                    if (tweens != null) tweens.Scale((RectTransform)_cards[i].transform, 0.6f, 1f, 0.3f, Ease.OutBack, centered: true);
                }
                _sold[i].SetActive(card.Sold);
            }
            _rerollLabel.text = shop.RerollCost.ToString();
            _rerollLabel.color = shop.RerollCost > _flow.Run.Coins ? new Color32(0xFF, 0x9A, 0x8A, 0xFF) : (Color)Color.white;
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

        void OnDisable() => EndFlip();

        void Update()
        {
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

        void Tap(int i)
        {
            if (_flow == null || _screen.Locked) return;
            var detail = _screen.Detail;
            var card = (RectTransform)_cards[i].transform;
            _screen.FlyFrom(i, card.TransformPoint(card.rect.center));
            if (detail.gameObject.activeSelf && detail.ShownShopCard == i) detail.Hide(); // tap again to close
            else detail.ShowShopCard(_flow.Shop, i);
        }
    }
}
