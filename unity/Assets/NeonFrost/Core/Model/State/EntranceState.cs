using System.Collections.Generic;

namespace NeonFrost.Core.Model
{
    /// <summary>Nennt, wer da auftritt; danach richten sich Dauer, Ring und die Zeile auf dem Schild.</summary>
    public enum EntranceRole
    {
        None,
        Boss,
        Psycho,

        /// <summary>Besonders gefährliche Truppe mit Implantaten.</summary>
        Elite
    }

    /// <summary>
    /// Hält den Auftritt eines gefährlichen Gegners. Wartende stehen in keiner Liste: Der Nächste wird erst gesucht, wenn
    /// der Platz frei ist. So kann weder ein Toter noch einer der letzten Ebene die Reihe aufhalten.
    /// </summary>
    public sealed class EntranceState
    {
        internal readonly List<int> ShownList = new List<int>();

        /// <summary>Wer gerade auftritt; 0 ohne.</summary>
        public int ActorId { get; internal set; }

        public EntranceRole Role { get; internal set; }

        /// <summary>So lange steht das Schild noch.</summary>
        public float Left { get; internal set; }

        /// <summary>Ganze Dauer dieses Auftritts.</summary>
        public float Total { get; internal set; }

        /// <summary>Er steht noch still und greift nicht an. Der erste Treffer beendet das, das Schild bleibt.</summary>
        public bool IsHolding { get; internal set; }

        /// <summary>Ruhe bis zum nächsten Auftritt.</summary>
        public float PauseLeft { get; internal set; }

        public bool IsActive => ActorId != 0;
    }
}
