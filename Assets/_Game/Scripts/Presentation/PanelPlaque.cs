using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// The spot of a panel's name plaque ("BACKPACK"). The painted plaque starts as its child; <see cref="Lift"/> moves
    /// it to a layer drawn above the items, and from then on it follows this spot (position, size, visibility) so an
    /// item in the top row or a merge pop never covers the name.
    /// </summary>
    public sealed class PanelPlaque : MonoBehaviour
    {
        public RectTransform Visual { get; private set; }
        public Text Label { get; private set; }
        RectTransform Rect => (RectTransform)transform;
        bool _lifted;

        public static PanelPlaque Create(RectTransform spot, RectTransform visual, Text label)
        {
            var p = spot.gameObject.AddComponent<PanelPlaque>();
            p.Visual = visual;
            p.Label = label;
            return p;
        }

        /// <summary>Moves the plaque under <paramref name="layer"/> (keeps following this spot).</summary>
        public void Lift(Transform layer)
        {
            Visual.SetParent(layer, false);
            Visual.anchorMin = Visual.anchorMax = Visual.pivot = new Vector2(0.5f, 0.5f);
            _lifted = true;
            Visual.gameObject.SetActive(isActiveAndEnabled);
            Sync();
        }

        void OnEnable() { if (_lifted && Visual != null) { Visual.gameObject.SetActive(true); Sync(); } }
        void OnDisable() { if (_lifted && Visual != null) Visual.gameObject.SetActive(false); }
        void OnDestroy() { if (_lifted && Visual != null) Destroy(Visual.gameObject); }
        void LateUpdate() { if (_lifted) Sync(); }

        public void Sync()
        {
            if (!_lifted || Visual == null) return;
            var parent = (RectTransform)Visual.parent;
            var c = new Vector3[4];
            Rect.GetWorldCorners(c);
            Vector2 a = parent.InverseTransformPoint(c[0]), b = parent.InverseTransformPoint(c[2]);
            Visual.localPosition = (a + b) / 2f;
            Visual.sizeDelta = b - a;
            Visual.localScale = Vector3.one;
        }
    }
}
