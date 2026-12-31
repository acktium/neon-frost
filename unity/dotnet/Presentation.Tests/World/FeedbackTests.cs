using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Feedback;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.World;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.World
{
    /// <summary>Prüft Rückmeldungen: Budgets, Schadenszahlen und dass jede Komfort-Option wirklich wirkt.</summary>
    public sealed class FeedbackTests
    {
        private TestWorld _world;
        private Stage _stage;

        [SetUp]
        public void SetUp()
        {
            _world = new TestWorld(
                "##############",
                "#............#",
                "#..A..n...B..#",
                "#.....u......#",
                "##############");
            _stage = new Stage(_world);
        }

        [Test]
        public void QuickHitsBecomeOneNumber()
        {
            _stage.Draw(HitOn(_world.Npc, 7f));
            _stage.Draw(HitOn(_world.Npc, 8f));
            Assert.That(_stage.Builder.Numbers.Count, Is.EqualTo(1));
            Assert.That(_stage.Plan.Ui.Any(item => item.Content == "15"), Is.True);
        }

        [Test]
        public void NumbersStackOnlySoHighAndNeverExceedTheBudget()
        {
            int most = _stage.Content.Tuning.Feedback.NumberStackMax;
            for (int i = 0; i < 100; i++)
            {
                HitFlags flags = i % 2 == 0 ? HitFlags.Weak : HitFlags.Crit;
                _stage.Draw(HitOn(_world.Npc, 5f, flags));
                Assert.That(_stage.Builder.Numbers.Count, Is.LessThanOrEqualTo(most));
            }

            var many = new List<SimEvent>();
            for (int i = 0; i < DamageNumbers.Capacity * 2; i++)
            {
                many.Add(new SimEvent(SimEventKind.Hit, _world.Big.Id, 5000 + i, _world.Npc.Pos, amount: 5f));
            }

            FeedbackTuning tuning = _stage.Content.Tuning.Feedback;
            _stage.Builder.Numbers.Clear();
            _stage.Draw(many);
            Assert.That(_stage.Builder.Numbers.Count, Is.EqualTo(tuning.NumberSmallMax));
            many.Clear();
            for (int i = 0; i < DamageNumbers.Capacity * 2; i++)
            {
                many.Add(new SimEvent(SimEventKind.Hit, _world.Big.Id, 6000 + i, _world.Npc.Pos, amount: 5f, flags: HitFlags.Crit));
            }

            _stage.Draw(many);
            Assert.That(_stage.Builder.Numbers.Count, Is.EqualTo(tuning.NumberSmallMax + tuning.NumberLargeMax),
                "Große verdrängen keine kleinen und umgekehrt.");
        }

        [Test]
        public void DamageOverTimeWritesNoNumbers()
        {
            _stage.Draw(HitOn(_world.Npc, 5f, HitFlags.OverTime));
            Assert.That(_stage.Builder.Numbers.Count, Is.EqualTo(0));
        }

        [Test]
        public void ParticlesNeverExceedTheirBudget()
        {
            for (int i = 0; i < 200; i++)
            {
                _stage.Draw(Blast(150f));
                Assert.That(_stage.Builder.Effects.Particles.Count, Is.LessThanOrEqualTo(Particles.Capacity));
            }

            Assert.That(_stage.Builder.Effects.Particles.Count, Is.GreaterThan(0));
        }

        [TestCase(0, "on", false)]
        [TestCase(1, "on", true)]
        [TestCase(1, "off", false)]
        public void GoldTrailNeedsAVictoryAndTheOption(int wins, string choice, bool isExpected)
        {
            _stage.Settings.NoteWins(wins);
            _stage.Settings.Set("gold_trail", choice);
            for (int i = 0; i < 40; i++)
            {
                _stage.Draw();
                _stage.Builder.Trail.Update(_world.Floor, _stage.Builder.Effects.Particles, Stage.FrameSeconds);
            }

            Assert.That(_stage.Builder.Effects.Particles.Count, Is.Zero, "Wer steht, hinterlässt nichts.");
            _world.Step(10, Inputs.Walk(new Vec2(1f, 0f)), Inputs.Walk(new Vec2(1f, 0f)));
            _stage.Builder.Trail.Update(_world.Floor, _stage.Builder.Effects.Particles, 1f);
            Assert.That(_stage.Builder.Effects.Particles.Count, Is.EqualTo(isExpected ? 2 : 0));
        }

        [Test]
        public void ShakeOffMeansNoMovementAtAll()
        {
            _stage.Draw(Blast(150f));
            _stage.Shake.Update(Stage.FrameSeconds);
            Assert.That(_stage.Shake.Offset.Length, Is.GreaterThan(0f));
            _stage.Settings.Set("shake", "off");
            for (int i = 0; i < 20; i++)
            {
                _stage.Draw(Blast(150f));
                _stage.Shake.Update(Stage.FrameSeconds);
                Assert.That(_stage.Shake.Offset.Length, Is.EqualTo(0f));
            }
        }

        [Test]
        public void ManyExplosionsShakeNoMoreThanTheTunedLimit()
        {
            var tuning = _stage.Content.Tuning.Feedback;
            TunedRules.Apply(_stage.Content, _stage.Shake);
            for (int i = 0; i < 100; i++)
            {
                _stage.Draw(Blast(400f));
                _stage.Shake.Update(Stage.FrameSeconds);
                Assert.That(_stage.Shake.Offset.Length, Is.LessThanOrEqualTo((tuning.ShakeMaxPx + tuning.KickMaxPx) * 1.5f));
            }
        }

        [Test]
        public void FlashOffRemovesTheFullScreenFlash()
        {
            _stage.Draw(Blast(300f));
            Assert.That(_stage.Plan.Post.Flash, Is.GreaterThan(0f));
            _stage.Settings.Set("flash", "off");
            _stage.Draw(Blast(300f));
            Assert.That(_stage.Plan.Post.Flash, Is.EqualTo(0f));
        }

        [Test]
        public void OnlyTheHurtBrothersViewTurnsRed()
        {
            _stage.Plan.Clear();
            _stage.Builder.Mood.Hurt(BrotherId.Small);
            _stage.Plan.ViewCount = 2;
            _stage.Plan.View(0).Brother = (int)BrotherId.Big;
            _stage.Plan.View(1).Brother = (int)BrotherId.Small;
            _stage.Builder.Build(_stage.Plan, _world.Floor, 1f);
            Assert.That(_stage.Plan.View(0).HurtVignette, Is.EqualTo(0f));
            Assert.That(_stage.Plan.View(1).HurtVignette, Is.GreaterThan(0f));
        }

        [Test]
        public void OnlyABrokenWindowLeavesShards()
        {
            _stage.Draw(new SimEvent(SimEventKind.TileChanged, targetId: 0, pos: _world.Big.Pos, key: "rubble"));
            Assert.That(_stage.Shown("fx/decal_glass_shards"), Is.Empty, "Hier brach eine Wand.");
            _stage.Draw(new SimEvent(SimEventKind.TileChanged, targetId: 1, pos: _world.Big.Pos, key: "rubble"));
            Assert.That(_stage.Shown("fx/decal_glass_shards"), Is.Not.Empty);
        }

        [Test]
        public void ANewFloorStartsWithoutLeftovers()
        {
            _stage.Draw(Blast(150f));
            _stage.Draw(HitOn(_world.Npc, 9f));
            var next = new TestWorld("#######", "#.A.B.#", "#######");
            _stage.Plan.Clear();
            _stage.Feedback.Apply(new[] { Blast(150f) }, next.Floor, _stage.Settings, _stage.Seats, _stage.Shake, _stage.Rumble,
                Stage.FrameSeconds);
            _stage.Builder.Build(_stage.Plan, next.Floor, 1f);
            Assert.That(_stage.Builder.Effects.Particles.Count, Is.EqualTo(0));
            Assert.That(_stage.Builder.Numbers.Count, Is.EqualTo(0));
        }

        private SimEvent HitOn(Npc target, float amount, HitFlags flags = HitFlags.None)
        {
            return new SimEvent(SimEventKind.Hit, _world.Big.Id, target.Id, target.Pos, new Vec2(1f, 0f), amount, flags: flags);
        }

        private SimEvent Blast(float radius)
        {
            return new SimEvent(SimEventKind.Explosion, pos: _world.Big.Pos + new Vec2(60f, 0f), amount: radius);
        }
    }
}
