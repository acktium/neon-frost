using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Brains
{
    /// <summary>Lässt Unbeteiligte einen Cyberpsycho bemerken und rechtzeitig fliehen.</summary>
    internal static class DangerSense
    {
        // Drei Blicke je Sekunde genügen und sparen Rechenzeit.
        private const int StepsPerLook = 20;

        public static void Look(FloorContext c, Npc npc)
        {
            if ((c.Floor.Tick + npc.Id) % StepsPerLook != 0)
            {
                return;
            }

            foreach (Npc other in c.Floor.NpcList)
            {
                if (other.Faction == Defs.Faction.Psycho && other.IsStanding && !other.IsAlly
                    && Vec2.Distance(npc.Pos, other.Pos) <= c.Tuning.Psycho.CivilianFleeRangePx
                    && World.LineOfSight.IsClear(c.Floor, npc.Pos, other.Pos))
                {
                    FleeMoves.Begin(c, npc, other.Pos, c.Tuning.Psycho.CivilianFleeSeconds);
                    return;
                }
            }
        }
    }
}
