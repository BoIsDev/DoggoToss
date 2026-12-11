using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M27 (device check): a popup's dim covers the safe-area stage, so on phones with a notch / Dynamic Island / home
    /// indicator the bands outside it stayed bright. Four strips just outside the dim copy its colour and fill those bands.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class DimBleed : MonoBehaviour
    {
        const float Far = 4000f;
        Graphic _dim;
        readonly Image[] _strips = new Image[4];
        Color _shown = new Color(0, 0, 0, -1f);

        public static void Add(Graphic dim) => dim.gameObject.AddComponent<DimBleed>();

        /// <summary>Tests: the strips' colour (the dim's).</summary>
        public Color StripColor => _strips[0].color;

        void Awake()
        {
            _dim = GetComponent<Graphic>();
            for (int i = 0; i < 4; i++)
            {
                var s = UiFactory.Image("Bleed" + i, transform, Color.clear);
                s.raycastTarget = false;
                var rt = s.rectTransform;
                rt.SetAsFirstSibling();
                rt.pivot = new Vector2(0.5f, 0.5f);
                switch (i)
                {
                    case 0: rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.offsetMin = new Vector2(-Far, 0f); rt.offsetMax = new Vector2(Far, Far); break; // above
                    case 1: rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(1f, 0f); rt.offsetMin = new Vector2(-Far, -Far); rt.offsetMax = new Vector2(Far, 0f); break; // below
                    case 2: rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(0f, 1f); rt.offsetMin = new Vector2(-Far, 0f); rt.offsetMax = Vector2.zero; break; // left
                    default: rt.anchorMin = new Vector2(1f, 0f); rt.anchorMax = new Vector2(1f, 1f); rt.offsetMin = Vector2.zero; rt.offsetMax = new Vector2(Far, 0f); break; // right
                }
                _strips[i] = s;
            }
            Sync();
        }

        void LateUpdate() => Sync();

        /// <summary>Copies the dim's colour now (a fade must not leave the bands a frame behind).</summary>
        public void Sync()
        {
            var c = _dim.color;
            if (c == _shown) return;
            _shown = c;
            for (int i = 0; i < 4; i++) _strips[i].color = c;
        }
    }
}
