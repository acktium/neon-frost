using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Interactions;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft auf echten Karten, dass Dienste vorher sagen, was sie bringen, und danach melden, was geschah.</summary>
    public sealed class ServiceExplainTests
    {
        [Test]
        public void TheJobGiverNamesExactlyWhatTheJobWillBe()
        {
            FloorContext c = FloorWith(level => level.Stations.Any(station => station.Kind == StationKind.Fixer));
            Station station = c.Floor.Stations.StationList.First(entry => entry.Level.Kind == StationKind.Fixer);
            Player big = c.Floor.PlayerOf(BrotherId.Big);
            var giver = (Npc)c.Floor.FindActor(station.NpcId);
            Assert.That(new StationJobs().TryOffer(c, big, giver, station, out ServiceOffer offer), Is.True);
            int before = c.Floor.ObjectiveList.Count;
            new StationJobs().Perform(c, big, giver, station);
            Assert.That(c.Floor.ObjectiveList.Count, Is.EqualTo(before + 1));
            Objective job = c.Floor.ObjectiveList.Last();
            Assert.That(offer.Count, Is.EqualTo(job.State.Total).And.GreaterThan(0));
            Assert.That(offer.Reward, Is.EqualTo(ObjectiveSystem.RewardOf(job.Def, c.Floor.Number)).And.GreaterThan(0));
        }

        [Test]
        public void TheBribedGuardReportsHowManyDoorsAreOpen()
        {
            FloorContext c = FloorWith(level => level.Floor > 1);
            Door door = c.Floor.DoorList[0];
            door.State.IsLocked = true;
            Npc guard = c.Floor.NpcList.First(npc => npc.Faction == Defs.Faction.Corp && npc.Enemy.Body != Defs.BodyKind.Robot);
            MotionService.Teleport(guard, c.Floor.Map.CenterOf(door.TileX, door.TileY));
            Player big = c.Floor.PlayerOf(BrotherId.Big);
            Assert.That(new StationBribe().TryOffer(c, big, guard, null, out ServiceOffer offer), Is.True);
            new StationBribe().Perform(c, big, guard, null);
            Assert.That(offer.Count, Is.GreaterThan(0));
            Assert.That(c.Events.Count(e => e.Kind == SimEventKind.Unlocked), Is.EqualTo(offer.Count));
            Assert.That(c.Events.Single(e => e.Key == "notices.guard_bribed").Amount2, Is.EqualTo(offer.Count));
        }

        [Test]
        public void TheDocSaysWhichImplantGoesAwayAndThatItIsGone()
        {
            FloorContext c = FloorWith(level => level.Stations.Any(station => station.Kind == StationKind.Doc
                && station.OfferSlots.Count > 1));
            Station doc = c.Floor.Stations.StationList.First(entry => entry.Level.Kind == StationKind.Doc);
            StationWares.Step(c);
            Assert.That(doc.OfferList.Count, Is.EqualTo(2));
            Assert.That(c.Events.Any(e => e.Key == "notices.doc_closed"), Is.False);
            c.Floor.FindPickup(doc.OfferList[0]).Removed = true;
            StationWares.Step(c);
            StationWares.Step(c);
            Assert.That(c.Events.Count(e => e.Key == "notices.doc_closed"), Is.EqualTo(1));
        }

        [Test]
        public void HackersReadOtherTextsThanTheRest()
        {
            foreach ((string prop, string plain, string hacked) in new[]
            {
                ("terminal", "stations.terminal", "stations.terminal_hack"), ("safe", "stations.safe_crack", "stations.safe_hack"),
                ("atm", "stations.atm_break", "stations.atm_hack")
            })
            {
                Assert.That(TextAt(prop, "tank"), Is.EqualTo(plain));
                Assert.That(TextAt(prop, "hacker"), Is.EqualTo(hacked));
                Assert.That(TestContent.Real.Texts.Contains(plain + "_detail"), Is.True);
                Assert.That(TestContent.Real.Texts.Contains(hacked + "_detail"), Is.True);
            }
        }

        [Test]
        public void ExplanationsTakeTheirNumbersFromTheThingItself()
        {
            Defs.PropDef atm = TestContent.Real.Props["atm"];
            Assert.That(TestContent.Real.Texts.All("stations.atm_hack_detail")[0],
                Does.Contain(atm.Interaction.HackerCredits + " Credits"));
            Assert.That(TestContent.Real.Texts.All("stations.atm_break_detail")[0], Does.Contain(atm.Interaction.CreditsMin + " Credits"));
        }

        private static string TextAt(string prop, string className)
        {
            FloorContext c = null;
            for (int floor = 1; floor < 10 && (c == null || c.Floor.PropList.All(entry => entry.Def.Id != prop)); floor++)
            {
                c = GameSession.StartRun(TestContent.Real, new RunSetup(3, className, "runner", startFloor: floor)).Context;
            }

            Player big = c.Floor.PlayerOf(BrotherId.Big);
            c.Floor.PickupList.Clear();
            Prop thing = c.Floor.PropList.First(entry => entry.Def.Id == prop);
            MotionService.Teleport(big, thing.Pos + new Vec2(0f, 40f));
            Assert.That(new PropInteraction().TryFind(c, big, out InteractionTarget target), Is.True, prop);
            Assert.That(target.Id, Is.EqualTo(thing.Id), prop);
            return target.TextKey;
        }

        private static FloorContext FloorWith(System.Func<LevelDef, bool> isWanted)
        {
            FloorContext c = RealFloor.Of(TestContent.Real.Levels.All.First(isWanted));
            c.Run.Credits = 5000;
            return c;
        }
    }
}
