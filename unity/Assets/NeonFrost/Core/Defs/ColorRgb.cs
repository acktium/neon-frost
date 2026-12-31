using System.Globalization;

namespace NeonFrost.Core.Defs
{
    /// <summary>Hält eine Farbe aus drei Anteilen von 0 bis 255; in den Dateien steht sie als "#rrggbb".</summary>
    public readonly struct ColorRgb
    {
        private const int HexLength = 7;

        public readonly byte R;
        public readonly byte G;
        public readonly byte B;

        public ColorRgb(byte r, byte g, byte b)
        {
            R = r;
            G = g;
            B = b;
        }

        public static bool TryParse(string text, out ColorRgb color)
        {
            color = default;
            if (text == null || text.Length != HexLength || text[0] != '#'
                || !int.TryParse(text.Substring(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int value))
            {
                return false;
            }

            color = new ColorRgb((byte)(value >> 16), (byte)(value >> 8), (byte)value);
            return true;
        }

        public override string ToString()
        {
            return "#" + R.ToString("x2") + G.ToString("x2") + B.ToString("x2");
        }
    }
}
