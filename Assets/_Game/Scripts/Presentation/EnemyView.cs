using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>Rough enemy: tinted disc with its code letter and a small HP bar.</summary>
    public sealed class EnemyView : MonoBehaviour
    {
        Image _shadow;
        Image _rim;
        Image _body;
        Text _label;
        RectTransform _hpFill;
        public int EnemyId { get; private set; } = -1;
        public RectTransform Rect => (RectTransform)transform;

        public static EnemyView Create(Transform parent)
        {
            var rt = UiFactory.Rect("Enemy", parent);
            var v = rt.gameObject.AddComponent<EnemyView>();
            v._shadow = UiFactory.Image("Shadow", rt, Color.white);
            v._shadow.sprite = ProceduralArt.Shadow;
            v._rim = UiFactory.Image("Rim", rt, Color.white);
            v._rim.sprite = ProceduralArt.Particle;
            v._body = UiFactory.Image("Body", rt, Color.white);
            v._body.preserveAspect = true;
            UiFactory.Stretch((RectTransform)v._body.transform);
            v._label = UiFactory.Text("Code", rt, "", 28, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Stretch((RectTransform)v._label.transform);
            v._label.enabled = false; // art replaces the letter
            var bar = UiFactory.Image("HpBar", rt, new Color(0f, 0f, 0f, 0.35f));
            v._hpFill = (RectTransform)UiFactory.Image("Fill", bar.transform, new Color32(0x6B, 0xD1, 0x6B, 0xFF)).transform;
            return v;
        }

        public void Show(in EnemyState e, Vector2 center, float size, Color? rim)
        {
            if (EnemyId != e.Id)
            {
                EnemyId = e.Id;
                _body.sprite = ProceduralArt.Enemy(e.Def.Code);
                _body.color = Color.white;
                _label.text = e.Def.Code.ToString();
            }
            _rim.enabled = rim.HasValue;
            if (rim.HasValue) _rim.color = rim.Value;
            float r = size * 0.22f;
            UiFactory.Place((RectTransform)_rim.transform, -r, -r, size + 2 * r, size + 2 * r);
            UiFactory.Place((RectTransform)_shadow.transform, size * 0.08f, size * 0.78f, size * 0.84f, size * 0.3f);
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
    }
}
