using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>HP as number + bar (no hearts, per GD) and coins.</summary>
    public sealed class HudView : MonoBehaviour
    {
        Text _hp;
        Text _coins;
        RectTransform _barFill;
        float _barWidth;

        public static HudView Create(Transform parent)
        {
            var rt = UiFactory.Rect("Hud", parent);
            var view = rt.gameObject.AddComponent<HudView>();
            view._hp = UiFactory.Text("Hp", rt, "", 40, TextAnchor.MiddleLeft, ItemPalette.Ink);
            view._coins = UiFactory.Text("Coins", rt, "", 44, TextAnchor.MiddleRight, ItemPalette.Ink);
            var bar = UiFactory.Image("HpBar", rt, ItemPalette.Panel);
            view._barFill = (RectTransform)UiFactory.Image("Fill", bar.transform, new Color32(0xE2, 0x5B, 0x5B, 0xFF)).transform;
            return view;
        }

        public void Layout(float width)
        {
            var m = LayoutMath.Margin;
            UiFactory.Place((RectTransform)transform, 0, 0, width, LayoutMath.HudHeight);
            UiFactory.Place((RectTransform)_hp.transform, m, m, width * 0.5f, 50);
            _barWidth = width * 0.45f;
            UiFactory.Place((RectTransform)_hp.transform.parent.Find("HpBar"), m, m + 56, _barWidth, 18);
            UiFactory.Place((RectTransform)_coins.transform, width * 0.5f, m, width * 0.5f - m, 60);
        }

        public void Render(RunState run)
        {
            _hp.text = $"HP {run.Hp}/{run.MaxHp}";
            _coins.text = $"Coins {run.Coins}";
            UiFactory.Place(_barFill, 0, 0, _barWidth * run.Hp / Mathf.Max(1, run.MaxHp), 18);
        }
    }
}
