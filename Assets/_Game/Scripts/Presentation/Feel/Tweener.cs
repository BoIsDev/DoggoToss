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
        }

        const int Capacity = 64;
        readonly Tween[] _tweens = new Tween[Capacity];

        public int ActiveCount
        {
            get { int n = 0; for (int i = 0; i < Capacity; i++) if (_tweens[i].Active) n++; return n; }
        }

        public void Move(RectTransform rt, Vector2 to, float seconds, Func<float, float> ease) =>
            Start(rt, Kind.Move, rt.anchoredPosition, to, seconds, ease);

        public void Scale(RectTransform rt, float from, float to, float seconds, Func<float, float> ease)
        {
            rt.localScale = new Vector3(from, from, 1f);
            Start(rt, Kind.Scale, new Vector3(from, from, 1f), new Vector3(to, to, 1f), seconds, ease);
        }

        void Start(RectTransform rt, Kind kind, Vector3 from, Vector3 to, float seconds, Func<float, float> ease)
        {
            int free = -1;
            for (int i = 0; i < Capacity; i++)
            {
                if (_tweens[i].Active && _tweens[i].Target == rt && _tweens[i].Kind == kind) { free = i; break; }
                if (!_tweens[i].Active && free < 0) free = i;
            }
            if (Juice.ReduceMotion || seconds <= 0f || free < 0) { Apply(rt, kind, to); if (free >= 0) _tweens[free].Active = false; return; }
            _tweens[free] = new Tween { Active = true, Target = rt, Kind = kind, From = from, To = to, Duration = seconds, Time = 0f, Ease = ease };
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
            if (t.Target != null) Apply(t.Target, t.Kind, t.To);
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
                Apply(t.Target, t.Kind, Vector3.LerpUnclamped(t.From, t.To, e));
                if (u >= 1f) { Apply(t.Target, t.Kind, t.To); t.Active = false; }
            }
        }

        static void Apply(RectTransform rt, Kind kind, Vector3 v)
        {
            if (kind == Kind.Move) rt.anchoredPosition = v;
            else rt.localScale = v;
        }
    }
}
