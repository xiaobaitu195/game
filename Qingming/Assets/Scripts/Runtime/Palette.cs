using UnityEngine;

namespace Qingming
{
    internal static class Palette
    {
        internal static readonly Color StoneBlue = Hex("3E5F70");
        internal static readonly Color StoneGreen = Hex("6E8F6A");
        internal static readonly Color Ochre = Hex("8C5A3C");
        internal static readonly Color Paper = Hex("EFE9DC");
        internal static readonly Color CloudWhite = Hex("F4F1E8");
        internal static readonly Color Zenith = Hex("78959D");
        internal static readonly Color Ambient = Hex("CFD8DC");

        internal static Color FarMountain(int index)
        {
            return Color.Lerp(Hex("6B7C86"), Hex("B8C4CC"), index / 3f);
        }

        internal static Color Shade(Color color, float factor)
        {
            return new Color(color.r * factor, color.g * factor, color.b * factor, color.a);
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlColor("#" + value, out Color color);
            return color;
        }
    }
}
