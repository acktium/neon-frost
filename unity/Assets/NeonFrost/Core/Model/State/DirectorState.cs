using System.Collections.Generic;

namespace NeonFrost.Core.Model
{
    /// <summary>Nennt die beiden Arten von Angriffsrechten; die Grenzen je Ebene stehen in tuning/calm.</summary>
    public enum AttackRightKind
    {
        /// <summary>Darf schießen: gilt für Ansage, Salve und die Atempause danach.</summary>
        Ranged,

        /// <summary>Darf bedrängen: gilt, solange der Nahkämpfer an seinem Ziel ist.</summary>
        Melee
    }

    /// <summary>Hält ein vergebenes Angriffsrecht.</summary>
    public sealed class AttackRight
    {
        internal AttackRight(int sourceId, int targetId, AttackRightKind kind, float secondsLeft)
        {
            SourceId = sourceId;
            TargetId = targetId;
            Kind = kind;
            SecondsLeft = secondsLeft;
        }

        /// <summary>Angreifer: Figur oder Geschütz.</summary>
        public int SourceId { get; }

        public int TargetId { get; }
        public AttackRightKind Kind { get; }

        /// <summary>Restliche Sekunden, bis es von selbst frei wird.</summary>
        public float SecondsLeft { get; internal set; }
    }

    /// <summary>Hält alle vergebenen Angriffsrechte. Nur AttackDirector ändert sie.</summary>
    public sealed class DirectorState
    {
        internal readonly List<AttackRight> RightList = new List<AttackRight>();

        /// <summary>Vergebene Rechte in der Reihenfolge der Vergabe.</summary>
        public IReadOnlyList<AttackRight> Rights => RightList;
    }
}
