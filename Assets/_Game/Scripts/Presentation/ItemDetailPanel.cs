using System.Linq;
using System.Text;
using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>Opened by tapping an item: name, level, sell price, size, stats or support buff (GD 9.1).</summary>
    public sealed class ItemDetailPanel : MonoBehaviour
    {
        PrepareScreen _screen;
        Text _text;
        Text _error;
        Text _buyLabel;
        ShopService _shop;
        int _shopCard = -1;
        public int ShownUid { get; private set; } = -1;
        public Button BuyButton { get; private set; }
        public Button CloseButton { get; private set; }
        public int ShownShopCard => _shopCard;
        public string BuyLabel => _buyLabel.text;
        public string ErrorText => _error.text;
        public string Body => _text.text;
        public RectTransform BodyRect => (RectTransform)_text.transform;

        public static ItemDetailPanel Create(Transform parent, PrepareScreen screen)
        {
            var bg = UiFactory.Image("ItemDetail", parent, Color.white, raycast: true); // opaque: nothing shows through
            var panel = bg.gameObject.AddComponent<ItemDetailPanel>();
            panel._screen = screen;
            UiSkin.Panel(bg, Frame);
            panel._text = UiFactory.Text("Text", bg.transform, "", 30, TextAnchor.UpperLeft, ItemPalette.Ink);
            panel._text.resizeTextForBestFit = false; // sized to the text (Fit); shrinks only if the strip is too short
            panel._text.resizeTextMinSize = 14;
            panel._text.resizeTextMaxSize = 30;
            panel._text.verticalOverflow = VerticalWrapMode.Truncate;
            UiFactory.Stretch((RectTransform)panel._text.transform, 16f);
            panel.BuyButton = UiFactory.Button("Buy", bg.transform, "", ItemPalette.Valid, panel.BuyShown, out panel._buyLabel);
            panel._buyLabel.fontSize = 40;
            UiSkin.Primary(panel.BuyButton);
            panel._error = UiFactory.Text("Error", bg.transform, "", 28, TextAnchor.MiddleRight, new Color32(0xC0, 0x30, 0x30, 0xFF));
            panel.BuyButton.gameObject.SetActive(false);
            panel.CloseButton = UiFactory.Button("Close", bg.transform, "✕", ItemPalette.Panel, panel.Hide, out var x);
            x.fontSize = 36;
            UiSkin.Icon(panel.CloseButton, KitGui.Close);
            bg.gameObject.SetActive(false);
            return panel;
        }

        Rect _area;

        /// <summary>The strip the panel may use; it sits at the strip's bottom (on the stats row), as tall as its text.</summary>
        public void Layout(float x, float y, float w, float h)
        {
            _area = new Rect(x, y, w, h);
            Fit();
        }

        /// <summary>M11: the panel's height follows its text (user: "auto size theo text"), docked at the area's bottom.</summary>
        void Fit()
        {
            float x = _area.x, w = _area.width, max = _area.height;
            if (w <= 0f) return;
            float textW = w - Pad - (Pad + CloseSize + 8f);
            _text.resizeTextForBestFit = false;
            var settings = _text.GetGenerationSettings(new Vector2(textW, 0f));
            float pref = _text.cachedTextGeneratorForLayout.GetPreferredHeight(_text.text, settings) / _text.pixelsPerUnit;
            float h = Mathf.Clamp(pref + 2 * Pad, 2 * Pad + CloseSize, max);
            if (pref + 2 * Pad > max) _text.resizeTextForBestFit = true; // a very short strip: shrink the words instead
            float y = _area.y + max - h;
            UiFactory.Place((RectTransform)transform, x, y, w, h);
            float bh = Mathf.Min(96f, h * 0.35f);
            UiFactory.Place((RectTransform)BuyButton.transform, w - Pad - 320f, h - Pad - bh, 320f, bh);
            UiFactory.Place((RectTransform)_error.transform, Pad, h - Pad - bh, w - 2 * Pad - 330f, bh);
            UiFactory.Place((RectTransform)CloseButton.transform, w - Pad - CloseSize, Pad, CloseSize, CloseSize);
            // Text clears the painted frame on every side and the ✕ on the right.
            var tr = (RectTransform)_text.transform;
            tr.offsetMin = new Vector2(Pad, Pad);
            tr.offsetMax = new Vector2(-(Pad + CloseSize + 8f), -Pad);
        }

        /// <summary>Inner margin: the panel frame is <see cref="Frame"/> thick, content keeps 10 more off it.</summary>
        public const float Frame = 24f, Pad = Frame + 10f, CloseSize = 60f;

        /// <summary>Shop card detail (GD 9.2 tutorial: "pick a shop item to see its price") with a Buy button.</summary>
        public void ShowShopCard(ShopService shop, int card)
        {
            Hide();
            var item = shop.Cards[card].Item;
            if (item == null) return; // M44: no shop yet (the kit is being chosen)
            _shop = shop;
            _shopCard = card;
            _text.text = Describe(item, shop.Cards[card].Level, null, null, shop.Cards[card].Price); // M44: a level-2 deal shows its level-2 stats
            Fit();
            _error.text = "";
            BuyButton.gameObject.SetActive(false); // M7c: info only — tapping the card buys
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        void RefreshBuy()
        {
            var card = _shop.Cards[_shopCard];
            _buyLabel.text = card.Sold ? "Sold" : $"Buy {card.Price}";
            BuyButton.interactable = true; // errors are explained in place rather than silently disabled
        }

        void BuyShown()
        {
            if (_shop == null || _shopCard < 0) return;
            var result = _shop.Buy(_shopCard);
            AudioPlayer.Play(result == ShopResult.Ok ? Sfx.Buy : Sfx.Invalid);
            _error.text = result switch
            {
                ShopResult.Ok => "",
                ShopResult.NotEnoughCoins => "Not enough coins",
                ShopResult.StashFull => "Stash full",
                ShopResult.AlreadySold => "Sold",
                _ => "",
            };
            RefreshBuy();
        }

        public void Show(int uid)
        {
            var run = _screen.Run;
            var item = run.Bag.Get(uid) ?? (run.Stash.TryFind(uid, out var slot) ? run.Stash.Get(slot) : null);
            if (item == null) { Hide(); return; }

            HideShop();
            ShownUid = uid;
            _text.text = Describe(item.Def, item.Level, _screen.Service.SellPrice(item.Uid),
                _screen.CurrentBuffs.TryGetValue(item.Uid, out var buffs) ? buffs : (Buffs?)null);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Fit();

            _screen.Backpack.ClearHighlight();
            if (item.Def.Kind == ItemKind.Support)
                foreach (var kv in _screen.CurrentBuffs.Where(kv => kv.Value.SourceUids.Contains(uid)))
                    foreach (var c in run.Bag.CellsOf(kv.Key)) _screen.Backpack.Highlight(c, ItemPalette.Buff);
        }

        public void Hide()
        {
            if (ShownUid >= 0) _screen.Backpack.ClearHighlight();
            ShownUid = -1;
            HideShop();
            gameObject.SetActive(false);
        }

        void HideShop()
        {
            _shop = null;
            _shopCard = -1;
            if (BuyButton != null) BuyButton.gameObject.SetActive(false);
            if (_error != null) _error.text = "";
        }

        static string Describe(ItemDef d, int level, int? sellPrice, Buffs? buffs, int? shopPrice = null)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"<b>{d.Name}</b>   Level {level}");
            sb.AppendLine(sellPrice.HasValue
                ? $"Sell {sellPrice.Value}   Size {d.Footprint.Width}×{d.Footprint.Height}"
                : $"Price {shopPrice ?? d.Price}   Size {d.Footprint.Width}×{d.Footprint.Height}");
            if (d.Kind == ItemKind.Attack)
            {
                float dmg = d.BaseDamage * BalanceDef.LevelMultiplier(level);
                sb.AppendLine($"Damage {dmg:0.#}   Cooldown {d.Cooldown:0.##}s   Range {d.Range:0.##}   {(d.Targets == TargetMask.GroundAndAir ? "Ground + Air" : "Ground")}");
                if (buffs.HasValue)
                {
                    var b = buffs.Value;
                    sb.Append("Buffed:");
                    if (b.CdReduction > 0) sb.Append($" −{ItemPalette.Percent(b.CdReduction)} cooldown");
                    if (b.DmgBonus > 0) sb.Append($" +{ItemPalette.Percent(b.DmgBonus)} damage");
                    if (b.CritBonus > 0) sb.Append($" +{ItemPalette.Percent(b.CritBonus)} crit");
                    sb.AppendLine();
                }
            }
            else
            {
                float cd = d.LevelStat(StatKeys.CdReduction, level);
                float dmg = d.LevelStat(StatKeys.DmgBonus, level);
                float crit = d.LevelStat(StatKeys.CritBonus, level);
                sb.Append("Adjacent attack items:");
                if (cd > 0) sb.Append($" −{ItemPalette.Percent(cd)} cooldown");
                if (dmg > 0) sb.Append($" +{ItemPalette.Percent(dmg)} damage +{ItemPalette.Percent(crit)} crit");
                sb.AppendLine();
            }
            var skills = d.LevelStats
                .Where(kv => kv.Key != StatKeys.CdReduction && kv.Key != StatKeys.DmgBonus && kv.Key != StatKeys.CritBonus)
                .Select(kv => SkillText(kv.Key, kv.Value[level - 1]));
            sb.Append(string.Join("   ", skills));
            return sb.ToString().TrimEnd();
        }

        /// <summary>A skill stat in player words ("Bounces 2", "10% crit"), never the raw data key.</summary>
        public static string SkillText(string key, float v) => key switch
        {
            StatKeys.MaxTargets => $"Hits {v:0} enemies",
            StatKeys.MaxBounces => $"Bounces {v:0}",
            StatKeys.HealPerKill => $"+{v:0} HP per kill",
            StatKeys.CritChance => $"{ItemPalette.Percent(v)} crit",
            StatKeys.SlowDuration => $"Slow {v:0.##}s",
            StatKeys.RootDuration => $"Root {v:0.##}s",
            StatKeys.PushDistance => $"Knockback {v:0.##}",
            StatKeys.Pellets => $"{v:0} pellets",
            StatKeys.Weaken => $"Weaken +{ItemPalette.Percent(v)} damage taken",
            _ => $"{key} {v:0.##}",
        };
    }
}
