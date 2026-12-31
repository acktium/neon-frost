namespace NeonFrost.Core.Api
{
    /// <summary>Nennt den festen Takt des Kerns; nichts im Kern rechnet mit einer anderen Zeit.</summary>
    public static class Sim
    {
        /// <summary>Schritte je Sekunde.</summary>
        public const int TickRate = 60;

        /// <summary>Dauer eines Schritts in Sekunden.</summary>
        public const float Dt = 1f / TickRate;

        /// <summary>Kantenlänge einer Kachel in Pixeln; ein Meter in der Anzeige.</summary>
        public const float TilePx = 48f;
    }
}
