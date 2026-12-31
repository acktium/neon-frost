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
    /// <summary>Prüft die Gegenmittel gegen Cyberpsychos, ihre Gefahr für Bewohner und kurze Betäubung durch Verbündete.</summary>
    public sealed class PsychoCounterTests
    {
        [Test]
        public void AHitBreaksTheAnnouncedAbilityButBurningDoesNot()
        {
            Npc psycho = Spawn(out EnemyArena arena, "schockwelle", 100f);
            Assert.That(arena.World.StepUntil(() => psycho.Brain.IsSpecialAttack, 12f), Is.True);
            arena.World.Hit(psycho, 1f, SourceSide.Brother, HitFlags.OverTime, arena.Big.Id);
            Assert.That(psycho.Brain.IsSpecialAttack, Is.True);
            arena.World.Hit(psycho, 1f, SourceSide.Brother, HitFlags.None, arena.Big.Id);
            Assert.That(psycho.Brain.IsSpecialAttack, Is.False);
            Assert.That(psycho.Brain.Plan, Is.Null);
            Assert.That(psycho.Brain.SpecialCooldown,
                Is.GreaterThanOrEqualTo(arena.World.Context.Tuning.Psycho.InterruptPauseSeconds));
            Assert.That(arena.World.Context.Events.Any(happened => happened.Key == "notices.psycho_broken"), Is.True);
        }

        [Test]
        public void ATranquilizerDartBreaksItTooThoughItDoesNotPutHimToSleep()
        {
            Npc psycho = Spawn(out EnemyArena arena, "schockwelle", 100f);
            Assert.That(arena.World.StepUntil(() => psycho.Brain.IsSpecialAttack, 12f), Is.True);
            DamageService.Apply(arena.World.Context, psycho, new HitRequest
            {
                SourceId = arena.Big.Id, Side = SourceSide.Brother, Type = DamageType.Tranq, Pos = psycho.Pos
            });
            Assert.That(psycho.Status.Has(StatusKind.Asleep), Is.False);
            Assert.That(psycho.Brain.IsSpecialAttack, Is.False);
        }

        [Test]
        public void MeleeBeatsTheSprintAndShockTheArmor()
        {
            Npc sprinter = Spawn(out EnemyArena arena, "sandevistan", 250f);
            float ability = arena.World.Context.Tuning.Psycho.Abilities["sandevistan"].DamageTakenFactor;
            sprinter.Brain.SpecialLeft = 0.5f;
            float melee = FactorOf(arena, sprinter, DamageType.Kinetic, HitFlags.Melee);
            Assert.That(melee, Is.EqualTo(1f));
            Assert.That(FactorOf(arena, sprinter, DamageType.Kinetic, HitFlags.None), Is.EqualTo(ability));
            Assert.That(FactorOf(arena, sprinter, DamageType.Fire, HitFlags.OverTime), Is.EqualTo(1f));
            Npc heavy = Spawn(out arena, "schockwelle", 250f);
            Assert.That(FactorOf(arena, heavy, DamageType.Kinetic, HitFlags.Melee), Is.EqualTo(0.84f).Within(0.001f));
            Assert.That(FactorOf(arena, heavy, DamageType.Shock, HitFlags.None), Is.EqualTo(1f));
            Assert.That(FactorOf(arena, heavy, DamageType.Explosive, HitFlags.None), Is.EqualTo(1f));
        }

        [Test]
        public void ResidentsAreInRealDanger()
        {
            Npc psycho = Spawn(out EnemyArena arena, "mantis", 250f);
            Npc civilian = arena.Spawn("civilian", new Vec2(-200f, 0f));
            float factor = PsychoArmor.DamageFactor(arena.World.Context, civilian, new HitRequest { SourceId = psycho.Id, Damage = 1f });
            Assert.That(factor, Is.EqualTo(arena.World.Context.Tuning.Psycho.CivilianDamageFactor));
            Assert.That(PsychoArmor.DamageFactor(arena.World.Context, civilian, new HitRequest { SourceId = arena.Big.Id }),
                Is.EqualTo(1f));
        }

        [TestCase(SourceSide.Ally)]
        [TestCase(SourceSide.Brother)]
        public void AlliesStunOnlyBriefly(SourceSide side)
        {
            var arena = new EnemyArena(1, isCoop: false);
            Npc npc = arena.Spawn("zombie", new Vec2(200f, 0f));
            WeaponDef bat = arena.World.Context.Content.Weapons["bat"];
            DamageService.Apply(arena.World.Context, npc, new HitRequest
            {
                SourceId = arena.Big.Id, Side = side, Damage = 1f, Type = bat.DamageType, Flags = HitFlags.Melee, Weapon = bat,
                Pos = npc.Pos
            });
            float ally = arena.World.Context.Tuning.Enemies.AllyStunSeconds;
            float left = npc.Status.Left(StatusKind.Stunned);
            Assert.That(left, side == SourceSide.Ally ? Is.EqualTo(ally).Within(0.001f) : Is.GreaterThan(ally));
        }

        private static float FactorOf(EnemyArena arena, Npc npc, DamageType type, HitFlags flags)
        {
            return PsychoArmor.DamageFactor(arena.World.Context, npc,
                new HitRequest { SourceId = arena.Big.Id, Type = type, Flags = flags });
        }

        private static Npc Spawn(out EnemyArena arena, string ability, float distance)
        {
            arena = new EnemyArena(3, isCoop: false);
            Vec2 pos = arena.Big.Pos + new Vec2(distance, 0f);
            string json = "{ \"id\": \"n1\", \"kind\": \"" + TestContent.Brawler + "\", \"xPx\": " + (int)pos.X + ", \"yPx\": " + (int)pos.Y
                + ", \"faction\": \"psycho\", \"behavior\": \"idle\", \"role\": \"psycho\", \"psychoAbility\": \"" + ability + "\" }";
            var fields = NeonFrost.Core.Content.ContentFile.Open(new NeonFrost.Core.Content.MemoryContentSource().With("spawn.json", json),
                "spawn.json", "Figur", new NeonFrost.Core.Content.ContentReadContext());
            Npc psycho = Spawner.Spawn(arena.World.Context, TestContent.Brawler, new NpcOrigin(new LevelSpawn(fields)));
            arena.World.Step();
            arena.World.MakeFight(psycho, arena.Big);
            psycho.Brain.SpecialCooldown = 0f;
            return psycho;
        }
    }
}
