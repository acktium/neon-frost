using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Model;
using NeonFrost.Core.Run;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Content;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft den End Tower: Etagen, Aufzug, Speicherpunkte, Rückfall, Neustart und den Sieg nur ganz oben.</summary>
    public sealed class TowerTests
    {
        private static ContentDb Content => TestContent.Real;
        private static FloorDef Tower => Content.Floors.All[Content.Tuning.Run.FloorCount - 1];

        [Test]
        public void TowerHasFiveStagesAndTheBossOnlyOnTop()
        {
            Assert.That(Tower.Stages.Select(stage => stage.Id), Is.EqualTo(new[] { "lobby", "security", "panorama", "core", "top" }));
            for (int stage = 1; stage <= Tower.LastStage; stage++)
            {
                bool isTop = stage == Tower.LastStage;
                Assert.That(Tower.BossOn(stage), Is.EqualTo(isTop ? Tower.Boss : ""));
                foreach (string id in Tower.LevelsOn(stage))
                {
                    LevelDef level = Content.Levels[id];
                    Assert.That(Tower.StageOf(id), Is.EqualTo(stage), id);
                    Assert.That(level.Objectives.Count, Is.EqualTo(1), id);
                    Assert.That(level.Spawns.Any(spawn => spawn.Role == SpawnRole.Boss), Is.EqualTo(isTop), id);
                }
            }
        }

        /// <summary>W-09, W-10: Jede Etage hat mehr Gegner als die darunter und keine so viele wie eine ganze Ebene.</summary>
        [Test]
        public void FoesGrowWithEveryStageButStayBelowAWholeFloor()
        {
            int wholeFloor = Content.Floors.All[Tower.Number - 2].Levels.Min(Foes);
            int below = 0;
            for (int stage = 1; stage <= Tower.LastStage; stage++)
            {
                Assert.That(Tower.LevelsOn(stage).Min(Foes), Is.GreaterThan(below), Tower.Stages[stage - 1].Name);
                below = Tower.LevelsOn(stage).Max(Foes);
            }

            Assert.That(below, Is.LessThan(wholeFloor));
        }

        [Test]
        public void ElevatorLeadsFromStageToStageAndTheSummitComesAfterTheTop()
        {
            GameSession session = At(1);
            int done = session.Run.Statistics.FloorsDone;
            for (int stage = 1; stage < Tower.LastStage; stage++)
            {
                Assert.That(session.Floor.Stage, Is.EqualTo(stage));
                Assert.That(Tower.LevelsOn(stage), Does.Contain(session.Run.Level));
                FloorState old = session.Floor;
                Leave(session, FloorOutcome.Completed);
                Assert.That(session.Phase, Is.EqualTo(SessionPhase.Elevator));
                Assert.That(session.Step(default), Is.Empty, "Im Aufzug steht das Spiel.");
                Assert.That(session.Execute(RunCommand.FinishRest()).IsDone, Is.False);
                Assert.That(session.Execute(RunCommand.FinishRide()).IsDone, Is.True);
                Assert.That(session.Floor, Is.Not.SameAs(old));
                Assert.That(session.Floor.Time, Is.Zero);
                Assert.That(session.Run.Floor, Is.EqualTo(Tower.Number));
            }

            Assert.That(session.Run.Statistics.FloorsDone, Is.EqualTo(done), "Eine Etage ist keine Ebene.");
            Assert.That(session.Floor.Boss, Is.EqualTo(Tower.Boss));
            Leave(session, FloorOutcome.Completed);
            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Summit));
            Assert.That(session.Run.Statistics.FloorsDone, Is.EqualTo(done + 1));
        }

        [Test]
        public void RideCannotBeFinishedWhileAFloorIsRunning()
        {
            GameSession session = At(2);
            FloorState floor = session.Floor;
            Assert.That(session.Execute(RunCommand.FinishRide()).IsDone, Is.False);
            Assert.That(session.Floor, Is.SameAs(floor));
        }

        [Test]
        public void RestComesBeforeTheTowerAndItStartsInTheLobby()
        {
            GameSession session = GameSession.StartRun(Content, new RunSetup(4, "tank", "runner", startFloor: Tower.Number - 1));
            Leave(session, FloorOutcome.Completed);
            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Rest));
            session.Execute(RunCommand.FinishRest());
            Assert.That(session.Run.Floor, Is.EqualTo(Tower.Number));
            Assert.That(session.Run.Stage, Is.EqualTo(1));
            Assert.That(session.Floor.Stage, Is.EqualTo(1));
        }

        [TestCase(1)]
        [TestCase(3)]
        [TestCase(5)]
        public void EveryStageIsACheckpointAndRestartBeginsIt(int stage)
        {
            GameSession session = At(stage);
            ulong start = StateHash.Of(session.Run, session.Floor);
            for (int i = 0; i < 90; i++)
            {
                session.Step(default);
            }

            // "Etage neu starten" speichert und lädt genau diesen Stand.
            SaveGame save = Read(session.CreateSave().Text);
            Assert.That(save.Stage, Is.EqualTo(stage));
            GameSession again = GameSession.Resume(Content, save);
            Assert.That(again.Floor.Stage, Is.EqualTo(stage));
            again.Run.Statistics.PlaySeconds = 0f;
            Assert.That(StateHash.Of(again.Run, again.Floor), Is.EqualTo(start));
        }

        [Test]
        public void ASaveInTheElevatorLeadsToTheNextStage()
        {
            GameSession session = At(2);
            session.Run.Credits = 321;
            Leave(session, FloorOutcome.Completed);
            GameSession again = GameSession.Resume(Content, Read(session.CreateSave().Text));
            session.Execute(RunCommand.FinishRide());
            Assert.That(again.Phase, Is.EqualTo(SessionPhase.Floor));
            Assert.That(again.Floor.Stage, Is.EqualTo(3));
            Assert.That(StateHash.Of(again.Run, again.Floor), Is.EqualTo(StateHash.Of(session.Run, session.Floor)));
        }

        [Test]
        public void SetbackGoesOneStageDownAndFromTheLobbyToTheFloorBelow()
        {
            GameSession session = At(3);
            Leave(session, FloorOutcome.Setback);
            Assert.That(session.Run.Floor, Is.EqualTo(Tower.Number));
            Assert.That(session.Floor.Stage, Is.EqualTo(2));
            Assert.That(Tower.LevelsOn(2), Does.Contain(session.Run.Level));

            session = At(1);
            Leave(session, FloorOutcome.Setback);
            Assert.That(session.Floor.Number, Is.EqualTo(Tower.Number - 1));
            Assert.That(session.Floor.Stage, Is.EqualTo(1));
            Assert.That(session.Run.Setbacks, Is.EqualTo(1));
        }

        /// <summary>Wer geht, während beide liegen, bekommt im Spielstand denselben Rückfall wie beim Bleiben.</summary>
        [TestCase(4, 10, 3)]
        [TestCase(1, 9, 1)]
        public void LeavingWhileBothAreDownSavesTheSameSetback(int stage, int floorAfter, int stageAfter)
        {
            GameSession session = At(stage);
            session.Run.Chips = 0;
            for (int i = 0; i < 30 && !session.Floor.Players.All(player => player.IsDowned); i++)
            {
                foreach (Player player in session.Floor.Players.Where(player => !player.IsDowned))
                {
                    player.InvulnerableLeft = 0f;
                    DamageService.Apply(session.Context, player, new HitRequest { Damage = 99999f, Side = SourceSide.World });
                }

                session.Step(default);
            }

            Assert.That(Preview.LeaveCostOf(session), Is.EqualTo(LeaveCost.Setback));
            SaveGame save = Read(session.CreateSave().Text);
            Assert.That(save.Floor, Is.EqualTo(floorAfter));
            Assert.That(save.Stage, Is.EqualTo(stageAfter));
        }

        /// <summary>Spielstände aus der Zeit vor den Etagen kennen kein Feld stage und nennen eine Karte mit Boss.</summary>
        [Test]
        public void AnOldSaveOnTheLastFloorBeginsInTheLobby()
        {
            string text = At(5).CreateSave().Text;
            string old = Regex.Replace(text, "\\s*\"stage\": 5,", "");
            Assert.That(old, Is.Not.EqualTo(text));
            SaveGame save = Read(old);
            Assert.That(save.Floor, Is.EqualTo(Tower.Number));
            Assert.That(save.Stage, Is.EqualTo(1));
            GameSession session = GameSession.Resume(Content, save);
            Assert.That(session.Floor.Stage, Is.EqualTo(1));
            Assert.That(Tower.LevelsOn(1), Does.Contain(session.Floor.Level.Id));
        }

        [Test]
        public void AnOldSaveOnAnotherFloorKeepsItsLevel()
        {
            GameSession session = GameSession.StartRun(Content, new RunSetup(4, "tank", "runner", startFloor: 4));
            string old = Regex.Replace(session.CreateSave().Text, "\\s*\"stage\": 1,", "");
            Assert.That(GameSession.Resume(Content, Read(old)).Run.Level, Is.EqualTo(session.Run.Level));
        }

        [Test]
        public void AStageThatDoesNotExistIsAGermanMessage()
        {
            string text = At(5).CreateSave().Text.Replace("\"stage\": 5", "\"stage\": 6");
            Assert.That(SaveGame.TryRead(Content, text, out SaveGame _, out ProblemList problems), Is.False);
            Assert.That(problems.Format(), Does.Contain("Etage gibt es nicht"));
        }

        [Test]
        public void ALevelOfItsOwnBringsItsStage()
        {
            string level = Tower.LevelsOn(3)[0];
            var setup = new RunSetup(4, "tank", "runner", startFloor: Tower.Number, level: level);
            Assert.That(GameSession.StartRun(Content, setup).Floor.Stage, Is.EqualTo(3));
            Assert.That(() => At(6), Throws.ArgumentException);
        }

        [Test]
        public void ABossBelowTheTopIsReported()
        {
            MemoryContentSource swapped = RealContent.Damaged("floors/10.json", "[\"e10_lobby_v01\"]", "[\"e10_v01\"]");
            string text = ContentLoader.Load(swapped).Problems.Format();
            Assert.That(text, Does.Contain("Boss auf einer Turm-Etage"));
            Assert.That(text, Does.Contain("Karte doppelt eingetragen"), "e10_v01 steht jetzt unten und oben.");
            Assert.That(text, Does.Contain("Karte gehört zu keiner Ebene"), "Die Lobby fehlt.");
        }

        private static int Foes(string level)
        {
            return Content.Levels[level].Spawns.Count(spawn => spawn.Role != SpawnRole.Boss && Content.Enemies.Contains(spawn.Kind)
                && Content.Enemies[spawn.Kind].CanBeElite);
        }

        private static GameSession At(int stage)
        {
            return GameSession.StartRun(Content, new RunSetup(4, "tank", "runner", startFloor: Tower.Number, startStage: stage));
        }

        private static void Leave(GameSession session, FloorOutcome outcome)
        {
            session.Floor.Outcome = outcome;
            session.Step(default);
        }

        private static SaveGame Read(string text)
        {
            Assert.That(SaveGame.TryRead(Content, text, out SaveGame save, out ProblemList problems), Is.True, problems.Format());
            return save;
        }
    }
}
