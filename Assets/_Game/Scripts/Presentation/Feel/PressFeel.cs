using UnityEngine;
using UnityEngine.EventSystems;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M35 (step 5): a button dips when pressed and springs back when let go, with a soft tap. Never blocks the click.
    /// Scales on top of the scale the button had when pressed and puts that back exactly. Reduce Motion: sound only.
    /// </summary>
    public sealed class PressFeel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public const float Pressed = 0.92f, DownTime = 0.06f, UpTime = 0.2f;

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
            }
            _active = _held = true;
            _t = 0f;
        }

        public void OnPointerUp(PointerEventData e) => Release();
        public void OnPointerExit(PointerEventData e) { if (_held) Release(); }

        void Release()
        {
            if (!_held) return;
            // Start the spring from wherever the dip got to.
            _held = false;
            _t = 0f;
        }

        void OnDisable()
        {
            if (_active) transform.localScale = _base;
            _active = _held = false;
        }

        void Update()
        {
            if (!_active) return;
            _t += Time.unscaledDeltaTime;
            float k = ScaleAt(_held, _t);
            transform.localScale = new Vector3(_base.x * k, _base.y * k, _base.z);
            if (!_held && _t >= UpTime) { transform.localScale = _base; _active = false; }
        }
    }
}
