using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>Rough enemy: tinted disc with its code letter and a small HP bar.</summary>
    public sealed class EnemyView : MonoBehaviour
    {
        Image _body;
        Text _label;
        RectTransform _hpFill;
        public int EnemyId { get; private set; } = -1;
        public RectTransform Rect => (RectTransform)transform;

        public static EnemyView Create(Transform parent)
        {
            var rt = UiFactory.Rect("Enemy", parent);
            var v = rt.gameObject.AddComponent<EnemyView>();
            v._body = UiFactory.Image("Body", rt, Color.white);
            v._body.sprite = UiFactory.Circle;
            UiFactory.Stretch((RectTransform)v._body.transform);
            v._label = UiFactory.Text("Code", rt, "", 28, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Stretch((RectTransform)v._label.transform);
            var bar = UiFactory.Image("HpBar", rt, new Color(0f, 0f, 0f, 0.35f));
            v._hpFill = (RectTransform)UiFactory.Image("Fill", bar.transform, new Color32(0x6B, 0xD1, 0x6B, 0xFF)).transform;
            return v;
        }

        public void Show(in EnemyState e, Vector2 center, float size)
        {
            if (EnemyId != e.Id)
            {
                EnemyId = e.Id;
                _body.color = ColorFor(e.Def.Code);
                _label.text = e.Def.Code.ToString();
            }
            gameObject.SetActive(true);
            UiFactory.Place(Rect, center.x - size / 2f, center.y - size / 2f, size, size);
            _label.fontSize = Mathf.Max(12, Mathf.RoundToInt(size * 0.45f));
            var bar = (RectTransform)_hpFill.parent;
            UiFactory.Place(bar, 0, -10, size, 6);
            UiFactory.Place(_hpFill, 0, 0, size * Mathf.Clamp01((float)e.Hp / e.MaxHp), 6);
        }

        public void Hide()
        {
            EnemyId = -1;
            gameObject.SetActive(false);
        }

        static Color ColorFor(char code)
        {
            switch (code)
            {
                case 'B': return new Color32(0x4A, 0x90, 0xE2, 0xFF);
                case 'R': return new Color32(0xE0, 0x4F, 0x4F, 0xFF);
                case 'M': return new Color32(0x9A, 0x6A, 0x3A, 0xFF);
                default: return new Color32(0x70, 0x70, 0x80, 0xFF);
            }
        }
    }
}
