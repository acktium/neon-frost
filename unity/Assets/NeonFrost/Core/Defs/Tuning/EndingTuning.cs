using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Nennt, wohin die Brüder die Stadt geführt haben.</summary>
    public enum CityPath
    {
        /// <summary>Kein Weg ist weit genug gegangen, oder Retten und ein böser Weg halten sich die Waage.</summary>
        Open,
        Rescue,
        Doom,
        Takeover
    }

    /// <summary>Nennt, wie sich die Lichtpunkte im Bild eines Endes bewegen.</summary>
    public enum LightMotion
    {
        /// <summary>Sie treiben ruhig zur Seite.</summary>
        Drift,

        /// <summary>Sie steigen wie Funken.</summary>
        Rise,
        Fall,

        /// <summary>Sie pendeln um ihren Ort.</summary>
        Swing
    }

    /// <summary>
    /// Hält die Abstimmung auf der Spitze und alle Enden: ihre Bedingungen und ihr Bild. Datei: tuning/endings.json; die Texte
    /// stehen unter der Kennung jedes Endes in texts/endings.json.
    /// </summary>
    public sealed class EndingTuning
    {
        internal EndingTuning(FieldReader r)
        {
            PathFrom = r.Int("pathFrom", 1, 100, "ab diesem Wert zählen Retten, Verdammen und Übernehmen als Weg der Stadt");
            Summit = new CampfireQuestionDef(r.Object("summit", "die Abstimmung nach dem letzten Boss; Texte in texts/campfire.json"));
            var endings = new List<EndingDef>();
            foreach (FieldReader ending in r.ObjectList("endings", 1, 20,
                "Enden nach Vorrang: Das erste, dessen Bedingungen stimmen, gilt; das letzte hat keine"))
            {
                endings.Add(new EndingDef(ending));
            }

            All = endings;
            if (endings.Count > 0 && !endings[endings.Count - 1].FitsAlways)
            {
                r.ReportRule("endings", "Das letzte Ende hat Bedingungen", endings[endings.Count - 1].Id, "ein Ende ohne Bedingungen",
                    "Manche Läufe hätten kein Ende.", "Stelle das offene Ende an den Schluss der Liste.");
            }
        }

        public int PathFrom { get; }
        public CampfireQuestionDef Summit { get; }

        /// <summary>Alle Enden nach Vorrang; das letzte passt immer.</summary>
        public IReadOnlyList<EndingDef> All { get; }

        /// <summary>Ende mit dieser Kennung; null, wenn es keines gibt.</summary>
        public EndingDef Find(string id)
        {
            foreach (EndingDef ending in All)
            {
                if (string.Equals(ending.Id, id, StringComparison.Ordinal))
                {
                    return ending;
                }
            }

            return null;
        }
    }

    /// <summary>Beschreibt ein Ende. Was als Bedingung fehlt, ist egal.</summary>
    public sealed class EndingDef
    {
        private const int MaxTrust = 100;
        private const int MaxCount = 99;

        internal EndingDef(FieldReader r)
        {
            Id = r.Text("id", "Kennung; danach heißen seine Texte, seine Musik (ending_<Kennung>) und seine Zeile in der Statistik");
            IsForAnyPath = !r.Has("path");
            Path = r.EnumOr("path", CityPath.Open, "Bedingung: Weg der Stadt");
            MinBrotherTrust = r.IntOr("minBrotherTrust", 0, MaxTrust, 0, "Bedingung: mindestens so viel Vertrauen der Brüder");
            MinQuarrels = r.IntOr("minQuarrels", 0, MaxCount, 0, "Bedingung: mindestens so oft waren sie uneinig");
            MaxQuarrels = r.IntOr("maxQuarrels", 0, MaxCount, MaxCount, "Bedingung: höchstens so oft waren sie uneinig");
            MinSecretRooms = r.IntOr("minSecretRooms", 0, MaxCount, 0, "Bedingung: so viele Geheimräume haben sie im Lauf betreten");
            SunShare = r.Float("sunShare", 0f, 1f, "wie weit die Sonne aufgeht, 1 heißt ganz");
            SnowWindFactor = r.Float("snowWindFactor", -2f, 2f, "Wind im Bild: seitliches Tempo als Anteil des Falltempos");
            LightColor = r.Color("lightColor", "Farbe der Lichtpunkte und des Titels");
            LightMotion = r.Enum<LightMotion>("lightMotion", "Bewegung der Lichtpunkte");
        }

        public string Id { get; }
        public bool IsForAnyPath { get; }
        public CityPath Path { get; }
        public int MinBrotherTrust { get; }
        public int MinQuarrels { get; }
        public int MaxQuarrels { get; }
        public int MinSecretRooms { get; }
        public float SunShare { get; }
        public float SnowWindFactor { get; }
        public ColorRgb LightColor { get; }
        public LightMotion LightMotion { get; }

        internal bool FitsAlways => IsForAnyPath && MinBrotherTrust == 0 && MinQuarrels == 0 && MaxQuarrels == MaxCount
            && MinSecretRooms == 0;
    }
}
