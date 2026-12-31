using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Enemies
{
    /// <summary>Prüft Rufe, Alarm mit Entwarnung und die eine angekündigte Verstärkung.</summary>
    public sealed class AlarmTests
    {
        [Test]
        public void AShoutReachesTheNearOnesAtOnceAndTheRadioTheOthersLater()
        {
            var arena = new EnemyArena(1);
            AlarmTuning tuning = arena.World.Context.Tuning.Alarm;
            Npc caller = arena.Spawn("guard", new Vec2(250f, 0f));
            Npc near = arena.Spawn("guard", new Vec2(250f, tuning.ShoutRadiusPx - 60f));
            Npc far = arena.Spawn("guard", new Vec2(-400f, 0f));
            AlarmCalls.Begin(arena.World.Context, caller, arena.Big.Pos);
            Assert.That(near.Brain.IsAlerted, Is.True);
            Assert.That(far.Brain.IsAlerted, Is.False);
            arena.World.Step((int)(tuning.CallSeconds * Sim.TickRate) + 2);
            Assert.That(Vec2.Distance(far.Pos, caller.Pos) > tuning.RadioRadiusPx || far.Brain.IsAlerted, Is.True);
            Assert.That(arena.World.Events.Count(happened => happened.Kind == SimEventKind.CallForHelp && happened.Amount == 0f),
                Is.EqualTo(1));
            AlarmCalls.Begin(arena.World.Context, caller, arena.Big.Pos);
            Assert.That(caller.Brain.CallLeft, Is.EqualTo(0f), "Nicht zweimal kurz nacheinander.");
        }

        [Test]
        public void SilencingTheCallerStopsTheRadio()
        {
            var arena = new EnemyArena(1);
            Npc caller = arena.Spawn("guard", new Vec2(250f, 0f));
            Npc far = arena.Spawn("guard", new Vec2(-150f, 0f));
            AlarmCalls.Begin(arena.World.Context, caller, arena.Big.Pos);
            StatusService.Start(arena.World.Context, caller, StatusKind.Stunned, 1f, 0, SourceSide.World);
            arena.World.Step(200);
            Assert.That(far.Brain.IsAlerted, Is.False);
            Assert.That(arena.World.Events.Any(happened => happened.Kind == SimEventKind.CallForHelp && happened.Amount == 0f), Is.False);
        }

        [Test]
        public void AlarmMakesTheCorpHostileAndEndsAgain()
        {
            var arena = new EnemyArena(1);
            Npc guard = arena.Spawn("guard", new Vec2(330f, 250f));
            guard.Facing = Vec2.Right;
            arena.World.Step();
            Assert.That(FactionRules.IsHostileToBrothers(arena.World.Context, guard), Is.False);
            arena.Big.Ability.CloakLeft = 1000f;
            arena.World.Small.Ability.CloakLeft = 1000f;
            AlarmService.Raise(arena.World.Context, guard.Pos + new Vec2(0f, 20f), 0, AlarmReasons.Noise);
            arena.World.Step();
            Assert.That(guard.Brain.IsAlerted, Is.True);
            Assert.That(FactionRules.IsHostileToBrothers(arena.World.Context, guard), Is.True);
            Assert.That(arena.World.StepUntil(() => !guard.Brain.IsAlerted, 60f), Is.True, "Entwarnung");
            Assert.That(arena.Floor.Alarm.IsActive, Is.False);
            Assert.That(FactionRules.IsHostileToBrothers(arena.World.Context, guard), Is.False);
            Assert.That(arena.World.Events.Count(happened => happened.Kind == SimEventKind.AlarmChanged && happened.Amount == 0f),
                Is.EqualTo(1));
        }

        [Test]
        public void LoudFightingCallsOneAnnouncedReinforcementAndOnlyOne()
        {
            var arena = new EnemyArena(4, isRestricted: true);
            FloorContext c = arena.World.Context;
            for (int wave = 0; wave < 2; wave++)
            {
                AlarmService.Raise(c, arena.Big.Pos, 0, AlarmReasons.Noise);
                for (int i = 0; i < 40; i++)
                {
                    NoiseService.Make(c, arena.Big.Pos, c.Tuning.Combat.ExplosionNoiseRadiusPx, arena.Big.Id,
                        cause: NoiseCause.Explosion);
                    arena.World.Step();
                }

                if (wave == 0)
                {
                    Assert.That(arena.Floor.Npcs, Is.Empty, "Erst die Ansage, dann die Verstärkung.");
                    Assert.That(arena.Floor.Alarm.ReinforcementLeft, Is.GreaterThan(0f));
                }

                arena.Big.Ability.CloakLeft = 1000f;
                arena.World.Small.Ability.CloakLeft = 1000f;
                arena.World.Step((int)(c.Tuning.Alarm.ReinforcementEtaSeconds * Sim.TickRate) + 5);
            }

            Assert.That(arena.World.CountEvents(SimEventKind.Reinforcement), Is.EqualTo(1));
            Assert.That(arena.World.CountEvents(SimEventKind.Spawned), Is.LessThanOrEqualTo(c.Tuning.Alarm.ReinforcementCount + 1));
        }

        [Test]
        public void ReinforcementArrivesOutOfSightAndSearches()
        {
            // Eine Mauer teilt die Halle: Drüben ist man außer Sicht.
            var rows = new string[14];
            for (int y = 0; y < rows.Length; y++)
            {
                rows[y] = y == 0 || y == rows.Length - 1 ? new string('#', 30) : "#............" + (y == 11 ? "."
                    : "#") + new string('.', 15) + "#";
            }

            rows[2] = "#.A" + rows[2].Substring(3);
            var world = new TestWorld(new TestMap(rows) { RestrictedTiles = "1, 1, 28, 12" }, floor: 6);
            FloorContext c = world.Context;
            world.Step();
            AlarmService.Raise(c, world.Big.Pos, 0, AlarmReasons.Noise);
            for (int i = 0; i < 10; i++)
            {
                NoiseService.Make(c, world.Big.Pos, c.Tuning.Combat.ExplosionNoiseRadiusPx, world.Big.Id,
                    cause: NoiseCause.Explosion);
                world.Step();
            }

            Assert.That(world.StepUntil(() => world.CountEvents(SimEventKind.Spawned) > 0, 14f), Is.True);
            world.Step();
            Assert.That(world.Floor.Npcs.Count, Is.EqualTo(c.Tuning.Alarm.ReinforcementCount + 1));
            foreach (Npc npc in world.Floor.Npcs)
            {
                Assert.That(Vec2.Distance(npc.Origin.Home, world.Big.Pos), Is.GreaterThan(c.Tuning.Alarm.ReinforcementMinDistancePx - 40f));
                Assert.That(npc.Brain.Mood, Is.EqualTo(NpcMood.Search));
            }
        }
    }
}
