using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M35 (step 5): a popup opens with its dim fading in and its panel springing up from 85% (OutBack). Taps work at once.
    /// The panel's own (fit) scale is the rest scale. Reduce Motion: shown at once.
    /// </summary>
    public sealed class PopIn : MonoBehaviour
    {
        public const float From = 0.85f, PanelTime = 0.26f, DimTime = 0.15f;

        RectTransform _panel;
        Graphic _dim;
        Vector3 _rest, _wrote;
        float _dimAlpha, _t;
        bool _active;

        public bool Active => _active;

        public static PopIn Play(RectTransform panel, Graphic dim, float dimAlpha)
        {
            var host = dim != null ? dim.gameObject : panel.gameObject;
            var p = host.GetComponent<PopIn>();
            if (p == null) p = host.AddComponent<PopIn>(); // not ??: Unity's missing component is not a C# null
            if (p._active) p.Finish();
            p._panel = panel;
            p._dim = dim;
            p._rest = p._wrote = panel.localScale;
            p._dimAlpha = dimAlpha;
            p._t = 0f;
            p._active = !Juice.ReduceMotion;
            p.Apply();
            return p;
        }

        public void Finish()
        {
            if (!_active) return;
            _t = PanelTime;
            Apply();
            _active = false;
        }

        void OnDisable() => Finish();

        void Update()
        {
            if (!_active) return;
            _t += Time.unscaledDeltaTime;
            Apply();
            if (_t >= PanelTime) _active = false;
        }

        void Apply()
        {
            bool done = !_active || _t >= PanelTime;
            float k = done ? 1f : Mathf.LerpUnclamped(From, 1f, Ease.OutBack(_t / PanelTime));
            if (_panel != null)
            {
                if (_panel.localScale != _wrote) _rest = _panel.localScale; // M64: laid out anew while springing in (first frames, rotation)
                _panel.localScale = _wrote = new Vector3(_rest.x * k, _rest.y * k, _rest.z);
            }
            if (_dim != null)
            {
                var c = _dim.color;
                c.a = done ? _dimAlpha : _dimAlpha * Mathf.Clamp01(_t / DimTime);
                _dim.color = c;
                var bleed = _dim.GetComponent<DimBleed>();
                if (bleed != null) bleed.Sync();
            }
        }
    }
}
