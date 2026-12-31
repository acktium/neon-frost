using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Run;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.World
{
    /// <summary>Prüft an echten Figuren, wie sie laufen: um Möbel herum und bis zum nächsten erreichbaren Ort.</summary>
    public sealed class WalkingTests
    {
        private const float StuckLimitSeconds = 0.35f;
        private const float ReachedPx = 110f;

        [Test]
        public void FurnitureInTheWayIsWalkedAroundWithoutGettingStuck()
        {
            var world = new TestWorld(
                "##################",
                "#................#",
                "#.......c........#",
                "#.......c........#",
                "#...A...c.....n..#",
                "#.......c........#",
                "#................#",
                "##################");
            Npc npc = world.Npc;
            world.MakeFight(npc, world.Big);
            float longestStuck = 0f;
            bool hasArrived = world.StepUntil(() =>
            {
                world.Big.InvulnerableLeft = 1f;
                longestStuck = System.Math.Max(longestStuck, npc.Brain.StuckSeconds);
                return Vec2.Distance(npc.Pos, world.Big.Pos) < ReachedPx;
            }, 10f);
            Assert.That(hasArrived, Is.True, "Sie sieht ihn über die Kisten hinweg und muss herumlaufen.");
            Assert.That(longestStuck, Is.LessThan(StuckLimitSeconds));
        }

        [Test]
        public void ToALockedRoomAFighterGoesAsNearAsHeCanAndABossStays()
        {
            float before = DistanceAfterWalking("thug", out float fighter);
            Assert.That(fighter, Is.LessThan(before * 0.6f), "Er läuft bis vor die Tür.");
            before = DistanceAfterWalking("krampus", out float boss);
            Assert.That(boss, Is.EqualTo(before).Within(1f), "Ein Boss bricht lieber durch, statt vor der Wand zu stehen.");
        }

        private static float DistanceAfterWalking(string kind, out float after)
        {
            var world = new TestWorld(
                "####################",
                "#..................#",
                "#.A.............2..#",
                "#..................#",
                "#..................#",
                "########L###########",
                "#..................#",
                "#.......1..........#",
                "#..................#",
                "####################");
            Npc npc = RunWorlds.AddNpc(world, kind, world.Spot('2'));
            npc.Faction = Faction.Gang;
            Vec2 goal = world.Spot('1');
            float before = Vec2.Distance(npc.Pos, goal);
            for (int i = 0; i < 10 * Sim.TickRate; i++)
            {
                npc.Brain.WantedVelocity = Vec2.Zero;
                CombatMoves.WalkTo(world.Context, npc, goal, 1f);
                MotionService.Move(world.Context, npc, npc.Brain.WantedVelocity * world.Context.Dt);
            }

            after = Vec2.Distance(npc.Pos, goal);
            return before;
        }
    }
}
