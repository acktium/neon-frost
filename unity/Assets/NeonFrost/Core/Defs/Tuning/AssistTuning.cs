using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält die Hilfestufen, die in den Einstellungen zur Wahl stehen. Datei: tuning/assist.json.</summary>
    public sealed class AssistTuning
    {
        internal AssistTuning(FieldReader r)
        {
            Normal = new AssistLevelDef(r.Object("normal", "Vorgabe: das Spiel, wie es gedacht ist"));
            Gentle = new AssistLevelDef(r.Object("gentle", "Hilfe Sanft"));
            Strong = new AssistLevelDef(r.Object("strong", "Hilfe Stark"));
        }

        public AssistLevelDef Normal { get; }
        public AssistLevelDef Gentle { get; }
        public AssistLevelDef Strong { get; }

        /// <summary>Stufe zu einer Kennung der Option assist; Unbekanntes ist Normal.</summary>
        public AssistLevelDef Of(string choice)
        {
            return choice == "gentle" ? Gentle : choice == "strong" ? Strong : Normal;
        }
    }

    /// <summary>
    /// Beschreibt eine Hilfestufe. Sie ändert nur, was die Brüder einstecken und wie sie aufstehen; Gegner, Tempo, Klon-Chips und
    /// Beute bleiben gleich.
    /// </summary>
    public sealed class AssistLevelDef
    {
        internal AssistLevelDef(FieldReader r)
        {
            DamageTakenFactor = r.Float("damageTakenFactor", 0.1f, 1f, "Faktor auf Schaden durch Gegner und Umwelt");
            ReviveSecondsFactor = r.Float("reviveSecondsFactor", 0.1f, 1f, "Faktor auf die Dauer des Aufhelfens");
            ReviveHealthFactor = r.Float("reviveHealthFactor", 1f, 3f, "Faktor auf das Leben nach dem Aufhelfen");
        }

        public float DamageTakenFactor { get; }
        public float ReviveSecondsFactor { get; }
        public float ReviveHealthFactor { get; }
    }
}
