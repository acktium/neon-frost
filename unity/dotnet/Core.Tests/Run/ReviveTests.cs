using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft Niedergang, Aufhelfen, Klon-Chip, Rückfall und dass Weggehen nichts erspart.</summary>
    public sealed class ReviveTests
    {
        [Test]
        public void BrotherHelpsUpByHolding()
        {
            TestWorld world = RunWorlds.Room();
            MotionService.Teleport(world.Small, world.Spot('1'));
            world.Hit(world.Small, 100000f);
            Assert.That(world.Small.IsDowned, Is.True);
            world.Step(30, RunWorlds.HoldUse);
            Assert.That(world.Small.IsDowned, Is.True);
            Assert.That(world.Small.Revive.HelperId, Is.EqualTo(world.Big.Id));

            world.Step(2);
            Assert.That(world.Small.Revive.HelperId, Is.Zero, "Wer loslässt, hilft nicht mehr.");
            Assert.That(world.StepUntil(() => !world.Small.IsDowned, 4f, RunWorlds.HoldUse), Is.True);
            Assert.That(world.Small.HealthFraction, Is.EqualTo(world.Context.Tuning.Revive.ReviveHealthFraction).Within(0.01f));
            Assert.That(world.Context.Run.Statistics.Revives, Is.EqualTo(1));
        }

        [Test]
        public void HelpingUpComesBeforeEverythingElse()
        {
            TestWorld world = RunWorlds.Room();
            RunWorlds.AddProp(world, "vending", world.Spot('1'));
            MotionService.Teleport(world.Small, world.Spot('1'));
            world.Hit(world.Small, 100000f);
            world.Step(3, RunWorlds.HoldUse);
            Assert.That(world.Big.Interaction.TargetId, Is.EqualTo(world.Small.Id));
        }

        [Test]
        public void ChipSavesBothAndIsUsedUp()
        {
            TestWorld world = RunWorlds.Room();
            RunWorlds.KnockDownAll(world);
            world.Step(30);
            Assert.That(world.Big.IsDowned, Is.True, "Erst nach kurzem Warten.");
            Assert.That(world.StepUntil(() => !world.Big.IsDowned, 3f), Is.True);
            Assert.That(world.Small.IsDowned, Is.False);
            Assert.That(world.Context.Run.Chips, Is.EqualTo(1));
            Assert.That(world.Floor.Defeat.ChipsUsed, Is.EqualTo(1));
            Assert.That(world.CountEvents(SimEventKind.ChipsChanged), Is.EqualTo(1));
        }

        [TestCase(1, 0, FloorOutcome.Defeat)]
        [TestCase(3, 0, FloorOutcome.Setback)]
        [TestCase(3, 99, FloorOutcome.Defeat)]
        public void WithoutChipTheFloorOrTheRunIsLost(int floor, int setbacks, FloorOutcome expected)
        {
            TestWorld world = RunWorlds.Room(floor);
            RunState run = world.Context.Run;
            run.Chips = 0;
            run.Setbacks = setbacks;
            run.Credits = 101;
            RunWorlds.KnockDownAll(world);
            Assert.That(world.StepUntil(() => world.Floor.Outcome != FloorOutcome.Running, 3f), Is.True);
            Assert.That(world.Floor.Outcome, Is.EqualTo(expected));
            if (expected == FloorOutcome.Setback)
            {
                ReviveTuning tuning = world.Context.Tuning.Revive;
                Assert.That(run.Credits, Is.EqualTo((int)(101 * tuning.SetbackCreditsFraction)));
                Assert.That(world.Big.HealthFraction, Is.EqualTo(tuning.SetbackHealthFraction).Within(0.01f));
                Assert.That(world.Big.Shield, Is.Zero);
            }
        }

        [Test]
        public void LeavingWhileBothAreDownCostsTheSameAsStaying()
        {
            ContentDb content = TestContent.Real;
            GameSession session = GameSession.StartRun(content, new RunSetup(5, "tank", "runner", startFloor: 3));
            int chips = session.Run.Chips;
            session.Run.Credits = 0;
            KnockDown(session);
            GameSession resumed = GameSession.Resume(content, session.CreateSave());
            Assert.That(resumed.Run.Chips, Is.EqualTo(chips - 1));
            Assert.That(resumed.Run.Floor, Is.EqualTo(3));
        }

        [Test]
        public void LeavingWithoutChipIsASetback()
        {
            ContentDb content = TestContent.Real;
            GameSession session = GameSession.StartRun(content, new RunSetup(5, "tank", "runner", startFloor: 3));
            int credits = session.Run.Credits;
            session.Run.Chips = 0;
            KnockDown(session);
            GameSession resumed = GameSession.Resume(content, session.CreateSave());
            Assert.That(resumed.Run.Floor, Is.EqualTo(2));
            Assert.That(resumed.Run.Setbacks, Is.EqualTo(1));
            Assert.That(resumed.Run.Credits, Is.LessThan(credits));
        }

        [Test]
        public void LeavingWithoutChipLeavesTheSameHealthAsStaying()
        {
            ContentDb content = TestContent.Real;
            GameSession session = GameSession.StartRun(content, new RunSetup(5, "tank", "runner", startFloor: 3));
            session.Run.Chips = 0;
            foreach (Player player in session.Floor.Players)
            {
                HealService.SetMaxHealth(player, player.MaxHealth + 60f);
            }

            KnockDown(session);
            SaveGame left = session.CreateSave();
            for (int i = 0; i < 5 * Sim.TickRate && session.Run.Floor == 3; i++)
            {
                session.Step(default);
            }

            Assert.That(SaveGame.TryRead(content, left.Text, out SaveGame read, out ProblemList _), Is.True);
            GameSession resumed = GameSession.Resume(content, read);
            for (int i = 0; i < RunState.BrotherCount; i++)
            {
                float stayed = session.Floor.Players[i].Health;
                Assert.That(resumed.Floor.Players[i].Health, Is.EqualTo(stayed).Within(0.01f));
            }
        }

        [Test]
        public void LeavingTheLastFightOfTheRunLeavesNoSave()
        {
            GameSession session = GameSession.StartRun(TestContent.Real, new RunSetup(5, "tank", "runner"));
            session.Run.Chips = 0;
            KnockDown(session);
            Assert.That(session.CreateSave(), Is.Null);
        }

        [Test]
        public void UsedChipStaysUsedAfterResuming()
        {
            ContentDb content = TestContent.Real;
            GameSession session = GameSession.StartRun(content, new RunSetup(5, "tank", "runner"));
            int chips = session.Run.Chips;
            KnockDown(session);
            for (int i = 0; i < 3 * Sim.TickRate; i++)
            {
                session.Step(default);
            }

            Assert.That(session.Floor.Defeat.ChipsUsed, Is.EqualTo(1));
            Assert.That(GameSession.Resume(content, session.CreateSave()).Run.Chips, Is.EqualTo(chips - 1));
        }

        private static void KnockDown(GameSession session)
        {
            foreach (Player player in session.Floor.Players)
            {
                player.InvulnerableLeft = 0f;
                DamageService.Apply(session.Context, player, new HitRequest { Damage = 100000f, Side = SourceSide.World });
            }

            session.Step(default);
        }
    }
}
