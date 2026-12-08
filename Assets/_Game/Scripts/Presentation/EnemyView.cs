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
            v._rim.color = Color.clear;
            v._rim.canvasRenderer.cullTransparentMesh = true; // invisible (no status) rims cost no overdraw
            v._body = UiFactory.Image("Body", rt, Color.white);
            v._body.preserveAspect = true;
            UiFactory.Stretch((RectTransform)v._body.transform);
            v._flash = UiFactory.Image("Flash", rt, new Color(1f, 1f, 1f, 0f));
            v._flash.preserveAspect = true;
            UiFactory.Stretch((RectTransform)v._flash.transform);

            v._label = UiFactory.Text("Code", rt, "", 28, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Stretch((RectTransform)v._label.transform);
            v._label.enabled = false; // art replaces the letter
            var bar = UiFactory.Image("HpBar", rt, new Color32(0x71, 0x5E, 0x46, 0xFF)); // demo colours
            v._hpFill = (RectTransform)UiFactory.Image("Fill", bar.transform, new Color32(0xA1, 0xC7, 0x6C, 0xFF)).transform;
            return v;
        }

        /// <param name="feet">Where the enemy stands (demo: sprite drawn up from its feet, 95% above them).</param>
        int _nativeFacing;

        /// <summary>True when the drawn enemy looks left (at Doggo) or straight at the camera.</summary>
        public bool FacingLeft => _nativeFacing * _body.rectTransform.localScale.x <= 0f;

        /// <summary>Screen y (down) of the feet, used to draw nearer actors on top.</summary>
        public float FeetY { get; private set; }

        public void Show(in EnemyState e, Vector2 feet, float size, Color? rim, float bob = 0f)
        {
            FeetY = feet.y;
            feet.y -= bob;
            if (EnemyId != e.Id)
            {
                EnemyId = e.Id;
                _body.sprite = GameArt.Enemy(e.Def.Code);
                _flash.sprite = GameArt.EnemyFlash(e.Def.Code);
                // Face Doggo: mirror only art drawn looking right (kit) — the procedural fish already looks left.
                _nativeFacing = EnemyLook.NativeFacing(e.Def.Code);
                var face = new Vector3(EnemyLook.Mirror(e.Def.Code) ? -1f : 1f, 1f, 1f);
                _body.rectTransform.localScale = face;
                _flash.rectTransform.localScale = face;
                _flashLeft = 0f;
                _flash.color = new Color(1f, 1f, 1f, 0f);
                _body.color = Color.white;
            }
            // Always enabled; no status = transparent (enabling Graphics mid-battle re-registers them with the canvas).
            _rim.color = rim ?? Color.clear;
            float r = size * 0.22f;
            UiFactory.Place((RectTransform)_rim.transform, -r, -r, size + 2 * r, size + 2 * r);
            UiFactory.Place((RectTransform)_shadow.transform, size * 0.22f, size * 0.9f, size * 0.56f, size * 0.12f);
            gameObject.SetActive(true);
            UiFactory.Place(Rect, feet.x - size / 2f, feet.y - size * 0.95f, size, size);
            _label.fontSize = Mathf.Max(12, Mathf.RoundToInt(size * 0.45f));
            // Demo bar: short and fixed (27 px, boss 45 px at 430 wide → ×2.5), just above the head.
            var bar = (RectTransform)_hpFill.parent;
            bool boss = (e.Def.Skills & EnemySkill.Boss) != 0;
            float bw = boss ? 112f : 68f, bh = 12f;
            UiFactory.Place(bar, (size - bw) / 2f, size * 0.05f - bh - 4f, bw, bh);
            UiFactory.Place(_hpFill, 2f, 2f, (bw - 4f) * Mathf.Clamp01((float)e.Hp / e.MaxHp), bh - 4f);
        }

        public bool ShowsCharge { get; private set; }
        public bool ShowsEnrage { get; private set; }
        public float BodyLean => _body.rectTransform.localEulerAngles.z;
        public float FlashLean => _flash.rectTransform.localEulerAngles.z;

        /// <summary>
        /// Readable skills (GD 7.1): a charging boar leans into its run; an enraged red slime (below half HP, faster)
        /// pulses red. Reduce Motion keeps the tint but drops the lean and pulse.
        /// </summary>
        public void SetMood(bool charging, bool enraged, float time)
        {
            ShowsCharge = charging;
            ShowsEnrage = enraged;
            bool still = Juice.ReduceMotion;
            var lean = new Vector3(0f, 0f, charging && !still ? 9f : 0f);
            _body.rectTransform.localEulerAngles = lean;
            _flash.rectTransform.localEulerAngles = lean; // the white hit flash must cover the leaning body
            float pulse = still ? 0.5f : 0.5f + 0.5f * Mathf.Sin(time * 10f);
            _body.color = enraged ? Color.Lerp(Color.white, new Color(1f, 0.55f, 0.5f, 1f), 0.35f + 0.45f * pulse) : Color.white;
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
