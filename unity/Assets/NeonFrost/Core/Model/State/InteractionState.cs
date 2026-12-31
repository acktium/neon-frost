namespace NeonFrost.Core.Model
{
    /// <summary>Hält, was ein Bruder gerade mit der Aktionstaste tun würde und wie weit er damit ist.</summary>
    public sealed class InteractionState
    {
        /// <summary>Kennung des Ziels; 0 ohne Ziel. Wechselt es, beginnt der Fortschritt von vorn.</summary>
        public int TargetId { get; internal set; }

        /// <summary>Gehaltene Sekunden.</summary>
        public float HeldSeconds { get; internal set; }

        /// <summary>Nötige Sekunden; 0 heißt: ein Druck genügt.</summary>
        public float NeededSeconds { get; internal set; }

        /// <summary>Bei "Antippen statt Halten": Der erste Druck läuft noch, ein zweiter bräche ab.</summary>
        public bool IsTapped { get; internal set; }

        /// <summary>
        /// Ziel der letzten vollen Haltezeit, solange die Taste noch gedrückt ist. Es geht erst nach dem Loslassen wieder, sonst
        /// stiege man mit einem langen Druck ein und gleich wieder aus.
        /// </summary>
        public int DoneId { get; internal set; }

        /// <summary>Fortschritt 0 bis 1.</summary>
        public float Progress => NeededSeconds > 0f ? HeldSeconds / NeededSeconds : 0f;
    }
}
