using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Classes
{
    /// <summary>Misst, was die Affixe der Elitegegner wirklich tun. Sie benutzen dieselben Bausteine wie die Brüder (W-13).</summary>
    public sealed class AffixTests
    {
        [Test]
        public void ArmorSkinMeansMoreHealthAndAnArmoredBody()
        {
            Npc plain = Elite(out _);
            Npc elite = Elite(out _, "panzer");
            Assert.That(elite.MaxHealth, Is.EqualTo(plain.MaxHealth * Value("panzer", "healthFactor")).Within(0.01f));
            Assert.That(elite.Health, Is.EqualTo(elite.MaxHealth));
            Assert.That(elite.Body, Is.EqualTo(BodyKind.Armor));
        }

        [Test]
        public void ShieldAffixStartsFullAndRefills()
        {
            Npc elite = Elite(out TestWorld world, "schild");
            float full = Value("schild", "shield");
            Assert.That(elite.Shield, Is.EqualTo(full));
            world.Hit(elite, 10f);
            world.Floor.PlayerList.Clear();
            world.Step((int)((Value("schild", "delaySeconds") + 3f) * Sim.TickRate));
            Assert.That(elite.Shield, Is.EqualTo(full).Within(0.01f));
        }

        [Test]
        public void HiddenEliteShowsUpWhenNearOrHurt()
        {
            Npc elite = Elite(out TestWorld world, "tarn");
            world.Step();
            Assert.That(elite.Passives.Opacity, Is.EqualTo(Value("tarn", "farOpacity")).Within(0.001f));
            world.Hit(elite, 1f);
            world.Step();
            Assert.That(elite.Passives.Opacity, Is.EqualTo(1f));
        }

        [Test]
        public void LeaperJumpsTowardsItsTargetAndLandsWithAPause()
        {
            Npc elite = Elite(out TestWorld world, "sprung");
            world.MakeFight(elite, world.Big);
            Assert.That(world.StepUntil(() => elite.Knockback.Length > 400f, 5f), Is.True);
            Assert.That(elite.Knockback.X, Is.LessThan(0f));
            Assert.That(elite.Brain.Plan, Is.Null);
            Assert.That(elite.Brain.AttackPauseLeft, Is.GreaterThan(0.2f));
        }

        [Test]
        public void FireAndFrostStickToTheVictim()
        {
            Npc elite = Elite(out TestWorld world, "feuer");
            world.Hit(world.Big, 1f, SourceSide.Npc, HitFlags.Melee, elite.Id);
            Assert.That(world.Big.Status.Has(StatusKind.Burning), Is.True);
            elite = Elite(out world, "frost");
            world.Hit(world.Big, 1f, SourceSide.Npc, HitFlags.Melee, elite.Id);
            Assert.That(world.Big.Status.Has(StatusKind.Chilled), Is.True);
        }

        [Test]
        public void DeathExplosionAndColdWaveReachTheBrother()
        {
            Npc elite = Elite(out TestWorld world, "feuer");
            elite.Pos = world.Big.Pos + Vec2.Right * 50f;
            world.Hit(elite, 100000f, SourceSide.Brother, sourceId: world.Big.Id);
            world.Step(60);
            Assert.That(world.CountEvents(SimEventKind.Explosion), Is.EqualTo(1));
            Assert.That(world.Big.Health, Is.LessThan(world.Big.MaxHealth));

            elite = Elite(out world, "frost");
            elite.Pos = world.Big.Pos + Vec2.Right * 50f;
            world.Hit(elite, 100000f, SourceSide.Brother, sourceId: world.Big.Id);
            Assert.That(world.StepUntil(() => world.Big.Status.Has(StatusKind.Chilled), 0.3f), Is.True, "nach dem Trefferstopp");
        }

        [Test]
        public void VampireHealsByHealthReallyLost()
        {
            Npc elite = Elite(out TestWorld world, "vampir");
            world.Hit(elite, 40f);
            float before = elite.Health;
            HitResult result = world.Hit(world.Big, 20f, SourceSide.Npc, HitFlags.Melee, elite.Id);
            Assert.That(elite.Health, Is.EqualTo(before + result.HealthLost * Value("vampir", "damageFraction")).Within(0.01f));
        }

        private static Npc Elite(out TestWorld world, params string[] affixes)
        {
            world = new TestWorld("##############", "#A....1......#", "#............#", "##############");
            return GearWorld.AddNpc(world, TestContent.Brawler, world.Spot('1'), affixes);
        }

        private static float Value(string affix, string field)
        {
            BlockSpec spec = TestContent.Real.Affixes[affix].Passives.First(passive => passive.Has(field));
            return spec.NumberOr(field, float.NaN);
        }
    }
}
