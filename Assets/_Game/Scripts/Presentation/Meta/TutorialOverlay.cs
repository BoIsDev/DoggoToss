using System;
using System.Linq;
using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// First-run hints (prompt §11): a speech bubble and a pulsing frame around the thing to touch. Nothing here
    /// catches touches except Skip, so the player can always ignore it and play.
    /// </summary>
    public sealed class TutorialOverlay : MonoBehaviour
    {
        const float Frame = 6f;

        RectTransform _stage, _bubble;
        Text _text;
        readonly Image[] _edges = new Image[4];
        readonly Vector3[] _corners = new Vector3[4];
        TutorialFlow _flow;
        Func<RunPhase> _phase;
        Func<RectTransform> _target;
        PrepareScreen _screen;
        RunScreen _run;

        public Button SkipButton { get; private set; }
        public bool IsShown => _flow != null && !_flow.IsDone && gameObject.activeSelf;
        public TutorialStep Step => _flow?.Step ?? TutorialStep.Done;
        public string Text => _text.text;
        public event Action Finished;

        public static TutorialOverlay Create(RectTransform stage, PrepareScreen screen, RunScreen run)
        {
            var rt = UiFactory.Rect("Tutorial", stage);
            UiFactory.Stretch(rt);
            var t = rt.gameObject.AddComponent<TutorialOverlay>();
            t._stage = stage;
            t._screen = screen;
            t._run = run;
            for (int i = 0; i < 4; i++) t._edges[i] = UiFactory.Image($"Edge{i}", rt, ItemPalette.Merge);
            t._bubble = (RectTransform)UiFactory.Image("Bubble", rt, new Color32(0x3B, 0x2F, 0x2A, 0xFF)).transform;
            t._text = UiFactory.Text("Hint", t._bubble, "", 32, TextAnchor.MiddleLeft, Color.white);
            t._text.horizontalOverflow = HorizontalWrapMode.Wrap;
            t._text.resizeTextForBestFit = true;
            t._text.resizeTextMinSize = 18;
            t._text.resizeTextMaxSize = 32;
            t._text.verticalOverflow = VerticalWrapMode.Truncate; // M49: best fit never shrinks text allowed to overflow
            t.SkipButton = UiFactory.Button("Skip", t._bubble, "Skip", ItemPalette.Panel, t.Skip, out _);
            UiSkin.Plaque(t.SkipButton);
            rt.gameObject.SetActive(false);
            return t;
        }

        public void Begin(Func<RunPhase> phase)
        {
            _phase = phase;
            _flow = new TutorialFlow();
            _flow.Finished += OnFinished;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Tick();
        }

        public void Stop()
        {
            if (_flow != null) _flow.Finished -= OnFinished;
            _flow = null;
            gameObject.SetActive(false);
        }

        void Skip() => _flow?.Skip();

        void OnFinished()
        {
            Stop();
            Finished?.Invoke();
        }

        void Update() => Tick();

        void Tick()
        {
            if (_flow == null) return;
            var run = _screen.Run;
            var detail = _screen.Detail;
            // Water already gone (sold/merged away) counts as done: never show a hint that cannot be followed.
            _flow.Notify(
                bagHasWater: Find(run.Bag.Items) != null || Find(run.Stash.Items) == null,
                // Step 2 is done by looking at a card (hover / long press) or simply buying one with a tap (M7c).
                shopDetailOpen: detail.gameObject.activeSelf && detail.ShownShopCard >= 0 || _run.Flow != null && _run.Flow.Shop.Cards.Any(c => c.Sold),
                battleStarted: _phase() != RunPhase.Prepare);
            if (_flow == null || _flow.IsDone) return;

            RectTransform target;
            switch (_flow.Step)
            {
                case TutorialStep.DragWater:
                    _text.text = "Drag the Water Balloon into your backpack";
                    var water = Find(run.Stash.Items);
                    target = water != null ? _screen.ViewOf(water.Uid)?.Rect : _screen.StashRow.Rect;
                    break;
                case TutorialStep.OpenShopCard:
                    _text.text = "Tap a shop card to buy it — hold to see what it does";
                    target = (RectTransform)_run.Shop.transform;
                    break;
                default:
                    _text.text = "Ready? Press Battle!";
                    target = (RectTransform)_run.BattleButton.transform;
                    break;
            }
            if (target != null) Place(target);
        }

        /// <summary>No LINQ lambdas: this runs every frame while preparing.</summary>
        static ItemInstance Find(System.Collections.Generic.IEnumerable<ItemInstance> items)
        {
            foreach (var item in items) if (item.Def.Id == "water-balloon") return item;
            return null;
        }

        void Place(RectTransform target)
        {
            // Target bounds in stage "down-positive" coordinates, wherever the target lives.
            target.GetWorldCorners(_corners);
            var a = _stage.InverseTransformPoint(_corners[1]); // top-left
            var b = _stage.InverseTransformPoint(_corners[3]); // bottom-right
            // Local points are relative to the stage pivot (its centre); Place() measures from the top-left.
            var r = _stage.rect;
            float x = a.x - r.xMin, y = r.yMax - a.y, w = b.x - a.x, h = a.y - b.y;
            var stage = _stage.rect.size;

            float pulse = Juice.ReduceMotion ? 1f : 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 6f);
            for (int i = 0; i < 4; i++) _edges[i].color = new Color(ItemPalette.Merge.r, ItemPalette.Merge.g, ItemPalette.Merge.b, pulse);
            UiFactory.Place(_edges[0].rectTransform, x - Frame, y - Frame, w + 2 * Frame, Frame);
            UiFactory.Place(_edges[1].rectTransform, x - Frame, y + h, w + 2 * Frame, Frame);
            UiFactory.Place(_edges[2].rectTransform, x - Frame, y, Frame, h);
            UiFactory.Place(_edges[3].rectTransform, x + w, y, Frame, h);

            // The bubble sits over the threat line and the bag's stats row: nothing to drag or tap there, and the wave
            // preview above stays visible (its NEW! silhouettes are part of the first wave).
            var l = _screen.Layout;
            float m = LayoutMath.Margin, bw = stage.x - 2 * m;
            float by = l.ThreatY, bh = Mathf.Max(LayoutMath.ThreatHeight, l.StatsY + LayoutMath.StatsHeight - by), skipH = Mathf.Min(68f, bh - 8f);
            UiFactory.Place(_bubble, m, by, bw, bh);
            UiFactory.Place((RectTransform)_text.transform, 24f, 0f, bw - 24f - 170f, bh);
            UiFactory.Place((RectTransform)SkipButton.transform, bw - 150f, (bh - skipH) / 2f, 130f, skipH);
        }
    }
}
