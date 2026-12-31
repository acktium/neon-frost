using System;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Weapons
{
    /// <summary>Prüft Explosionen, Feuerflächen, Trefferstopp und dass kein Geschoss etwas überspringt.</summary>
    public sealed class BlastAndHitStopTests
    {
        private static readonly CombatTuning Combat = TestContent.Db.Tuning.Combat;
        private static readonly FeedbackTuning Feedback = TestContent.Db.Tuning.Feedback;

        private static void Explode(TestWorld world, Vec2 pos, float radius, float damage, bool sparesTiles = false)
        {
            ZoneService.Explode(world.Context, new BlastRequest
            {
                Pos = pos, Radius = radius, Damage = damage, Side = SourceSide.Brother, SourceId = world.Big.Id, SparesTiles = sparesTiles
            });
        }

        [Test]
        public void BarrelsSetEachOtherOffOverSeveralStepsAndTheChainEnds()
        {
            var world = new TestWorld("################", "#A............o#", "#..........ooo.#", "#..........ooo.#", "################");
            int barrels = world.Floor.PropList.Count(prop => prop.Def.Id == "barrel");
            Explode(world, world.Spot('o'), 60f, 500f);
            int most = 0;
            int before = 0;
            for (int i = 0; i < 300; i++)
            {
                world.Step();
                int now = world.CountEvents(SimEventKind.Explosion);
                most = System.Math.Max(most, now - before);
                before = now;
            }

            Assert.That(before, Is.EqualTo(barrels + 1), "Jedes Fass zündet genau einmal.");
            Assert.That(most, Is.LessThan(barrels + 1), "Nicht alles in einem einzigen Schritt.");
            Assert.That(world.Floor.Zones.Any(zone => zone.Effect == ZoneEffect.Blast), Is.False);
        }

        [Test]
        public void BlastFadesTowardsItsEdgeAndStopsAtSteel()
        {
            var world = new TestWorld("################", "#..n..n........#", "#..............#", "################");
            foreach (Npc npc in world.Floor.Npcs)
            {
                npc.Health = 10000f;
                npc.Brain.Mood = NpcMood.Combat;
            }

            ZoneService.Explode(world.Context, new BlastRequest { Pos = world.Floor.Npcs[0].Pos, Radius = 180f, Damage = 100f });
            world.Step(3);
            float[] hits = world.Events.Where(e => e.Kind == SimEventKind.Hit).Select(e => e.Amount).ToArray();
            Assert.That(hits[0], Is.EqualTo(100f).Within(0.1f));
            Assert.That(hits[1], Is.InRange(100f * Combat.ExplosionEdgeDamageFactor, 70f));

            var steel = new TestWorld("##########", "#A.X.n...#", "#..X.....#", "#..X.....#", "##########");
            Explode(steel, steel.Spot('A') + Vec2.Right * 60f, 200f, 100f);
            steel.Step(3);
            Assert.That(steel.CountEvents(SimEventKind.Explosion), Is.EqualTo(1));
            Assert.That(steel.Events.Any(e => e.Kind == SimEventKind.Hit && e.TargetId == steel.Npc.Id), Is.False);
        }

        [Test]
        public void BlastBreaksWallsUnlessItSparesTiles()
        {
            var world = new TestWorld("##########", "#A..#....#", "##########");
            Explode(world, world.Spot('A') + Vec2.Right * 100f, 80f, 50f, sparesTiles: true);
            world.Step(10);
            Assert.That(world.CountEvents(SimEventKind.Explosion), Is.EqualTo(1));
            Assert.That(world.Floor.Map.IsSolid(4, 1), Is.True);
            Explode(world, world.Spot('A') + Vec2.Right * 100f, 80f, 50f);
            world.Step(10);
            Assert.That(world.Floor.Map.IsSolid(4, 1), Is.False);
        }

        [Test]
        public void FireHurtsInTicksAndGoesOut()
        {
            var world = new TestWorld("##########", "#A...u...#", "##########");
            world.Npc.Brain.Mood = NpcMood.Combat;
            ZoneService.StartFire(world.Context, world.Spot('u'), 60f, 1f, 0, SourceSide.World);
            world.Step(59);
            int ticks = world.CountEvents(SimEventKind.Hit);
            Assert.That(ticks, Is.LessThanOrEqualTo(2 * (int)MathF.Ceiling(1f / Combat.FireZoneTickSeconds) + 2));
            Assert.That(ticks, Is.GreaterThan(2));
            world.Step(10);
            Assert.That(world.Floor.Zones, Is.Empty);
        }

        [Test]
        public void HitStopSlowsTheWorldButNotTooOften()
        {
            TestWorld world = Range.With("fist", "##########", "#An......#", "##########");
            world.Npc.Health = 10000f;
            world.Npc.Brain.Mood = NpcMood.Combat;
            world.Step(1, Inputs.AimAt(world.Spot('n'), pressed: Buttons.Melee));
            Assert.That(world.CountEvents(SimEventKind.HitStop), Is.EqualTo(1));
            float time = world.Floor.Time;
            world.Step();
            Assert.That(world.Floor.Time - time, Is.EqualTo(Sim.Dt * Feedback.HitStopTimeFactor).Within(1e-5f), "Fast steht die Welt.");
            HitStopSystem.Request(world.Context, 1f);
            Assert.That(world.CountEvents(SimEventKind.HitStop), Is.EqualTo(1), "Zu dicht aufeinander gibt es keinen zweiten.");
            Assert.That(world.Floor.HitStop.Left, Is.LessThanOrEqualTo(Feedback.HitStopMaxSeconds));
        }

        [TestCase(10f, 0f)]
        [TestCase(17f, 0.018f)]
        [TestCase(24f, 0.03f)]
        [TestCase(40f, 0.05f)]
        public void StrongSingleShotsStopTheWorldByTheirDamage(float damage, float expected)
        {
            TestWorld world = Range.With(TestContent.Gun);
            world.Npc.Health = 10000f;
            world.Npc.Brain.Mood = NpcMood.Combat;
            DamageService.Apply(world.Context, world.Npc, new HitRequest
            {
                Damage = damage, Side = SourceSide.Brother, SourceId = world.Big.Id, Pos = world.Npc.Pos,
                Weapon = TestContent.Db.Weapons["railgun"]
            });
            Assert.That(world.Floor.HitStop.Left, Is.EqualTo(expected).Within(1e-5f));
        }

        [Test]
        public void RapidFireNeverStopsTheWorldExceptWhenSomebodySpecialFalls()
        {
            TestWorld world = Range.With("smg");
            world.StepUntil(() => world.Floor.Npcs.Count == 0, 4f, Inputs.AimAt(world.Spot('n'), Buttons.Fire));
            Assert.That(world.CountEvents(SimEventKind.Death), Is.EqualTo(1));
            SimEvent[] stops = world.Events.Where(e => e.Kind == SimEventKind.HitStop).ToArray();
            Assert.That(stops.Select(e => e.Amount), Is.EqualTo(new[] { Feedback.HitStopRapidKillSeconds }), "Nur der tote Psycho.");
        }

        [TestCase(20f)]
        [TestCase(300f)]
        [TestCase(2000f)]
        [TestCase(30000f)]
        public void NoBulletSkipsABodyOrAWall(float speed)
        {
            var world = new TestWorld("################", "#A....u..X.u...#", "################");
            world.Step(1, Inputs.AimAt(world.Spot('A') + Vec2.Right * 100f, pressed: Buttons.Fire));
            Projectile bullet = world.Floor.Projectiles.Count > 0 ? world.Floor.Projectiles[0] : null;
            if (bullet == null)
            {
                world.Step();
                bullet = world.Floor.Projectiles[0];
            }

            bullet.Velocity = Vec2.Right * speed;
            bullet.State.RangeLeft = 100000f;
            bullet.State.TargetsLeft = 100;
            Assert.That(world.StepUntil(() => bullet.Removed, 30f), Is.True);
            // Nur diese Kugel zählt: Auf den Schuss hin darf eine Streife kommen und zurückschießen.
            int[] targets = world.Events.Where(e => e.Kind == SimEventKind.Hit && e.SourceId == world.Big.Id)
                .Select(e => e.TargetId).ToArray();
            Assert.That(targets, Is.EqualTo(new[] { world.Floor.Npcs[0].Id }));
        }
    }
}
