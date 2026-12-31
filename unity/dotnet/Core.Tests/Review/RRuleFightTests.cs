using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Enemies;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Review
{
    /// <summary>Vergleicht Angriffsrechte, Ansagen, Gegnerkugeln und die Härte der Gegner mit docs/vorlage/bereich_gegner.md.</summary>
    public sealed class RRuleFightTests
    {
        [TestCase(1, 2)]
        [TestCase(6, 2)]
        [TestCase(7, 3)]
        [TestCase(10, 3)]
        public void RangedRightsCountPerBrotherAndTogether(int floor, int together)
        {
            FloorContext c = new EnemyArena(floor).World.Context;
            int big = c.Floor.PlayerOf(BrotherId.Big).Id;
            int small = c.Floor.PlayerOf(BrotherId.Small).Id;
            int[] granted = new int[2];
            for (int i = 0; i < 5; i++)
            {
                granted[0] += AttackDirector.TryRequest(c, 1000 + i, big, AttackRightKind.Ranged, 5f) ? 1 : 0;
            }

            for (int i = 0; i < 5; i++)
            {
                granted[1] += AttackDirector.TryRequest(c, 2000 + i, small, AttackRightKind.Ranged, 5f) ? 1 : 0;
            }

            Assert.That(granted, Is.EqualTo(new[] { 2, together - 2 }));
        }

        [Test]
        public void TwoBrawlersPerBrotherAreCountedForEachBrotherAlone()
        {
            FloorContext c = new EnemyArena(1).World.Context;
            foreach (Player player in c.Floor.Players)
            {
                int granted = Enumerable.Range(0, 5).Count(i =>
                    AttackDirector.TryRequest(c, player.Id * 1000 + i, player.Id, AttackRightKind.Melee, 4f));
                Assert.That(granted, Is.EqualTo(2), "Bruder " + player.Brother);
            }
        }

        [TestCase("gunner", 0.72f)]
        [TestCase("guard", 0.72f)]
        [TestCase("heavy", 0.88f)]
        public void ShotFollowsTheWholeAnnouncementOnTheLockedLine(string kind, float shortest)
        {
            var arena = new EnemyArena(1, isCoop: false);
            Npc npc = arena.Spawn(kind, new Vec2(200f, 0f));
            arena.World.MakeFight(npc, arena.Big);
            Assert.That(arena.World.StepUntil(() => npc.Brain.Plan != null, 10f), Is.True, "sagt nie an");
            AttackPlan plan = npc.Brain.Plan;
            Assert.That(plan.WindupTotal, Is.GreaterThanOrEqualTo(shortest - 0.001f));
            Assert.That(arena.World.StepUntil(() => plan.IsLocked, 2f), Is.True);
            Vec2 locked = plan.Direction;
            int left = 0;
            while (arena.World.CountEvents(SimEventKind.Shot) == 0 && left < 60)
            {
                MotionService.Teleport(arena.Big, arena.Big.Pos + new Vec2(0f, 4f));
                arena.World.Step();
                left++;
            }

            Assert.That(left, Is.InRange(11, 14), "0,2 s vor dem Schuss steht die Linie fest.");
            Projectile bullet = arena.Floor.Projectiles.Count > 0 ? arena.Floor.Projectiles[0] : null;
            if (bullet == null)
            {
                arena.World.Step();
                bullet = arena.Floor.Projectiles[0];
            }

            Assert.That(plan.Direction, Is.EqualTo(locked));
            Assert.That(Vec2.Dot(bullet.Velocity.Normalized, locked), Is.GreaterThan(0.96f), "folgt der Linie, nicht dem Bruder");
            Assert.That(bullet.Velocity.Length, Is.LessThanOrEqualTo(285.5f));
        }

        [TestCase(4, 2, 0)]
        [TestCase(6, 3, 1)]
        public void OnlyTheThirdManOfAReinforcementIsHeavy(int floor, int men, int heavies)
        {
            string wall = "#............#" + new string('.', 15) + "#";
            var rows = Enumerable.Repeat(wall, 14).ToArray();
            rows[0] = rows[13] = new string('#', 30);
            rows[2] = "#.A" + wall.Substring(3);
            rows[11] = "#" + new string('.', 28) + "#";
            var world = new TestWorld(new TestMap(rows) { RestrictedTiles = "1, 1, 28, 12" }, floor: floor);
            world.Step();
            AlarmService.Raise(world.Context, world.Big.Pos, 0, AlarmReasons.Noise);
            for (int i = 0; i < 10; i++)
            {
                NoiseService.Make(world.Context, world.Big.Pos, world.Context.Tuning.Combat.ExplosionNoiseRadiusPx, world.Big.Id,
                    cause: NoiseCause.Explosion);
                world.Step();
            }

            Assert.That(world.StepUntil(() => world.Floor.Npcs.Count > 0, 14f), Is.True, "kommt nie an");
            Assert.That(world.Floor.Npcs.Count, Is.EqualTo(men));
            Assert.That(world.Floor.Npcs.Count(npc => npc.Kind == "heavy"), Is.EqualTo(heavies));
        }

        [Test]
        public void EveryAnnouncedShooterIsReleasedByAStun()
        {
            var arena = new EnemyArena(1, isCoop: false);
            Npc npc = arena.Spawn("gunner", new Vec2(200f, 0f));
            arena.World.MakeFight(npc, arena.Big);
            Assert.That(arena.World.StepUntil(() => npc.Brain.Plan != null, 10f), Is.True);
            StatusService.Start(arena.World.Context, npc, StatusKind.Stunned, 1f, arena.Big.Id, SourceSide.Brother);
            arena.World.Step();
            Assert.That(npc.Brain.Plan, Is.Null);
            Assert.That(AttackDirector.HasRight(arena.Floor, npc.Id), Is.False);
            arena.World.Step(30);
            Assert.That(arena.World.CountEvents(SimEventKind.Shot), Is.Zero);
        }

        [TestCase("krampus", 6)]
        [TestCase("nikolaus", 10)]
        public void BossDamageNeverGrowsWithTheFloorItself(string kind, int floor)
        {
            var arena = new EnemyArena(floor);
            Assert.That(arena.Spawn(kind, new Vec2(260f, 0f)).DamageFactor, Is.EqualTo(1.12f).Within(0.001f));
        }

        [TestCase("thug", 0.03f, 0.012f)]
        [TestCase("krampus", 0.035f, 0.02f)]
        public void ImplantsCountOnAveragePerBrother(string kind, float healthPerMod, float damagePerMod)
        {
            Npc plain = new EnemyArena(6).Spawn(kind, new Vec2(260f, 0f));
            var arena = new EnemyArena(6);
            List<string> mods = arena.World.Context.Run.LoadoutOf(BrotherId.Big).ModList;
            mods.AddRange(arena.World.Context.Content.Mods.All.Take(3).Select(mod => mod.Id));
            Npc tougher = arena.Spawn(kind, new Vec2(260f, 0f));

            // Drei Implantate bei Kai, keines bei Milo: im Schnitt eineinhalb.
            Assert.That(tougher.MaxHealth / plain.MaxHealth, Is.EqualTo(1f + 1.5f * healthPerMod).Within(0.001f));
            Assert.That(tougher.DamageFactor / plain.DamageFactor, Is.EqualTo(1f + 1.5f * damagePerMod).Within(0.001f));
        }
    }
}
