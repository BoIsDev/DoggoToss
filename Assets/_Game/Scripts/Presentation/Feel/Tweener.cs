using System;
using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Tiny pooled tween runner for RectTransform position/scale (no third-party package, no per-frame allocation).
    /// A new tween on the same target+kind replaces the old one. ReduceMotion makes every tween instant.
    /// </summary>
    public sealed class Tweener : MonoBehaviour
    {
        enum Kind { Move, Scale }

        struct Tween
        {
            public bool Active;
            public RectTransform Target;
            public Kind Kind;
            public Vector3 From, To;
            public float Duration, Time;
            public Func<float, float> Ease;
            public bool Centered;
            public Vector2 RestPos; // Centered scale: where the target sits at its final scale
        }

        const int Capacity = 64;
        readonly Tween[] _tweens = new Tween[Capacity];

        public int ActiveCount
        {
            get { int n = 0; for (int i = 0; i < Capacity; i++) if (_tweens[i].Active) n++; return n; }
        }

        public void Move(RectTransform rt, Vector2 to, float seconds, Func<float, float> ease) =>
            StartTween(rt, Kind.Move, rt.anchoredPosition, to, seconds, ease);

        void ApplyAt(int i, Vector3 v)
        {
            ref var t = ref _tweens[i];
            Apply(t.Target, t.Kind, v);
            if (t.Kind == Kind.Scale && t.Centered)
            {
                var size = t.Target.rect.size;
                float d = (t.To.x - v.x) / 2f;
                t.Target.anchoredPosition = t.RestPos + new Vector2(size.x * d, -size.y * d);
            }
        }

        /// <param name="centered">
        /// Grow/shrink around the visual centre (our rects pivot top-left). Only for targets nothing else moves while
        /// the tween runs; rt must already be at its rest position for scale <paramref name="to"/>.
        /// </param>
        public void Scale(RectTransform rt, float from, float to, float seconds, Func<float, float> ease, bool centered = false)
        {
            for (int k = 0; k < Capacity; k++)
                if (_tweens[k].Active && _tweens[k].Target == rt && _tweens[k].Kind == Kind.Scale) Finish(k);
            var restPos = rt.anchoredPosition; // after settling a replaced centred tween
            int i = StartTween(rt, Kind.Scale, new Vector3(from, from, 1f), new Vector3(to, to, 1f), seconds, ease);
            if (i < 0) return;
            _tweens[i].Centered = centered;
            _tweens[i].RestPos = restPos;
            ApplyAt(i, _tweens[i].From);
        }

        /// <returns>The running slot, or -1 when it was applied instantly.</returns>
        int StartTween(RectTransform rt, Kind kind, Vector3 from, Vector3 to, float seconds, Func<float, float> ease)
        {
            int free = -1;
            for (int i = 0; i < Capacity; i++)
            {
                if (_tweens[i].Active && _tweens[i].Target == rt && _tweens[i].Kind == kind) { free = i; break; }
                if (!_tweens[i].Active && free < 0) free = i;
            }
            if (free >= 0 && _tweens[free].Active) Finish(free); // replaced: settle the old one (restores a centred rest spot)
            if (Juice.ReduceMotion || seconds <= 0f || free < 0) { Apply(rt, kind, to); return -1; }
            _tweens[free] = new Tween { Active = true, Target = rt, Kind = kind, From = from, To = to, Duration = seconds, Time = 0f, Ease = ease };
            return free;
        }

        /// <summary>Jump every tween on rt to its end (e.g. before the layout changes under it).</summary>
        public void Complete(RectTransform rt)
        {
            for (int i = 0; i < Capacity; i++)
                if (_tweens[i].Active && _tweens[i].Target == rt) Finish(i);
        }

        public void CompleteAll()
        {
            for (int i = 0; i < Capacity; i++) if (_tweens[i].Active) Finish(i);
        }

        void Finish(int i)
        {
            ref var t = ref _tweens[i];
            if (t.Target != null) ApplyAt(i, t.To);
            t.Active = false;
        }

        void Update()
        {
            float dt = UnityEngine.Time.unscaledDeltaTime;
            for (int i = 0; i < Capacity; i++)
            {
                ref var t = ref _tweens[i];
                if (!t.Active) continue;
                if (t.Target == null) { t.Active = false; continue; }
                t.Time += dt;
                float u = t.Duration <= 0f ? 1f : Mathf.Clamp01(t.Time / t.Duration);
                float e = t.Ease != null ? t.Ease(u) : u;
                ApplyAt(i, Vector3.LerpUnclamped(t.From, t.To, e));
                if (u >= 1f) { ApplyAt(i, t.To); t.Active = false; }
            }
        }

        static void Apply(RectTransform rt, Kind kind, Vector3 v)
        {
            if (kind == Kind.Move) rt.anchoredPosition = v;
            else rt.localScale = v;
        }
    }
}
