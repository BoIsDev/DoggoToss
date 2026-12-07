using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>Development builds only: add any item to the stash (stand-in for the M3 shop) and reset the run.</summary>
    public sealed class DebugPanel : MonoBehaviour
    {
        const int Columns = 7;
        PrepareScreen _screen;
        RectTransform[] _buttons;

        public static DebugPanel Create(Transform parent, PrepareScreen screen)
        {
            var rt = UiFactory.Rect("DebugPanel", parent);
            var panel = rt.gameObject.AddComponent<DebugPanel>();
            panel._screen = screen;
            var items = screen.Run.Balance.Items;
            panel._buttons = new RectTransform[items.Count + 1];
            for (int i = 0; i < items.Count; i++)
            {
                var def = items[i];
                panel._buttons[i] = Button(rt, "+" + ItemPalette.ShortName(def), ItemPalette.For(def.Id),
                    () => panel._screen.Service.AddToStash(def));
            }
            panel._buttons[items.Count] = Button(rt, "Reset", ItemPalette.Invalid,
                () => panel.GetComponentInParent<Bootstrap>().NewRun());
            rt.gameObject.SetActive(Debug.isDebugBuild);
            return panel;
        }

        public void Layout(float x, float y, float w)
        {
            float bw = (w - (Columns - 1) * 6f) / Columns, bh = 56f;
            UiFactory.Place((RectTransform)transform, x, y, w, 2 * bh + 6f);
            for (int i = 0; i < _buttons.Length; i++)
                UiFactory.Place(_buttons[i], (i % Columns) * (bw + 6f), (i / Columns) * (bh + 6f), bw, bh);
        }

        public static float Height => 2 * 56f + 6f;

        static RectTransform Button(Transform parent, string label, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var img = UiFactory.Image(label, parent, color, raycast: true);
            img.gameObject.AddComponent<Button>().onClick.AddListener(onClick);
            var t = UiFactory.Text("Label", img.transform, label, 22, TextAnchor.MiddleCenter, ItemPalette.Ink);
            UiFactory.Stretch((RectTransform)t.transform, 2f);
            return (RectTransform)img.transform;
        }
    }
}
