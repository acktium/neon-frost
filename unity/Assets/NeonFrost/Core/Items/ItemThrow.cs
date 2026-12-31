using NeonFrost.Core.Abilities;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Items
{
    /// <summary>Wirft ein Item in Blickrichtung; alle Wurf-Items benutzen dieselbe Größe.</summary>
    internal static class ItemThrow
    {
        // Größe des Flugkörpers; die Wirkung steht beim Item.
        private const float RadiusPx = 6f;

        public static void Execute(FloorContext c, Player player, IThrownEffect effect, float speedPxPerSecond, float flightSeconds,
            int bounces, ColorRgb color)
        {
            Throwing.Throw(c, player, effect, new ThrowSpec
            {
                Direction = player.Facing,
                SpeedPxPerSecond = speedPxPerSecond,
                FlightSeconds = flightSeconds,
                Bounces = bounces,
                RadiusPx = RadiusPx,
                Color = color
            });
        }
    }
}
