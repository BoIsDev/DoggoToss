using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Wave reward (M7 A5): up to 12 paw coins arc from the field into the HUD wallet, one after another; each landing
    /// ticks the wallet up (<see cref="HudView.AddCoin"/>). Pooled; Reduce Motion skips the flight and shows the total.
    /// M55 (user's pick "Bung ra rồi hút vào"): the coins burst out in a ring, hang for a beat, then are sucked into the
    /// wallet one after another.
    /// </summary>
    public sealed class CoinFly : MonoBehaviour
    {
        public const int MaxCoins = 12;
        public const float Burst = 0.3f, Hang = 0.12f, Suck = 0.35f, SuckGap = 0.03f;

        /// <summary>Seconds after the start when coin <paramref name="i"/> lands in the wallet.</summary>
        public static float LandAt(int i) => Burst + Hang + SuckGap * i + Suck;

        /// <summary>
        /// Coin <paramref name="i"/> of <paramref name="n"/> at <paramref name="t"/> s (y down): out to its spot on the ring,
        /// a little bob while it hangs, then an accelerating pull into <paramref name="to"/>. Size in px, spin in degrees.
        /// </summary>
        public static Vector2 PathAt(int i, int n, float t, Vector2 from, Vector2 to, out float size, out float spin)
        {
            float a = (i + 0.5f) / Mathf.Max(1, n) * Mathf.PI * 2f + 0.35f * Mathf.Sin(i * 7.1f);
            float r = 130f + 30f * (i * 7 % 5);
            var spot = from + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.8f) * r;
            float outK = Ease.OutCubic(t / Burst);
            spin = 200f * outK;
            float pull = (t - Burst - Hang - SuckGap * i) / Suck;
            if (pull <= 0f)
            {
                size = 64f;
                return Vector2.LerpUnclamped(from, spot, outK) + new Vector2(0f, t > Burst ? -4f * Mathf.Sin((t - Burst) * 18f) : 0f);
            }
            float k = Ease.InCubic(pull);
            size = Mathf.Lerp(64f, 44f, k);
            return Vector2.Lerp(spot, to, k);
        }
        readonly Image[] _coins = new Image[MaxCoins];
        readonly float[] _t = new float[MaxCoins];
        readonly int[] _value = new int[MaxCoins];
        Vector2 _from, _to;
        int _count;
        HudView _hud;

        public bool Flying => _count > 0;
        public int CoinsInFlight { get { int n = 0; for (int i = 0; i < _count; i++) if (_t[i] < LandAt(i)) n++; return n; } }

        public static CoinFly Create(Transform parent)
        {
            var rt = UiFactory.Rect("CoinFly", parent);
            UiFactory.Stretch(rt);
            rt.pivot = new Vector2(0f, 1f);
            var f = rt.gameObject.AddComponent<CoinFly>();
            var sprite = KitArt.Gui(KitGui.PawCoin);
            for (int i = 0; i < MaxCoins; i++)
            {
                var img = UiFactory.Image($"Coin{i}", rt, sprite != null ? Color.white : new Color32(0xF5, 0xC0, 0x30, 0xFF));
                img.sprite = sprite != null ? sprite : ProceduralArt.Particle;
                img.preserveAspect = true;
                img.raycastTarget = false;
                img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                img.gameObject.SetActive(false);
                f._coins[i] = img;
            }
            return f;
        }

        /// <summary>
        /// Flies <paramref name="amount"/> coins from <paramref name="from"/> (this layer's space, y down) to the wallet.
        /// The wallet shows <paramref name="before"/> until they land.
        /// </summary>
        public void Fly(Vector2 from, int before, int amount, HudView hud)
        {
            Finish();
            if (amount <= 0) return;
            _hud = hud;
            if (Juice.ReduceMotion) return; // the wallet simply shows the new total
            hud.HoldCoins(before);
            _from = from;
            var rt = (RectTransform)transform;
            Vector2 local = rt.InverseTransformPoint(hud.CoinTarget.TransformPoint(hud.CoinTarget.rect.center));
            _to = new Vector2(local.x - rt.rect.xMin, rt.rect.yMax - local.y);
            _count = Mathf.Min(MaxCoins, amount);
            for (int i = 0; i < _count; i++)
            {
                _value[i] = amount / _count + (i < amount % _count ? 1 : 0);
                _t[i] = 0f; // all burst out together; the pull is staggered (PathAt)
                _coins[i].gameObject.SetActive(false);
            }
            transform.SetAsLastSibling();
        }

        /// <summary>Lands everything now (phase changes, new run).</summary>
        public void Finish()
        {
            for (int i = 0; i < MaxCoins; i++) _coins[i].gameObject.SetActive(false);
            _count = 0;
            if (_hud != null && _hud.HoldingCoins) _hud.ReleaseCoins();
        }

        void Update()
        {
            if (_count == 0) return;
            float dt = Time.unscaledDeltaTime;
            bool any = false;
            for (int i = 0; i < _count; i++)
            {
                float land = LandAt(i);
                if (_t[i] >= land) continue;
                any = true;
                _t[i] += dt;
                var img = _coins[i];
                if (_t[i] >= land)
                {
                    img.gameObject.SetActive(false);
                    _hud.AddCoin(_value[i]);
                    continue;
                }
                if (!img.gameObject.activeSelf) img.gameObject.SetActive(true);
                var p = PathAt(i, _count, _t[i], _from, _to, out float s, out float spin);
                img.rectTransform.anchoredPosition = new Vector2(p.x, -p.y);
                img.rectTransform.sizeDelta = new Vector2(s, s);
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, spin);
            }
            if (!any) Finish();
        }
    }
}
