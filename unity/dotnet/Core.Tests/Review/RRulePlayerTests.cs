using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Review
{
    /// <summary>
    /// Vergleicht Rolle, Nachladen, Puffer, Zielhilfe und Wetter mit docs/vorlage/bereich_spieler.md und bereich_kernspiel.md.
    /// </summary>
    public sealed class RRulePlayerTests
    {
        private static readonly string[] Hall = { "######################", "#A...................#", "######################" };

        [Test]
        public void RollTakesTheSpecifiedTimesAndDistance()
        {
            var world = new TestWorld(Hall);
            Vec2 start = world.Big.Pos;
            world.Step(1, Inputs.Press(Buttons.Dodge, Vec2.Right));
            Assert.That(world.Big.InvulnerableLeft, Is.EqualTo(0.3f).Within(0.02f));
            Assert.That(world.Big.Motion.RollCooldown, Is.EqualTo(0.9f).Within(0.02f), "zählt ab Beginn der Rolle");
            Assert.That(world.StepUntil(() => world.Big.Mode != PlayerMode.Rolling, 0.26f), Is.True);
            Assert.That(world.Big.Pos.X - start.X, Is.EqualTo(132.6f).Within(2f), "0,26 s von 640 auf 380 px/s");
        }

        [Test]
        public void RollPressedMuchTooEarlyIsForgottenShortlyBeforeItIsNot()
        {
            Assert.That(RollsAfterPressingAt(0.5f), Is.EqualTo(1));
            Assert.That(RollsAfterPressingAt(0.25f), Is.EqualTo(2));

            var world = new TestWorld(Hall);
            world.Big.Motion.RollCooldown = 0.03f;
            world.Big.Ability.CooldownLeft = 5f;
            world.Step(1, Inputs.Press(Buttons.Dodge | Buttons.Ability));
            Assert.That(world.Big.Input.RollBuffer, Is.LessThanOrEqualTo(0.12f), "Kurze Restzeit, kurzer Puffer.");
        }

        private static int RollsAfterPressingAt(float cooldownLeft)
        {
            var world = new TestWorld(Hall);
            world.Step(1, Inputs.Press(Buttons.Dodge, Vec2.Right));
            world.StepUntil(() => world.Big.Motion.RollCooldown <= cooldownLeft, 1f);
            world.Step(1, Inputs.Press(Buttons.Dodge, Vec2.Right));
            world.Step(60);
            return world.CountEvents(SimEventKind.Roll);
        }

        [Test]
        public void ReloadTimesAreTheSpecifiedOnes()
        {
            var world = new TestWorld(Hall);
            WeaponSlot gun = world.Big.Weapons.Active;
            world.Step(1, Inputs.AimAt(world.Spot('A') + Vec2.Right * 200f, pressed: Buttons.Fire));
            Assert.That(world.StepUntil(() => gun.IsReloading, 3f), Is.True);
            float quiet = world.Big.Weapons.SecondsSinceShot;
            Assert.That(quiet, Is.EqualTo(2.2f).Within(0.04f));
            Assert.That(gun.ReloadTotal, Is.EqualTo(0.6f).Within(0.001f), "angebrochen: 60 % von 1 s");
            Assert.That(world.StepUntil(() => gun.Magazine == 5, 0.65f), Is.True);

            gun.Magazine = 0;
            world.Step();
            Assert.That(gun.ReloadTotal, Is.EqualTo(1f).Within(0.001f), "leer: sofort und ganz");
        }

        [TestCase(10f, true)]
        [TestCase(20f, false)]
        public void StickAimIsPulledOnlyByASmallAngle(float degreesBeside, bool isPulled)
        {
            var world = new TestWorld("############", "#..........#", "#..........#", "#A....n....#", "#..........#", "#..........#",
                "############");
            world.Step();
            Vec2 toNpc = (world.Npc.Pos - world.Big.Pos).Normalized;
            Vec2 stick = toNpc.Rotate(degreesBeside * MathUtil.Pi / 180f);
            world.Step(1, new PlayerCommand(Vec2.Zero, stick, false, Buttons.None, Buttons.None));
            Assert.That(world.Big.Input.AimTargetId, Is.EqualTo(isPulled ? world.Npc.Id : 0));
        }

        [Test]
        public void SnowstormSlowsEverybodyByATenth()
        {
            var world = new TestWorld(new TestMap(Hall) { Weather = TestMap.OpenSky });
            float normal = PlayerStats.SpeedOf(world.Context, world.Big);
            world.Floor.Weather.Storm = 1f;
            Assert.That(PlayerStats.SpeedOf(world.Context, world.Big), Is.EqualTo(normal).Within(0.01f), "ohne Schnee kein Bremsen");
            world.Floor.Weather.Snow = 1f;
            Assert.That(PlayerStats.SpeedOf(world.Context, world.Big), Is.EqualTo(normal * 0.9f).Within(0.01f));
        }

        [Test]
        public void RainSwallowsNoiseAndAClearNightLetsThemSeeFarther()
        {
            var world = new TestWorld(new TestMap("################", "#A......s......#", "#..............#", "################")
            {
                Weather = TestMap.OpenSky
            });
            WeatherState weather = world.Floor.Weather;
            Assert.That(WeatherSystem.NoiseFactor(world.Context.Tuning.Weather, world.Floor, world.Big.Pos), Is.EqualTo(1f));
            weather.Rain = 1f;
            weather.Storm = 1f;
            float loud = WeatherSystem.NoiseFactor(world.Context.Tuning.Weather, world.Floor, world.Big.Pos);
            Assert.That(loud, Is.EqualTo(0.5f).Within(0.001f));

            weather.Rain = 0f;
            weather.Storm = 0f;
            weather.Current = "schnee";
            weather.Blend = 1f;
            world.Npc.Facing = -Vec2.Right;
            world.Npc.SightPx = Vec2.Distance(world.Npc.Pos, world.Big.Pos) / 1.2f;
            Assert.That(PerceptionSystem.CanSee(world.Context, world.Npc, world.Big), Is.False);
            weather.Current = "klar";
            Assert.That(PerceptionSystem.CanSee(world.Context, world.Npc, world.Big), Is.True);
        }
    }
}
