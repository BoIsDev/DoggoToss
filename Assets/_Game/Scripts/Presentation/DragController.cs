using DoggoToss.Core;
using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Drag & drop on the Prepare screen. Only calls InventoryService.Preview while moving and Drop on release;
    /// cancelling never touches the service, so an interrupted drag cannot change the run.
    /// </summary>
    [RequireComponent(typeof(PrepareScreen))]
    public sealed class DragController : MonoBehaviour
    {
        /// <summary>
        /// How far (in backpack cells) the grabbed cell floats above the finger. Every drop zone is judged at that
        /// floating point, so it must stay small enough that the bottom bag row, the stash and Supplies all remain
        /// reachable (a full cell put the finger on the stash while aiming at the bottom row).
        /// </summary>
        public const float LiftCells = 0.4f;
        const float LiftScale = 1.1f;
        const float ReturnSeconds = 0.15f;
        const float SnapSeconds = 0.18f;

        PrepareScreen _screen;
        Canvas _canvas;

        int _uid = -1;
        int _pointerId;
        Cell _grab;
        ItemView _view;
        Vector2Int _screenSize;

        int _itemLayerIndex = -1;
        ItemView _returning;
        Vector2 _returnFrom, _returnTo;
        float _returnT;

        public bool IsDragging => _uid >= 0;

        // ---- M57: the held piece swings with the hand, and the pieces it could merge with breathe ----
        public const float LeanMax = 12f;
        const float LeanPerWidth = 9f, LeanFollow = 14f; // degrees per screen-width/s; how fast it follows
        const float HintGrow = 0.05f, HintPeriod = 0.7f;
        Vector2 _heldAt, _lastAt;
        float _lean, _hintClock;
        readonly System.Collections.Generic.List<(ItemView view, Vector2 at)> _mates = new System.Collections.Generic.List<(ItemView, Vector2)>();
        /// <summary>Tilt of the held piece in degrees (0 at rest).</summary>
        public float Lean => _lean;
        /// <summary>Bag pieces the held one could merge with.</summary>
        public int MergeHints => _mates.Count;

        void FindMates(ItemInstance held)
        {
            _mates.Clear();
            if (held.Level >= ItemInstance.MaxLevel) return;
            foreach (var i in _screen.Run.Bag.Items)
            {
                if (i.Uid == held.Uid || i.Def != held.Def || i.Level != held.Level) continue;
                var v = _screen.ViewOf(i.Uid);
                if (v == null) continue;
                _screen.Tweens?.Complete(v.Rect);
                _mates.Add((v, v.Rect.anchoredPosition));
            }
        }

        static void ScaleAbout(ItemView v, Vector2 rest, float s)
        {
            var size = v.Rect.sizeDelta;
            v.Rect.localScale = new Vector3(s, s, 1f);
            v.Rect.anchoredPosition = rest + new Vector2(size.x * (1f - s) / 2f, -size.y * (1f - s) / 2f);
        }

        void Swing(float dt)
        {
            if (_view == null || dt <= 0f) return;
            float width = Mathf.Max(1f, _screen.ItemLayer.rect.width);
            float want = Juice.ReduceMotion ? 0f : Mathf.Clamp(-(_heldAt.x - _lastAt.x) / width / dt * LeanPerWidth, -LeanMax, LeanMax);
            _lastAt = _heldAt;
            _lean = Mathf.Lerp(_lean, want, 1f - Mathf.Exp(-LeanFollow * dt));
            if (Mathf.Abs(_lean) < 0.05f) _lean = 0f;
            PoseHeld();
            if (Juice.ReduceMotion) return;
            _hintClock += dt;
            float s = 1f + HintGrow * (0.5f - 0.5f * Mathf.Cos(_hintClock / HintPeriod * Mathf.PI * 2f));
            foreach (var m in _mates) if (m.view != null) ScaleAbout(m.view, m.at, s);
        }

        /// <summary>Tilts about the piece's middle (the rect pivot is top-left).</summary>
        void PoseHeld()
        {
            var size = _view.Rect.sizeDelta * LiftScale;
            var mid = new Vector3(size.x / 2f, -size.y / 2f, 0f);
            var turn = Quaternion.Euler(0f, 0f, _lean);
            _view.Rect.localRotation = turn;
            _view.Rect.anchoredPosition = _lean == 0f ? _heldAt : _heldAt + (Vector2)(mid - turn * mid);
        }

        /// <summary>Upright again and every hint back at rest, before anything reads or places the views.</summary>
        void EndSwing()
        {
            if (_view != null)
            {
                _view.Rect.localRotation = Quaternion.identity;
                _view.Rect.anchoredPosition = _heldAt;
            }
            _lean = 0f;
            foreach (var m in _mates) if (m.view != null) ScaleAbout(m.view, m.at, 1f);
            _mates.Clear();
        }

        void Awake()
        {
            _screen = GetComponent<PrepareScreen>();
            _canvas = GetComponentInParent<Canvas>().rootCanvas;
        }

        Camera Cam => _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;

        public void Tap(int uid)
        {
            if (IsDragging || _screen.Locked) return;
            var panel = _screen.Detail;
            if (panel.ShownUid == uid) panel.Hide();
            else panel.Show(uid);
        }

        public void Begin(int uid, int pointerId, Vector2 screen)
        {
            if (IsDragging || _screen.Locked) return; // second finger, or not in Prepare
            var run = _screen.Run;
            var view = _screen.ViewOf(uid);
            if (view == null) return;

            _uid = uid;
            _pointerId = pointerId;
            _view = view;
            _screenSize = new Vector2Int(Screen.width, Screen.height);
            _screen.Detail.Hide();

            var fp = view.Item.Def.Footprint;
            if (run.Bag.TryGetAnchor(uid, out var anchor) && _screen.Backpack.TryScreenToCell(screen, Cam, out var cell))
                _grab = DragMath.GrabOffset(fp, anchor, cell);
            else
                _grab = fp.Cells[0];

            FinishReturn();
            // The held piece must draw over the dock (shop offers, Sell +N, BATTLE): lift the item layer while dragging.
            _itemLayerIndex = _screen.ItemLayer.GetSiblingIndex();
            _screen.ItemLayer.SetAsLastSibling();
            _screen.Tweens?.Complete(view.Rect); // a pop/snap/slide still running would pull the held piece back
            AudioPlayer.Play(Sfx.Pick);
            view.Rect.SetAsLastSibling();
            view.SetRaycast(false);
            view.Render(view.Item, _screen.CurrentBuffs.ContainsKey(uid), _screen.Backpack.Cell);
            _lean = _hintClock = 0f;
            FindMates(view.Item);
            Move(pointerId, screen);
            _lastAt = _heldAt;
        }

        public void Move(int pointerId, Vector2 screen)
        {
            if (!IsDragging || pointerId != _pointerId) return;
            float cell = _screen.Backpack.Cell;
            float step = cell + LayoutMath.Spacing;

            // The piece floats a little above the finger so the finger does not hide it.
            var hot = Hot(screen);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_screen.ItemLayer, hot, Cam, out var local);
            var grabCenter = new Vector2(_grab.X * step + cell / 2f, _grab.Y * step + cell / 2f) * LiftScale;
            _view.Rect.localScale = new Vector3(LiftScale, LiftScale, 1f);
            _heldAt = new Vector2(local.x - grabCenter.x, local.y + grabCenter.y);
            PoseHeld();

            ShowPreview(Resolve(screen, hot));
        }

        /// <param name="cancelled">The OS cancelled the touch (gesture nav, system overlay): roll back, never drop.</param>
        public void End(int pointerId, Vector2 screen, bool cancelled = false)
        {
            if (!IsDragging || pointerId != _pointerId) return;
            if (cancelled) { Cancel(); return; }
            var target = Resolve(screen, Hot(screen));
            var uid = _uid;
            EndSwing();
            var from = _view.Rect.anchoredPosition;
            var view = _view;
            Clear();

            var kind = target.HasValue ? _screen.Service.Preview(uid, target.Value).Kind : DropKind.Invalid;
            bool ok = target.HasValue && _screen.Service.Drop(uid, target.Value).Ok;
            AudioPlayer.Play(!ok ? Sfx.Invalid : kind == DropKind.Merge ? Sfx.Merge : kind == DropKind.Sell ? Sfx.Sell : Sfx.Drop);
            if (ok) Haptics.Pulse(kind == DropKind.Merge ? HapticKind.Medium : HapticKind.Light); // M57: the hand feels it land
            if (!ok)
            {
                _screen.Refresh();
                StartReturn(view, from);
                Wobble(view);
            }
            else if (kind == DropKind.Place || kind == DropKind.Stash)
            {
                // Refresh already put it home: glide there from the drop point with a little overshoot.
                _screen.SlideFrom(view.Rect, from, SnapSeconds, Ease.OutBack);
                var t = _screen.Tweens;
                float rest = view.Rect.localScale.x;
                if (t != null) t.Scale(view.Rect, rest * LiftScale, rest, SnapSeconds, Ease.OutCubic);
                if (kind == DropKind.Place) _screen.PuffUnder(view);
            }
        }

        public void Cancel()
        {
            if (!IsDragging) return;
            var view = _view;
            EndSwing();
            Clear();
            if (view == null) return; // the view was destroyed (run reset): nothing to animate back
            var from = view.Rect.anchoredPosition;
            _screen.Refresh();
            StartReturn(view, from);
        }

        void Update()
        {
            if (IsDragging && (Screen.width != _screenSize.x || Screen.height != _screenSize.y)) Cancel();
            if (IsDragging) Swing(Time.unscaledDeltaTime);

            if (_returning == null) return;
            _returnT += Time.unscaledDeltaTime / ReturnSeconds;
            _returning.Rect.anchoredPosition = Vector2.Lerp(_returnFrom, _returnTo, Mathf.SmoothStep(0f, 1f, _returnT));
            if (_returnT >= 1f) FinishReturn();
        }

        void OnApplicationFocus(bool focus) { if (!focus) Cancel(); }
        void OnApplicationPause(bool paused) { if (paused) Cancel(); }
        // On disable/unload the views may already be gone: drop the drag state without touching visuals.
        void OnDisable() { if (IsDragging) Clear(); }

        Vector2 Hot(Vector2 finger) => finger + new Vector2(0f, LiftCells * _screen.Backpack.Cell * _canvas.scaleFactor);

        /// <summary>Zones are judged where the piece is (hot point); Supplies also accepts the finger itself.</summary>
        DropTarget? Resolve(Vector2 finger, Vector2 hot)
        {
            bool overSupplies = _screen.Supplies.Contains(finger, Cam) || _screen.Supplies.Contains(hot, Cam);
            int hotSlot = _screen.StashRow.TryScreenToSlot(hot, Cam, out var hs) ? hs : -1;
            int fingerSlot = _screen.StashRow.TryScreenToSlot(finger, Cam, out var fs) ? fs : -1;
            bool overBag = _screen.Backpack.TryScreenToCell(hot, Cam, out var cell);
            return DragMath.ResolveTarget(overSupplies, hotSlot, fingerSlot, overBag, cell, _grab);
        }

        void ShowPreview(DropTarget? target)
        {
            _screen.Backpack.ClearHighlight();
            _screen.StashRow.ClearHighlight();
            _screen.Supplies.ShowSellPrice(null);
            if (!target.HasValue) return;

            var t = target.Value;
            var p = _screen.Service.Preview(_uid, t);
            var bag = _screen.Run.Bag;
            switch (t.Kind)
            {
                case DropTargetKind.Supplies:
                    _screen.Supplies.ShowSellPrice(p.SellPrice);
                    break;
                case DropTargetKind.StashSlot:
                    _screen.StashRow.Highlight(t.Slot, p.Kind == DropKind.Stash ? ItemPalette.Valid : ItemPalette.Invalid);
                    break;
                default:
                    if (p.Kind == DropKind.Merge)
                    {
                        foreach (var c in bag.CellsOf(p.TargetUid)) _screen.Backpack.Highlight(c, ItemPalette.Merge);
                        break;
                    }
                    var color = p.Kind == DropKind.Place ? ItemPalette.Valid : ItemPalette.Invalid;
                    foreach (var offset in _view.Item.Def.Footprint.Cells) _screen.Backpack.Highlight(t.Anchor + offset, color);
                    // M7 E3: a support shows which attack toys it would buff from here.
                    if (p.Kind == DropKind.Place && _view.Item.Def.Kind == ItemKind.Support)
                        foreach (var buffed in AdjacencyResolver.WouldBuff(bag, _view.Item.Def, t.Anchor, _uid))
                            foreach (var c in bag.CellsOf(buffed)) _screen.Backpack.Highlight(c, ItemPalette.Buff);
                    break;
            }
        }

        void Clear()
        {
            if (_itemLayerIndex >= 0 && _screen != null && _screen.ItemLayer != null)
                _screen.ItemLayer.SetSiblingIndex(_itemLayerIndex);
            _itemLayerIndex = -1;
            if (_screen != null && _screen.Backpack != null)
            {
                _screen.Backpack.ClearHighlight();
                _screen.StashRow.ClearHighlight();
                _screen.Supplies.ShowSellPrice(null);
            }
            if (_view != null) { _view.SetRaycast(true); _view.Rect.localRotation = Quaternion.identity; }
            _uid = -1;
            _view = null;
            _mates.Clear();
        }

        /// <summary>Invalid drop: the piece shrinks a touch and springs back while it flies home.</summary>
        void Wobble(ItemView view)
        {
            var t = _screen.Tweens;
            if (view == null || t == null) return;
            float rest = view.Rect.localScale.x;
            t.Scale(view.Rect, rest * 0.85f, rest, 0.25f, Ease.OutBack);
        }

        void StartReturn(ItemView view, Vector2 from)
        {
            if (view == null) return;
            _returning = view;
            _returnTo = view.Rect.anchoredPosition; // Refresh already put it back at its home position
            _returnFrom = from;
            _returnT = 0f;
            view.Rect.anchoredPosition = from;
        }

        void FinishReturn()
        {
            if (_returning != null) _returning.Rect.anchoredPosition = _returnTo;
            _returning = null;
        }
    }
}
