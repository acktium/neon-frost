using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Services
{
    /// <summary>Prüft jede Stufe der Schadensrechnung einzeln und ihre Reihenfolge.</summary>
    public sealed class DamageServiceTests
    {
        private static readonly CombatTuning Combat = TestContent.Db.Tuning.Combat;
        private TestWorld world;

        [SetUp]
        public void BuildWorld()
        {
            world = new TestWorld("##############", "#A...B...u...#", "##############");
        }

        [Test]
        public void InvulnerableTakesNothingAndReportsWhy()
        {
            world.Big.InvulnerableLeft = 1f;
            HitResult result = world.Hit(world.Big, 50f);
            Assert.That(result.IsApplied, Is.False);
            Assert.That(result.Flags & HitFlags.Invulnerable, Is.EqualTo(HitFlags.Invulnerable));
            Assert.That(world.Big.Health, Is.EqualTo(world.Big.MaxHealth));
        }

        [TestCase(HitFlags.Melee)]
        [TestCase(HitFlags.OverTime)]
        public void BrothersHurtEachOtherOnlyWithBulletsAndExplosions(HitFlags flags)
        {
            Assert.That(world.Hit(world.Big, 50f, SourceSide.Brother, flags, world.Small.Id).IsApplied, Is.False);
            Assert.That(world.Hit(world.Big, 50f, SourceSide.Brother, HitFlags.None, world.Small.Id).IsApplied, Is.True);
        }

        [Test]
        public void AlliesNeverHurtBrothersOrBystanders()
        {
            Assert.That(world.Hit(world.Big, 50f, SourceSide.Ally).IsApplied, Is.False);
            Assert.That(world.Hit(world.Npc, 50f, SourceSide.Ally).IsApplied, Is.False);
        }

        [Test]
        public void AttackBonusIsCapped()
        {
            world.Npc.Brain.Mood = NpcMood.Combat;
            HitResult result = Apply(world.Npc, new HitRequest { Damage = 10f, BonusFactor = 50f, Side = SourceSide.World });
            Assert.That(result.HealthLost, Is.EqualTo(10f * Combat.MaxDamageFactor * Body(DamageType.Kinetic)).Within(0.01f));
        }

        [Test]
        public void OnlyTheHighestSurpriseCounts()
        {
            StatusService.Start(world.Context, world.Npc, StatusKind.Asleep, 10f, 0, SourceSide.World);
            HitResult result = Apply(world.Npc, new HitRequest
            {
                Damage = 10f, AmbushFactor = 3f, Side = SourceSide.Brother, SourceId = world.Big.Id
            });
            Assert.That(result.HealthLost, Is.EqualTo(10f * 3f * Body(DamageType.Kinetic)).Within(0.01f));
            Assert.That(result.Flags & HitFlags.Surprise, Is.EqualTo(HitFlags.Surprise));
        }

        [Test]
        public void UnawareCountsOnlyForBrothersAndNeverForDamageOverTime()
        {
            float normal = 10f * Body(DamageType.Kinetic);
            Assert.That(world.Hit(world.Npc, 10f).HealthLost, Is.EqualTo(normal).Within(0.01f));
            Assert.That(world.Hit(world.Npc, 10f, SourceSide.Brother, HitFlags.OverTime, world.Big.Id).HealthLost,
                Is.EqualTo(normal).Within(0.01f));
            Assert.That(world.Hit(world.Npc, 10f, SourceSide.Brother, HitFlags.None, world.Big.Id).HealthLost,
                Is.EqualTo(normal * Combat.UnawareDamageFactor).Within(0.01f));
        }

        [Test]
        public void FrozenShattersOnlyFromBluntForceAndThawsThen()
        {
            world.Npc.Brain.Mood = NpcMood.Combat;
            StatusService.Start(world.Context, world.Npc, StatusKind.Frozen, 10f, 0, SourceSide.World);
            float normal = 10f * Body(DamageType.Kinetic);
            Assert.That(world.Hit(world.Npc, 10f).HealthLost, Is.EqualTo(normal).Within(0.01f));
            Assert.That(world.Hit(world.Npc, 10f, flags: HitFlags.Melee).HealthLost,
                Is.EqualTo(normal * Combat.FrozenMeleeDamageFactor).Within(0.01f));
            Assert.That(world.Npc.Status.Has(StatusKind.Frozen), Is.False);
        }

        [Test]
        public void BodyKindDecidesHowADamageTypeWorks()
        {
            world.Npc.Brain.Mood = NpcMood.Combat;
            foreach (BodyKind body in new[] { BodyKind.Flesh, BodyKind.Armor, BodyKind.Robot })
            {
                world.Npc.Body = body;
                HitResult result = Apply(world.Npc, new HitRequest { Damage = 10f, Type = DamageType.Energy });
                Assert.That(result.HealthLost, Is.EqualTo(10f * Combat.DamageByBody.Factor(DamageType.Energy, body)).Within(0.01f));
            }
        }

        [Test]
        public void ExactlyOneOriginFactorAppliesToBrothers()
        {
            Assert.That(LostBy(SourceSide.Brother, HitFlags.None, world.Small.Id),
                Is.EqualTo(10f * Combat.BrotherDamageFactor).Within(0.01f));
            Assert.That(LostBy(SourceSide.Brother, HitFlags.Explosion, world.Small.Id),
                Is.EqualTo(10f * Combat.BrotherDamageFactor).Within(0.01f));
            Assert.That(LostBy(SourceSide.Brother, HitFlags.Explosion, world.Big.Id),
                Is.EqualTo(10f * Combat.PlayerExplosionDamageFactor).Within(0.01f));
            Assert.That(LostBy(SourceSide.Npc, HitFlags.Explosion, 0), Is.EqualTo(10f * Combat.PlayerExplosionDamageFactor).Within(0.01f));
            Assert.That(LostBy(SourceSide.Npc, HitFlags.None, 0), Is.EqualTo(10f).Within(0.01f));
        }

        [Test]
        public void AssistanceLevelSoftensOnlyForeignDamage()
        {
            world = new TestWorld(new TestMap("########", "#A..B..#"), options: new RunOptions(damageTakenFactor: 0.5f));
            Assert.That(LostBy(SourceSide.Npc, HitFlags.None, 0), Is.EqualTo(5f).Within(0.01f));
            Assert.That(LostBy(SourceSide.Brother, HitFlags.Explosion, world.Big.Id),
                Is.EqualTo(10f * Combat.PlayerExplosionDamageFactor).Within(0.01f));
        }

        [Test]
        public void ShieldIsLostBeforeHealth()
        {
            HealService.AddShield(world.Context, world.Big, 6f, 100f);
            HitResult result = world.Hit(world.Big, 10f);
            Assert.That(result.ShieldLost, Is.EqualTo(6f));
            Assert.That(result.HealthLost, Is.EqualTo(4f));
            Assert.That(world.Big.Shield, Is.EqualTo(0f));
            Assert.That(world.Big.Health, Is.EqualTo(world.Big.MaxHealth - 4f));
            HealService.AddShield(world.Context, world.Big, 50f, 100f);
            Assert.That(world.Hit(world.Big, 10f).Flags & HitFlags.Shielded, Is.EqualTo(HitFlags.Shielded));
        }

        [Test]
        public void BrotherGoesDownInsteadOfDyingAndTakesNothingMore()
        {
            HitResult result = world.Hit(world.Big, 10000f);
            Assert.That(result.IsLethal, Is.True);
            Assert.That(world.Big.IsDowned, Is.True);
            Assert.That(world.Hit(world.Big, 10f).IsApplied, Is.False);
            world.Step(5);
            Assert.That(world.Floor.Players.Count, Is.EqualTo(2));
            Assert.That(world.CountEvents(SimEventKind.Death), Is.EqualTo(0));
        }

        [Test]
        public void EveryHitIsReportedOnceWithItsRealAmount()
        {
            world.Hit(world.Npc, 7f);
            SimEvent[] hits = world.Context.Events.Where(simEvent => simEvent.Kind == SimEventKind.Hit).ToArray();
            Assert.That(hits.Length, Is.EqualTo(1));
            Assert.That(hits[0].Amount, Is.EqualTo(7f * Body(DamageType.Kinetic)).Within(0.01f));
            Assert.That(hits[0].Key, Is.EqualTo("kinetic"));
        }

        [Test]
        public void HolderOfAHelpingHandRevivesTheBrother()
        {
            world = new TestWorld("########", "#AB....#");
            world.Hit(world.Small, 10000f);
            float seconds = world.Context.Tuning.Revive.ReviveSeconds;
            world.Step((int)((seconds - 0.2f) * Sim.TickRate), Inputs.Press(Buttons.Interact));
            Assert.That(world.Small.IsDowned, Is.True);
            Assert.That(world.Big.Interaction.Progress, Is.GreaterThan(0.8f));
            world.Step(20, Inputs.Press(Buttons.Interact));
            Assert.That(world.Small.IsDowned, Is.False);
            Assert.That(world.Big.Mode, Is.EqualTo(PlayerMode.Free));
        }

        private float LostBy(SourceSide side, HitFlags flags, int sourceId)
        {
            HealService.Heal(world.Context, world.Big, 1000f);
            return world.Hit(world.Big, 10f, side, flags, sourceId).HealthLost;
        }

        private HitResult Apply(Actor target, HitRequest request)
        {
            request.Pos = target.Pos;
            request.Direction = Vec2.Right;
            return DamageService.Apply(world.Context, target, request);
        }

        private float Body(DamageType type)
        {
            return Combat.DamageByBody.Factor(type, world.Npc.Body);
        }
    }
}
