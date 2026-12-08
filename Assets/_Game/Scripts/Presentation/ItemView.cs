using System.Collections.Generic;
using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Rough item block: one tile per real footprint cell (so the L gap stays visibly free), bridged across the
    /// spacing between neighbouring cells. Level = border thickness/shade; buffed = thin gold outline.
    /// </summary>
    public sealed class ItemView : MonoBehaviour
    {
        public int Uid { get; private set; }
        public ItemInstance Item { get; private set; }
        public RectTransform Rect => (RectTransform)transform;
        /// <summary>The tile of the footprint's first cell (what a finger grabs in tests).</summary>
        public RectTransform FirstTile => (RectTransform)_tiles[0].border.transform;

        readonly List<(Image border, Image fill, Image glow, Cell cell)> _tiles = new List<(Image, Image, Image, Cell)>();
        Text _label;
        Image _icon;
        bool _kit;
        static readonly Color KitTile = new Color32(0xE8, 0xD5, 0xB5, 0xFF);

        public Sprite IconSprite => _icon.sprite;
        public RectTransform IconRect => _icon.rectTransform;
        Image _cdBack, _cdFill;
        float _cdWidth, _cdHeight;
        public bool CooldownVisible => _cdBack != null && _cdBack.gameObject.activeSelf;
        public float CooldownFill { get; private set; }

        /// <summary>
        /// Battle-only cooldown underline (the demo's blue bar): full = ready to throw. Created lazily, reused.
        /// </summary>
        public void SetCooldown(bool visible, float fill)
        {
            if (_cdBack == null)
            {
                if (!visible) return;
                _cdBack = UiFactory.Image("Cooldown", Rect, new Color(0.18f, 0.14f, 0.1f, 0.55f));
                _cdFill = UiFactory.Image("Fill", _cdBack.transform, new Color32(0x5B, 0xB8, 0xF5, 0xFF));
            }
            if (_cdBack.gameObject.activeSelf != visible)
            {
                _cdBack.gameObject.SetActive(visible);
                FitLabel();
            }
            if (!visible) return;
            CooldownFill = Mathf.Clamp01(fill);
            var r = Rect.rect;
            float w = r.width * 0.7f;
            // Re-place on any size change (a width-only check missed pieces whose height alone changed).
            if (!Mathf.Approximately(w, _cdWidth) || !Mathf.Approximately(r.height, _cdHeight))
            {
                _cdWidth = w;
                _cdHeight = r.height;
                UiFactory.Place(_cdBack.rectTransform, (r.width - w) / 2f, r.height - 14f, w, 9f);
                FitLabel();
            }
            UiFactory.Place(_cdFill.rectTransform, 0f, 0f, w * CooldownFill, 9f);
            _cdFill.color = CooldownFill >= 1f ? new Color32(0x7C, 0xE0, 0x6A, 0xFF) : new Color32(0x5B, 0xB8, 0xF5, 0xFF);
        }
        public bool LabelShown => _label.enabled;

        // ---- M7 A1: the piece kicks when it throws, so the bag and the field read as one machine ----
        const float KickTime = 0.2f, KickScale = 0.14f;
        float _kickLeft;
        Vector2 _kickBase;
        public bool Kicking => _kickLeft > 0f;

        /// <summary>This toy was just thrown: the piece swells 14% about its centre and springs back (OutBack).</summary>
        public void Kick()
        {
            if (Juice.ReduceMotion || !gameObject.activeInHierarchy || Rect.localScale.x != 1f && !Kicking) return;
            if (!Kicking) _kickBase = Rect.anchoredPosition;
            _kickLeft = KickTime;
            ApplyKick();
        }

        void ApplyKick()
        {
            float t = 1f - _kickLeft / KickTime;
            float s = 1f + KickScale * (1f - Ease.OutBack(t));
            var size = Rect.sizeDelta;
            Rect.localScale = new Vector3(s, s, 1f);
            Rect.anchoredPosition = _kickBase + new Vector2(size.x * (1f - s) / 2f, -size.y * (1f - s) / 2f);
        }

        /// <summary>Ends a kick at once (layout is about to place the piece).</summary>
        public void StopKick()
        {
            if (!Kicking) return;
            _kickLeft = 0f;
            Rect.localScale = Vector3.one;
            Rect.anchoredPosition = _kickBase;
        }

        void Update()
        {
            if (_kickLeft <= 0f) return;
            _kickLeft = Mathf.Max(0f, _kickLeft - Time.unscaledDeltaTime);
            if (_kickLeft <= 0f) { Rect.localScale = Vector3.one; Rect.anchoredPosition = _kickBase; }
            else ApplyKick();
        }

        public static ItemView Create(Transform parent, ItemInstance item)
        {
            var rt = UiFactory.Rect($"Item_{item.Def.Id}_{item.Uid}", parent);
            var view = rt.gameObject.AddComponent<ItemView>();
            view.Uid = item.Uid;
            view.Item = item;
            foreach (var c in item.Def.Footprint.Cells)
            {
                var glow = UiFactory.Image($"Glow{c}", rt, ItemPalette.Buff);
                var border = UiFactory.Image($"Tile{c}", rt, Color.white, raycast: true);
                var fill = UiFactory.Image("Fill", border.transform, Color.white);
                view._tiles.Add((border, fill, glow, c));
            }
            // All buff glows go under all tiles; interleaved, each glow drew a gold seam across its neighbour.
            for (int i = view._tiles.Count - 1; i >= 0; i--) view._tiles[i].glow.transform.SetAsFirstSibling();
            rt.gameObject.AddComponent<ItemInput>();
            view._icon = UiFactory.Image("Icon", rt, Color.white);
            view._kit = GameArt.HasKitItem(item.Def.Id);
            view._icon.sprite = GameArt.Item(item.Def.Id, item.Level);
            view._icon.preserveAspect = true;
            view._label = UiFactory.Text("Label", rt, ItemPalette.ShortName(item.Def), 30, TextAnchor.LowerLeft, ItemPalette.Ink);
            view._label.enabled = !view._kit; // kit art is the name (and its rank art is the level)
            return view;
        }

        /// <summary>Draws the item at the given cell size; the caller positions the root.</summary>
        public void Render(ItemInstance item, bool buffed, float cell)
        {
            StopKick(); // layout places the piece: no half-finished kick offset survives
            Item = item;
            float sp = LayoutMath.Spacing;
            var fp = item.Def.Footprint;
            // Kit art brings its own colours: its tiles are a quiet parchment so the toy is what you see.
            var baseColor = _kit ? KitTile : ItemPalette.For(item.Def.Id);
            float bw = ItemPalette.BorderWidth(item.Level) * cell / 200f + 1f;

            UiFactory.Place(Rect, Rect.anchoredPosition.x, -Rect.anchoredPosition.y,
                LayoutMath.GridSize(fp.Width, cell, sp), LayoutMath.GridSize(fp.Height, cell, sp));

            var occupied = new HashSet<Cell>(fp.Cells);
            foreach (var (border, fill, glow, c) in _tiles)
            {
                // Extend the tile over the spacing towards footprint neighbours so the piece reads as one block.
                float x = c.X * (cell + sp), y = c.Y * (cell + sp), w = cell, h = cell;
                if (occupied.Contains(c + new Cell(1, 0))) w += sp;
                if (occupied.Contains(c + new Cell(0, 1))) h += sp;
                UiFactory.Place((RectTransform)border.transform, x, y, w, h);
                UiFactory.Place((RectTransform)glow.transform, x - 4, y - 4, w + 8, h + 8);
                glow.enabled = buffed;
                if (_kit && glow.sprite == null)
                {
                    // Tiles are invisible under kit art, so a filled glow would read as a yellow block: draw a frame.
                    UiSkin.Sliced(glow, KitArt.Gui(KitGui.Cell), 14f);
                    glow.fillCenter = false;
                    glow.color = ItemPalette.Buff;
                }
                border.color = ItemPalette.Border(baseColor, item.Level);
                fill.color = Canvas32.Lighten(baseColor, 0.55f); // pastel tile so the toy icon reads
                if (_kit)
                {
                    // Demo: kit toys sit straight on the green cells. The tiles stay (invisible) as the grab area.
                    border.color = new Color(1f, 1f, 1f, 0f);
                    fill.color = new Color(1f, 1f, 1f, 0f);
                }
                // Border only on the piece's outer edges: inner edges run the fill to the tile edge.
                var fr = (RectTransform)fill.transform;
                UiFactory.Stretch(fr);
                fr.offsetMin = new Vector2(occupied.Contains(c + new Cell(-1, 0)) ? 0f : bw,
                    occupied.Contains(c + new Cell(0, 1)) ? 0f : bw);
                fr.offsetMax = new Vector2(occupied.Contains(c + new Cell(1, 0)) ? 0f : -bw,
                    occupied.Contains(c + new Cell(0, -1)) ? 0f : -bw);
            }

            if (_kit)
            {
                // The kit draws each toy over its footprint box (the L leaves its corner transparent).
                var rank = GameArt.Item(item.Def.Id, item.Level);
                if (_icon.sprite != rank) _icon.sprite = rank;
                float inset = bw + 2f;
                UiFactory.Place((RectTransform)_icon.transform, inset, inset,
                    LayoutMath.GridSize(fp.Width, cell, sp) - 2 * inset, LayoutMath.GridSize(fp.Height, cell, sp) - 2 * inset);
                return;
            }

            var first = fp.Cells[0];
            float boxW = LayoutMath.GridSize(fp.Width, cell, sp), boxH = LayoutMath.GridSize(fp.Height, cell, sp);
            bool solid = fp.Cells.Count == fp.Width * fp.Height;
            float iconSize = solid ? Mathf.Min(boxW, boxH) * 0.82f : cell * 0.86f;
            float ix = solid ? (boxW - iconSize) / 2f : first.X * (cell + sp) + (cell - iconSize) / 2f;
            float iy = solid ? (boxH - iconSize) / 2f : first.Y * (cell + sp) + (cell - iconSize) / 2f;
            UiFactory.Place((RectTransform)_icon.transform, ix, iy, iconSize, iconSize);
            // Name in the bottom-left corner of the whole piece (or of its first cell for the L shape).
            if (solid) UiFactory.Place((RectTransform)_label.transform, bw + 6f, 0f, boxW, boxH - bw - 4f);
            else UiFactory.Place((RectTransform)_label.transform, first.X * (cell + sp) + bw + 6f, first.Y * (cell + sp), cell, cell - bw - 4f);
            _label.fontSize = Mathf.Clamp(Mathf.RoundToInt(cell * 0.11f), 12, 28);
            _labelSize = _label.rectTransform.sizeDelta;
            FitLabel();
        }

        Vector2 _labelSize;
        /// <summary>Space the battle cooldown bar takes at the bottom of the piece (bar 9 + its 5 margin + 4 air).</summary>
        public const float CooldownRoom = 18f;

        /// <summary>In battle the name rises above the cooldown bar instead of sitting under it.</summary>
        void FitLabel()
        {
            if (_label == null || _labelSize == Vector2.zero) return;
            if (!CooldownVisible) { _label.rectTransform.sizeDelta = _labelSize; return; }
            // Bottom of the name stays CooldownRoom above the piece's real bottom, where the bar is drawn.
            float room = Rect.rect.height - CooldownRoom + _label.rectTransform.anchoredPosition.y;
            _label.rectTransform.sizeDelta = new Vector2(_labelSize.x, Mathf.Max(0f, Mathf.Min(_labelSize.y - CooldownRoom, room)));
        }

        /// <summary>Bottom of the name's box, in this piece's local space (y grows down from the top).</summary>
        public float LabelBottom => -_label.rectTransform.anchoredPosition.y + _label.rectTransform.sizeDelta.y;
        public float CooldownTop => _cdBack == null ? float.MaxValue : -_cdBack.rectTransform.anchoredPosition.y;

        public void SetRaycast(bool on)
        {
            foreach (var t in _tiles) t.border.raycastTarget = on;
        }
    }
}
