using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft den Bandenkrieg auf echten Karten: Anteil, Aufstellung, Seiten, Ausgang, Lohn, Polizei danach.</summary>
    public sealed class GangWarTests
    {
        [Test]
        public void AboutHalfOfTheFloorsPlanAWar()
        {
            int planned = 0;
            for (ulong seed = 1; seed <= 60; seed++)
            {
                planned += StreetWorlds.Start(1, seed).Floor.Gangs.War.IsPlanned ? 1 : 0;
            }

            Assert.That(planned, Is.InRange(22, 44));
        }

        [TestCase(1, 4)]
        [TestCase(3, 5)]
        [TestCase(7, 6)]
        public void SidesOnlyFightEachOther(int floor, int perSide)
        {
            GameSession session = Begin(floor);
            FloorContext c = session.Context;
            GangWarState war = c.Floor.Gangs.War;
            Assert.That(war.First, Has.Count.EqualTo(perSide));
            Assert.That(war.Second, Has.Count.EqualTo(perSide));
            StreetWorlds.Run(session, 0.1f);
            Npc first = c.Floor.FindNpc(war.First[0]);
            Npc second = c.Floor.FindNpc(war.Second[0]);
            Assert.That(FactionRules.IsHostileTo(c, first, second) && FactionRules.IsHostileTo(c, second, first), Is.True);
            Assert.That(FactionRules.IsHostileTo(c, first, c.Floor.FindNpc(war.First[1])), Is.False);
            Assert.That(c.Floor.Npcs.Where(npc => npc.Brain.WarSide == 0).Any(npc => FactionRules.IsHostileTo(c, npc, first)
                && npc.Faction != Defs.Faction.Psycho), Is.False);
            Assert.That(FactionRules.IsHostileToBrothers(c, first), Is.False);
            Assert.That(second.Faction, Is.EqualTo(floor >= 7 ? Defs.Faction.Corp : Defs.Faction.Gang));
        }

        [Test]
        public void TheyReallyHurtEachOtherWhenABrotherWatches([Values(1, 3, 7)] int floor)
        {
            GameSession session = Begin(floor);
            FloorContext c = session.Context;
            int hits = 0;
            StreetWorlds.Run(session, 25f, () => hits += session.Context.Events.Count(happened => happened.Kind == SimEventKind.Hit
                && c.Floor.FindNpc(happened.TargetId)?.Brain.WarSide > 0));
            Assert.That(hits, Is.GreaterThan(8));
        }

        [TestCase(1, false)]
        [TestCase(5, true)]
        public void AWarEndsAndThePoliceLeavesAgain(int floor, bool hasStreetNear)
        {
            GameSession session = Begin(floor);
            FloorContext c = session.Context;
            GangWarState war = c.Floor.Gangs.War;
            c.Floor.Stations.Incident.NextLeft = 9999f;
            bool wasFighting = war.Phase == GangWarPhase.Fighting;
            StreetWorlds.Run(session, c.Tuning.Gangs.WarMaxSeconds + 1f);
            Assert.That(wasFighting && war.Phase != GangWarPhase.Fighting, Is.True);
            int officers = 0;
            int cars = 0;
            StreetWorlds.Run(session, 140f, () =>
            {
                officers = System.Math.Max(officers, war.Officers.Count);
                cars = System.Math.Max(cars, c.Floor.Traffic.Vehicles.Count);
            });
            Assert.That(officers, Is.GreaterThanOrEqualTo(3), "Angesagt ist, dass die Polizei anrückt.");
            Assert.That(cars, Is.EqualTo(hasStreetNear ? 2 : 0));
            Assert.That(war.Phase, Is.EqualTo(GangWarPhase.Over));
            Assert.That(c.Floor.Stations.Incident.IsRunning, Is.False);
            Assert.That(c.Floor.Traffic.Vehicles, Is.Empty);
            Assert.That(c.Run.Wanted.Stars, Is.Zero, "Ein fremder Krieg macht niemanden zum Gesuchten.");
        }

        [Test]
        public void TheHiredBrothersArePaidOnlyWhenTheirSideWins([Values] bool isWon)
        {
            GameSession session = StreetWorlds.Start(3);
            FloorContext c = session.Context;
            GangWarState war = c.Floor.Gangs.War;
            war.EmployerNumber = 2;
            Assert.That(GangWar.TryStart(c, c.Floor.Stations.Incident), Is.True);
            CleanupSystem.Step(c);
            Assert.That(war.FirstNumber, Is.EqualTo(2));
            StreetWorlds.Run(session, 0.1f);
            foreach (int id in (isWon ? war.Second : war.First).ToArray())
            {
                c.Floor.FindNpc(id).Removed = true;
            }

            int before = c.Run.Credits;
            StreetWorlds.Run(session, c.Tuning.Gangs.WarDecidedSeconds + 0.5f);
            int reward = c.Tuning.Gangs.WarRewardCredits + c.Tuning.Gangs.WarRewardCreditsPerFloor * 3;
            Assert.That(c.Run.Credits - before, Is.EqualTo(isWon ? reward : 0));
            Assert.That(war.Phase, Is.EqualTo(GangWarPhase.Police));
            int chest = c.Tuning.Gangs.WarChestCredits + c.Tuning.Gangs.WarChestCreditsPerFloor * 3;
            Assert.That(c.Floor.Pickups.Count(pickup => pickup.Item == PickupKeys.Credits && pickup.Amount == chest), Is.EqualTo(1));
        }

        [Test]
        public void AnOrderedWarBeginsSoonAndOnlyOnce()
        {
            GameSession session = StreetWorlds.Start(3);
            FloorContext c = session.Context;
            GangWarState war = c.Floor.Gangs.War;
            GangCorner corner = c.Floor.Gangs.CornerList[0];
            Npc boss = c.Floor.Npcs.Single(npc => npc.Origin.Group == corner.Group
                && npc.Origin.Role == Defs.Levels.SpawnRole.GangLeader);
            var service = new StationGang();
            Assert.That(service.TryOffer(c, c.Floor.PlayerList[0], boss, null, out ServiceOffer offer), Is.True);
            Assert.That(offer.TextKey, Is.EqualTo("stations.gang_job"));
            Assert.That(offer.PriceCredits, Is.EqualTo(-StationGang.Reward(c)));
            service.Perform(c, c.Floor.PlayerList[0], boss, null);
            Assert.That(corner.Mood, Is.EqualTo(GangMood.Friendly));
            StreetWorlds.Run(session, c.Tuning.Economy.Incidents.CalmSeconds + c.Tuning.Gangs.OrderedWarSeconds + 15f);
            Assert.That(war.Phase, Is.Not.EqualTo(GangWarPhase.None));
            Assert.That(GangWar.IsDue(c), Is.False);
        }

        // Beginnt ihn sofort; die Brüder stehen so, dass sie zusehen können.
        private static GameSession Begin(int floor)
        {
            // Auf Ebene 1 hat nicht jede Karte am Start genug freien Platz; diese hat ihn.
            GameSession session = StreetWorlds.Start(floor, seed: floor == 1 ? 1UL : 3UL);
            FloorContext c = session.Context;
            IncidentState incident = c.Floor.Stations.Incident;
            Assert.That(GangWar.TryStart(c, incident), Is.True);

            // Wie am Ende jedes Schritts: Erst jetzt stehen die Neuen in der Liste der Figuren.
            CleanupSystem.Step(c);
            Assert.That(incident.Kind, Is.EqualTo(IncidentKind.GangWar));
            Vec2 site = c.Floor.Gangs.War.Site;
            Assert.That(WorldIncidents.DistanceToBrothers(c, site), Is.GreaterThanOrEqualTo(c.Tuning.Gangs.WarDistanceMinPx));
            StreetWorlds.MoveBrothers(session, StreetWorlds.FreeAround(session, site, 520f));
            return session;
        }
    }
}
