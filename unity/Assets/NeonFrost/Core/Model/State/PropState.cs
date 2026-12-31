using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>Hält, was mit einem Ding geschehen ist; welche Felder gelten, hängt von seiner Art ab.</summary>
    public sealed class PropState
    {
        /// <summary>Geöffnet, geplündert, gehackt: gibt nichts mehr her.</summary>
        public bool IsUsed { get; internal set; }

        /// <summary>Wie oft es benutzt wurde (Automat).</summary>
        public int UseCount { get; internal set; }

        /// <summary>Körper ist offen und lässt alles durch: Energiebarriere der Zelle.</summary>
        public bool IsBodyOpen { get; internal set; }

        /// <summary>Restliche Sekunden, in denen es durch EMP oder Hack aus ist.</summary>
        public float OffLeft { get; internal set; }

        /// <summary>Restliche Sekunden, in denen es für die Brüder kämpft.</summary>
        public float AllyLeft { get; internal set; }

        /// <summary>So viele Sekunden ist es aus, sobald AllyLeft abgelaufen ist.</summary>
        public float RestSeconds { get; internal set; }

        /// <summary>Restliche Sekunden bis zur Kettenexplosion; 0 ohne.</summary>
        public float FuseLeft { get; internal set; }

        /// <summary>Wer es zur Explosion gebracht hat.</summary>
        public int FuseSourceId { get; internal set; }

        public SourceSide FuseSide { get; internal set; }

        /// <summary>Blickrichtung von Geschütz und Kamera im Bogenmaß.</summary>
        public float AimRadians { get; internal set; }

        /// <summary>Ziel von Geschütz oder Kamera; 0 ohne.</summary>
        public int TargetId { get; internal set; }

        /// <summary>Laufende Ansage eines Geschützes; null ohne.</summary>
        public AttackPlan Plan { get; internal set; }

        /// <summary>Sekunden bis zum nächsten Schuss eines Geschützes.</summary>
        public float CooldownLeft { get; internal set; }

        /// <summary>Entdeckung einer Kamera 0 bis 1.</summary>
        public float Detection { get; internal set; }

        /// <summary>Lampe ist an.</summary>
        public bool IsLit { get; internal set; } = true;

        /// <summary>Restliche Sekunden, in denen die gelöschte Lampe Gegnern auffällt; 0 ohne Spur.</summary>
        public float TraceLeft { get; internal set; }

        /// <summary>Wie sicher ein Gegner die dunkle Stelle schon bemerkt hat, 0 bis 1.</summary>
        public float TraceSeen { get; internal set; }

        /// <summary>Kennung dessen, der gerade nachsehen geht; 0 ohne.</summary>
        public int TraceFinderId { get; internal set; }
    }
}
