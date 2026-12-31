using System.Collections.Generic;
using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>Nennt die Vorfälle auf der Straße.</summary>
    public enum IncidentKind
    {
        None,

        /// <summary>Zwei Gangster erpressen einen Händler.</summary>
        Shakedown,

        /// <summary>Eine Lieferdrohne lässt ihre Fracht fallen.</summary>
        Delivery,

        /// <summary>Gangster und Polizisten geraten aneinander.</summary>
        Quarrel,

        /// <summary>Zwei Gangs, später Gang und Konzern, kämpfen um eine Straße.</summary>
        GangWar,

        /// <summary>Ein Streifenwagen fährt durch das Viertel.</summary>
        Patrol,

        /// <summary>Ein betrunkener Weihnachtsmann braucht Hilfe.</summary>
        Santa,

        /// <summary>Sternsinger am Weihnachtsbaum.</summary>
        Carol,

        /// <summary>Etwas brennt, die Feuerwehr löscht.</summary>
        Fire,

        /// <summary>Sanitäter kümmern sich um einen Gefallenen.</summary>
        Medics
    }

    /// <summary>
    /// Hält den einen laufenden Vorfall der Ebene. Für einen zweiten gibt es keinen Platz: So kann nie mehr als einer zugleich
    /// laufen (W-10).
    /// </summary>
    public sealed class IncidentState
    {
        internal readonly List<int> MemberList = new List<int>();
        internal readonly List<int> LeavingList = new List<int>();
        internal readonly List<IncidentKind> RecentList = new List<IncidentKind>();

        public IncidentKind Kind { get; internal set; }
        public bool IsRunning => Kind != IncidentKind.None;

        /// <summary>Beteiligte Figuren.</summary>
        public IReadOnlyList<int> Members => MemberList;

        /// <summary>Beteiligte eines beendeten Vorfalls; sie verschwinden, sobald kein Bruder mehr in der Nähe ist.</summary>
        public IReadOnlyList<int> Leaving => LeavingList;

        /// <summary>Zuletzt gelaufene Arten, älteste zuerst.</summary>
        public IReadOnlyList<IncidentKind> Recent => RecentList;

        /// <summary>Bedrohter Händler; 0 ohne.</summary>
        public int VictimId { get; internal set; }

        /// <summary>Wahr, sobald einer der Erpresser seinen Spruch gesagt hat.</summary>
        public bool HasSpoken { get; internal set; }

        /// <summary>Wo er begann.</summary>
        public Vec2 Center { get; internal set; }

        /// <summary>Restliche Sekunden, bis sich der Vorfall entscheidet.</summary>
        public float Left { get; internal set; }

        /// <summary>Restliche Sekunden, nach denen er auf jeden Fall endet, auch wenn nie ein Bruder kam.</summary>
        public float WithdrawLeft { get; internal set; }

        /// <summary>Sekunden bis zum nächsten Versuch; negativ heißt: noch nicht ausgelost.</summary>
        public float NextLeft { get; internal set; } = -1f;

        /// <summary>So lange ist es schon ruhig: kein Alarm, keine Fahndung, niemand getroffen.</summary>
        public float CalmSeconds { get; internal set; }

        /// <summary>Wie viele Vorfälle es auf dieser Ebene schon gab.</summary>
        public int Count { get; internal set; }
    }
}
