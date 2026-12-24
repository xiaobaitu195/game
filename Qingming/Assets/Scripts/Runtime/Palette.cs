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

        // 越远越淡、越远越偏蓝灰：远山四层的唯一分层依据
        internal static Color FarMountain(int index)
        {
            switch (index)
            {
                case 0: return Hex("8496A4");
                case 1: return Hex("96A7B3");
                case 2: return Hex("A8B7C1");
                default: return Hex("BCC8D0");
            }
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
