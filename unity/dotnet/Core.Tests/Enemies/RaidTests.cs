using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Run;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Enemies
{
    /// <summary>Prüft die Razzia: erst ab drei Sternen, nie mehr Leute als sonst, und sie sehen in Verstecken nach.</summary>
    public sealed class RaidTests
    {
        [TestCase(2, false)]
        [TestCase(3, true)]
        public void OnlyAHighHuntBringsARaid(int stars, bool isRaid)
        {
            TestWorld world = Hunted(stars, withHideout: true);
            SimEvent announced = Announce(world);
            Assert.That(announced.Amount2 > 0f, Is.EqualTo(isRaid));
            Assert.That(world.Floor.Police.IsRaidComing, Is.EqualTo(isRaid));
        }

        [Test]
        public void WithoutHideoutsItStaysAPatrol()
        {
            TestWorld world = Hunted(3, withHideout: false);
            Assert.That(Announce(world).Amount2, Is.Zero);
        }

        [Test]
        public void TheRaidGoesToTheHideoutAndFindsHim()
        {
            TestWorld world = Hunted(3, withHideout: true);
            FloorContext c = world.Context;
            HideoutService.Enter(c, world.Big, world.Floor.Props.Single(prop => HideoutService.IsHideout(prop)));
            Assert.That(world.Big.Hideout.KnownLeft, Is.Zero);
            Announce(world);
            world.Floor.Police.PatrolLeft = 0f;
            world.Step(2);
            int police = world.Floor.Npcs.Count(npc => npc.Faction == Faction.Law);
            Assert.That(police, Is.InRange(1, c.Tuning.Wanted.MaxActivePolice));
            Assert.That(world.Floor.Npcs.Any(npc => npc.Brain.LastKnownPos == HideoutService.AccessTo(c, Locker(world), npc.Pos)), Is.True);
            bool isFound = world.StepUntil(() =>
            {
                c.Run.Wanted.ChaseLeft = 100f;
                return world.Big.Hideout.KnownLeft > 0f;
            }, 20f);
            Assert.That(isFound, Is.True);
        }

        [Test]
        public void TheNextRaidTakesItsTime()
        {
            TestWorld world = Hunted(3, withHideout: true);
            Announce(world);
            world.Step();
            WantedTuning tuning = world.Context.Tuning.Wanted;
            Assert.That(world.Floor.Police.RaidLeft, Is.InRange(tuning.RaidGapMinSeconds - 1f, tuning.RaidGapMaxSeconds));
        }

        [TestCase(2)]
        [TestCase(0)]
        public void ARaidThatIsCalledOffSaysSoOnce(int stars)
        {
            TestWorld world = Hunted(3, withHideout: true);
            Announce(world);
            world.Context.Run.Wanted.Stars = stars;
            world.Step(5);
            Assert.That(world.Floor.Police.IsRaidComing, Is.False);
            Assert.That(world.Events.Count(happened => happened.Key == "notices.raid_cancelled"), Is.EqualTo(1));
        }

        private static Prop Locker(TestWorld world)
        {
            return world.Floor.Props.Single(prop => HideoutService.IsHideout(prop));
        }

        private static SimEvent Announce(TestWorld world)
        {
            FloorContext c = world.Context;
            world.Floor.Police.PatrolLeft = 5f;
            world.Step();
            world.Floor.Police.RaidLeft = 0f;
            bool isAnnounced = world.StepUntil(() =>
            {
                c.Run.Wanted.ChaseLeft = 100f;
                world.Floor.Police.PatrolLeft = world.Floor.Police.IsPatrolComing ? 5f : 0f;
                return world.CountEvents(SimEventKind.PatrolAnnounced) > 0;
            }, 3f);
            Assert.That(isAnnounced, Is.True);
            return world.Events.First(e => e.Kind == SimEventKind.PatrolAnnounced);
        }

        private static TestWorld Hunted(int stars, bool withHideout)
        {
            // Zwei Hallen mit einem Durchgang: Streifen kommen nur von dort, wo niemand hinsieht.
            var rows = new string[14];
            for (int y = 0; y < rows.Length; y++)
            {
                rows[y] = y == 0 || y == rows.Length - 1 ? new string('#', 34)
                    : "#............" + (y == 11 ? "." : "#") + new string('.', 19) + "#";
            }

            rows[4] = "#.A" + rows[4].Substring(3);
            var world = new TestWorld(new TestMap(rows) { IsOutdoor = true });
            world.Step();
            FloorContext c = world.Context;
            c.Run.Wanted.Stars = stars;
            c.Run.Wanted.Heat = c.Tuning.Wanted.StarHeat[stars - 1];
            c.Run.Wanted.ChaseLeft = 100f;
            PoliceKnowledge.Remember(c, world.Big.Pos, 100f);
            if (withHideout)
            {
                RunWorlds.AddProp(world, "locker", world.Big.Pos + new Vec2(0f, -34f));
            }

            return world;
        }
    }
}
