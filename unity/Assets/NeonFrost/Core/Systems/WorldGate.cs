namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Beantwortet an einer Stelle, ob von der Straße etwas dazukommen darf: Vorfälle, Streifen, Blitze. Nie auf einer
    /// Boss-Ebene und nie auf einer Ebene ohne Himmel.
    /// </summary>
    internal static class WorldGate
    {
        public static bool AllowsStreetLife(FloorContext c)
        {
            return c.Floor.Level.IsOutdoor && string.IsNullOrEmpty(c.Floor.Def.Boss);
        }
    }
}
