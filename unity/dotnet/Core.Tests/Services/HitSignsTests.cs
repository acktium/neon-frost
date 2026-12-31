using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Services
{
    /// <summary>Prüft, was ein Treffer dem Bild sagt: stark oder schwach, Wucht beim Tod, standhafte Türen, Wetterleuchten.</summary>
    public sealed class HitSignsTests
    {
        private TestWorld _world;

        [SetUp]
        public void SetUp()
        {
            _world = new TestWorld(
                "############",
                "#..........#",
                "#.A.n.B....#",
                "#.....L....#",
                "############");
        }

        [TestCase(1.2f, HitFlags.None)]
        [TestCase(2f, HitFlags.Strong)]
        public void ASurpriseCountsAsStrongOnlyAboveTheTunedFactor(float ambush, HitFlags expected)
        {
            float limit = _world.Context.Tuning.Feedback.NumberStrongFactor;
            Assert.That(ambush > limit, Is.EqualTo(expected == HitFlags.Strong), "Der Testfall liegt auf der falschen Seite der Schwelle");
            Assert.That(FlagsOf(DamageType.Explosive, ambush) & (HitFlags.Strong | HitFlags.Weak), Is.EqualTo(expected));
        }

        [Test]
        public void ADamageTypeThatHardlyWorksIsWeak()
        {
            float factor = _world.Context.Tuning.Combat.DamageByBody.Factor(DamageType.Shock, BodyKind.Flesh);
            bool isWeak = factor < _world.Context.Tuning.Feedback.NumberWeakFactor;
            Assert.That((FlagsOf(DamageType.Shock, 0f) & HitFlags.Weak) != 0, Is.EqualTo(isWeak));
        }

        [Test]
        public void ADeathTellsHowHardTheLastHitPushed()
        {
            Npc npc = _world.Npc;
            DamageService.Apply(_world.Context, npc, new HitRequest
            {
                Damage = 9999f, Side = SourceSide.Brother, SourceId = _world.Big.Id, Pos = npc.Pos,
                Direction = new Vec2(1f, 0f), Knockback = 400f
            });
            SimEvent death = _world.Context.Events.Single(e => e.Kind == SimEventKind.Death);
            Assert.That(death.Amount, Is.GreaterThan(100f));
        }

        [Test]
        public void ALockedDoorSaysOnceInAWhileThatItHolds()
        {
            Door door = _world.Floor.DoorList.Single();
            for (int i = 0; i < 5; i++)
            {
                TileService.ReportHeld(_world.Context, door.TileX, door.TileY, _world.Big.Id);
            }

            Assert.That(Count(SimEventKind.DoorHeld), Is.EqualTo(1));
            Assert.That(Notices(), Is.EqualTo(1));
            _world.Step((int)(_world.Context.Tuning.Doors.HeldGapSeconds * Sim.TickRate) + 2);
            TileService.ReportHeld(_world.Context, door.TileX, door.TileY, _world.Big.Id);
            Assert.That(Count(SimEventKind.DoorHeld), Is.EqualTo(1), "Nach der Pause meldet sie sich wieder");
            Assert.That(Notices(), Is.EqualTo(0), "Der Hinweis kommt nur einmal im Lauf");
        }

        [Test]
        public void OnlyABrotherHearsThatADoorHolds()
        {
            Door door = _world.Floor.DoorList.Single();
            TileService.ReportHeld(_world.Context, door.TileX, door.TileY, _world.Npc.Id);
            Assert.That(Count(SimEventKind.DoorHeld), Is.EqualTo(0));
        }

        [TestCase(1f, 0f, true)]
        [TestCase(0f, 1f, false)]
        public void AThunderstormFlashesAndThunderFollows(float rain, float snow, bool flashes)
        {
            WeatherState weather = _world.Floor.Weather;
            weather.Storm = 1f;
            weather.Rain = rain;
            weather.Snow = snow;
            int ticks = (int)(_world.Context.Tuning.Weather.SkyFlashGapMaxSeconds * 3f * Sim.TickRate);
            for (int i = 0; i < ticks; i++)
            {
                SkyFlashes.Step(_world.Context, weather);
            }

            Assert.That(Count(SimEventKind.SkyFlash) > 0, Is.EqualTo(flashes));
            Assert.That(_world.Context.Events.Any(e => e.Kind == SimEventKind.Sound && e.Key == "thunder"), Is.EqualTo(flashes));
        }

        [Test]
        public void OnlyASingleHitCountsAsAStrike()
        {
            _world.Hit(_world.Npc, 5f);
            Assert.That(_world.Npc.SecondsSinceStruck, Is.Zero);
            Assert.That(_world.Npc.LastStrikeDamage, Is.EqualTo(5f).Within(0.01f));
            _world.Step(30);
            _world.Hit(_world.Npc, 2f, flags: HitFlags.OverTime);
            Assert.That(_world.Npc.SecondsSinceHurt, Is.Zero, "Verletzt ist er trotzdem.");
            Assert.That(_world.Npc.SecondsSinceStruck, Is.EqualTo(0.5f).Within(0.02f));
            Assert.That(_world.Npc.LastStrikeDamage, Is.EqualTo(5f).Within(0.01f));
        }

        // Ereignisse seit dem letzten Schritt; der nächste leert die Liste.
        private int Count(SimEventKind kind)
        {
            return _world.Context.Events.Count(e => e.Kind == kind);
        }

        private int Notices()
        {
            return _world.Context.Events.Count(e => e.Kind == SimEventKind.Notice && e.Key == "notices.door_held");
        }

        private HitFlags FlagsOf(DamageType type, float ambush)
        {
            return DamageService.Apply(_world.Context, _world.Npc, new HitRequest
            {
                Damage = 1f, Type = type, Side = SourceSide.World, AmbushFactor = ambush, Pos = _world.Npc.Pos
            }).Flags;
        }
    }
}
