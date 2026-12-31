using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Run;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft den Lauf von Ebene zu Ebene: frischer Zustand, Rast, Spielstand mitten im Lauf und Sieg.</summary>
    public sealed class RunFlowTests
    {
        [Test]
        public void RunGoesFromTheFirstFloorToVictory()
        {
            ContentDb content = TestContent.Real;
            GameSession session = GameSession.StartRun(content, new RunSetup(11, "tank", "runner"));
            for (int floor = 1; floor <= content.Tuning.Run.FloorCount; floor++)
            {
                Assert.That(session.Phase, Is.EqualTo(SessionPhase.Floor));
                Assert.That(session.Run.Floor, Is.EqualTo(floor));
                for (int stage = 1; stage < content.Floors.All[floor - 1].LastStage; stage++)
                {
                    SolveFloor(session);
                    Assert.That(session.Phase, Is.EqualTo(SessionPhase.Elevator));
                    Assert.That(session.Execute(RunCommand.FinishRide()).IsDone, Is.True);
                }

                SolveFloor(session);
                if (floor < content.Tuning.Run.FloorCount)
                {
                    Assert.That(session.Phase, Is.EqualTo(SessionPhase.Rest));
                    Assert.That(session.Execute(RunCommand.FinishRest()).IsDone, Is.True);
                }
            }

            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Summit));
            Assert.That(session.Execute(RunCommand.Decide(0, 0)).IsDone, Is.True);
            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Victory));
            Assert.That(session.Run.Statistics.FloorsDone, Is.EqualTo(content.Tuning.Run.FloorCount));
            Assert.That(session.CreateSave(), Is.Null);
        }

        [Test]
        public void NothingOfTheFirstFloorLivesOn()
        {
            GameSession session = GameSession.StartRun(TestContent.Real, new RunSetup(11, "tank", "runner"));
            FloorState first = session.Floor;
            first.Stations.PriceFactor = 0.5f;
            first.Stations.Incident.Count = 7;
            first.Alarm.Count = 3;
            first.Defeat.ChipsUsed = 1;
            first.Weather.CalmChanges = 9;
            SolveFloor(session);
            session.Execute(RunCommand.FinishRest());
            FloorState second = session.Floor;
            Assert.That(second, Is.Not.SameAs(first));
            Assert.That(second.Number, Is.EqualTo(2));
            Assert.That(second.Time, Is.Zero);
            Assert.That(second.Stations.PriceFactor, Is.EqualTo(1f));
            Assert.That(second.Stations.Incident.Count, Is.Zero);
            Assert.That(second.Alarm.Count, Is.Zero);
            Assert.That(second.Defeat.ChipsUsed, Is.Zero);
            Assert.That(second.Weather.IsStarted, Is.False);
            Assert.That(second.Elevator.IsOpen, Is.False);
            Assert.That(second.Objectives.Any(objective => objective.IsResolved), Is.False);
        }

        [Test]
        public void RestOffersOnlyWhatABrotherDoesNotOwn()
        {
            GameSession session = GameSession.StartRun(TestContent.Real, new RunSetup(11, "tank", "runner"));
            SolveFloor(session);
            foreach (BrotherId brother in new[] { BrotherId.Big, BrotherId.Small })
            {
                foreach (string offer in session.Run.Rest.OffersOf(brother))
                {
                    Assert.That(session.Run.LoadoutOf(brother).Mods, Does.Not.Contain(offer));
                    Assert.That(session.Context.Blocks.CanOffer(TestContent.Real.Mods[offer]), Is.True);
                }

                Assert.That(session.Run.Rest.OffersOf(brother).Distinct().Count(), Is.EqualTo(session.Run.Rest.OffersOf(brother).Count));
            }
        }

        [Test]
        public void AFloorWonAgainAfterASetbackBringsNoOffers()
        {
            GameSession session = GameSession.StartRun(TestContent.Real, new RunSetup(11, "tank", "runner"));
            session.Run.HighestFloorDone = 1;
            SolveFloor(session);
            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Rest));
            Assert.That(session.Run.Rest.OffersOf(BrotherId.Big), Is.Empty);
        }

        [Test]
        public void CampfireSellsExactlyOneChipPerRun()
        {
            GameSession session = GameSession.StartRun(TestContent.Real, new RunSetup(11, "tank", "runner"));
            SolveFloor(session);
            RunState run = session.Run;
            run.Chips = 0;
            run.Credits = 0;
            Assert.That(session.Execute(RunCommand.BuyChip()).Reason, Is.EqualTo("stations.no_credits"));
            run.Credits = 10000;
            int price = Prices.OfChipAtRest(TestContent.Real.Tuning.Economy, run);
            Assert.That(session.Execute(RunCommand.BuyChip()).IsDone, Is.True);
            Assert.That(run.Credits, Is.EqualTo(10000 - price));
            run.Chips = 0;
            Assert.That(session.Execute(RunCommand.BuyChip()).IsDone, Is.False);
            Assert.That(run.Chips, Is.Zero);
        }

        [Test]
        public void SaveInTheMiddleOfTheRunComesBackTheSame()
        {
            ContentDb content = TestContent.Real;
            GameSession session = GameSession.StartRun(content, new RunSetup(11, "tank", "runner"));
            SolveFloor(session);
            SaveGame atRest = session.CreateSave();
            GameSession resumed = GameSession.Resume(content, atRest);
            Assert.That(resumed.Phase, Is.EqualTo(SessionPhase.Rest));
            Assert.That(resumed.CreateSave().Text, Is.EqualTo(atRest.Text));

            session.Execute(RunCommand.FinishRest());
            resumed.Execute(RunCommand.FinishRest());
            Assert.That(StateHash.Of(resumed.Run, resumed.Floor), Is.EqualTo(StateHash.Of(session.Run, session.Floor)));
        }

        [Test]
        public void DamagedSaveGivesAGermanMessage()
        {
            const string Damaged = "{ \"formatVersion\": 1, ";
            Assert.That(SaveGame.TryRead(TestContent.Real, Damaged, out SaveGame save, out ProblemList problems), Is.False);
            Assert.That(save, Is.Null);
            Assert.That(problems.Format(), Does.Contain("FEHLER"));
        }

        /// <summary>Kurzweg: erledigt alle Ziele sofort und stellt beide Brüder in den Aufzug.</summary>
        private static void SolveFloor(GameSession session)
        {
            FloorState floor = session.Floor;
            foreach (Objective objective in floor.ObjectiveList)
            {
                foreach (int id in objective.Targets)
                {
                    Solve(session, floor, id);
                }
            }

            for (int i = 0; i < 10 * Sim.TickRate && floor.Outcome == FloorOutcome.Running; i++)
            {
                foreach (Player player in floor.Players)
                {
                    player.InvulnerableLeft = 1f;
                    MotionService.Teleport(player, floor.Elevator.Pos);
                }

                session.Step(default);
            }

            Assert.That(floor.Outcome, Is.EqualTo(FloorOutcome.Completed), "Ebene " + floor.Number);
        }

        private static void Solve(GameSession session, FloorState floor, int id)
        {
            Npc npc = floor.FindNpc(id);
            if (npc != null && npc.Origin.Role == Defs.Levels.SpawnRole.Hostage)
            {
                npc.Brain.IsServed = true;
            }
            else if (npc != null)
            {
                HealService.Initialize(npc, 0f, npc.MaxHealth);
            }
            else
            {
                Prop prop = floor.FindProp(id);
                prop.State.IsUsed = true;
                PropDamageService.Damage(session.Context, prop, 1e6f, 0, SourceSide.World);
            }
        }
    }
}
