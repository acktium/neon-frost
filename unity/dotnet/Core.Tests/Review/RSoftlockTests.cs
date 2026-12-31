using System;
using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Interactions;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Review
{
    /// <summary>Prüft auf jeder Karte: Was die Brüder auch zerstören oder töten, die Ebene lässt sich immer noch beenden.</summary>
    [Parallelizable(ParallelScope.All)]
    public sealed class RSoftlockTests
    {
        private const float Everything = 99999f;

        public static IEnumerable<string> Levels => TestContent.Real.Levels.Ids.OrderBy(id => id, StringComparer.Ordinal);

        [TestCaseSource(nameof(Levels))]
        public void DestroyingEverythingNeverBlocksTheElevator(string level)
        {
            GameSession session = Start(level);
            FloorContext c = session.Context;
            Protect(c);
            foreach (Prop prop in c.Floor.Props.ToArray())
            {
                PropDamageService.Damage(c, prop, Everything, c.Floor.Players[0].Id, SourceSide.Brother);
            }

            for (int y = 0; y < c.Map.Height; y++)
            {
                for (int x = 0; x < c.Map.Width; x++)
                {
                    TileService.Damage(c, x, y, Everything, c.Floor.Players[0].Id, isTool: true);
                }
            }

            Wait(session, 180);
            foreach (Npc npc in c.Floor.Npcs.Where(npc => npc.Origin.Role != SpawnRole.Hostage).ToArray())
            {
                DamageService.Apply(c, npc, new HitRequest { Damage = Everything, Side = SourceSide.Brother,
                    SourceId = c.Floor.Players[0].Id, Pos = npc.Pos });
            }

            Wait(session, 180);
            Assert.That(c.Floor.Elevator.PropId, Is.GreaterThan(0));
            Assert.That(c.Floor.FindProp(c.Floor.Elevator.PropId).IsDestroyed, Is.False, "Der Aufzug ist zerstört.");
            foreach (Objective objective in c.Floor.Objectives.Where(objective => !objective.IsResolved && !objective.Def.IsSide).ToArray())
            {
                Solve(session, objective);
            }

            Wait(session, 60);
            Assert.That(c.Floor.Elevator.IsOpen, Is.True,
                "offen: " + string.Join(", ", c.Floor.Objectives.Where(o => !o.IsResolved).Select(o => o.Def.Id)));
        }

        // Nur über die Aktionstaste, wie ein Spieler: hinstellen, wo Platz ist, und halten.
        private static void Solve(GameSession session, Objective objective)
        {
            FloorContext c = session.Context;
            for (int guard = 0; guard < 12 && !objective.IsResolved; guard++)
            {
                Assert.That(c.Blocks.Goal(objective.Def.Id).TryFindGoal(c.Floor, objective, out Vec2 goal), Is.True,
                    objective.Def.Id + " ist offen und hat kein Ziel mehr.");
                int target = objective.Targets.First(id => c.Floor.FindNpc(id)?.Pos == goal || c.Floor.FindProp(id)?.Pos == goal);
                Player player = c.Floor.PlayerList[0];
                Assert.That(TryStandNear(c, player, goal, target), Is.True,
                    objective.Def.Id + ": Aktionstaste erreicht " + goal + " nicht mehr.");
                var hold = new PlayerCommand(Vec2.Zero, Vec2.Zero, false, Buttons.Interact, Buttons.Interact);
                session.Step(new TickInput(hold, default));
                for (int i = 0; i < 900 && !objective.IsResolved; i++)
                {
                    Protect(c);
                    session.Step(new TickInput(Inputs.WithoutPresses(hold), default));
                    if (c.Blocks.Goal(objective.Def.Id).TryFindGoal(c.Floor, objective, out Vec2 next) && next != goal)
                    {
                        break;
                    }
                }
            }
        }

        private static bool TryStandNear(FloorContext c, Player player, Vec2 goal, int target)
        {
            for (float distance = 10f; distance < 90f; distance += 8f)
            {
                for (int i = 0; i < 16; i++)
                {
                    Vec2 spot = goal + Vec2.FromAngle(MathUtil.TwoPi * i / 16f) * distance;
                    if (!Collision.IsFree(c.Floor, spot, 14f))
                    {
                        continue;
                    }

                    MotionService.Teleport(player, spot);
                    if (InteractionList.TryFind(c, player, out InteractionTarget found) && found.Id == target)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static GameSession Start(string level)
        {
            return GameSession.StartRun(TestContent.Real, new RunSetup(1, "tank", "runner",
                startFloor: TestContent.Real.Levels[level].Floor, level: level));
        }

        private static void Wait(GameSession session, int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                Protect(session.Context);
                session.Step(default);
            }
        }

        private static void Protect(FloorContext c)
        {
            foreach (Player player in c.Floor.Players)
            {
                player.InvulnerableLeft = 5f;
            }
        }
    }
}
