using System.Globalization;
using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M7c: the backpack's power right above its panel — damage per volley, throws per second, crit chance and
    /// anti-air toys, each with an icon. Lives under the backpack so it slides with it between Prepare and Battle.
    /// </summary>
    public sealed class BagStatsBar : MonoBehaviour
    {
        readonly Text[] _values = new Text[4];
        readonly Image[] _icons = new Image[4];
        Image _back;

        public string DamageText => _values[0].text;
        public string SpeedText => _values[1].text;
        public string CritText => _values[2].text;
        public string AirText => _values[3].text;

        public static string FormatDamage(float v) => Mathf.RoundToInt(v).ToString(CultureInfo.InvariantCulture);
        public static string FormatSpeed(float v) => v.ToString("0.0", CultureInfo.InvariantCulture) + "/s";
        public static string FormatCrit(float v) => Mathf.RoundToInt(v * 100f) + "%";

        public static BagStatsBar Create(Transform backpack)
        {
            var rt = UiFactory.Rect("BagStats", backpack);
            var bar = rt.gameObject.AddComponent<BagStatsBar>();
            bar._back = UiFactory.Image("Back", rt, new Color(0.24f, 0.13f, 0.05f, 0.72f));
            bar._back.raycastTarget = false;
            UiFactory.Stretch(bar._back.rectTransform);
            var track = KitArt.Gui(KitGui.HpTrack); // the HUD's rounded wooden track, so the row matches the pills
            if (track != null) { UiSkin.Sliced(bar._back, track, 20f); bar._back.color = Color.white; }
            for (int i = 0; i < 4; i++)
            {
                bar._icons[i] = UiFactory.Image("Icon" + i, rt, Color.white);
                bar._icons[i].sprite = ProceduralArt.StatIcon(i);
                bar._icons[i].preserveAspect = true;
                bar._icons[i].raycastTarget = false;
                var t = UiFactory.Text("Value" + i, rt, "", 30, TextAnchor.MiddleLeft, Color.white);
                t.fontStyle = FontStyle.Bold;
                t.raycastTarget = false;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                var o = t.gameObject.AddComponent<Outline>();
                o.effectColor = new Color32(0x2E, 0x1A, 0x0C, 0xFF);
                o.effectDistance = new Vector2(2f, -2f);
                bar._values[i] = t;
            }
            return bar;
        }

        /// <summary>Spans the backpack panel's width, <paramref name="above"/> units over the grid's top edge.</summary>
        public void Layout(float gridWidth, float above)
        {
            float pad = LayoutMath.PanelPad, h = LayoutMath.StatsHeight, w = gridWidth + 2f * pad;
            UiFactory.Place((RectTransform)transform, -pad, -above, w, h);
            float slot = w / 4f, ic = h - 12f;
            for (int i = 0; i < 4; i++)
            {
                UiFactory.Place(_icons[i].rectTransform, i * slot + 14f, 6f, ic, ic);
                UiFactory.Place(_values[i].rectTransform, i * slot + 22f + ic, 0f, slot - ic - 26f, h);
                _values[i].fontSize = Mathf.Clamp(Mathf.RoundToInt(h * 0.66f), 18, 40);
            }
        }

        public void Render(BagStats s)
        {
            Set(0, FormatDamage(s.Damage));
            Set(1, FormatSpeed(s.ThrowsPerSecond));
            Set(2, FormatCrit(s.Crit));
            Set(3, s.AntiAir.ToString(CultureInfo.InvariantCulture));
        }

        void Set(int i, string v) { if (_values[i].text != v) _values[i].text = v; }
    }
}
