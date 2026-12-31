using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Brains
{
    /// <summary>Geisel: wartet, bis ein Bruder sie befreit (Brain.IsServed), läuft dann zum Aufzug und ist in Sicherheit.</summary>
    internal sealed class CaptiveBrain : Brain
    {
        // So nah am Aufzug ist die Geisel in Sicherheit: etwa die halbe Kabine.
        private const float ArrivePx = 60f;

        public CaptiveBrain(FieldReader r)
        {
        }

        public override bool CanFlee(Npc npc)
        {
            return npc.Brain.IsServed;
        }

        public override void Think(FloorContext c, Npc npc)
        {
            if (!npc.Brain.IsServed)
            {
                return;
            }

            if (npc.Brain.Mood == NpcMood.Flee)
            {
                FleeMoves.Step(c, npc);
                return;
            }

            Vec2 exit = c.Floor.Elevator.Pos;
            if (Vec2.Distance(npc.Pos, exit) <= ArrivePx)
            {
                npc.Removed = true;
                return;
            }

            CombatMoves.WalkTo(c, npc, exit, 1f);
            CombatMoves.FaceWalk(npc);
        }
    }
}
