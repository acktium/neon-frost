using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält die Regeln eines Laufs: Ebenen, Klon-Chips und Rückfälle. Datei: tuning/run.json.</summary>
    public sealed class RunTuning
    {
        internal RunTuning(FieldReader r)
        {
            FloorCount = r.Int("floorCount", 1, 99, "Zahl der Ebenen");
            ChipsCoop = r.Int("chipsCoop", 0, 20, "Klon-Chips zu zweit");
            ChipsSolo = r.Int("chipsSolo", 0, 20, "Klon-Chips allein");
            MaxSetbacks = r.Int("maxSetbacks", 0, 20, "Rückfälle, bevor der Lauf endet");
            StoryYear = r.Int("storyYear", 2000, 3000, "Jahr der Geschichte, für den Vorspann");
            HolidayMax = r.Int("holidayMax", 0, 20, "höchste Stufe des Heiligabend-Modus; jeder Sieg schaltet eine frei");
            HolidayHealthPerLevel = r.Float("holidayHealthPerLevel", 0f, 2f, "Anteil Leben, den Gegner und Bosse je Stufe dazubekommen");
        }

        public int FloorCount { get; }
        public int ChipsCoop { get; }
        public int ChipsSolo { get; }
        public int MaxSetbacks { get; }
        public int StoryYear { get; }
        public int HolidayMax { get; }
        public float HolidayHealthPerLevel { get; }
    }
}
