using UnityEngine;
using UnityEngine.UI;

namespace EnglishStrike.UI
{
    /// <summary>
    /// Shared Alpha HUD colours and UGUI interaction states.
    /// Presentation-only: never owns shooting, answering or save state.
    /// </summary>
    public static class TacticalPalette
    {
        public static readonly Color Night = Rgb(7, 21, 34, .94f);
        public static readonly Color Panel = Rgb(13, 29, 43, .88f);
        public static readonly Color PanelSoft = Rgb(13, 29, 43, .72f);
        public static readonly Color Cyan = Rgb(86, 224, 234);
        public static readonly Color Success = Rgb(126, 244, 190);
        public static readonly Color Amber = Rgb(249, 182, 101);
        public static readonly Color Danger = Rgb(255, 113, 107);
        public static readonly Color Text = Rgb(236, 247, 251);
        public static readonly Color Muted = Rgb(153, 182, 195);
        public static readonly Color Track = Rgb(31, 59, 74, .95f);

        static Color Rgb(byte r, byte g, byte b, float alpha = 1)
        {
            return new Color(r / 255f, g / 255f, b / 255f, alpha);
        }

        public static void Decorate(Image image)
        {
            if (image) image.raycastTarget = false;
        }

        public static void StyleButton(Button button, Color normal)
        {
            if (!button) return;
            var colors = button.colors;
            colors.normalColor = normal;
            colors.highlightedColor = Color.Lerp(normal, Cyan, .22f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = Color.Lerp(normal, Cyan, .42f);
            colors.disabledColor = new Color(normal.r, normal.g, normal.b, .35f);
            colors.colorMultiplier = 1;
            colors.fadeDuration = .08f;
            button.colors = colors;
            button.transition = Selectable.Transition.ColorTint;
        }
    }
}
