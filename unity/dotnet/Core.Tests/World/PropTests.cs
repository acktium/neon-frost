using System.Linq;
using System.Text.RegularExpressions;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.World
{
    /// <summary>Prüft, was mit Props geschieht: Kettenexplosion, Tresor, Licht, Geschütz und Kamera.</summary>
    public sealed class PropTests
    {
        private static readonly string[] Yard = { "############", "#A.....c...#", "#..........#", "############" };

        /// <summary>Welt, in der das Zeichen c für ein anderes echtes Prop steht.</summary>
        private static TestWorld WorldWith(string prop, params string[] rows)
        {
            MemoryContentSource source = TestContent.CreateSource();
            string sprites = string.Join(", ", Enumerable.Repeat("\"props/crate_0\"", 12));
            string json = Regex.Replace(source.ReadText("props/" + prop + ".json"), "\"sprites\": \\[[^\\]]*\\]",
                "\"sprites\": [" + sprites + "]");
            ContentLoadResult content = ContentLoader.Load(source.With("props/crate.json", json));
            Assert.That(content.Problems.Format(), Is.Empty);
            return new TestWorld(new TestMap(rows), content: content.Db);
        }

        [Test]
        public void ADirectHitExplodesAtOnceAndTheNextBarrelAfterAFuse()
        {
            var world = new TestWorld("############", "#A.......oo#", "############");
            PropDamageService.Damage(world.Context, world.Floor.Props[0], 10000f, world.Big.Id, SourceSide.Brother);
            world.Step(2);
            Assert.That(world.CountEvents(SimEventKind.Explosion), Is.EqualTo(1));
            Prop second = world.Floor.Props[1];
            Assert.That(second.IsDestroyed, Is.False);
            CombatTuning combat = world.Context.Tuning.Combat;
            Assert.That(second.State.FuseLeft, Is.InRange(0.001f, combat.BarrelFuseMaxSeconds));

            Assert.That(world.StepUntil(() => second.IsDestroyed, combat.BarrelFuseMaxSeconds + 0.05f), Is.True);
            world.Step(2);
            Assert.That(world.CountEvents(SimEventKind.Explosion), Is.EqualTo(2));
            Assert.That(second.HasBody, Is.False);
        }

        [Test]
        public void AnExplosionBreaksTheWallAndOpensTheWay()
        {
            var world = new TestWorld("##########", "#A.#o....#", "####.....#");
            PropDamageService.Damage(world.Context, world.Floor.Props[0], 10000f, 0, SourceSide.World);
            world.Step(3);
            Assert.That(world.Context.Map.IsSolid(3, 1), Is.False);
            Assert.That(world.Context.Map.IsSolid(4, 0), Is.True, "Der Kartenrand hält alles aus.");
        }

        [Test]
        public void ASafeSpringsOpenOnceUnderAHardHitAndStandsForever()
        {
            TestWorld world = WorldWith("safe", Yard);
            Prop safe = world.Floor.Props[0];
            float needed = safe.Def.Interaction.OpensAtHitDamage;
            PropDamageService.Damage(world.Context, safe, needed - 1f, world.Big.Id, SourceSide.Brother);
            Assert.That(safe.State.IsUsed, Is.False);
            PropDamageService.Damage(world.Context, safe, needed, world.Big.Id, SourceSide.Brother);
            PropDamageService.Damage(world.Context, safe, needed, world.Big.Id, SourceSide.Brother);
            world.Step();
            Assert.That(safe.State.IsUsed, Is.True);
            Assert.That(safe.HasBody, Is.True);
            Pickup credits = world.Floor.Pickups.Single();
            Assert.That(credits.Amount, Is.InRange(safe.Def.Interaction.CreditsMin, safe.Def.Interaction.CreditsMax));
            Assert.That(world.CountEvents(SimEventKind.PropUsed), Is.LessThanOrEqualTo(1));
        }

        [Test]
        public void ABrokenLampIsDark()
        {
            TestWorld world = WorldWith("streetlamp", Yard);
            PropDamageService.Damage(world.Context, world.Floor.Props[0], 10000f, world.Big.Id, SourceSide.Brother);
            Assert.That(world.Floor.Props[0].State.IsLit, Is.False);
        }

        [Test]
        public void ATurretIsQuietUntilTheAlarmAndThenAnnouncesEveryShot()
        {
            TestWorld world = WorldWith("turret", Yard);
            Prop turret = world.Floor.Props[0];
            world.Step(180);
            Assert.That(turret.State.Plan, Is.Null);
            Assert.That(world.Floor.Projectiles, Is.Empty);

            AlarmService.Raise(world.Context, world.Big.Pos, 0, AlarmReasons.Noise);
            Assert.That(world.StepUntil(() => turret.State.Plan != null, 3f), Is.True);
            int announced = world.Floor.Tick;
            Assert.That(world.StepUntil(() => world.Floor.Projectiles.Count > 0, 2f), Is.True);
            float seconds = (world.Floor.Tick - announced) * world.Context.Dt;
            Assert.That(seconds, Is.GreaterThanOrEqualTo(world.Context.Tuning.Calm.MinTurretWindupSeconds - 0.02f));
            float health = world.Big.Health;
            Assert.That(world.StepUntil(() => world.Big.Health < health, 4f), Is.True, "Wer stehen bleibt, wird getroffen.");
        }

        [Test]
        public void ATurretSwitchedOffForgetsItsAim()
        {
            TestWorld world = WorldWith("turret", Yard);
            Prop turret = world.Floor.Props[0];
            AlarmService.Raise(world.Context, world.Big.Pos, 0, AlarmReasons.Noise);
            Assert.That(world.StepUntil(() => turret.State.Plan != null, 3f), Is.True);
            turret.State.OffLeft = 2f;
            world.Step();
            Assert.That(turret.State.Plan, Is.Null);
            Assert.That(AttackDirector.HasRight(world.Floor, turret.Id), Is.False);
            world.Step(60);
            Assert.That(world.Floor.Projectiles, Is.Empty);
        }

        [Test]
        public void ATurnedTurretShootsEnemiesAndNeverTheBrothers()
        {
            TestWorld world = WorldWith("turret", "############", "#A..n..c...#", "#..........#", "############");
            Prop turret = world.Floor.Props[0];
            turret.State.AllyLeft = 30f;
            AlarmService.Raise(world.Context, world.Big.Pos, 0, AlarmReasons.Noise);
            Npc enemy = world.Npc;
            float health = enemy.Health;
            Assert.That(world.StepUntil(() => enemy.Health < health, 5f), Is.True);
            Assert.That(turret.State.TargetId, Is.Not.EqualTo(world.Big.Id));
        }

        [Test]
        public void ACameraNeedsAReasonAndTimeAndForgets()
        {
            TestWorld world = WorldWith("camera", "############", "#....A.c...#", "#..........#", "############");
            Prop camera = world.Floor.Props[0];
            world.Step(120);
            Assert.That(camera.State.Detection, Is.EqualTo(0f));

            world.Context.Run.Wanted.Stars = 1;
            world.Context.Run.Wanted.ChaseLeft = 100f;
            world.Step(10);
            Assert.That(camera.State.Detection, Is.InRange(0.01f, 0.99f));
            Assert.That(world.Floor.Alarm.IsActive, Is.False);
            Assert.That(world.StepUntil(() => world.Floor.Alarm.IsActive, camera.Def.Camera.DetectSeconds + 0.1f), Is.True);

            world.Context.Run.Wanted.Stars = 0;
            Assert.That(world.StepUntil(() => camera.State.Detection <= 0f, camera.Def.Camera.ForgetSeconds * 2f + 0.2f), Is.True);
        }
    }
}
