using System;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Services
{
    /// <summary>Beantwortet, welche Feinde ein Bruder durch Wände spürt (Dauerwirkung EnemySense). Nur Lesefunktion.</summary>
    internal static class EnemySight
    {
        public static bool SensesThroughWall(FloorContext c, Player player, Npc npc)
        {
            Vec2 half = player.Passives.SenseHalfSizePx;
            Vec2 way = npc.Pos - player.Pos;
            return !player.IsDowned && npc.IsStanding && MathF.Abs(way.X) < half.X && MathF.Abs(way.Y) < half.Y
                && FactionRules.IsHostileToBrothers(c, npc) && !LineOfSight.IsClear(c.Floor, player.Pos, npc.Pos, ignoresProps: true);
        }
    }
}
