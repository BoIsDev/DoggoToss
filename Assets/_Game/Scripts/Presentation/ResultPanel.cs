using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>Victory / Defeat overlay with Play again (GD 2: results only offer replay).</summary>
    public sealed class ResultPanel : MonoBehaviour
    {
        Text _title;
        RectTransform _box;
        public Button PlayAgain { get; private set; }
        public string Title => _title.text;

        public static ResultPanel Create(Transform parent, UnityEngine.Events.UnityAction onPlayAgain)
        {
            var dim = UiFactory.Image("Result", parent, new Color(0f, 0f, 0f, 0.45f), raycast: true);
            UiFactory.Stretch((RectTransform)dim.transform);
            var panel = dim.gameObject.AddComponent<ResultPanel>();
            var box = UiFactory.Image("Box", dim.transform, ItemPalette.Background);
            panel._box = (RectTransform)box.transform;
            UiSkin.Panel(box, 30f);
            panel._title = UiFactory.Text("Title", box.transform, "", 56, TextAnchor.MiddleCenter, ItemPalette.Ink);
            panel.PlayAgain = UiFactory.Button("PlayAgain", box.transform, "Play again", ItemPalette.Valid, onPlayAgain, out _);
            UiSkin.Primary(panel.PlayAgain);
            dim.gameObject.SetActive(false);
            return panel;
        }

        public void Layout(float width, float height)
        {
            float w = Mathf.Min(width - 2 * LayoutMath.Margin, 800f), h = 360f;
            _box.anchorMin = _box.anchorMax = new Vector2(0f, 1f);
            UiFactory.Place(_box, (width - w) / 2f, (height - h) / 2f, w, h);
            UiFactory.Place((RectTransform)_title.transform, 0, 40, w, 120);
            UiFactory.Place((RectTransform)PlayAgain.transform, (w - 420f) / 2f, 210, 420, 96);
        }

        public void Show(string title)
        {
            _title.text = title;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
