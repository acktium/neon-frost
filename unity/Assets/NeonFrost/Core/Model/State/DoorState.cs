namespace NeonFrost.Core.Model
{
    /// <summary>
    /// Hält Schloss und Uhr einer Tür. Einmal entriegelt bleibt entriegelt; öffnet eine Wache mit Schlüssel, schnappt das
    /// Schloss danach wieder ein.
    /// </summary>
    public sealed class DoorState
    {
        public bool IsOpen { get; internal set; }
        public bool IsLocked { get; internal set; }

        /// <summary>Weggesprengt oder eingeschlagen: Die Kachel ist Schutt, die Tür kommt nicht wieder.</summary>
        public bool IsDestroyed { get; internal set; }

        /// <summary>Restliche Sekunden, bis sie wieder zufällt.</summary>
        public float CloseLeft { get; internal set; }

        /// <summary>Kennung der Figur, die sie zuletzt geöffnet hat.</summary>
        public int OpenedBy { get; internal set; }

        /// <summary>Sekunden bis zum nächsten hörbaren Klick beim Knacken.</summary>
        public float ClickLeft { get; internal set; }

        /// <summary>
        /// Bruder, der diese Tür gerade bedient hat und die Aktionstaste noch hält; 0 ohne. Bis er loslässt, bietet sie ihm
        /// nichts an.
        /// </summary>
        public int HeldBy { get; internal set; }

        /// <summary>Schritt, in dem ihr Schloss zuletzt einem Treffer standhielt; 0 heißt: noch nie.</summary>
        public int HeldTick { get; internal set; }
    }
}
