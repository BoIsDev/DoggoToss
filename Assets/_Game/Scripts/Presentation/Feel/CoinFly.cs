using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Wave reward (M7 A5): up to 12 paw coins arc from the field into the HUD wallet, one after another; each landing
    /// ticks the wallet up (<see cref="HudView.AddCoin"/>). Pooled; Reduce Motion skips the flight and shows the total.
    /// </summary>
    public sealed class CoinFly : MonoBehaviour
    {
        public const int MaxCoins = 12;
        const float Flight = 0.45f, Stagger = 0.06f;
        readonly Image[] _coins = new Image[MaxCoins];
        readonly float[] _t = new float[MaxCoins];
        readonly int[] _value = new int[MaxCoins];
        Vector2 _from, _to;
        int _count;
        HudView _hud;

        public bool Flying => _count > 0;
        public int CoinsInFlight { get { int n = 0; for (int i = 0; i < _count; i++) if (_t[i] < Flight) n++; return n; } }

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
                _t[i] = -i * Stagger;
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
                if (_t[i] >= Flight) continue;
                any = true;
                _t[i] += dt;
                var img = _coins[i];
                if (_t[i] < 0f) continue;
                if (_t[i] >= Flight)
                {
                    img.gameObject.SetActive(false);
                    _hud.AddCoin(_value[i]);
                    continue;
                }
                if (!img.gameObject.activeSelf) img.gameObject.SetActive(true);
                float u = Ease.InOutSine(_t[i] / Flight);
                // Quadratic arc: spread sideways a little per coin, peak above the straight line.
                var mid = (_from + _to) / 2f + new Vector2((i % 3 - 1) * 60f, -160f);
                var p = (1 - u) * (1 - u) * _from + 2 * (1 - u) * u * mid + u * u * _to;
                float s = Mathf.Lerp(64f, 44f, u);
                img.rectTransform.anchoredPosition = new Vector2(p.x, -p.y);
                img.rectTransform.sizeDelta = new Vector2(s, s);
            }
            if (!any) Finish();
        }
    }
}
