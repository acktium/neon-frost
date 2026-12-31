using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Enemies
{
    /// <summary>Prüft Cyberpsychos, Verbündete, Tier und Söldnerin, Beute von Props und Elitegegner.</summary>
    public sealed class SpecialRoleTests
    {
        [Test]
        public void EveryPsychoAbilityIsAnnouncedAndWorks()
        {
            foreach (PsychoAbilityDef ability in TestContent.Db.Tuning.Psycho.Abilities.All)
            {
                TestWorld world = PsychoWorld(ability.Id, (ability.MinDistancePx + ability.MaxDistancePx) * 0.5f);
                Npc psycho = world.Npc;
                float health = world.Big.Health;
                Assert.That(world.StepUntil(() => psycho.Brain.IsSpecialAttack, 12f), Is.True, ability.Id);
                Assert.That(psycho.Brain.Plan.WindupTotal, Is.EqualTo(ability.WindupSeconds));
                Assert.That(AttackDirector.HasRight(world.Floor, psycho.Id), Is.True);
                Vec2 before = psycho.Pos;
                int hits = world.CountEvents(SimEventKind.Hit);
                Assert.That(world.StepUntil(() => !psycho.Brain.IsSpecialAttack, ability.WindupSeconds + 1f), Is.True);
                world.Step(15);
                bool hasMoved = Vec2.Distance(before, psycho.Pos) > 30f;
                Assert.That(ability.SpeedPxPerSecond > 0f, Is.EqualTo(hasMoved), ability.Id);
                Assert.That(ability.RadiusPx <= 0f || world.CountEvents(SimEventKind.Hit) > hits, Is.True, ability.Id);
                Assert.That(ability.AbilityJamSeconds <= 0f || world.Big.Weapons.JamLeft > 0f, Is.True, ability.Id);
                Assert.That(psycho.Brain.SpecialCooldown, Is.GreaterThan(1f));
            }
        }

        [Test]
        public void StunningAPsychoInterruptsHisSpecialAttack()
        {
            TestWorld world = PsychoWorld("schockwelle", 100f);
            Assert.That(world.StepUntil(() => world.Npc.Brain.IsSpecialAttack, 12f), Is.True);
            int hits = world.CountEvents(SimEventKind.Hit);
            StatusService.Start(world.Context, world.Npc, StatusKind.Stunned, 0.5f, world.Big.Id, SourceSide.Brother);
            world.Step(60);
            Assert.That(world.CountEvents(SimEventKind.Hit), Is.EqualTo(hits));
            Assert.That(world.Npc.Brain.SpecialCooldown, Is.GreaterThan(0f));
        }

        [Test]
        public void APsychoIsTougherAndRagesOnce()
        {
            TestWorld world = PsychoWorld("mantis", 200f);
            Npc psycho = world.Npc;
            Assert.That(psycho.MaxHealth, Is.GreaterThan(world.Context.Tuning.Psycho.Health));
            float damage = psycho.DamageFactor;
            HealService.Initialize(psycho, psycho.MaxHealth * 0.2f, psycho.MaxHealth);
            Assert.That(world.StepUntil(() => psycho.Shield > 0f, 2f), Is.True, "Nach seinem Auftritt dreht er auf.");
            Assert.That(psycho.Shield, Is.EqualTo(world.Context.Tuning.Psycho.RageShield));
            Assert.That(psycho.DamageFactor, Is.GreaterThan(damage));
            world.Hit(psycho, 60f);
            world.Step(30);
            Assert.That(psycho.Shield, Is.EqualTo(0f), "Den Schild gibt es nur einmal.");
        }

        [Test]
        public void AnAllyFollowsFightsForTheBrothersAndTurnsBack()
        {
            var arena = new EnemyArena(1);
            Npc ally = arena.Spawn("gunner", new Vec2(300f, 0f));
            ally.AllyLeft = 15f;
            arena.Fight(4f);
            Assert.That(Vec2.Distance(ally.Pos, arena.Big.Pos), Is.LessThan(130f));
            Npc zombie = arena.Spawn("zombie", new Vec2(280f, 0f));
            arena.Fight(8f);
            Assert.That(arena.World.Events.Any(happened => happened.Kind == SimEventKind.Hit && happened.SourceId == ally.Id
                && happened.TargetId == zombie.Id), Is.True);
            Assert.That(arena.World.Events.Any(happened => happened.Kind == SimEventKind.Hit && happened.SourceId == ally.Id
                && arena.Floor.Players.Any(player => player.Id == happened.TargetId)), Is.False);
            arena.Fight(5f);
            Assert.That(ally.IsAlly, Is.False);
            Assert.That(arena.World.Events.Count(happened => happened.Kind == SimEventKind.AllyChanged && happened.Amount == 0f),
                Is.EqualTo(1));
        }

        [TestCase("merc")]
        [TestCase("reindeer")]
        public void HiredHelpersFightOnlyAtTheBrothersSide(string kind)
        {
            var arena = new EnemyArena(1);
            Npc helper = arena.Spawn(kind, new Vec2(120f, 0f));
            arena.Fight(3f);
            Assert.That(arena.CountWindups, Is.EqualTo(0));
            helper.AllyLeft = float.PositiveInfinity;
            Npc zombie = arena.Spawn("zombie", new Vec2(260f, 0f));
            arena.Fight(12f);
            Assert.That(arena.World.Events.Any(happened => happened.Kind == SimEventKind.Hit && happened.SourceId == helper.Id
                && happened.TargetId == zombie.Id), Is.True);
        }

        [Test]
        public void APetRestsAfterItsFight()
        {
            var arena = new EnemyArena(1);
            Npc pet = arena.Spawn("reindeer", new Vec2(120f, 0f));
            pet.AllyLeft = float.PositiveInfinity;
            Npc zombie = arena.Spawn("zombie", new Vec2(220f, 0f));
            HealService.Initialize(zombie, 1e6f, 1e6f);

            // Geprüft wird die Kampfzeit, nicht, wer gewinnt: Der Hieb nach Kai trifft auch, wer dazwischensteht.
            HealService.Initialize(pet, 1e6f, 1e6f);
            arena.Fight(60f, () => pet.Brain.RestLeft > 0f);
            Assert.That(pet.Brain.RestLeft, Is.GreaterThan(0f));
            arena.Fight(5f);
            Assert.That(pet.Brain.Mood, Is.Not.EqualTo(NpcMood.Combat));
            Assert.That(pet.Brain.Plan, Is.Null);
        }

        [Test]
        public void ElitesAnnounceLonger()
        {
            var arena = new EnemyArena(3);
            Npc npc = arena.Spawn("gunner", new Vec2(200f, 0f));
            npc.AffixList.Add(TestContent.Db.Affixes.Ids[0]);
            arena.World.MakeFight(npc, arena.Big);
            Assert.That(arena.World.StepUntil(() => npc.Brain.Plan != null, 6f), Is.True);
            Assert.That(npc.Brain.Plan.WindupTotal, Is.GreaterThanOrEqualTo(arena.Calm.EliteRangedWindupSeconds));
        }

        [Test]
        public void PropsDropWhatTheirFileSaysAndUsedOnesNothingReserved()
        {
            FloorContext c = GameSession.StartRun(TestContent.Real, new RunSetup(3, "runner", "ghost")).Context;
            int before = c.Floor.NewPickups.Count;
            foreach (Prop prop in c.Floor.PropList.Where(prop => prop.Def.Loot.Count > 0))
            {
                LootService.DropFrom(c, prop);
            }

            Assert.That(c.Floor.PropList.Any(prop => prop.Def.Loot.Count > 0), Is.True);
            Assert.That(c.Floor.NewPickups.Count, Is.GreaterThan(before));
        }

        private static TestWorld PsychoWorld(string ability, float distance)
        {
            var arena = new EnemyArena(3, isCoop: false);
            Vec2 pos = arena.Big.Pos + new Vec2(distance, 0f);
            string json = "{ \"id\": \"n1\", \"kind\": \"" + TestContent.Brawler + "\", \"xPx\": " + (int)pos.X + ", \"yPx\": " + (int)pos.Y
                + ", \"faction\": \"psycho\", \"behavior\": \"idle\", \"role\": \"psycho\", \"psychoAbility\": \"" + ability + "\" }";
            FieldReader fields = ContentFile.Open(new MemoryContentSource().With("spawn.json", json), "spawn.json", "Figur",
                new ContentReadContext());
            Npc psycho = Spawner.Spawn(arena.World.Context, TestContent.Brawler, new NpcOrigin(new LevelSpawn(fields)));
            arena.World.Step();
            arena.World.MakeFight(psycho, arena.Big);
            psycho.Brain.SpecialCooldown = 0f;
            return arena.World;
        }
    }
}
