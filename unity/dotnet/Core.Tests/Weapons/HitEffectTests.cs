using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Weapons
{
    /// <summary>Prüft jede Trefferwirkung an echten Waffen und die Regeln, wer davon verschont bleibt.</summary>
    public sealed class HitEffectTests
    {
        private static readonly CombatTuning Combat = TestContent.Db.Tuning.Combat;

        /// <summary>Trifft einmal mit einer Waffe, ohne den Umweg über Eingabe und Flug.</summary>
        private static HitResult Strike(TestWorld world, Actor target, string weapon, float damage = -1f,
            SourceSide side = SourceSide.Brother, HitFlags flags = HitFlags.None)
        {
            WeaponDef def = TestContent.Db.Weapons[weapon];
            return DamageService.Apply(world.Context, target, new HitRequest
            {
                SourceId = side == SourceSide.Brother ? world.Big.Id : world.Npc.Id,
                Side = side,
                Damage = damage < 0f ? def.Damage : damage,
                Type = def.DamageType,
                Pos = target.Pos,
                Flags = flags | (def.Kind == WeaponKind.Melee ? HitFlags.Melee : HitFlags.None),
                Weapon = def
            });
        }

        private static TestWorld Duel(char enemy = 'u')
        {
            return new TestWorld("##############", "#A.......B...#", "#......" + enemy + ".....#", "#............#", "##############");
        }

        [Test]
        public void ColdAddsUpToFreezingAndFadesBetweenHits()
        {
            TestWorld world = Duel();
            Strike(world, world.Npc, "snowgun");
            Assert.That(world.Npc.Status.Has(StatusKind.Chilled), Is.True);
            Assert.That(world.Npc.Status.Has(StatusKind.Frozen), Is.False);
            world.Step(120);
            Assert.That(world.Npc.Status.ChillStack, Is.EqualTo(0f));
            for (int i = 0; i < 3; i++)
            {
                Strike(world, world.Npc, "snowgun");
            }

            Assert.That(world.Npc.Status.Left(StatusKind.Frozen), Is.EqualTo(4f).Within(0.01f), "Kennwert der Schneekanone.");
        }

        [Test]
        public void PsychosGetSlowInsteadOfFrozen()
        {
            TestWorld world = Duel('n');
            world.Npc.Health = 10000f;
            for (int i = 0; i < 10; i++)
            {
                Strike(world, world.Npc, "snowgun");
            }

            Strike(world, world.Npc, "iceblade");
            Assert.That(world.Npc.Status.Has(StatusKind.Frozen), Is.False);
            Assert.That(world.Npc.Status.Has(StatusKind.Chilled), Is.True);
            Assert.That(world.Npc.Status.Has(StatusKind.Slowed), Is.True);
            Assert.That(world.Npc.Status.SlowFactor, Is.LessThan(1f));
        }

        [Test]
        public void IceBladeFreezesAtOnceAndTheNextBlowShattersTheIce()
        {
            TestWorld world = Duel();
            world.MakeFight(world.Npc, world.Big);
            Strike(world, world.Npc, "iceblade");
            Assert.That(world.Npc.Status.Has(StatusKind.Frozen), Is.True);
            HitResult blow = Strike(world, world.Npc, "fist");
            Assert.That(blow.HealthLost, Is.EqualTo(TestContent.Db.Weapons["fist"].Damage * Combat.FrozenMeleeDamageFactor).Within(0.1f));
            Assert.That(world.Npc.Status.Has(StatusKind.Frozen), Is.False);
        }

        [Test]
        public void DartsPutPeopleToSleepButNotPsychosAndNeverTheBrother()
        {
            TestWorld world = Duel();
            Strike(world, world.Npc, "tranq");
            Assert.That(world.Npc.Status.Has(StatusKind.Asleep), Is.True);
            Assert.That(Strike(world, world.Small, "tranq").IsApplied, Is.False);
            TestWorld psycho = Duel('n');
            Strike(psycho, psycho.Npc, "tranq");
            Assert.That(psycho.Npc.Status.Has(StatusKind.Asleep), Is.False);
        }

        [Test]
        public void FireGrowsPerHitUpToItsLimitAndHurtsInTicksNotPerFrame()
        {
            TestWorld world = Duel();
            world.MakeFight(world.Npc, world.Big);
            world.Npc.Brain.ReactionLeft = 100f;
            for (int i = 0; i < 40; i++)
            {
                Strike(world, world.Npc, "flamer");
            }

            Assert.That(world.Npc.Status.Left(StatusKind.Burning), Is.EqualTo(2f).Within(0.01f), "Kennwert des Glühweinkochers.");
            int before = world.CountEvents(SimEventKind.Hit);
            world.Step(60);
            int ticks = world.Events.Count(e => e.Kind == SimEventKind.Hit && (e.Flags & HitFlags.OverTime) != 0);
            Assert.That(before, Is.EqualTo(0));
            Assert.That(ticks, Is.EqualTo(1f / Combat.BurnTickSeconds).Within(1));
        }

        [Test]
        public void BatStunsEnemiesButNeverTheBrothers()
        {
            TestWorld world = Duel();
            Strike(world, world.Npc, "bat");
            Assert.That(world.Npc.Status.Has(StatusKind.Stunned), Is.True);
            Strike(world, world.Big, "bat", side: SourceSide.Npc);
            Assert.That(world.Big.Status.IsDisabled, Is.False);
        }

        [Test]
        public void ShockStunsWithoutAnOwnEffect()
        {
            TestWorld world = Duel();
            Strike(world, world.Npc, "tesla");
            Assert.That(world.Npc.Status.Left(StatusKind.Stunned), Is.EqualTo(Combat.ShockStunPersonSeconds).Within(1e-3f));
        }

        [Test]
        public void CandyCaneHealsPerKillWithAPause()
        {
            TestWorld world = Duel();
            world.Big.Health = 20f;
            Strike(world, world.Npc, "candycane");
            Assert.That(world.Big.Health, Is.EqualTo(20f), "Ohne Tötung keine Heilung.");
            Strike(world, world.Npc, "candycane", 100000f);
            Assert.That(world.Big.Health, Is.EqualTo(24f).Within(0.01f), "Kennwert der Zuckerstange.");
            Assert.That(world.Big.Weapons.KillHealLeft, Is.GreaterThan(1f));
        }

        [Test]
        public void GiftSometimesLeavesSomethingBehind()
        {
            TestWorld world = Range.With("giftgun");
            int shots = 0;
            for (int i = 0; i < 60 * Sim.TickRate; i++)
            {
                world.Big.Weapons.Active.Magazine = 6;
                world.Big.InvulnerableLeft = 1f;
                world.Npc.Health = 10000f;
                world.Step(1, Inputs.AimAt(world.Spot('A') - Vec2.Right * 100f, Buttons.Fire));
                shots = world.CountEvents(SimEventKind.Shot);
            }

            // Funde, deren Item noch nicht programmiert ist, erscheinen nie; ihr Anteil fehlt dann.
            string[] items = { "cookie", "ammo", "medkit" };
            float share = items.Count(item => world.Context.Blocks.CanAppear(world.Context.Content, item)) / (float)items.Length;
            int found = world.CountEvents(SimEventKind.LootDropped);
            Assert.That(share, Is.GreaterThan(0f));
            Assert.That((float)found / shots, Is.EqualTo(0.25f * share).Within(0.12f * share), "Kennwert der Bescherung.");
        }

        [Test]
        public void SleepersWakeFromDamage()
        {
            TestWorld world = Duel();
            Strike(world, world.Npc, "tranq");
            Strike(world, world.Npc, "pistol");
            Assert.That(world.Npc.Status.Has(StatusKind.Asleep), Is.False);
        }

        [Test]
        public void BrotherTakesOnlyAPartOfABulletAndNothingFromBladeOrFlame()
        {
            TestWorld world = Duel();
            HitResult bullet = Strike(world, world.Small, "pistol");
            float armor = HitRules.ArmorFactor(world.Context, world.Small, default);
            Assert.That(bullet.HealthLost + bullet.ShieldLost,
                Is.EqualTo(TestContent.Db.Weapons["pistol"].Damage * Combat.BrotherDamageFactor * armor).Within(0.01f));
            Assert.That(Strike(world, world.Small, "katana").IsApplied, Is.False);
            Assert.That(Strike(world, world.Small, "flamer").IsApplied, Is.False);
            Assert.That(Strike(world, world.Small, "snowgun").IsApplied, Is.False);
        }

        [Test]
        public void WeakRapidFirePassesTheBrother()
        {
            TestWorld world = Range.With("minigun", "################", "#A..B....n.....#", "################");
            world.Npc.Health = 10000f;
            PlayerCommand fire = Inputs.AimAt(world.Spot('A') + Vec2.Right * 200f, Buttons.Fire);
            Assert.That(world.StepUntil(() => Range.HitsBy(world, world.Npc.Id).Any(), 3f, fire), Is.True);
            Assert.That(Range.HitsBy(world, world.Small.Id).Any(), Is.False);
        }

        [Test]
        public void FlinchComesOnlyNowAndThen()
        {
            TestWorld world = Duel();
            Strike(world, world.Npc, "katana");
            float first = world.Npc.Status.FlinchLeft;
            Assert.That(first, Is.InRange(0.01f, world.Context.Tuning.Feedback.FlinchMaxSeconds));
            world.Step(20);
            Assert.That(world.Npc.Status.FlinchLeft, Is.EqualTo(0f));
            Strike(world, world.Npc, "katana");
            Assert.That(world.Npc.Status.FlinchLeft, Is.EqualTo(0f));
        }
    }
}
