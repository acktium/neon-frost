using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Bringt die Brüder zur nächsten Ebene: Hat der Aufzug Strom und stehen alle lange genug darin, ist die Ebene geschafft.
    /// Ein liegender Bruder wird nie zurückgelassen; darauf weist der Aufzug hin. Maße stehen am Prop des Aufzugs.
    /// </summary>
    internal static class ElevatorSystem
    {
        internal static void Step(FloorContext c)
        {
            ElevatorState elevator = c.Floor.Elevator;
            elevator.HintLeft = MathF.Max(0f, elevator.HintLeft - c.Dt);
            if (!elevator.IsOpen)
            {
                return;
            }

            PropInteractionDef def = c.Floor.FindProp(elevator.PropId).Def.Interaction;
            Count(c, elevator, def.RadiusPx, out int inside, out int standing, out int downed);
            if (inside == 0 || inside < standing || downed > 0)
            {
                elevator.HeldSeconds = 0f;
                if (inside > 0 && downed > 0 && elevator.HintLeft <= 0f)
                {
                    elevator.HintLeft = c.Tuning.Interaction.ElevatorHintPauseSeconds;
                    c.Notice("run.elevator_brother_down", importance: 2);
                }

                return;
            }

            elevator.HeldSeconds += c.Dt;
            if (elevator.HeldSeconds > def.HoldSeconds)
            {
                c.Emit(new SimEvent(SimEventKind.ElevatorLeft, pos: elevator.Pos));
                c.Floor.Outcome = FloorOutcome.Completed;
            }
        }

        private static void Count(FloorContext c, ElevatorState elevator, float radius, out int inside, out int standing, out int downed)
        {
            inside = 0;
            standing = 0;
            downed = 0;
            foreach (Player player in c.Floor.PlayerList)
            {
                if (player.IsDowned)
                {
                    downed++;
                    continue;
                }

                standing++;
                // Wer noch im Versteck steckt, fährt nicht mit; der Aufzug wartet auf ihn.
                inside += !player.IsHidden && Vec2.Distance(player.Pos, elevator.Pos) <= radius ? 1 : 0;
            }
        }
    }
}
