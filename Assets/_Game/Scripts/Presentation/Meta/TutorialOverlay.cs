using System;
using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M52 (user): the first-run tutorial, turn by turn (<see cref="TutorialFlow"/>). Each step dims the screen but for
    /// a hole over the thing to use: only the hole takes touches (Skip too), so the player does exactly that step. A
    /// paw pointer shows the move: it taps a shop card, or carries a ghost of the toy from the stash into the bag.
    /// Hides itself while a popup, Home or a settings screen is over the run, and during the battle (one short line).
    /// </summary>
    public sealed class TutorialOverlay : MonoBehaviour
    {
        const float BattleLineY = 190f, Frame = 6f, HolePad = 10f, BubbleH = 150f, PawW = 84f, PawH = 98f, PawLift = 34f;
        /// <summary>How far the dim reaches past the safe-area stage: dark over the notch and home-indicator bands too.</summary>
        const float Bleed = 4000f;
        static readonly Color Dim = new Color(0f, 0f, 0f, 0.6f);
        static readonly Color Ink = new Color32(0x5A, 0x3A, 0x22, 0xFF);
        /// <summary>The battle's line stays this long (seconds, unscaled).</summary>
        public const float BattleLineSeconds = 4f;

        RectTransform _stage, _bubble, _paw, _ghost;
        Text _text;
        readonly Image[] _edges = new Image[4];
        readonly Image[] _dims = new Image[4];
        Image _catch, _ghostImage;
        readonly Vector3[] _corners = new Vector3[4];
        TutorialFlow _flow;
        Func<RunPhase> _phase;
        PrepareScreen _screen;
        RunScreen _run;

        // The step's context, picked when the step starts.
        TutorialStep _contextOf = TutorialStep.Done;
        int _card = -1, _toyUid = -1, _twinUid = -1;
        ItemDef _toyDef;
        Cell _spot;
        bool _tapped;
        DragController _drag;
        float _battleSince = -1f;

        public Button SkipButton { get; private set; }
        public bool IsShown => _flow != null && !_flow.IsDone && gameObject.activeSelf;
        /// <summary>The dim, the bubble and the paw are drawn this frame (not covered by a popup or the battle).</summary>
        public bool Visible => IsShown && _bubble.gameObject.activeSelf;
        public TutorialStep Step => _flow?.Step ?? TutorialStep.Done;
        public string Text => _text.text;
        /// <summary>Tests: the shop card the buying step points at (-1 for none).</summary>
        public int TargetCard => _card;
        /// <summary>Tests: the bag cell the placing step drags to; the toy and its twin in the merging step.</summary>
        public Cell TargetSpot => _spot;
        public int ToyUid => _toyUid;
        public int TwinUid => _twinUid;
        /// <summary>Tests: the hole that takes touches, in the stage's top-left coordinates (zero size: none).</summary>
        public Rect Hole { get; private set; }
        public RectTransform Paw => _paw;
        public RectTransform Bubble => _bubble;
        public event Action Finished;

        public static TutorialOverlay Create(RectTransform stage, PrepareScreen screen, RunScreen run)
        {
            var rt = UiFactory.Rect("Tutorial", stage);
            UiFactory.Stretch(rt);
            var t = rt.gameObject.AddComponent<TutorialOverlay>();
            t._stage = stage;
            t._screen = screen;
            t._run = run;
            for (int i = 0; i < 4; i++)
            {
                t._dims[i] = UiFactory.Image($"Dim{i}", rt, Dim, raycast: true); // they catch the touches around the hole
                var relay = t._dims[i].gameObject.AddComponent<PointerRelay>();
                relay.Down = t.OnDimTap;
            }
            t._catch = UiFactory.Image("Catch", rt, new Color(0f, 0f, 0f, 0f), raycast: true); // "tap to go on" steps: the hole too
            t._catch.gameObject.AddComponent<PointerRelay>().Down = t.OnDimTap;
            for (int i = 0; i < 4; i++)
            {
                t._edges[i] = UiFactory.Image($"Edge{i}", rt, ItemPalette.Merge);
                t._edges[i].raycastTarget = false;
            }

            t._ghost = UiFactory.Rect("Ghost", rt);
            t._ghostImage = t._ghost.gameObject.AddComponent<Image>();
            t._ghostImage.preserveAspect = true;
            t._ghostImage.raycastTarget = false;
            var paw = UiFactory.Image("Paw", rt, Color.white);
            paw.sprite = KitArt.Popup("paw-marker");
            if (paw.sprite == null) paw.color = ItemPalette.Merge;
            paw.preserveAspect = true;
            paw.raycastTarget = false;
            t._paw = paw.rectTransform;

            var bubble = UiFactory.Image("Bubble", rt, new Color32(0xF6, 0xE7, 0xC8, 0xFF));
            var cream = KitArt.Popup("cream-pill");
            if (cream != null) UiSkin.Sliced(bubble, cream, 40f);
            t._bubble = bubble.rectTransform;
            var dog = UiFactory.Image("Doggo", t._bubble, Color.white);
            dog.sprite = KitArt.Popup("wave-dog");
            dog.enabled = dog.sprite != null;
            dog.preserveAspect = true;
            dog.raycastTarget = false;
            t._text = UiFactory.Text("Hint", t._bubble, "", 34, TextAnchor.MiddleLeft, Ink);
            t._text.fontStyle = FontStyle.Bold;
            t._text.horizontalOverflow = HorizontalWrapMode.Wrap;
            t._text.resizeTextForBestFit = true;
            t._text.resizeTextMinSize = 18;
            t._text.resizeTextMaxSize = 34;
            t._text.verticalOverflow = VerticalWrapMode.Truncate; // M49: best fit never shrinks text allowed to overflow
            t._text.raycastTarget = false;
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
            _contextOf = TutorialStep.Done;
            _battleSince = -1f;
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

        void OnDimTap() => _tapped = true;

        void OnFinished()
        {
            Stop();
            Finished?.Invoke();
        }

        void Update() => Tick();

        /// <summary>A popup, Home or a settings screen is over the run, or the wave's popup is about to open: the tutorial waits.</summary>
        bool Covered() =>
            _run.WavePanel.Expanded || _run.PreviewWaiting || _run.ClearHolding || _run.Settings.gameObject.activeSelf || _run.Home.IsShown || _run.KitPopup.IsShown
            || _run.LevelMap.gameObject.activeSelf || _run.Collection.IsShown || _run.QuitPopup.IsShown
            || _run.Ads != null && _run.Ads.Showing || _run.Paused;

        void Tick()
        {
            if (_flow == null) return;
            var phase = _phase();
            bool covered = Covered();
            if (!covered || phase != RunPhase.Prepare) Notify(phase);
            _tapped = false;
            if (_flow == null || _flow.IsDone) return;
            if (_contextOf != _flow.Step) Enter(_flow.Step);
            if (_flow.Step == TutorialStep.WatchBattle)
            {
                if (_battleSince < 0f) _battleSince = Time.unscaledTime;
                bool line = !covered && phase == RunPhase.Battle && Time.unscaledTime - _battleSince < BattleLineSeconds;
                ShowBattleLine(line);
                return;
            }
            _battleSince = -1f;
            if (covered || phase != RunPhase.Prepare) { SetVisible(false); return; }
            bool dragging = Dragging;
            if (!dragging) ToFront();
            if (_screen.LevelUpShowing && !dragging)
            {
                // M58: the merge has its moment ("Lv 2!") on a clear screen; touches wait for the next step.
                SetVisible(false);
                _catch.gameObject.SetActive(true);
                UiFactory.Place(_catch.rectTransform, 0f, 0f, _stage.rect.width, _stage.rect.height);
                return;
            }
            SetVisible(true);
            Draw();
        }

        bool Dragging
        {
            get
            {
                if (_drag == null) _drag = _screen.GetComponent<DragController>();
                return _drag != null && _drag.IsDragging;
            }
        }

        /// <summary>
        /// M58 (user: "layer"): the wave popup's badge and the stats panel bring themselves to the front when they open;
        /// the tutorial goes back over them, or the badge stays bright on the dim and the panel hides the paw. Popups that
        /// cover the run hide the tutorial (<see cref="Covered"/>), and a held toy must stay over it, so neither fights this.
        /// </summary>
        void ToFront()
        {
            if (transform.GetSiblingIndex() != transform.parent.childCount - 1) transform.SetAsLastSibling();
        }

        void Notify(RunPhase phase)
        {
            var run = _screen.Run;
            var f = new TutorialFacts { Phase = phase, Tapped = _tapped };
            var detail = _screen.Detail;
            f.DetailOpen = detail.gameObject.activeSelf;
            f.DetailOnBagToy = f.DetailOpen && detail.ShownShopCard < 0 && detail.ShownUid >= 0 && run.Bag.Get(detail.ShownUid) != null;
            var step = _flow.Step;
            if (_contextOf != step) Enter(step);
            if (step == TutorialStep.BuyToy || step == TutorialStep.BuyTwin)
            {
                var cards = _run.Flow.Shop.Cards;
                f.CannotBuy = _card < 0;
                f.Bought = _card >= 0 && cards[_card].Sold;
            }
            else if (step == TutorialStep.PlaceToy)
                f.ToyInBag = !InStash(_toyUid);
            else if (step == TutorialStep.MergeTwin)
                f.Merged = !Exists(_toyUid) || HasLevel2(_toyDef);
            _flow.Notify(f);
        }

        /// <summary>Picks what the new step points at, from the run as it is now.</summary>
        void Enter(TutorialStep step)
        {
            _contextOf = step;
            var run = _screen.Run;
            switch (step)
            {
                case TutorialStep.BuyToy:
                    _card = PickNewToyCard();
                    break;
                case TutorialStep.PlaceToy:
                    _toyDef = _card >= 0 ? _run.Flow.Shop.Cards[_card].Item : null;
                    _toyUid = NewestInStash(_toyDef);
                    if (!FindSpot(_toyDef, out _spot)) _spot = new Cell(0, 0);
                    break;
                case TutorialStep.BuyTwin:
                    _card = PickTwinCard(out _twinUid);
                    break;
                case TutorialStep.MergeTwin:
                    _toyDef = _card >= 0 ? _run.Flow.Shop.Cards[_card].Item : null;
                    _toyUid = NewestInStash(_toyDef);
                    if (run.Bag.Get(_twinUid) == null) _twinUid = TwinInBag(_toyDef, _toyUid);
                    break;
            }
        }

        // ---------- what to point at ----------

        /// <summary>
        /// Turn 1: an affordable weapon on sale that fits in the bag, a kind the bag does not hold first (level 1's
        /// shop: the Frisbee). -1 when there is none.
        /// </summary>
        int PickNewToyCard()
        {
            var run = _screen.Run;
            var cards = _run.Flow.Shop.Cards;
            if (run.Stash.FirstEmpty() < 0) return -1;
            int best = -1, bestScore = int.MinValue;
            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i];
                if (c.Item == null || c.Sold || c.Item.Kind != ItemKind.Attack || c.Price > run.Coins || !FindSpot(c.Item, out _)) continue;
                int score = (InBag(c.Item) ? 0 : 1000) + c.Price;
                if (score > bestScore) { bestScore = score; best = i; }
            }
            return best;
        }

        /// <summary>
        /// Turn 2: a level-1 weapon of the bag the player can buy again. A card already selling it is used; otherwise
        /// the first card is turned into it (the lesson needs the twin on sale). -1 when there is none.
        /// </summary>
        int PickTwinCard(out int twinUid)
        {
            twinUid = -1;
            var run = _screen.Run;
            var shop = _run.Flow.Shop;
            if (run.Stash.FirstEmpty() < 0) return -1;
            ItemInstance pick = null;
            foreach (var item in run.Bag.Items)
            {
                if (item.Level != 1 || item.Def.Kind != ItemKind.Attack || item.Def.Price > run.Coins) continue;
                if (pick == null || item.Def.Price < pick.Def.Price) pick = item;
            }
            if (pick == null) return -1;
            twinUid = pick.Uid;
            for (int i = 0; i < shop.Cards.Count; i++)
                if (!shop.Cards[i].Sold && shop.Cards[i].Item == pick.Def && shop.Cards[i].Level == 1 && shop.Cards[i].Price <= run.Coins) return i;
            // A card selling it at level 2 (a deal) is turned into the level-1 twin: never two cards of one toy.
            int slot = 0;
            for (int i = 0; i < shop.Cards.Count; i++) if (!shop.Cards[i].Sold && shop.Cards[i].Item == pick.Def) { slot = i; break; }
            shop.Offer(slot, pick.Def);
            return slot;
        }

        bool FindSpot(ItemDef def, out Cell spot)
        {
            spot = default;
            if (def == null) return false;
            for (int y = 0; y < BackpackGrid.Height; y++)
                for (int x = 0; x < BackpackGrid.Width; x++)
                    if (_screen.Run.Bag.CanPlace(def, new Cell(x, y))) { spot = new Cell(x, y); return true; }
            return false;
        }

        bool InBag(ItemDef def)
        {
            foreach (var i in _screen.Run.Bag.Items) if (i.Def == def) return true;
            return false;
        }

        bool HasLevel2(ItemDef def)
        {
            if (def == null) return true;
            foreach (var i in _screen.Run.Bag.Items) if (i.Def == def && i.Level >= 2) return true;
            foreach (var i in _screen.Run.Stash.Items) if (i.Def == def && i.Level >= 2) return true;
            return false;
        }

        int NewestInStash(ItemDef def)
        {
            int uid = -1;
            if (def == null) return uid;
            foreach (var i in _screen.Run.Stash.Items) if (i.Def == def && i.Uid > uid) uid = i.Uid;
            return uid;
        }

        int TwinInBag(ItemDef def, int notUid)
        {
            foreach (var i in _screen.Run.Bag.Items) if (i.Def == def && i.Level == 1 && i.Uid != notUid) return i.Uid;
            return -1;
        }

        bool InStash(int uid)
        {
            foreach (var i in _screen.Run.Stash.Items) if (i.Uid == uid) return true;
            return false;
        }

        bool Exists(int uid) => uid >= 0 && (InStash(uid) || _screen.Run.Bag.Get(uid) != null);

        // ---------- drawing ----------

        void SetVisible(bool on)
        {
            _bubble.gameObject.SetActive(on);
            _paw.gameObject.SetActive(on);
            for (int i = 0; i < 4; i++) { _dims[i].gameObject.SetActive(on); _edges[i].gameObject.SetActive(on); }
            if (!on) { _catch.gameObject.SetActive(false); _ghost.gameObject.SetActive(false); Hole = default; }
        }

        /// <summary>During the battle: no dim, no hole, only the bubble for a few seconds.</summary>
        void ShowBattleLine(bool on)
        {
            SetVisible(false);
            if (!on) return;
            _bubble.gameObject.SetActive(true);
            _text.text = "Doggo throws your toys by itself. Stop the monsters before they reach it!";
            SkipButton.gameObject.SetActive(false);
            PlaceBubble(BattleLineY); // under the HUD, over the sky: the path and the bag stay clear
        }

        void Draw()
        {
            SkipButton.gameObject.SetActive(true);
            var run = _screen.Run;
            Rect hole;
            bool tapToGo = false, drag = false, onTop = true; // onTop: the paw stands on the target's top edge, not over its middle
            float pad = HolePad;
            Rect from = default, to = default;
            Rect tapAt;
            switch (_flow.Step)
            {
                case TutorialStep.BuyToy:
                case TutorialStep.BuyTwin:
                    hole = RectOf((RectTransform)_run.Shop.CardButton(Mathf.Max(0, _card)).transform);
                    tapAt = hole;
                    pad = 2f; // the next card is close
                    _text.text = _flow.Step == TutorialStep.BuyToy
                        ? $"Tap the {Name(_card)} to buy it."
                        : $"Buy another {Name(_card)}: two of the same toy make a stronger one!";
                    break;
                case TutorialStep.PlaceToy:
                case TutorialStep.MergeTwin:
                {
                    var toy = _screen.ViewOf(_toyUid);
                    hole = toy != null ? RectOf(toy.Rect) : RectOf(_screen.StashRow.Rect);
                    from = hole;
                    if (_flow.Step == TutorialStep.PlaceToy) to = SpotRect(_toyDef, _spot);
                    else
                    {
                        var twin = _screen.ViewOf(_twinUid);
                        to = twin != null ? RectOf(twin.Rect) : RectOf(_screen.Backpack.Rect);
                    }
                    drag = true;
                    tapAt = hole;
                    _ghostImage.sprite = toy != null ? toy.IconSprite : null;
                    _text.text = _flow.Step == TutorialStep.PlaceToy
                        ? "Drag it into your backpack. Only toys in the backpack fight!"
                        : $"Drop it on your other {ShortName(_toyDef)} to merge them!";
                    break;
                }
                case TutorialStep.OpenStats:
                {
                    var toy = _screen.ViewOf(_toyUid);
                    if (toy == null || run.Bag.Get(_toyUid) == null)
                        foreach (var i in run.Bag.Items) { toy = _screen.ViewOf(i.Uid); if (toy != null) break; }
                    hole = toy != null ? RectOf(toy.Rect) : RectOf(_screen.Backpack.Rect);
                    tapAt = hole;
                    onTop = false;
                    _text.text = "Tap a toy in your backpack to see its stats.";
                    break;
                }
                case TutorialStep.ReadStats:
                    hole = RectOf((RectTransform)_screen.Detail.transform);
                    pad = 0f; // the panel covers the info card: no bright strip of it around the edge
                    tapAt = RectOf((RectTransform)_screen.Detail.CloseButton.transform);
                    _text.text = "Each toy's damage, throw speed and crit are here. Tap ✕ to close.";
                    break;
                case TutorialStep.BagTotals:
                    hole = RectOf((RectTransform)_run.StatsBar.transform);
                    tapAt = hole;
                    tapToGo = true;
                    _text.text = "Your backpack adds up here: damage, speed, crit, anti-air. Tap to go on.";
                    break;
                default: // PressBattle, PressBattle2
                    hole = RectOf((RectTransform)_run.BattleButton.transform);
                    tapAt = hole;
                    _text.text = _flow.Step == TutorialStep.PressBattle ? "All set? Press BATTLE!" : "Stronger toy, stronger throws. Press BATTLE!";
                    break;
            }
            bool held = drag && Dragging;
            if (held) hole = to; // M58: the frame waits where the toy goes, it does not chase the hand
            hole = Rect.MinMaxRect(hole.xMin - pad, hole.yMin - pad, hole.xMax + pad, hole.yMax + pad);
            Hole = hole;
            PlaceDim(hole, dimmed: !Dragging);
            _catch.gameObject.SetActive(tapToGo);
            if (tapToGo) UiFactory.Place(_catch.rectTransform, hole.x, hole.y, hole.width, hole.height);
            PlaceFrame(hole);
            if (held) { _paw.gameObject.SetActive(false); _ghost.gameObject.SetActive(false); } // the player's own hand is showing it
            else if (drag) AnimateDrag(from, to);
            else AnimateTap(tapAt, onTop);
            // A held toy (and the bag's toys with it) is drawn over the tutorial: the drag steps talk from under the stash.
            if (drag) PlaceBubble(Mathf.Min(RectOf(_screen.StashRow.Rect).yMax + 24f, _stage.rect.height - BubbleH - 20f));
            else PlaceBubble(hole);
        }

        string Name(int card) => card >= 0 ? _run.Flow.Shop.Cards[card].Item.Name : "toy";
        static string ShortName(ItemDef def) => def != null ? ItemPalette.ShortName(def) : "toy";

        void PlaceDim(Rect hole, bool dimmed)
        {
            var s = _stage.rect.size;
            var c = dimmed ? Dim : new Color(0f, 0f, 0f, 0f); // a drag shows the toy over a clear field
            for (int i = 0; i < 4; i++) _dims[i].color = c;
            float top = Mathf.Max(0f, hole.yMin), bottom = Mathf.Min(s.y, hole.yMax);
            float left = Mathf.Max(0f, hole.xMin), right = Mathf.Min(s.x, hole.xMax);
            UiFactory.Place(_dims[0].rectTransform, -Bleed, -Bleed, s.x + 2f * Bleed, top + Bleed);
            UiFactory.Place(_dims[1].rectTransform, -Bleed, bottom, s.x + 2f * Bleed, s.y - bottom + Bleed);
            UiFactory.Place(_dims[2].rectTransform, -Bleed, top, left + Bleed, bottom - top);
            UiFactory.Place(_dims[3].rectTransform, right, top, s.x - right + Bleed, bottom - top);
        }

        void PlaceFrame(Rect r)
        {
            float pulse = Juice.ReduceMotion ? 1f : 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 6f);
            var c = new Color(ItemPalette.Merge.r, ItemPalette.Merge.g, ItemPalette.Merge.b, pulse);
            for (int i = 0; i < 4; i++) _edges[i].color = c;
            UiFactory.Place(_edges[0].rectTransform, r.x - Frame, r.y - Frame, r.width + 2 * Frame, Frame);
            UiFactory.Place(_edges[1].rectTransform, r.x - Frame, r.yMax, r.width + 2 * Frame, Frame);
            UiFactory.Place(_edges[2].rectTransform, r.x - Frame, r.y, Frame, r.height);
            UiFactory.Place(_edges[3].rectTransform, r.xMax, r.y, Frame, r.height);
        }

        /// <summary>The paw's tip (the bottom of the marker) on <paramref name="p"/>, in stage top-left coordinates.</summary>
        void PawAt(Vector2 p, float scale = 1f)
        {
            UiFactory.Place(_paw, p.x - PawW * 0.5f, p.y - PawH, PawW, PawH);
            _paw.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>The paw bobs and presses on the target (1 s loop): on its top edge, so its name and ✕ stay readable, or its centre.</summary>
        void AnimateTap(Rect target, bool onTop)
        {
            _ghost.gameObject.SetActive(false);
            var c = onTop ? new Vector2(target.center.x, target.yMin + 8f) : target.center;
            if (Juice.ReduceMotion) { PawAt(c); return; }
            float t = Mathf.Repeat(Time.unscaledTime, 1f);
            float lift = t < 0.5f ? Mathf.Lerp(PawLift, 0f, Ease.OutCubic(t / 0.5f)) : Mathf.Lerp(0f, PawLift, Ease.OutCubic((t - 0.5f) / 0.5f));
            float press = t > 0.42f && t < 0.62f ? 0.9f : 1f;
            PawAt(c - new Vector2(0f, lift), press);
        }

        /// <summary>
        /// The paw carries a ghost of the toy from <paramref name="from"/> to <paramref name="to"/>: press, slide,
        /// let go, then a short pause (2 s loop). With Reduce Motion it rests on the start and the ghost on the end.
        /// </summary>
        void AnimateDrag(Rect from, Rect to)
        {
            float t = Juice.ReduceMotion ? 1f : Mathf.Repeat(Time.unscaledTime, 2f) / 2f;
            float k = t < 0.15f ? 0f : t < 0.7f ? Ease.InOutSine((t - 0.15f) / 0.55f) : 1f;
            var p = Vector2.Lerp(from.center, to.center, k);
            bool carrying = t >= 0.1f && t < 0.85f || Juice.ReduceMotion;
            _ghost.gameObject.SetActive(carrying && _ghostImage.sprite != null);
            var size = to.size;
            if (_ghost.gameObject.activeSelf)
            {
                var gs = Vector2.Lerp(from.size, size, k) * 0.9f;
                var at = Juice.ReduceMotion ? to.center : p;
                UiFactory.Place(_ghost, at.x - gs.x / 2f, at.y - gs.y / 2f, gs.x, gs.y);
                _ghostImage.color = new Color(1f, 1f, 1f, 0.7f);
            }
            PawAt((Juice.ReduceMotion ? from.center : p) + new Vector2(0f, 18f), carrying ? 0.92f : 1f);
        }

        /// <summary>The bubble goes on the side of the hole with more room, never over it.</summary>
        void PlaceBubble(Rect hole)
        {
            var s = _stage.rect.size;
            float y = hole.center.y > s.y * 0.5f ? hole.yMin - BubbleH - PawH - PawLift - 6f : hole.yMax + 24f;
            PlaceBubble(Mathf.Clamp(y, 20f, s.y - BubbleH - 20f));
        }

        void PlaceBubble(float y)
        {
            var s = _stage.rect.size;
            float m = LayoutMath.Margin, w = s.x - 2 * m, dog = 120f;
            UiFactory.Place(_bubble, m, y, w, BubbleH);
            var dogRt = (RectTransform)_bubble.Find("Doggo");
            UiFactory.Place(dogRt, 18f, (BubbleH - 112f) / 2f, 104f, 112f);
            float skipW = SkipButton.gameObject.activeSelf ? 150f : 0f;
            UiFactory.Place((RectTransform)_text.transform, dog + 20f, 22f, w - dog - 20f - skipW - 32f, BubbleH - 44f); // inside the pill's painted rim
            if (SkipButton.gameObject.activeSelf)
                UiFactory.Place((RectTransform)SkipButton.transform, w - skipW - 16f, (BubbleH - 64f) / 2f, skipW, 64f);
        }

        /// <summary>A rect of any UI element, in the stage's top-left ("down-positive") coordinates.</summary>
        Rect RectOf(RectTransform target)
        {
            target.GetWorldCorners(_corners);
            var a = _stage.InverseTransformPoint(_corners[1]); // top-left
            var b = _stage.InverseTransformPoint(_corners[3]); // bottom-right
            var r = _stage.rect;
            return new Rect(a.x - r.xMin, r.yMax - a.y, b.x - a.x, a.y - b.y);
        }

        /// <summary>Where <paramref name="def"/> would sit with its anchor on <paramref name="spot"/>.</summary>
        Rect SpotRect(ItemDef def, Cell spot)
        {
            var bag = RectOf(_screen.Backpack.Rect);
            if (def == null) return bag;
            var cell = RectOf((RectTransform)_screen.Backpack.transform.Find($"Cell{spot.X}{spot.Y}"));
            var r = LayoutMath.ItemRect(def.Footprint, spot, _screen.Backpack.Cell, LayoutMath.Spacing);
            float k = cell.width / Mathf.Max(1f, _screen.Backpack.Cell); // stage units per bag unit
            return new Rect(cell.x, cell.y, r.width * k, r.height * k);
        }
    }
}
