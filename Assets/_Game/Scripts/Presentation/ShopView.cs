using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>Shop row: 3 level-1 cards (tap → detail with Buy) and a near-square Reroll button (GD 2, 5.1).</summary>
    public sealed class ShopView : MonoBehaviour
    {
        RunFlow _flow;
        PrepareScreen _screen;
        readonly Button[] _cards = new Button[3];
        readonly Text[] _names = new Text[3];
        readonly Image[] _icons = new Image[3];
        readonly Text[] _prices = new Text[3];
        readonly GameObject[] _sold = new GameObject[3];
        Text _rerollLabel;
        bool _rerollIcon;

        public Button RerollButton { get; private set; }
        public string RerollLabel => _rerollLabel.text;
        public Button CardButton(int i) => _cards[i];
        public bool IsShownSold(int i) => _sold[i].activeSelf;

        public static ShopView Create(Transform parent, PrepareScreen screen)
        {
            var rt = UiFactory.Rect("Shop", parent);
            var v = rt.gameObject.AddComponent<ShopView>();
            v._screen = screen;
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                v._cards[i] = UiFactory.Button($"Card{i}", rt, "", Color.white, () => v.Tap(index), out var name);
                UiSkin.Panel(v._cards[i].image, 16f);
                v._names[i] = name;
                var icon = UiFactory.Image("Icon", v._cards[i].transform, Color.white);
                icon.preserveAspect = true;
                UiFactory.Stretch((RectTransform)icon.transform, 22f);
                v._icons[i] = icon;
                name.alignment = TextAnchor.UpperCenter;
                v._prices[i] = UiFactory.Text("Price", v._cards[i].transform, "", 34, TextAnchor.LowerCenter, ItemPalette.Ink);
                UiFactory.Stretch((RectTransform)v._prices[i].transform, 8f);
                var sold = UiFactory.Image("Sold", v._cards[i].transform, new Color(0f, 0f, 0f, 0.55f));
                UiFactory.Stretch((RectTransform)sold.transform);
                var soldText = UiFactory.Text("Label", sold.transform, "SOLD", 34, TextAnchor.MiddleCenter, Color.white);
                UiFactory.Stretch((RectTransform)soldText.transform);
                v._sold[i] = sold.gameObject;
            }
            v.RerollButton = UiFactory.Button("Reroll", rt, "", ItemPalette.Panel, () =>
            {
                if (v._flow == null) return;
                AudioPlayer.Play(v._flow.Shop.Reroll() ? Sfx.Reroll : Sfx.Invalid);
            }, out v._rerollLabel);
            v._rerollLabel.fontSize = 34;
            UiSkin.Panel(v.RerollButton.image, 16f);
            var rerollIcon = KitArt.Gui(KitGui.Reroll);
            if (rerollIcon != null)
            {
                var icon = UiFactory.Image("RerollIcon", v.RerollButton.transform, Color.white);
                icon.sprite = rerollIcon;
                icon.preserveAspect = true;
                var ir = (RectTransform)icon.transform;
                UiFactory.Stretch(ir, 18f);
                ir.offsetMin = new Vector2(18f, 46f); // leave the bottom for the cost
                v._rerollLabel.alignment = TextAnchor.LowerCenter;
                v._rerollIcon = true;
            }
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

        public void Layout(float x, float y, float width, float card)
        {
            float total = 4 * card + 3 * LayoutMath.Spacing;
            UiFactory.Place((RectTransform)transform, x + (width - total) / 2f, y, total, card);
            for (int i = 0; i < 3; i++)
                UiFactory.Place((RectTransform)_cards[i].transform, i * (card + LayoutMath.Spacing), 0, card, card);
            UiFactory.Place((RectTransform)RerollButton.transform, 3 * (card + LayoutMath.Spacing), 0, card, card);
            int font = Mathf.Clamp(Mathf.RoundToInt(card * 0.17f), 14, 32);
            foreach (var n in _names) n.fontSize = font;
            foreach (var p in _prices) p.fontSize = Mathf.RoundToInt(font * 1.15f);
            // The toy sits between its name (top) and price (bottom) instead of under both.
            foreach (var icon in _icons)
            {
                var ir = (RectTransform)icon.transform;
                ir.offsetMin = new Vector2(12f, 8f + Mathf.RoundToInt(font * 1.15f) * 1.1f);
                ir.offsetMax = new Vector2(-12f, -(6f + font * 1.15f));
            }
        }

        public void Refresh()
        {
            if (_flow == null) return;
            var shop = _flow.Shop;
            for (int i = 0; i < 3; i++)
            {
                var card = shop.Cards[i];
                var img = _cards[i].GetComponent<Image>();
                UiSkin.Tint(img, GameArt.HasKitItem(card.Item.Id) ? (Color?)null : Canvas32.Lighten(ItemPalette.For(card.Item.Id), 0.55f));
                _icons[i].sprite = GameArt.Item(card.Item.Id, 1);
                _names[i].text = ItemPalette.ShortName(card.Item);
                _prices[i].text = card.Item.Price.ToString();
                _prices[i].color = card.Item.Price > _flow.Run.Coins ? (Color)ItemPalette.Invalid : ItemPalette.Ink;
                if (card.Sold && !_sold[i].activeSelf)
                {
                    // Flip-in: the card squeezes and springs back as SOLD lands on it.
                    var tweens = GetComponentInParent<Tweener>();
                    if (tweens != null) tweens.Scale((RectTransform)_cards[i].transform, 0.6f, 1f, 0.3f, Ease.OutBack, centered: true);
                }
                _sold[i].SetActive(card.Sold);
            }
            _rerollLabel.text = (_rerollIcon ? "" : "↻ ") + shop.RerollCost;
            _rerollLabel.color = shop.RerollCost > _flow.Run.Coins ? (Color)ItemPalette.Invalid : ItemPalette.Ink;
        }

        void Tap(int i)
        {
            if (_flow == null || _screen.Locked) return;
            var detail = _screen.Detail;
            if (detail.gameObject.activeSelf && detail.ShownShopCard == i) detail.Hide(); // tap again to close
            else detail.ShowShopCard(_flow.Shop, i);
        }
    }
}
