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
            float slot = w / 4f, ic = Mathf.Min(h - 12f, slot * 0.3f), gp = Mathf.Min(14f, slot * 0.06f); // narrow bars: smaller icons
            for (int i = 0; i < 4; i++)
            {
                UiFactory.Place(_icons[i].rectTransform, i * slot + gp, (h - ic) / 2f, ic, ic);
                UiFactory.Place(_values[i].rectTransform, i * slot + 2 * gp + ic, 0f, Mathf.Max(0f, slot - ic - 3 * gp), h);
                _values[i].fontSize = Mathf.Clamp(Mathf.RoundToInt(h * 0.66f), 18, 40);
            }
            _fullSize = _values[0].fontSize;
            Fit(0);
        }

        int _fullSize = 40;

        /// <summary>M27 (device check): on wide screens the bag — and this bar — is narrow; values shrink to stay in their slot.</summary>
        void Fit(int i)
        {
            if (_values[i].rectTransform.rect.width <= 0f) return;
            int size = _fullSize; // M59: one size for all four (a long 0.7/s alone looked like a lesser stat)
            foreach (var t in _values)
            {
                t.fontSize = size;
                while (t.fontSize > 12 && t.preferredWidth > t.rectTransform.rect.width) t.fontSize -= 2;
                size = t.fontSize;
            }
            foreach (var t in _values) t.fontSize = size;
        }

        /// <summary>Tests: every value fits its slot.</summary>
        public bool AllFit
        {
            get
            {
                foreach (var t in _values) if (t.preferredWidth > t.rectTransform.rect.width + 1f) return false;
                return true;
            }
        }

        public void Render(BagStats s)
        {
            Set(0, FormatDamage(s.Damage));
            Set(1, FormatSpeed(s.ThrowsPerSecond));
            Set(2, FormatCrit(s.Crit));
            Set(3, s.AntiAir.ToString(CultureInfo.InvariantCulture));
        }

        void Set(int i, string v)
        {
            if (_values[i].text == v) return;
            _values[i].text = v;
            Fit(i); // prepare-time only: the bar is rendered when the bag changes, not per battle frame
        }
    }
}
