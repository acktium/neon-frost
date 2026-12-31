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
    /// <summary>Prüft Gedanken friedlicher Leute, Namen und Schilde beim Aufstellen, Blickschwenk und späte Elite.</summary>
    public sealed class PeopleTests
    {
        [Test]
        public void PeopleTalkNowAndThenWhenABrotherIsNear()
        {
            var arena = new EnemyArena(1);
            arena.Spawn("civilian", new Vec2(60f, 60f));
            arena.Spawn("hobo", new Vec2(-60f, 60f));
            EnemyTuning tuning = arena.World.Context.Tuning.Enemies;
            arena.Floor.Elevator.IsOpen = true;
            for (int i = 0; i < 30; i++)
            {
                foreach (Npc npc in arena.Floor.Npcs)
                {
                    MotionService.Teleport(npc, npc.Origin.Home);
                    npc.Brain.ChatterLeft = 0f;
                    npc.Brain.BarkLeft = 0f;
                }

                arena.World.Step();
                Assert.That(arena.Floor.Npcs.All(npc => npc.Brain.ChatterLeft >= tuning.ChatterMinSeconds - 0.1f), Is.True);
            }

            Assert.That(CountBarks(arena, "barks.hobo"), Is.GreaterThan(0));
            Assert.That(CountBarks(arena, "barks.civil_hope") + CountBarks(arena, "barks.civil_idle"), Is.GreaterThan(0));
            var lonely = new EnemyArena(1);
            Npc far = lonely.Spawn("civilian", new Vec2(tuning.ChatterRangePx + 200f, 200f));
            for (int i = 0; i < 20; i++)
            {
                far.Brain.ChatterLeft = 0f;
                lonely.World.Step();
            }

            Assert.That(lonely.World.CountEvents(SimEventKind.Bark), Is.EqualTo(0));
        }

        [Test]
        public void PlatedEnemiesAreCalledSo()
        {
            FloorContext c = GameSession.StartRun(TestContent.Real, new RunSetup(3, "runner", "ghost", startFloor: 4)).Context;
            Npc[] plated = c.Floor.Npcs.Where(npc => npc.Origin.HasArmorPlates && npc.Origin.Role != SpawnRole.Target).ToArray();
            Assert.That(plated, Is.Not.Empty);
            Assert.That(plated.All(npc => npc.Name == "Gepanzerter " + npc.Enemy.Name), Is.True);
        }

        [Test]
        public void ManyModsMakeMoreElitesOnLateFloorsOnly()
        {
            Assert.That(CountElites(8, 16), Is.GreaterThan(CountElites(8, 0)));
            Assert.That(CountElites(4, 16), Is.EqualTo(CountElites(4, 0)));
        }

        [Test]
        public void APatrolLooksToBothSides()
        {
            var arena = new EnemyArena(1, isCoop: false);
            arena.Big.Ability.CloakLeft = 1000f;
            Npc npc = arena.Spawn("guard", new Vec2(200f, 0f));
            npc.Facing = Vec2.Right;
            float swing = arena.World.Context.Tuning.Stealth.PatrolLookDegrees * MathUtil.Pi / 180f;
            float least = 0f;
            float most = 0f;
            npc.Brain.LookLeft = arena.World.Context.Tuning.Stealth.PatrolPauseSeconds;
            for (int i = 0; i < 400 && npc.Brain.LookLeft > 0f; i++)
            {
                CalmMoves.LookAround(arena.World.Context, npc);
                least = System.Math.Min(least, npc.Facing.Angle);
                most = System.Math.Max(most, npc.Facing.Angle);
            }

            Assert.That(most, Is.EqualTo(swing).Within(0.05f));
            Assert.That(least, Is.EqualTo(-swing).Within(0.05f));
            Assert.That(npc.Facing.Angle, Is.EqualTo(0f).Within(0.02f));
        }

        private static int CountBarks(EnemyArena arena, string key)
        {
            return arena.World.Events.Count(happened => happened.Kind == SimEventKind.Bark && happened.Key == key);
        }

        private static int CountElites(int floor, int mods)
        {
            int count = 0;
            for (ulong seed = 1; seed <= 6; seed++)
            {
                RunState run = GameSession.StartRun(TestContent.Real, new RunSetup(seed, "runner", "ghost", startFloor: floor)).Run;
                foreach (BrotherId brother in new[] { BrotherId.Big, BrotherId.Small })
                {
                    // Nur die Zahl zählt; Wirkungen stehen hier nicht zur Prüfung.
                    run.LoadoutOf(brother).ModList.Clear();
                    run.LoadoutOf(brother).ModList.AddRange(TestContent.Real.Mods.Ids.Take(mods));
                }

                FloorContext c = FloorBuilder.Build(TestContent.Real, new NeonFrost.Core.Registry.BlockLibrary(TestContent.Real), run,
                    new System.Collections.Generic.List<SimEvent>());
                count += c.Floor.Npcs.Count(npc => npc.Affixes.Count > 0);
            }

            return count;
        }
    }
}
