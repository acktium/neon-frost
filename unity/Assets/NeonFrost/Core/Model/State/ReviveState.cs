namespace NeonFrost.Core.Model
{
    /// <summary>Hält Niedergang und Aufhelfen eines Bruders. Den Haltefortschritt hat der Helfer in InteractionState.</summary>
    public sealed class ReviveState
    {
        /// <summary>Sekunden, die er schon am Boden liegt; 0, solange er steht.</summary>
        public float DownSeconds { get; internal set; }

        /// <summary>Kennung des Bruders, der gerade aufhilft; 0 ohne Helfer.</summary>
        public int HelperId { get; internal set; }

        /// <summary>Wie oft er auf dieser Ebene zu Boden ging; Statistik.</summary>
        public int DownCount { get; internal set; }
    }

    /// <summary>Hält auf Ebenenweite, wie lange schon niemand mehr steht.</summary>
    public sealed class DefeatState
    {
        /// <summary>Sekunden, seit alle Brüder am Boden liegen; 0, solange einer steht.</summary>
        public float AllDownSeconds { get; internal set; }

        /// <summary>Klon-Chips, die auf dieser Ebene verbraucht wurden; der Spielstand vom Ebenenbeginn zieht sie ab.</summary>
        public int ChipsUsed { get; internal set; }
    }
}
