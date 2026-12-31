using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft Vorfälle, Wetter, Böen und Blitze auf echten Karten.</summary>
    public sealed class WorldEventTests
    {
        [Test]
        public void IncidentsHappenButNeverTwoAtOnceAndNotWhileFighting()
        {
            GameSession session = Outdoor(1);
            IncidentState incident = session.Floor.Stations.Incident;
            int notices = 0;
            for (int i = 0; i < 6 * 60 * Sim.TickRate && session.Phase == SessionPhase.Floor; i++)
            {
                int before = incident.Count;
                bool wasRunning = incident.IsRunning;
                bool wasCalm = WorldEventSystem.IsCalm(session.Context);
                Protect(session);
                session.Step(default);
                notices += incident.Count - before;
                Assert.That(incident.Count > before && (wasRunning || !wasCalm), Is.False, "Schritt " + i);
                Assert.That(incident.IsRunning || incident.Members.Count == 0, Is.True);
            }

            Assert.That(notices, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void AlarmHoldsIncidentsBack()
        {
            GameSession session = Outdoor(1);
            session.Floor.Stations.Incident.NextLeft = 0f;
            for (int i = 0; i < 60 * Sim.TickRate; i++)
            {
                session.Floor.Alarm.Left = 5f;
                Protect(session);
                session.Step(default);
            }

            Assert.That(session.Floor.Stations.Incident.Count, Is.Zero);
        }

        [Test]
        public void RescuedMerchantGivesADiscountAndALostOneCharges()
        {
            foreach (bool isRescued in new[] { true, false })
            {
                GameSession session = Outdoor(1);
                FloorContext c = session.Context;
                IncidentState incident = c.Floor.Stations.Incident;
                PutBrothersNearShop(session);
                Assert.That(WorldIncidents.TryStart(c, incident, IncidentKind.Shakedown), Is.True);
                Assert.That(incident.IsRunning, Is.True);
                session.Step(default);
                Vec2 shop = incident.Center;
                float factor = c.Floor.Stations.PriceFactor;
                foreach (int id in incident.Members.ToArray())
                {
                    Npc member = c.Floor.FindNpc(id);
                    if (isRescued)
                    {
                        HealService.Initialize(member, 0f, member.MaxHealth);
                    }
                }

                incident.Left = isRescued ? incident.Left : 0.1f;
                foreach (Player player in c.Floor.Players)
                {
                    MotionService.Teleport(player, shop);
                }

                Protect(session);
                for (int i = 0; i < Sim.TickRate; i++)
                {
                    session.Step(default);
                }

                Assert.That(incident.IsRunning, Is.False);
                EconomyTuning economy = c.Tuning.Economy;
                Assert.That(factor, Is.EqualTo(1f));
                Assert.That(c.Floor.Stations.PriceFactor, Is.EqualTo(isRescued ? economy.SavedShopFactor : economy.LostShopFactor));
            }
        }

        [Test]
        public void TheExtortionistSpeaksOnceTheBrothersAreNear()
        {
            GameSession session = Outdoor(1);
            FloorContext c = session.Context;
            IncidentState incident = c.Floor.Stations.Incident;
            PutBrothersNearShop(session);
            Assert.That(WorldIncidents.TryStart(c, incident, IncidentKind.Shakedown), Is.True);
            foreach (Player player in c.Floor.Players)
            {
                MotionService.Teleport(player, incident.Center);
            }

            int spoken = 0;
            for (int i = 0; i < 6 * Sim.TickRate; i++)
            {
                Protect(session);
                session.Step(default);
                spoken += c.Events.Count(happened => happened.Kind == SimEventKind.Bark && happened.Key == "barks.shakedown");
            }

            Assert.That(spoken, Is.EqualTo(1));
        }

        [Test]
        public void WeatherBlendsSoftlyAndHeavyWeatherIsRare()
        {
            GameSession session = Outdoor(1);
            FloorContext c = session.Context;
            WeatherState weather = c.Floor.Weather;
            int sinceIntense = 99;
            float last = weather.Storm;
            for (int i = 0; i < 40 * 60 * Sim.TickRate; i++)
            {
                string before = weather.Current;
                WeatherSystem.Step(c);
                c.Events.Clear();
                Assert.That(MathF(weather.Storm - last), Is.LessThan(0.05f));
                last = weather.Storm;
                if (weather.Current == before)
                {
                    continue;
                }

                bool isIntense = WeatherSystem.IsIntense(c.Tuning.Weather, c.Tuning.Weather.States[weather.Current]);
                if (isIntense)
                {
                    Assert.That(sinceIntense, Is.GreaterThanOrEqualTo(c.Tuning.Weather.CalmChangesBetween));
                }

                sinceIntense = isIntense ? 0 : sinceIntense + 1;
            }
        }

        [Test]
        public void GustHasOneStrengthAndFades()
        {
            GameSession session = Outdoor(1);
            FloorContext c = session.Context;
            WeatherSystem.Step(c);
            WeatherSystem.ChangeTo(c, c.Floor.Weather, "blizzard");
            c.Floor.Weather.Left = 100f;
            float strongest = 0f;
            for (int i = 0; i < 60 * Sim.TickRate; i++)
            {
                WeatherSystem.Step(c);
                strongest = System.Math.Max(strongest, c.Floor.Weather.Gust);
                Assert.That(c.Floor.Weather.LightningLeft, Is.Zero, "Im Schneesturm blitzt es nicht.");
            }

            Assert.That(strongest, Is.EqualTo(c.Tuning.Weather.GustStrength).Within(0.01f));
        }

        [Test]
        public void LightningIsAnnouncedAndMissesWhoLeavesTheRing()
        {
            GameSession session = Outdoor(1);
            FloorContext c = session.Context;
            Player player = c.Floor.PlayerList[0];
            player.InvulnerableLeft = 0f;
            WeatherSystem.Step(c);
            c.Floor.Weather.LightningPos = player.Pos;
            c.Floor.Weather.LightningLeft = c.Dt / 2f;
            float health = player.Health;
            WeatherSystem.Step(c);
            Assert.That(player.Health, Is.LessThan(health));
            Assert.That(player.Status.Has(StatusKind.Stunned), Is.True);

            health = player.Health;
            c.Floor.Weather.LightningPos = player.Pos + new Vec2(c.Tuning.Weather.LightningRadiusPx + 1f, 0f);
            c.Floor.Weather.LightningLeft = c.Dt / 2f;
            WeatherSystem.Step(c);
            Assert.That(player.Health, Is.EqualTo(health));
        }

        private static float MathF(float value)
        {
            return System.MathF.Abs(value);
        }

        private static GameSession Outdoor(int floor)
        {
            GameSession session = GameSession.StartRun(TestContent.Real, new RunSetup(3, "tank", "runner", startFloor: floor));
            Assert.That(session.Floor.Level.IsOutdoor, Is.True, "Diese Prüfung braucht eine Karte im Freien.");
            return session;
        }

        private static void Protect(GameSession session)
        {
            foreach (Player player in session.Floor.Players)
            {
                player.InvulnerableLeft = 1f;
            }
        }

        private static void PutBrothersNearShop(GameSession session)
        {
            FloorState floor = session.Floor;
            Station shop = floor.StationsOf(Defs.Levels.StationKind.Shop);
            Vec2 pos = floor.FindNpc(shop.NpcId).Pos;
            foreach (Player player in floor.Players)
            {
                MotionService.Teleport(player, pos + new Vec2(session.Context.Tuning.Economy.Incidents.DistanceMinPx + 50f, 0f));
            }
        }
    }

    /// <summary>Kurze Suche für Tests.</summary>
    internal static class StationSearch
    {
        public static Station StationsOf(this FloorState floor, Defs.Levels.StationKind kind)
        {
            return floor.Stations.All.First(station => station.Level.Kind == kind);
        }
    }
}
