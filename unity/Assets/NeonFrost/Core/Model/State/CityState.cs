using System.Collections.Generic;
using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>
    /// Hält, was in der lebenden Stadt dieser Ebene geschah: Brand, letzter Gefallener, Segen, Gespräche der Brüder und
    /// benutzte warme Orte.
    /// </summary>
    public sealed class CityState
    {
        // Nummern der Dinge, an denen sich die Brüder schon gewärmt haben, und Räume, über die sie schon sprachen.
        internal readonly List<int> WarmedList = new List<int>();
        internal readonly List<string> ToldList = new List<string>();
        internal readonly List<int> SprayerList = new List<int>();

        /// <summary>Kennungen der Feuerwehrleute, die in diesem Schritt löschen.</summary>
        public IReadOnlyList<int> Sprayers => SprayerList;

        /// <summary>Brennendes Feuer des laufenden Vorfalls; null ohne.</summary>
        public Zone Fire { get; internal set; }

        /// <summary>Restliche Sekunden, bis die Feuerwehr kommt.</summary>
        public float AlarmLeft { get; internal set; }

        /// <summary>Wahr, sobald die Helfer des laufenden Vorfalls unterwegs sind.</summary>
        public bool IsCrewCalled { get; internal set; }

        /// <summary>So lange wird schon gelöscht oder verbunden.</summary>
        public float WorkSeconds { get; internal set; }

        /// <summary>Wahr, wenn draußen jemand liegt, um den sich noch niemand gekümmert hat.</summary>
        public bool HasBody { get; internal set; }

        public Vec2 BodyPos { get; internal set; }

        /// <summary>Restliche Sekunden bis zur nächsten Liedzeile.</summary>
        public float SongLeft { get; internal set; }

        /// <summary>Der Segen ist bezahlt; er wirkt auf dieser Ebene genau einmal.</summary>
        public bool IsBlessingBought { get; internal set; }

        public bool IsBlessingUsed { get; internal set; }

        /// <summary>So lange ist es schon ruhig genug für ein Gespräch.</summary>
        public float QuietSeconds { get; internal set; }

        /// <summary>Restliche Sekunden, bis die Brüder wieder etwas zu einem Raum sagen.</summary>
        public float TalkPauseLeft { get; internal set; }

        /// <summary>Textschlüssel der Antwort, die noch kommt; leer ohne.</summary>
        public string AnswerKey { get; internal set; } = "";

        public int AnswerVariant { get; internal set; }
        public int AnswerSpeakerId { get; internal set; }
        public float AnswerLeft { get; internal set; }

        /// <summary>Die Nachricht über die letzte Antwort am Lagerfeuer war schon zu lesen.</summary>
        public bool IsNewsShown { get; internal set; }

        /// <summary>Ein Bewohner hat die Brüder schon darauf angesprochen.</summary>
        public bool IsFaceShown { get; internal set; }

        /// <summary>So lange stehen alle schon am selben warmen Ort.</summary>
        public float WarmSeconds { get; internal set; }

        /// <summary>Kennung dieses Orts; 0 ohne.</summary>
        public int WarmPropId { get; internal set; }
    }
}
