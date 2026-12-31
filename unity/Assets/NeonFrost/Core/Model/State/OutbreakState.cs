using System.Collections.Generic;
using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>Hält einen Klon, der gerade aus einem zerbrochenen Tank steigt.</summary>
    public sealed class HatchingClone
    {
        internal HatchingClone(Vec2 pos, float seconds)
        {
            Pos = pos;
            Total = seconds;
            Left = seconds;
        }

        /// <summary>Hier wird er stehen.</summary>
        public Vec2 Pos { get; }

        /// <summary>Ganze Dauer der Ansage in Sekunden.</summary>
        public float Total { get; }

        public float Left { get; internal set; }
    }

    /// <summary>Hält die Klon-Tanks der Ebene und den Ausbruch, den ein zerbrochener Tank auslöst.</summary>
    public sealed class OutbreakState
    {
        internal readonly List<int> TankList = new List<int>();
        internal readonly List<HatchingClone> HatchingList = new List<HatchingClone>();

        /// <summary>Kennungen der Tanks, die noch heil sind.</summary>
        public IReadOnlyList<int> Tanks => TankList;

        /// <summary>Klone, die gerade aussteigen.</summary>
        public IReadOnlyList<HatchingClone> Hatching => HatchingList;

        /// <summary>Sind die Tanks der Ebene schon gezählt?</summary>
        internal bool IsStarted { get; set; }

        /// <summary>Läuft ein Ausbruch? Er endet, wenn kein Klon mehr lebt oder aussteigt.</summary>
        public bool IsActive { get; internal set; }

        /// <summary>Wo der erste Tank dieses Ausbruchs brach.</summary>
        public Vec2 Center { get; internal set; }

        /// <summary>Restliche Sekunden des Warnlichts.</summary>
        public float WarningLeft { get; internal set; }

        /// <summary>Nachbartank, der als nächster bricht; 0 ohne.</summary>
        public int CrackingId { get; internal set; }

        public float CrackingLeft { get; internal set; }

        /// <summary>Wie viele Gefallene auf dieser Ebene schon als Klon aufgestanden sind.</summary>
        public int Infections { get; internal set; }

        public float MoanLeft { get; internal set; }
    }
}
