using UnityEngine;
using UnityEngine.EventSystems;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M35 (step 5): a button dips when pressed and springs back when let go, with a soft tap. Never blocks the click.
    /// Scales on top of the scale the button had when pressed and puts that back exactly. Reduce Motion: sound only.
    /// M55 (user's pick "Lóe trắng"): the dip is about the button's middle (buttons pivot top-left) and the button's
    /// face flashes white while held, fading as it springs back. The flash sits under the label, so the text stays crisp.
    /// </summary>
    public sealed class PressFeel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public const float Pressed = 0.93f, DownTime = 0.06f, UpTime = 0.2f, FlashPeak = 0.55f, FlashFade = 0.25f;

        /// <summary>White flash alpha <paramref name="t"/> s after the press (held) or after the release (not held).</summary>
        public static float FlashAt(bool held, float t, float from)
        {
            if (held) return Mathf.Lerp(0f, FlashPeak, Mathf.Clamp01(t / DownTime));
            return t >= FlashFade ? 0f : Mathf.Lerp(from, 0f, Ease.OutCubic(t / FlashFade));
        }

        static Material _flashMat;
        UnityEngine.UI.Image _flash;
        Vector2 _basePos;
        float _flashFrom;
        public float FlashAlpha => _flash != null ? _flash.color.a : 0f;

        /// <summary>Scale factor <paramref name="t"/> s after the press (held) or after the release (not held).</summary>
        public static float ScaleAt(bool held, float t)
        {
            if (held) return Mathf.Lerp(1f, Pressed, Ease.OutCubic(Mathf.Clamp01(t / DownTime)));
            if (t >= UpTime) return 1f;
            return Mathf.LerpUnclamped(Pressed, 1f, Ease.OutBack(Mathf.Clamp01(t / UpTime)));
        }

        Vector3 _base;
        bool _held, _active;
        float _t;

        public bool Active => _active;

        public void OnPointerDown(PointerEventData e)
        {
            var b = GetComponent<UnityEngine.UI.Selectable>();
            if (b != null && !b.IsInteractable()) return;
            AudioPlayer.Play(Sfx.Pick, 1.15f);
            if (Juice.ReduceMotion) return;
            if (!_active)
            {
                // A pop still running on this button would be captured half-way and left there (review M35): end it first.
                var tw = GetComponentInParent<Tweener>();
                if (tw != null && transform is RectTransform rt) tw.Complete(rt);
                _base = transform.localScale;
                if (transform is RectTransform r) _basePos = r.anchoredPosition;
            }
            EnsureFlash();
            _active = _held = true;
            _t = 0f;
        }

        public void OnPointerUp(PointerEventData e) => Release();
        public void OnPointerExit(PointerEventData e) { if (_held) Release(); }

        void Release()
        {
            if (!_held) return;
            // Start the spring from wherever the dip got to.
            _flashFrom = FlashAlpha;
            _held = false;
            _t = 0f;
        }

        void OnDisable()
        {
            if (_active) Put(1f);
            SetFlash(0f);
            _active = _held = false;
        }

        /// <summary>A white copy of the button's face, just above it and under its label and icons.</summary>
        void EnsureFlash()
        {
            if (_flash != null) return;
            var face = GetComponent<UnityEngine.UI.Image>();
            if (face == null || face.sprite == null) return;
            if (_flashMat == null)
            {
                var shader = Resources.Load<Shader>("Shaders/UIFlash");
                if (shader == null) return;
                _flashMat = new Material(shader) { name = "UIFlash" };
            }
            _flash = UiFactory.Image("PressFlash", transform, new Color(1f, 1f, 1f, 0f));
            _flash.sprite = face.sprite;
            _flash.type = face.type;
            _flash.preserveAspect = face.preserveAspect;
            _flash.pixelsPerUnitMultiplier = face.pixelsPerUnitMultiplier;
            _flash.material = _flashMat;
            _flash.raycastTarget = false;
            UiFactory.Stretch(_flash.rectTransform);
            _flash.transform.SetSiblingIndex(0);
        }

        void SetFlash(float a)
        {
            if (_flash == null) return;
            if (_flash.sprite != GetComponent<UnityEngine.UI.Image>()?.sprite) _flash.sprite = GetComponent<UnityEngine.UI.Image>().sprite;
            var c = _flash.color;
            if (Mathf.Approximately(c.a, a)) return;
            c.a = a;
            _flash.color = c;
        }

        /// <summary>Scale by <paramref name="k"/> about the middle: the corner pivot is moved to keep the centre still.</summary>
        void Put(float k)
        {
            transform.localScale = new Vector3(_base.x * k, _base.y * k, _base.z);
            if (transform is RectTransform r)
            {
                var size = Vector2.Scale(r.rect.size, new Vector2(_base.x, _base.y));
                r.anchoredPosition = _basePos + Vector2.Scale(new Vector2(0.5f, 0.5f) - r.pivot, size) * (1f - k);
            }
        }

        void Update()
        {
            if (!_active) return;
            _t += Time.unscaledDeltaTime;
            Put(ScaleAt(_held, _t));
            SetFlash(FlashAt(_held, _t, _flashFrom));
            if (!_held && _t >= Mathf.Max(UpTime, FlashFade)) { Put(1f); SetFlash(0f); _active = false; }
        }
    }
}
