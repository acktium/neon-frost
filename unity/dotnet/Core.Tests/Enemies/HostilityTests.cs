using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Enemies
{
    /// <summary>Prüft, wen der Konzern, eine Gang mit eigenem Viertel und Bestochene angreifen, und Wege durch Türen.</summary>
    public sealed class HostilityTests
    {
        [Test]
        public void AGuardOnlyMindsTheTrespasserAndStaysAlertedOnceSheKnowsHim()
        {
            var rows = new[] { "####################", "#.......#..........#", "#.A...............B#", "#.......#..........#",
                "####################" };
            var world = new TestWorld(new TestMap(rows) { RestrictedTiles = "1, 1, 7, 3" });
            FloorContext c = world.Context;
            Npc guard = Spawner.Spawn(c, "guard", new NpcOrigin(new Vec2(500f, 120f)));
            world.Step();
            Assert.That(FactionRules.IsTarget(c, guard, world.Big), Is.True);
            Assert.That(FactionRules.IsTarget(c, guard, world.Small), Is.False);
            guard.Facing = -Vec2.Right;
            Assert.That(world.StepUntil(() => guard.Brain.IsAlerted, 6f), Is.True);
            Assert.That(guard.Brain.TargetId, Is.EqualTo(world.Big.Id));
            Assert.That(FactionRules.IsTarget(c, guard, world.Small), Is.True, "Jetzt gilt es beiden.");
        }

        [Test]
        public void AGangWithATerritoryIsPeacefulUntilOneOfThemIsAttacked()
        {
            var arena = new EnemyArena(8, isCoop: false);
            Npc hit = SpawnGang(arena, new Vec2(200f, 100f), "gang1");
            Npc friend = SpawnGang(arena, new Vec2(260f, 100f), "gang1");
            Npc other = SpawnGang(arena, new Vec2(260f, -200f), "gang2");
            Npc stray = arena.Spawn("thug", new Vec2(-300f, 200f));
            FloorContext c = arena.World.Context;
            Assert.That(FactionRules.IsHostileToBrothers(c, stray), Is.True);
            Assert.That(FactionRules.IsHostileToBrothers(c, hit), Is.False);
            arena.Strike(hit, 1f);
            Assert.That(FactionRules.IsHostileToBrothers(c, hit) && FactionRules.IsHostileToBrothers(c, friend), Is.True);
            Assert.That(FactionRules.IsHostileToBrothers(c, other), Is.False);
        }

        [Test]
        public void ABribedGuardLooksAwayUntilProvoked()
        {
            var arena = new EnemyArena(1, isCoop: false, isRestricted: true);
            FloorContext c = arena.World.Context;
            Npc guard = arena.Spawn("guard", new Vec2(300f, 0f));
            Assert.That(FactionRules.IsHostileToBrothers(c, guard), Is.True);
            guard.Brain.IsServed = true;
            Assert.That(FactionRules.IsHostileToBrothers(c, guard), Is.False);
            guard.Brain.IsProvoked = true;
            Assert.That(FactionRules.IsHostileToBrothers(c, guard), Is.True);
        }

        [Test]
        public void AGuardWithAKeyWalksThroughTheLockedDoorAndAThugDoesNot()
        {
            Assert.That(CrossesLockedDoor("guard"), Is.True);
            Assert.That(CrossesLockedDoor("thug"), Is.False);
        }

        private static bool CrossesLockedDoor(string kind)
        {
            var world = new TestWorld("####################", "#A......#..........#", "#.......#..........#", "#.......L..........#",
                "#.......#..........#", "####################");
            Npc npc = Spawner.Spawn(world.Context, kind, new NpcOrigin(new Vec2(700f, 80f)));
            world.Step();
            world.Big.Ability.CloakLeft = 1000f;
            SearchMoves.Begin(world.Context, npc, world.Big.Pos, 30f);
            return world.StepUntil(() => npc.Pos.X < 8 * Sim.TilePx, 12f);
        }

        private static Npc SpawnGang(EnemyArena arena, Vec2 offset, string group)
        {
            string json = "{ \"id\": \"" + group + "\", \"kind\": \"thug\", \"xPx\": " + (int)(arena.Big.Pos.X + offset.X)
                + ", \"yPx\": " + (int)(arena.Big.Pos.Y + offset.Y) + ", \"faction\": \"gang\", \"behavior\": \"idle\", \"group\": \""
                + group + "\" }";
            var fields = NeonFrost.Core.Content.ContentFile.Open(new NeonFrost.Core.Content.MemoryContentSource().With("spawn.json", json),
                "spawn.json", "Figur", new NeonFrost.Core.Content.ContentReadContext());
            Npc npc = Spawner.Spawn(arena.World.Context, "thug", new NpcOrigin(new LevelSpawn(fields)));
            arena.World.Step();
            return npc;
        }
    }
}
