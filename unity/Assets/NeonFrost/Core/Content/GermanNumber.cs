using System.Globalization;

namespace NeonFrost.Core.Content
{
    /// <summary>Schreibt Zahlen so, wie sie in deutschen Texten stehen: Komma statt Punkt, keine überflüssigen Nullen.</summary>
    public static class GermanNumber
    {
        /// <summary>Höchstens decimals Nachkommastellen (Vorgabe drei).</summary>
        public static string Format(double value, int decimals = 3)
        {
            string pattern = decimals <= 0 ? "0" : "0." + new string('#', decimals);
            string text = value.ToString(pattern, CultureInfo.InvariantCulture).Replace('.', ',');
            return text == "-0" ? "0" : text;
        }
    }
}
