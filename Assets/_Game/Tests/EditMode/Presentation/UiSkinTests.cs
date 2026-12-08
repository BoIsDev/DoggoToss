using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Tests.Presentation
{
    public class UiSkinTests
    {
        static float Drawn(Sprite s, float multiplier) => Mathf.Max(Mathf.Max(s.border.x, s.border.z), Mathf.Max(s.border.y, s.border.w)) / multiplier;

        [Test]
        public void Sliced_EdgeNeverExceedsHalf()
        {
            var s = KitArt.Gui(KitGui.ButtonPrimary);
            Assert.That(Drawn(s, UiSkin.Multiplier(s, 40f, new Vector2(300f, 44f))), Is.LessThanOrEqualTo(22f + 1e-3f), "short HUD button");
            Assert.That(Drawn(s, UiSkin.Multiplier(s, 40f, new Vector2(600f, 140f))), Is.EqualTo(40f).Within(1e-3f), "roomy button keeps the asked edge");
            Assert.That(Drawn(s, UiSkin.Multiplier(s, 40f, new Vector2(0f, 0f))), Is.GreaterThan(0f), "zero size never divides by zero");
        }

        [Test]
        public void Sliced_WithoutSpriteLeavesImageAlone()
        {
            var go = new GameObject("img", typeof(RectTransform), typeof(Image));
            var img = go.GetComponent<Image>();
            UiSkin.Sliced(img, null, 20f);
            Assert.That(img.sprite, Is.Null);
            Assert.That(img.type, Is.EqualTo(Image.Type.Simple));
            Object.DestroyImmediate(go);
        }
    }
}
