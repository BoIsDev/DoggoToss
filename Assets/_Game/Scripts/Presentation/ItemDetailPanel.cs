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
        public int ShownUid { get; private set; } = -1;

        public static ItemDetailPanel Create(Transform parent, PrepareScreen screen)
        {
            var bg = UiFactory.Image("ItemDetail", parent, new Color(1f, 1f, 1f, 0.95f));
            var panel = bg.gameObject.AddComponent<ItemDetailPanel>();
            panel._screen = screen;
            panel._text = UiFactory.Text("Text", bg.transform, "", 30, TextAnchor.UpperLeft, ItemPalette.Ink);
            panel._text.resizeTextForBestFit = true;
            panel._text.resizeTextMinSize = 14;
            panel._text.resizeTextMaxSize = 30;
            panel._text.verticalOverflow = VerticalWrapMode.Truncate;
            UiFactory.Stretch((RectTransform)panel._text.transform, 16f);
            bg.gameObject.SetActive(false);
            return panel;
        }

        public void Layout(float x, float y, float w, float h) => UiFactory.Place((RectTransform)transform, x, y, w, h);

        public void Show(int uid)
        {
            var run = _screen.Run;
            var item = run.Bag.Get(uid) ?? (run.Stash.TryFind(uid, out var slot) ? run.Stash.Get(slot) : null);
            if (item == null) { Hide(); return; }

            ShownUid = uid;
            _text.text = Describe(item);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            _screen.Backpack.ClearHighlight();
            if (item.Def.Kind == ItemKind.Support)
                foreach (var kv in _screen.CurrentBuffs.Where(kv => kv.Value.SourceUids.Contains(uid)))
                    foreach (var c in run.Bag.CellsOf(kv.Key)) _screen.Backpack.Highlight(c, ItemPalette.Buff);
        }

        public void Hide()
        {
            if (ShownUid >= 0) _screen.Backpack.ClearHighlight();
            ShownUid = -1;
            gameObject.SetActive(false);
        }

        string Describe(ItemInstance item)
        {
            var d = item.Def;
            var sb = new StringBuilder();
            sb.AppendLine($"<b>{d.Name}</b>   Level {item.Level}");
            sb.AppendLine($"Sell {_screen.Service.SellPrice(item.Uid)}   Size {d.Footprint.Width}×{d.Footprint.Height}");
            if (d.Kind == ItemKind.Attack)
            {
                float dmg = d.BaseDamage * BalanceDef.LevelMultiplier(item.Level);
                sb.AppendLine($"Damage {dmg:0.#}   Cooldown {d.Cooldown:0.##}s   Range {d.Range:0.##}   {(d.Targets == TargetMask.GroundAndAir ? "Ground + Air" : "Ground")}");
                if (_screen.CurrentBuffs.TryGetValue(item.Uid, out var b))
                {
                    sb.Append("Buffed:");
                    if (b.CdReduction > 0) sb.Append($" −{ItemPalette.Percent(b.CdReduction)} cooldown");
                    if (b.DmgBonus > 0) sb.Append($" +{ItemPalette.Percent(b.DmgBonus)} damage");
                    if (b.CritBonus > 0) sb.Append($" +{ItemPalette.Percent(b.CritBonus)} crit");
                    sb.AppendLine();
                }
            }
            else
            {
                float cd = d.LevelStat(StatKeys.CdReduction, item.Level);
                float dmg = d.LevelStat(StatKeys.DmgBonus, item.Level);
                float crit = d.LevelStat(StatKeys.CritBonus, item.Level);
                sb.Append("Adjacent attack items:");
                if (cd > 0) sb.Append($" −{ItemPalette.Percent(cd)} cooldown");
                if (dmg > 0) sb.Append($" +{ItemPalette.Percent(dmg)} damage +{ItemPalette.Percent(crit)} crit");
                sb.AppendLine();
            }
            var skills = d.LevelStats
                .Where(kv => kv.Key != StatKeys.CdReduction && kv.Key != StatKeys.DmgBonus && kv.Key != StatKeys.CritBonus)
                .Select(kv => $"{kv.Key} {kv.Value[item.Level - 1]:0.##}");
            sb.Append(string.Join("   ", skills));
            return sb.ToString().TrimEnd();
        }
    }
}
