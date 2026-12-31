using System.Globalization;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>Schreibt Kommazahlen und lange Zeiten auf Deutsch. Nur aufrufen, wenn sich der Wert ändert.</summary>
    public static class UiNumbers
    {
        private const int SecondsPerMinute = 60;
        private const int MinutesPerHour = 60;

        /// <summary>Höchstens eine Stelle hinter dem Komma: "7,5", "12".</summary>
        public static string Short(float value)
        {
            return value.ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',');
        }

        /// <summary>"12 min 5 s", ab einer Stunde "3 h 20 min".</summary>
        public static string Time(UiTexts texts, double seconds)
        {
            int minutes = (int)(seconds / SecondsPerMinute);
            return minutes < MinutesPerHour
                ? texts.Fill("menu.stat_minutes", minutes, (int)seconds % SecondsPerMinute)
                : texts.Fill("menu.stat_hours", minutes / MinutesPerHour, minutes % MinutesPerHour);
        }
    }
}
