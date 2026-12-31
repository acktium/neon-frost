using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>Hält die Fahndung über Ebenen hinweg; Teil des Spielstands.</summary>
    public sealed class WantedState
    {
        /// <summary>Gesammelte Hitze aus Verbrechen; die Schwellen der Sterne stehen in tuning/wanted.</summary>
        public float Heat { get; internal set; }

        /// <summary>Fahndungssterne 0 bis 3.</summary>
        public int Stars { get; internal set; }

        /// <summary>Restliche Sekunden der Verfolgung.</summary>
        public float ChaseLeft { get; internal set; }

        /// <summary>Restliche Sekunden, in denen die Polizei einen frischen Ort kennt; danach sucht sie breiter.</summary>
        public float KnownLeft { get; internal set; }
    }

    /// <summary>Hält, was die Polizei auf dieser Ebene gerade tut. Entsteht je Ebene neu.</summary>
    public sealed class PoliceState
    {
        /// <summary>Sekunden bis zur nächsten Streife.</summary>
        public float PatrolLeft { get; internal set; }

        /// <summary>Wo die Streife ankommt.</summary>
        public Vec2 PatrolPos { get; internal set; }

        /// <summary>Sekunden seit dem letzten gemeldeten Verbrechen.</summary>
        public float SecondsSinceCrime { get; internal set; }

        /// <summary>Wahr, wenn eine Streife angekündigt und unterwegs ist.</summary>
        public bool IsPatrolComing { get; internal set; }

        /// <summary>Sekunden bis zur nächsten Razzia; ohne HasRaidClock ohne Bedeutung.</summary>
        public float RaidLeft { get; internal set; }

        /// <summary>Wahr, solange genug Sterne für eine Razzia da sind und ihre Uhr läuft.</summary>
        public bool HasRaidClock { get; internal set; }

        /// <summary>Die angekündigte Streife ist eine Razzia und sieht in den Verstecken nach.</summary>
        public bool IsRaidComing { get; internal set; }

        /// <summary>
        /// Wo die Polizei sucht: letzte Sichtung, gemeldeter Tatort, sonst die Mitte der Karte. Nie heimlich der Ort der Brüder.
        /// WantedState.KnownLeft sagt, wie lange die Meldung noch frisch ist. Ohne HasSearchPos ohne Bedeutung.
        /// </summary>
        public Vec2 SearchPos { get; internal set; }

        /// <summary>Falsch, solange die Polizei auf dieser Ebene keinen Ort kennt.</summary>
        public bool HasSearchPos { get; internal set; }

        /// <summary>Wahr, solange ein Polizist einen Bruder sieht; die Uhr der Fahndung läuft dann nicht ab.</summary>
        public bool IsSeeingBrothers { get; internal set; }

        /// <summary>Wahr, sobald auf dieser Ebene einmal gefahndet wurde; dann gilt kein Auftrag mehr als lautlos erledigt.</summary>
        public bool WasWanted { get; internal set; }
    }
}
