using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>Rough enemy: tinted disc with its code letter and a small HP bar.</summary>
    public sealed class EnemyView : MonoBehaviour
    {
        Image _shadow;
        Image _rim;
        Image _body;
        Image _flash;
        float _flashLeft;
        public int Stamp;
        Text _label;
        RectTransform _hpFill;
        public int EnemyId { get; private set; } = -1;
        public RectTransform Rect => (RectTransform)transform;

        RectTransform _overhead;

        /// <param name="overhead">Layer for the HP bar and status badge: drawn above stars/sparkles/banner, under numbers.</param>
        public static EnemyView Create(Transform parent, Transform overhead)
        {
            var rt = UiFactory.Rect("Enemy", parent);
            var v = rt.gameObject.AddComponent<EnemyView>();
            v._shadow = UiFactory.Image("Shadow", rt, Color.white);
            v._shadow.sprite = ProceduralArt.Shadow;
            v._rim = UiFactory.Image("Rim", rt, Color.white);
            v._rim.sprite = ProceduralArt.Particle;
            v._rim.color = Color.clear;
            v._rim.canvasRenderer.cullTransparentMesh = true; // invisible (no status) rims cost no overdraw
            v._body = UiFactory.Image("Body", rt, Color.white);
            v._body.preserveAspect = true;
            UiFactory.Stretch((RectTransform)v._body.transform);
            v._flash = UiFactory.Image("Flash", rt, new Color(1f, 1f, 1f, 0f));
            v._flash.preserveAspect = true;
            UiFactory.Stretch((RectTransform)v._flash.transform);

            v._label = UiFactory.Text("Code", rt, "", 28, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Stretch((RectTransform)v._label.transform);
            v._label.enabled = false; // art replaces the letter
            v._overhead = UiFactory.Rect("Overhead", overhead);
            var bar = UiFactory.Image("HpBar", v._overhead, new Color32(0x71, 0x5E, 0x46, 0xFF)); // demo colours
            v._hpFill = (RectTransform)UiFactory.Image("Fill", bar.transform, new Color32(0xA1, 0xC7, 0x6C, 0xFF)).transform;
            // M7 C2: status badge over the head. Always enabled, transparent with no status (no Graphic toggling).
            // One strip texture; the badge changes by its UV window, never by a sprite swap (player GC gate).
            v._statusIcon = UiFactory.Rect("Status", v._overhead).gameObject.AddComponent<RawImage>();
            v._statusIcon.texture = ProceduralArt.StatusStrip.texture;
            v._statusIcon.color = Color.clear;
            v._statusIcon.raycastTarget = false;
            v._statusIcon.canvasRenderer.cullTransparentMesh = true;
            return v;
        }

        /// <param name="feet">Where the enemy stands (demo: sprite drawn up from its feet, 95% above them).</param>
        int _nativeFacing;

        /// <summary>True when the drawn enemy looks left (at Doggo) or straight at the camera.</summary>
        public bool FacingLeft => _nativeFacing * _body.rectTransform.localScale.x <= 0f;

        /// <summary>Screen y (down) of the feet, used to draw nearer actors on top.</summary>
        public float FeetY { get; private set; }
        /// <summary>M39: flyers are drawn over the ground crowd (a bat behind a turtle could not be seen).</summary>
        public bool Flying { get; private set; }

        RawImage _statusIcon;
        EnemyLook.Status _shownStatus;
        /// <summary>Status badge currently drawn over the head (None = no badge).</summary>
        public EnemyLook.Status ShownStatus => _shownStatus;
        /// <summary>How far the shadow sits below the drawn feet (flyers, hops).</summary>
        public float ShadowDrop { get; private set; }

        // M39: a bat drawn frame by frame (the body rect is widened so the bat itself keeps its old size).
        bool _framed;
        public int BatFrame { get; private set; } = -1;

        // M46: every other enemy walks frame by frame on its gait clock and attacks when it reaches Doggo.
        bool _walker;
        char _code;
        int _walkCount, _walkSteps;
        float _attackLeft;
        /// <summary>The walk/attack frame shown (walk frames, then the attack); -1 for an enemy without frames.</summary>
        public int Frame { get; private set; } = -1;
        public bool Walker => _walker;
        public bool Attacking => _attackLeft > 0f;
        /// <summary>Set when this enemy got through to Doggo: it attacks before it goes.</summary>
        public bool Leaked { get; set; }
        /// <summary>Still playing its death pop or its attack: the pool takes it back after.</summary>
        public bool Busy => Dying || Attacking;

        // M45: the enemy's own gait clock (sim seconds × speed: stops while tied, slows while slowed) and its pose now.
        int _gaitId = -1;
        float _gaitClock, _gaitSim;
        EnemyGait.Pose _pose = EnemyGait.Pose.Rest;
        public EnemyGait.Pose Pose => _pose;
        public float GaitClock => _gaitClock;

        /// <summary>
        /// Advances this enemy's gait to <paramref name="simTime"/> at <paramref name="speed"/> (0 = frozen) and returns its
        /// pose; applied by <see cref="SetMood"/>. Reduce Motion rests every enemy.
        /// </summary>
        public EnemyGait.Pose Gait(in EnemyState e, float simTime, float speed)
        {
            if (_gaitId != e.Id)
            {
                _gaitId = e.Id;
                _gaitClock = e.Id * 0.37f; // out of step with its neighbours
                _gaitSim = simTime;
            }
            _gaitClock += Mathf.Max(0f, simTime - _gaitSim) * speed;
            _gaitSim = simTime;
            // M46: frames carry a walker's motion; the old squash and sway stay for anything without frames.
            _pose = Juice.ReduceMotion || KitArt.HasEnemyFrames(e.Def.Code) ? EnemyGait.Pose.Rest : EnemyGait.For(e.Def.Code, _gaitClock);
            return _pose;
        }

        public void Show(in EnemyState e, Vector2 feet, float size, Color? rim, float bob = 0f,
            EnemyLook.Status status = EnemyLook.Status.None, float lift = 0f, float simTime = 0f, float phaseStart = 0f)
        {
            FeetY = feet.y;
            Flying = e.Def.Flying;
            feet.y -= bob;
            if (EnemyId != e.Id)
            {
                EnemyId = e.Id;
                _body.sprite = GameArt.Enemy(e.Def.Code);
                _flash.sprite = GameArt.EnemyFlash(e.Def.Code);
                // Face Doggo: mirror only art drawn looking right (kit) — the procedural fish already looks left.
                _nativeFacing = EnemyLook.NativeFacing(e.Def.Code);
                var face = new Vector3(EnemyLook.Mirror(e.Def.Code) ? -1f : 1f, 1f, 1f);
                _face = face.x;
                _hitLeft = 0f;
                _dieLeft = 0f;
                _spawnLeft = Juice.ReduceMotion ? 0f : SpawnTime; // new enemy: grows in at its spot
                Killed = false;
                Rect.localScale = Vector3.one;
                ApplyHit(0f);
                _flashLeft = 0f;
                _flash.color = new Color(1f, 1f, 1f, 0f);
                _body.color = Color.white;
                _framed = e.Def.Code == 'A' && KitArt.HasBatFrames;
                BatFrame = -1;
                // Mirrored, the body sits at 1-X1 .. 1-X0 of the picture: stretch the picture so that span fills the rect.
                float span = KitArt.BatBodyX1 - KitArt.BatBodyX0, w = 1f / span, x0 = -(1f - KitArt.BatBodyX1) * w;
                // No array here: this runs on every spawn, and battles must not allocate (player GC gate, M39 review).
                // M46: the bat's box got taller (its new wings beat far up and down); the rect reaches half a body above
                // and below so the picture is still fitted by its width, about the same centre.
                var lo = _framed ? new Vector2(x0, -0.5f) : Vector2.zero;
                var hi = _framed ? new Vector2(x0 + w, 1.5f) : Vector2.one;
                _body.rectTransform.anchorMin = lo; _body.rectTransform.anchorMax = hi;
                _flash.rectTransform.anchorMin = lo; _flash.rectTransform.anchorMax = hi;
                // M45: gaits squash and sway about the feet (the bat keeps its centre: its frames carry the motion).
                var pivot = _framed ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0.05f);
                _body.rectTransform.pivot = pivot; _flash.rectTransform.pivot = pivot;
                _code = e.Def.Code;
                _attackLeft = 0f;
                Leaked = false;
                Frame = -1;
                _walker = !_framed && KitArt.HasEnemyFrames(_code) && KitArt.Enemy(_code) != null;
                _walkCount = _walker ? KitArt.WalkFrameCount(_code) : 0;
                _walkSteps = KitArt.WalkSteps(_code);
                if (_walker) FitFrames();
            }
            if (_walker && !Attacking)
                SetFrame(EnemyGait.WalkFrame(_code, _gaitClock, _walkCount, _walkSteps));
            if (_framed)
            {
                int f = KitArt.BatFrameIndex(e.Dash, simTime, phaseStart, e.Id);
                if (f != BatFrame)
                {
                    BatFrame = f;
                    _body.sprite = KitArt.BatFrame(f);
                    _flash.sprite = KitArt.BatFlash(f);
                }
            }
            // Always enabled; no status = transparent (enabling Graphics mid-battle re-registers them with the canvas).
            _rim.color = rim ?? Color.clear;
            float r = size * 0.22f;
            UiFactory.Place((RectTransform)_rim.transform, -r, -r, size + 2 * r, size + 2 * r);
            // The shadow stays on the ground under a hop, a flyer or a jumping fish, and shrinks the higher it is (M7 C1).
            float down = lift + bob;
            float sw = size * 0.56f * Mathf.Clamp(1f - down / (size * 1.5f), 0.55f, 1f);
            UiFactory.Place((RectTransform)_shadow.transform, (size - sw) / 2f, size * 0.9f + down, sw, size * 0.12f);
            ShadowDrop = down;
            gameObject.SetActive(true);
            UiFactory.Place(Rect, feet.x - size / 2f, feet.y - size * 0.95f, size, size);
            if (!_overhead.gameObject.activeSelf) _overhead.gameObject.SetActive(true);
            UiFactory.Place(_overhead, feet.x - size / 2f, feet.y - size * 0.95f, size, size);
            _label.fontSize = Mathf.Max(12, Mathf.RoundToInt(size * 0.45f));
            // Demo bar: short and fixed (27 px, boss 45 px at 430 wide → ×2.5), just above the head.
            var bar = (RectTransform)_hpFill.parent;
            bool boss = (e.Def.Skills & EnemySkill.Boss) != 0;
            float bw = boss ? 112f : 68f, bh = 12f;
            UiFactory.Place(bar, (size - bw) / 2f, size * 0.05f - bh - 4f, bw, bh);
            UiFactory.Place(_hpFill, 2f, 2f, (bw - 4f) * Mathf.Clamp01((float)e.Hp / e.MaxHp), bh - 4f);
            if (status != _shownStatus)
            {
                _shownStatus = status;
                _statusIcon.uvRect = ProceduralArt.StatusUv(status);
                _statusIcon.color = status == EnemyLook.Status.None ? Color.clear : Color.white;
            }
            float ic = Mathf.Max(32f, size * 0.3f);
            UiFactory.Place((RectTransform)_statusIcon.transform, (size - ic) / 2f, size * 0.05f - bh - 8f - ic, ic, ic);
        }

        /// <summary>
        /// M46: the frame box is laid over the rect so the walking body stands where, and as big as, the enemy's single
        /// picture would (that picture is drawn aspect-fit in the rect): body centre on the middle, ground line on its
        /// bottom. The frames look right, so they are mirrored to face Doggo; squash and flip pivot on the feet.
        /// </summary>
        void FitFrames()
        {
            KitArt.TryFrameBox(_code, out var b);
            var pic = KitArt.Enemy(_code).rect;
            float aspect = pic.width / pic.height;
            float sw = aspect >= 1f ? 1f : aspect, sh = aspect >= 1f ? 1f / aspect : 1f, bottom = (1f - sh) / 2f;
            float hw = (float)b.H / b.W;
            float wf = Mathf.Min(sw / b.BodyW, sh / (b.BodyH * hw)), hf = wf * hw;
            float x0 = 0.5f - b.CenterX * wf, y0 = bottom - (1f - b.Ground) * hf;
            var lo = new Vector2(x0, y0);
            var hi = new Vector2(x0 + wf, y0 + hf);
            _body.rectTransform.anchorMin = lo; _body.rectTransform.anchorMax = hi;
            _flash.rectTransform.anchorMin = lo; _flash.rectTransform.anchorMax = hi;
            var pivot = new Vector2(b.CenterX, 1f - b.Ground);
            _body.rectTransform.pivot = pivot; _flash.rectTransform.pivot = pivot;
            _nativeFacing = 1;
            _face = -1f;
            ApplyHit(0f);
        }

        void SetFrame(int i)
        {
            if (i == Frame) return;
            Frame = i;
            _body.sprite = KitArt.EnemyFrame(_code, i);
            _flash.sprite = KitArt.EnemyFrameFlash(_code, i);
        }

        /// <summary>
        /// M46: an enemy that reached Doggo plays its attack (4 frames) where it stands, then goes. False when there is
        /// nothing to play (no frames, Reduce Motion, already gone).
        /// </summary>
        public bool AttackHere()
        {
            if (!_walker || Juice.ReduceMotion || !gameObject.activeSelf || Dying) return false;
            _overhead.gameObject.SetActive(false);
            _rim.color = Color.clear;
            _hitLeft = 0f;
            ApplyHit(0f);
            _attackLeft = KitArt.AttackFrames * KitArt.AttackFrameTime;
            SetFrame(_walkCount);
            return true;
        }

        public RectTransform HpBar => (RectTransform)_hpFill.parent;
        public bool ShowsCharge { get; private set; }
        public bool ShowsEnrage { get; private set; }
        public float BodyLean => _body.rectTransform.localEulerAngles.z;
        public float FlashLean => _flash.rectTransform.localEulerAngles.z;

        /// <summary>
        /// Readable skills (GD 7.1): a charging boar leans into its run; an enraged red slime (below half HP, faster)
        /// pulses red. Reduce Motion keeps the tint but drops the lean and pulse.
        /// </summary>
        public void SetMood(bool charging, bool enraged, float time)
        {
            ShowsCharge = charging;
            ShowsEnrage = enraged;
            bool still = Juice.ReduceMotion;
            var lean = new Vector3(0f, 0f, (charging && !still ? 9f : 0f) + _pose.Tilt);
            _body.rectTransform.localEulerAngles = lean;
            _flash.rectTransform.localEulerAngles = lean; // the white hit flash must cover the leaning body
            ApplyHit(_hitLeft > 0f ? _hitLeft / HitTime : 0f); // M45: the gait's squash, under any hit squash
            float pulse = still ? 0.5f : 0.5f + 0.5f * Mathf.Sin(time * 10f);
            _body.color = enraged ? Color.Lerp(Color.white, new Color(1f, 0.55f, 0.5f, 1f), 0.35f + 0.45f * pulse) : Color.white;
        }

        /// <summary>White hit flash for 70 ms (prompt §10).</summary>
        public void Flash() => _flashLeft = 0.07f;

        float _face = 1f, _hitLeft, _dieLeft, _spawnLeft;
        const float SpawnTime = 0.22f;
        public bool Spawning => _spawnLeft > 0f;
        const float HitTime = 0.15f, DieTime = 0.18f;
        /// <summary>Px the body is knocked back on a hit (picture only: the sim position does not move).</summary>
        public const float Recoil = 7f;

        /// <summary>A hit: the body squashes and is knocked back a few px, then springs back (prompt §10 "lùi nhẹ hình ảnh").</summary>
        public void Hit()
        {
            Flash();
            _spawnLeft = 0f; // a hit lands on a fully grown body
            if (Juice.ReduceMotion || Dying) { ApplyHit(0f); return; }
            _hitLeft = HitTime;
            ApplyHit(1f);
        }

        /// <summary>Body squash this frame (1 = none): tests read it.</summary>
        public Vector2 BodySquash => new Vector2(Mathf.Abs(_body.rectTransform.localScale.x), _body.rectTransform.localScale.y);
        /// <summary>M45: the hit/spawn squash alone, without the gait's own squash.</summary>
        public Vector2 HitSquash => new Vector2(BodySquash.x / _pose.ScaleX, BodySquash.y / _pose.ScaleY);
        public float BodyOffsetX => _body.rectTransform.anchoredPosition.x;

        void ApplyHit(float k)
        {
            // k: 1 at the hit, 0 at rest. Squash wide-and-short, pushed away from Doggo (to the right).
            float sx = (1f + 0.18f * k) * _pose.ScaleX, sy = (1f - 0.16f * k) * _pose.ScaleY;
            float g = _spawnLeft > 0f ? Ease.OutBack(1f - _spawnLeft / SpawnTime) : 1f; // spawn pop-in
            var s = new Vector3(_face * sx * g, sy * g, 1f);
            _body.rectTransform.localScale = s;
            _flash.rectTransform.localScale = s;
            var off = new Vector2(Recoil * k, 0f);
            _body.rectTransform.anchoredPosition = off;
            _flash.rectTransform.anchoredPosition = off;
        }

        /// <summary>Set when the sim killed this enemy (not a leak): the view pops instead of vanishing.</summary>
        public bool Killed { get; set; }
        public bool Dying => _dieLeft > 0f;

        /// <summary>Death pop: swells to 120% then shrinks to nothing in 0.18 s. False when there is nothing to play.</summary>
        public bool Die()
        {
            if (Juice.ReduceMotion || !gameObject.activeSelf) return false;
            _overhead.gameObject.SetActive(false); // the bar goes with the last blow; the body pops
            _dieLeft = DieTime;
            _hitLeft = 0f;
            ApplyHit(0f);
            return true;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_flashLeft > 0f)
            {
                _flashLeft -= dt;
                _flash.color = new Color(1f, 1f, 1f, Mathf.Clamp01(_flashLeft / 0.07f) * 0.85f);
            }
            if (_spawnLeft > 0f)
            {
                _spawnLeft = Mathf.Max(0f, _spawnLeft - dt);
                if (_hitLeft <= 0f) ApplyHit(0f);
            }
            if (_hitLeft > 0f)
            {
                _hitLeft = Mathf.Max(0f, _hitLeft - dt);
                ApplyHit(_hitLeft / HitTime);
            }
            if (_attackLeft > 0f)
            {
                // At most one attack frame per drawn frame: a hitch never skips the strike.
                _attackLeft = Mathf.Max(0f, _attackLeft - Mathf.Min(dt, KitArt.AttackFrameTime));
                float done = KitArt.AttackFrames * KitArt.AttackFrameTime - _attackLeft;
                SetFrame(_walkCount + Mathf.Min(KitArt.AttackFrames - 1, (int)(done / KitArt.AttackFrameTime)));
            }
            if (_dieLeft > 0f)
            {
                _dieLeft = Mathf.Max(0f, _dieLeft - dt);
                float t = 1f - _dieLeft / DieTime;
                float s = t < 0.35f ? Mathf.Lerp(1f, 1.2f, t / 0.35f) : Mathf.Lerp(1.2f, 0f, (t - 0.35f) / 0.65f);
                // Scale about the feet-ish centre: the rect pivot is top-left, so shift to keep the middle in place.
                var size = Rect.sizeDelta;
                Rect.localScale = new Vector3(s, s, 1f);
                Rect.anchoredPosition = _dieAt + new Vector2(size.x * (1f - s) / 2f, -size.y * (1f - s) / 2f);
                if (_dieLeft <= 0f) Hide();
            }
        }

        Vector2 _dieAt;
        /// <summary>Starts the pop where the enemy last stood.</summary>
        public bool DieHere()
        {
            _dieAt = Rect.anchoredPosition;
            return Die();
        }

        public void Hide()
        {
            EnemyId = -1;
            _gaitId = -1;
            _pose = EnemyGait.Pose.Rest;
            _dieLeft = _hitLeft = _attackLeft = 0f;
            Killed = false;
            Leaked = false;
            Rect.localScale = Vector3.one;
            gameObject.SetActive(false);
            if (_overhead != null) _overhead.gameObject.SetActive(false);
        }

        /// <summary>The overhead holder (pool prewarm).</summary>
        public GameObject Overhead => _overhead.gameObject;
    }
}
