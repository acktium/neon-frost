namespace NeonFrost.Core.Model
{
    /// <summary>Hält den Trefferstopp: Die Welt läuft für wenige Schritte fast still, damit ein Treffer Gewicht bekommt.</summary>
    public sealed class HitStopState
    {
        /// <summary>Restliche Sekunden in echter Zeit.</summary>
        public float Left { get; internal set; }

        /// <summary>Restliche Spielsekunden, bis der nächste Trefferstopp erlaubt ist.</summary>
        public float GapLeft { get; internal set; }
    }
}
