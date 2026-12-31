using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Review
{
    /// <summary>
    /// Vergleicht die Schadensregeln mit den Zahlen der Vorlage (docs/vorlage/bereich_spieler.md, bereich_kampffx_eingabe.md).
    /// Die Zahlen stehen mit Absicht hier: Wer einen dieser Schlüsselwerte ändert, soll es merken.
    /// </summary>
    public sealed class RRuleDamageTests
    {
        private TestWorld world;

        [SetUp]
        public void BuildWorld()
        {
            world = new TestWorld("##############", "#A...B...u...#", "##############");
        }

        [TestCase(SourceSide.Npc, HitFlags.None, false, 40f)]
        [TestCase(SourceSide.Brother, HitFlags.None, false, 10f)]
        [TestCase(SourceSide.Brother, HitFlags.Melee, false, 0f)]
        [TestCase(SourceSide.Brother, HitFlags.OverTime, false, 0f)]
        [TestCase(SourceSide.Brother, HitFlags.Explosion, false, 10f)]
        [TestCase(SourceSide.Brother, HitFlags.Explosion, true, 18f)]
        [TestCase(SourceSide.Npc, HitFlags.Explosion, false, 18f)]
        [TestCase(SourceSide.Ally, HitFlags.None, false, 0f)]
        public void FortyDamageCostsABrotherWhatTheSpecificationSays(SourceSide side, HitFlags flags, bool isOwn, float expected)
        {
            int source = side != SourceSide.Brother ? 0 : isOwn ? world.Big.Id : world.Small.Id;
            Assert.That(world.Hit(world.Big, 40f, side, flags, source).HealthLost, Is.EqualTo(expected).Within(0.01f));
        }

        [Test]
        public void ShieldPaysFirstAndOnlyAfterTheOriginFactor()
        {
            HealService.AddShield(world.Context, world.Big, 6f, 100f);
            HitResult hit = world.Hit(world.Big, 40f, SourceSide.Brother, HitFlags.None, world.Small.Id);
            Assert.That(world.Big.Shield, Is.Zero);
            Assert.That(hit.HealthLost, Is.EqualTo(4f).Within(0.01f), "40 mal 0,25 sind 10; 6 davon trägt der Schild.");
        }

        [Test]
        public void BonusIsCappedBeforeSurpriseAndBodyFollow()
        {
            Npc npc = world.Npc;
            npc.Health = npc.MaxHealth;
            npc.Body = BodyKind.Armor;
            StatusService.Start(world.Context, npc, StatusKind.Asleep, 10f, 0, SourceSide.World);
            HitResult hit = DamageService.Apply(world.Context, npc, new HitRequest
            {
                Damage = 10f, BonusFactor = 9f, AmbushFactor = 3f, Type = DamageType.Kinetic,
                Side = SourceSide.Brother, SourceId = world.Big.Id
            });

            // 10 mal Deckel 2,6 mal Überraschung 3 mal Panzer gegen Kugeln 0,6; Schlaf und Hinterhalt vervielfachen sich nicht.
            Assert.That(hit.HealthLost, Is.EqualTo(46.8f).Within(0.05f));
            Assert.That(npc.Status.Has(StatusKind.Asleep), Is.False, "Schaden weckt.");
        }

        [Test]
        public void AnOrdinaryHitGivesNoProtection()
        {
            Assert.That(world.Hit(world.Big, 10f, SourceSide.Npc).HealthLost, Is.EqualTo(10f).Within(0.01f));
            Assert.That(world.Hit(world.Big, 10f, SourceSide.Npc).HealthLost, Is.EqualTo(10f).Within(0.01f));
        }
    }
}
