using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.World
{
    /// <summary>Beantwortet für Geschütze und Kameras, welchen Bruder sie sehen. Nur Lesefunktionen.</summary>
    internal static class DeviceSight
    {
        /// <summary>
        /// Sieht das Gerät diesen Bruder? Wer am Boden liegt oder getarnt ist, ist für Geräte Luft; Schleichen und
        /// Deckung wirken wie bei Gegnern.
        /// </summary>
        public static bool Sees(FloorContext c, Prop device, Player player, float rangePx)
        {
            float range = rangePx * (player.Motion.IsSneaking ? c.Tuning.Stealth.SneakSightFactor : 1f);
            return player.IsStanding && !player.IsDowned && !player.Ability.IsCloaked
                && Vec2.Distance(device.Body.Center, player.Pos) <= range
                && LineOfSight.IsClear(c.Floor, device.Body.Center, player.Pos)
                && !PropCover.Hides(c, device.Body.Center, player, device);
        }

        /// <summary>Ist er an einem Ort, an dem er nichts zu suchen hat?</summary>
        public static bool IsTrespassing(FloorState floor, Player player)
        {
            LevelRoom room = floor.RoomAt(player.Pos);
            return room != null && room.IsRestricted;
        }
    }
}
