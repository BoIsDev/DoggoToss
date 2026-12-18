using System.Collections.Generic;
using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Rough item block: one tile per real footprint cell (so the L gap stays visibly free), bridged across the
    /// spacing between neighbouring cells. Level = border thickness/shade; buffed = thick neon outline round the piece.
    /// </summary>
    public sealed class ItemView : MonoBehaviour
    {
        public int Uid { get; private set; }
        public ItemInstance Item { get; private set; }
        public RectTransform Rect => (RectTransform)transform;
        /// <summary>The tile of the footprint's first cell (what a finger grabs in tests).</summary>
        public RectTransform FirstTile => (RectTransform)_tiles[0].border.transform;

        readonly List<(Image border, Image fill, Image[] glow, Cell cell)> _tiles = new List<(Image, Image, Image[], Cell)>();
        /// <summary>The four glow bars of every tile, in tile order (top, bottom, left, right); tests read them.</summary>
        public IEnumerable<Image> GlowBars { get { foreach (var t in _tiles) foreach (var g in t.glow) yield return g; } }

        static Sprite _neonH, _neonV;

        /// <summary>
        /// M50 (user): a soft-edged bar, bright across its middle third, fading out to both long edges. White, so the
        /// tint is the exact neon colour (the old frame reused the green cell sprite, which turned the gold muddy green).
        /// </summary>
        static Sprite NeonBar(bool horizontal)
        {
            const int n = 32;
            var tex = new Texture2D(horizontal ? 1 : n, horizontal ? n : 1, TextureFormat.RGBA32, false)
            { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "NeonBar" };
            for (int i = 0; i < n; i++)
            {
                float d = Mathf.Abs((i + 0.5f) / n - 0.5f) * 2f; // 0 in the middle, 1 at the edges
                float u = Mathf.InverseLerp(0.34f, 1f, d);
                float a = d < 0.34f ? 1f : 0.65f * (1f - u) * (1f - u); // solid core, soft halo
                var c = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                if (horizontal) tex.SetPixel(0, i, c); else tex.SetPixel(i, 0, c);
            }
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Glow thickness for a cell size: thick enough to read at a glance on the green cells.</summary>
        public static float GlowThickness(float cell) => Mathf.Max(10f, cell * 0.15f);
        Text _label;
        Image _icon;
        bool _kit;
        static readonly Color KitTile = new Color32(0xE8, 0xD5, 0xB5, 0xFF);

        public Sprite IconSprite => _icon.sprite;
        public RectTransform IconRect => _icon.rectTransform;
        Image _cdShade;
        bool _thrown;
        static Material _cdMaterial;
        public bool CooldownVisible => _cdShade != null && _cdShade.gameObject.activeSelf;
        public float CooldownFill { get; private set; }
        /// <summary>Share of the icon still grey (from the bottom): 1 just after a throw, 0 when ready.</summary>
        public float CooldownShade => CooldownVisible ? _cdShade.fillAmount * _cdShade.color.a : 0f;

        /// <summary>
        /// M49 (user): battle cooldown on the toy itself. Once thrown a glossy, see-through black shade (the
        /// DoggoToss/UI/Cooldown shader) covers the icon and clears from the top down as it reloads; ready = no shade.
        /// Created lazily, reused; no bar.
        /// </summary>
        public void SetCooldown(bool visible, float fill)
        {
            if (_cdShade == null)
            {
                if (!visible) return;
                _cdShade = UiFactory.Image("Cooldown", _icon.transform, new Color(1f, 1f, 1f, 0f));
                UiFactory.Stretch(_cdShade.rectTransform);
                _cdShade.rectTransform.pivot = _icon.rectTransform.pivot; // preserveAspect aligns by pivot: sit exactly on the toy
                _cdShade.preserveAspect = true;
                _cdShade.type = Image.Type.Filled;
                _cdShade.fillMethod = Image.FillMethod.Vertical;
                _cdShade.fillOrigin = (int)Image.OriginVertical.Bottom; // the grey shrinks downwards: light comes from the top
                if (_cdMaterial == null)
                {
                    var shader = Resources.Load<Shader>("Shaders/UICooldown");
                    if (shader != null) _cdMaterial = new Material(shader) { name = "UICooldown" };
                }
                _cdShade.material = _cdMaterial; // without it the default UI shader would draw a plain copy (no shade)
            }
            if (_cdShade.gameObject.activeSelf != visible) _cdShade.gameObject.SetActive(visible);
            if (!visible) { _thrown = false; return; }
            // M49 (user): a toy that has not thrown yet this battle shows full colour; the shade starts with its first throw.
            CooldownFill = _thrown ? Mathf.Clamp01(fill) : 1f;
            if (_cdShade.sprite != _icon.sprite) _cdShade.sprite = _icon.sprite;
            float left = 1f - CooldownFill;
            if (!Mathf.Approximately(_cdShade.fillAmount, left)) _cdShade.fillAmount = left;
            var c = new Color(1f, 1f, 1f, left > 0.001f ? 1f : 0f); // the shader draws the glossy see-through black
            if (_cdShade.color != c) _cdShade.color = c;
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
            _thrown = true; // the cooldown shade starts from here (also with Reduce Motion)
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
                if (_neonH == null) { _neonH = NeonBar(true); _neonV = NeonBar(false); }
                var glow = new Image[4];
                for (int k = 0; k < 4; k++)
                {
                    glow[k] = UiFactory.Image($"Glow{c}{k}", rt, ItemPalette.BuffNeon);
                    glow[k].sprite = k < 2 ? _neonH : _neonV;
                    glow[k].raycastTarget = false;
                }
                var border = UiFactory.Image($"Tile{c}", rt, Color.white, raycast: true);
                var fill = UiFactory.Image("Fill", border.transform, Color.white);
                view._tiles.Add((border, fill, glow, c));
            }
            // All buff glows go under all tiles; interleaved, each glow drew a seam across its neighbour.
            for (int i = view._tiles.Count - 1; i >= 0; i--)
                foreach (var g in view._tiles[i].glow) g.transform.SetAsFirstSibling();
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
                PlaceGlow(glow, occupied, c, x, y, w, h, cell, buffed);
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

        /// <summary>
        /// M50 (user): neon bars on the piece's outer edges only (a 2x2 toy gets one ring, no cross through its middle),
        /// centred on the edge so half the glow spills outside the piece.
        /// </summary>
        static void PlaceGlow(Image[] g, HashSet<Cell> occupied, Cell c, float x, float y, float w, float h, float cell, bool buffed)
        {
            float t = GlowThickness(cell), o = t * 0.5f;
            bool top = !occupied.Contains(c + new Cell(0, -1)), bottom = !occupied.Contains(c + new Cell(0, 1));
            bool left = !occupied.Contains(c + new Cell(-1, 0)), right = !occupied.Contains(c + new Cell(1, 0));
            float x0 = x - (left ? o : 0f), x1 = x + w + (right ? o : 0f);
            float y0 = y - (top ? o : 0f), y1 = y + h + (bottom ? o : 0f);
            UiFactory.Place((RectTransform)g[0].transform, x0, y - o, x1 - x0, t);
            UiFactory.Place((RectTransform)g[1].transform, x0, y + h - o, x1 - x0, t);
            UiFactory.Place((RectTransform)g[2].transform, x - o, y0, t, y1 - y0);
            UiFactory.Place((RectTransform)g[3].transform, x + w - o, y0, t, y1 - y0);
            g[0].enabled = buffed && top;
            g[1].enabled = buffed && bottom;
            g[2].enabled = buffed && left;
            g[3].enabled = buffed && right;
        }

        void FitLabel()
        {
            if (_label == null || _labelSize == Vector2.zero) return;
            _label.rectTransform.sizeDelta = _labelSize; // M49: no cooldown bar under the name any more
        }

        /// <summary>Bottom of the name's box, in this piece's local space (y grows down from the top).</summary>
        public float LabelBottom => -_label.rectTransform.anchoredPosition.y + _label.rectTransform.sizeDelta.y;

        public void SetRaycast(bool on)
        {
            foreach (var t in _tiles) t.border.raycastTarget = on;
        }
    }
}
