using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M34 (review: buttons squeezed between the cream's rim and the popup's edge, margins different per popup): one frame for
    /// every wooden popup — Settings/pause, Victory/Defeat, QUIT. body-footer.png is the body with a taller bottom wooden band;
    /// the button row sits on that wood with the same margin above and below, and the side margins match.
    /// </summary>
    public static class PopupFrame
    {
        /// <summary>Drawn thickness of the top band and of the (taller) bottom band.</summary>
        public const float Top = 150f, Bottom = 190f;
        /// <summary>The bottom band's plain wood, measured from the popup's bottom edge (rim below, cream rim above).</summary>
        public const float WoodFrom = 14f, WoodTo = 152f;
        public const float ButtonH = 96f;
        /// <summary>Gap between a button and the wood's edges (top and bottom alike), and the side inset of a button row.</summary>
        public const float ButtonMargin = (WoodTo - WoodFrom - ButtonH) / 2f, SideInset = 44f;

        public static void Skin(Image body)
        {
            var s = KitArt.Popup("body-footer");
            if (s != null) UiSkin.Sliced(body, s, Bottom); // the bottom border is the sprite's biggest: it sets the scale
            else UiSkin.Sliced(body, KitArt.Popup("body"), Top);
        }

        /// <summary>Top of the button row for a body whose top is at <paramref name="bodyTop"/> (y down).</summary>
        public static float ButtonY(float bodyTop, float bodyH) => bodyTop + bodyH - WoodFrom - ButtonMargin - ButtonH;

        /// <summary>Body height for <paramref name="content"/> units of cream between the bands.</summary>
        public static float BodyHeight(float content) => Top + content + Bottom;

    }
}
