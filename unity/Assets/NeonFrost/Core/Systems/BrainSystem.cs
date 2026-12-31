using System;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Lässt Figuren in der Nähe der Brüder denken, nachdem AttackDirector alle Ansagen und Rechte weitergezählt hat.
    /// Wer nicht handeln kann oder zu fern ist, will auch nirgends hin.
    /// </summary>
    internal static class BrainSystem
    {
        internal static void Step(FloorContext c)
        {
            AttackDirector.Step(c);
            FrontLine.Step(c);
            foreach (Npc npc in c.Floor.NpcList)
            {
                npc.Brain.WantedVelocity = Vec2.Zero;
                npc.Brain.DashVelocity = Vec2.Zero;
                npc.Brain.BarkLeft = MathF.Max(0f, npc.Brain.BarkLeft - c.Dt);
                AllyMoves.StepTime(c, npc);
                if (!npc.IsStanding || npc.Status.IsDisabled || npc.Status.FlinchLeft > 0f)
                {
                    BossBrain.Interrupt(c, npc);
                    continue;
                }

                if (!npc.IsBoss && !Activity.IsNearBrothers(c, npc.Pos))
                {
                    AttackDirector.CancelAll(c, npc.Id);
                    continue;
                }

                if (HideoutHunt.IsOpening(c, npc) || EntranceSystem.IsHolding(c, npc))
                {
                    continue;
                }

                if (npc.IsBoss)
                {
                    BossBrain.Think(c, npc);
                }
                else
                {
                    c.Blocks.Brain(npc.Kind)?.Think(c, npc);
                }
            }
        }
    }
}
