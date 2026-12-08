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
        Image _flash;
        float _flashLeft;
        public int Stamp;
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
            v._flash = UiFactory.Image("Flash", rt, new Color(1f, 1f, 1f, 0f));
            v._flash.preserveAspect = true;
            UiFactory.Stretch((RectTransform)v._flash.transform);
            v._label = UiFactory.Text("Code", rt, "", 28, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Stretch((RectTransform)v._label.transform);
            v._label.enabled = false; // art replaces the letter
            var bar = UiFactory.Image("HpBar", rt, new Color(0f, 0f, 0f, 0.35f));
            v._hpFill = (RectTransform)UiFactory.Image("Fill", bar.transform, new Color32(0x6B, 0xD1, 0x6B, 0xFF)).transform;
            return v;
        }

        /// <param name="feet">Where the enemy stands (demo: sprite drawn up from its feet, 95% above them).</param>
        public void Show(in EnemyState e, Vector2 feet, float size, Color? rim)
        {
            if (EnemyId != e.Id)
            {
                EnemyId = e.Id;
                _body.sprite = GameArt.Enemy(e.Def.Code);
                _flash.sprite = GameArt.EnemyFlash(e.Def.Code);
                _flashLeft = 0f;
                _flash.color = new Color(1f, 1f, 1f, 0f);
                _body.color = Color.white;
                _label.text = e.Def.Code.ToString();
            }
            _rim.enabled = rim.HasValue;
            if (rim.HasValue) _rim.color = rim.Value;
            float r = size * 0.22f;
            UiFactory.Place((RectTransform)_rim.transform, -r, -r, size + 2 * r, size + 2 * r);
            UiFactory.Place((RectTransform)_shadow.transform, size * 0.22f, size * 0.9f, size * 0.56f, size * 0.12f);
            gameObject.SetActive(true);
            UiFactory.Place(Rect, feet.x - size / 2f, feet.y - size * 0.95f, size, size);
            _label.fontSize = Mathf.Max(12, Mathf.RoundToInt(size * 0.45f));
            var bar = (RectTransform)_hpFill.parent;
            UiFactory.Place(bar, 0, -10, size, 6);
            UiFactory.Place(_hpFill, 0, 0, size * Mathf.Clamp01((float)e.Hp / e.MaxHp), 6);
        }

        /// <summary>White hit flash for 70 ms (prompt §10).</summary>
        public void Flash() => _flashLeft = 0.07f;

        void Update()
        {
            if (_flashLeft <= 0f) return;
            _flashLeft -= Time.unscaledDeltaTime;
            _flash.color = new Color(1f, 1f, 1f, Mathf.Clamp01(_flashLeft / 0.07f) * 0.85f);
        }

        public void Hide()
        {
            EnemyId = -1;
            gameObject.SetActive(false);
        }
    }
}
