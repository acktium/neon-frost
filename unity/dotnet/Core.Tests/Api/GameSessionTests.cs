using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Api
{
    /// <summary>Prüft den ganzen Lauf über die öffentliche Schnittstelle: Wiederholbarkeit, Phasen, Spielstand, Preview.</summary>
    public sealed class GameSessionTests
    {
        private const int LongRun = 1800;

        [Test]
        public void SameSeedAndInputsGiveTheSameStateAndOthersDoNot()
        {
            var seen = new HashSet<SimEventKind>();
            ulong first = HashAfter(LongRun, seed: 5, seen);
            Assert.That(HashAfter(LongRun, seed: 5, seen), Is.EqualTo(first));
            Assert.That(HashAfter(LongRun, seed: 6, seen), Is.Not.EqualTo(first));
            Assert.That(seen, Is.SupersetOf(new[] { SimEventKind.Shot, SimEventKind.WindupStarted, SimEventKind.Hit, SimEventKind.Roll }),
                "Ohne Kampf beweist die Prüfsumme wenig.");
        }

        [Test]
        public void NobodyIsEverStuckInAWall()
        {
            var driver = new SimDriver(TestContent.Real, new RunSetup(21, "runner", "ghost", level: "e01_v02"), 22);
            driver.Run(3000, session =>
            {
                foreach (Player player in session.Floor.Players)
                {
                    HealService.Heal(session.Context, player, player.MaxHealth);
                    AssertFree(session, player);
                }

                foreach (Npc npc in session.Floor.Npcs)
                {
                    AssertFree(session, npc);
                }
            });
            Assert.That(driver.Session.Floor.Tick, Is.EqualTo(3000));
        }

        [Test]
        public void EveryFloorStartsFresh()
        {
            GameSession session = Start();
            Player before = session.Floor.Players[0];
            StatusService.Start(session.Context, session.Floor.Players[1], StatusKind.Burning, 100f, 0, SourceSide.World);
            before.Weapons.Active.Magazine = 1;
            session.Run.Credits = 77;
            FloorState oldFloor = session.Floor;
            LeaveWith(session, FloorOutcome.Completed);
            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Rest));
            Assert.That(session.Step(default), Is.Empty);
            Assert.That(session.Execute(RunCommand.FinishRest()).IsDone, Is.True);

            Player after = session.Floor.Players[0];
            Assert.That(session.Floor, Is.Not.SameAs(oldFloor));
            Assert.That(session.Floor.Number, Is.EqualTo(2));
            Assert.That(session.Floor.Time, Is.EqualTo(0f));
            Assert.That(session.Floor.Players[1].Status.Has(StatusKind.Burning), Is.False);
            Assert.That(after, Is.Not.SameAs(before));
            Assert.That(after.Weapons.Active.Magazine, Is.EqualTo(1), "Das Gepäck kommt mit.");
            Assert.That(session.Run.Credits, Is.EqualTo(77));
        }

        [Test]
        public void SetbackAndDefeatLeadWhereTheyShould()
        {
            GameSession session = GameSession.StartRun(TestContent.Db, new RunSetup(1, TestContent.Class, "", startFloor: 3));
            LeaveWith(session, FloorOutcome.Setback);
            Assert.That(session.Floor.Number, Is.EqualTo(2));
            Assert.That(session.Run.Setbacks, Is.EqualTo(1));
            LeaveWith(session, FloorOutcome.Defeat);
            Assert.That(session.Phase, Is.EqualTo(SessionPhase.GameOver));
            Assert.That(session.CreateSave(), Is.Null);
        }

        [Test]
        public void LastFloorEndsInVictoryAfterTheVote()
        {
            int last = TestContent.Db.Tuning.Run.FloorCount;
            GameSession session = GameSession.StartRun(TestContent.Db, new RunSetup(1, TestContent.Class, "", startFloor: last,
                startStage: TestContent.Db.Floors.All[last - 1].LastStage));
            LeaveWith(session, FloorOutcome.Completed);
            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Summit));
            session.Execute(RunCommand.Decide(0, 0));
            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Victory));
        }

        [Test]
        public void ResumeStartsTheSameFloorAgainExactlyAsBefore()
        {
            GameSession session = Start();
            ulong atStart = StateHash.Of(session.Run, session.Floor);
            for (int i = 0; i < 200; i++)
            {
                session.Step(new TickInput(Inputs.Walk(Vec2.Right), default));
            }

            SaveGame save = session.CreateSave();
            bool isRead = SaveGame.TryRead(TestContent.Db, save.Text, out SaveGame read, out ProblemList problems);
            Assert.That(isRead, Is.True, problems.Format());
            Assert.That(read.Floor, Is.EqualTo(1));
            Assert.That(read.BigClass, Is.EqualTo(TestContent.Class));
            GameSession resumed = GameSession.Resume(TestContent.Db, read);
            Assert.That(resumed.Run.Statistics.PlaySeconds, Is.EqualTo(session.Run.Statistics.PlaySeconds), "Gespielt ist gespielt.");
            resumed.Run.Statistics.PlaySeconds = 0f;
            Assert.That(StateHash.Of(resumed.Run, resumed.Floor), Is.EqualTo(atStart));
        }

        [Test]
        public void ResumeAtTheCampfireKeepsEveryRunField()
        {
            GameSession session = Start();
            LeaveWith(session, FloorOutcome.Completed);
            RunState run = session.Run;
            run.Credits = 123;
            run.Chips = 1;
            run.IsChipBought = true;
            run.Wanted.Heat = 2.25f;
            run.Wanted.Stars = 2;
            run.Statistics.Kills = 9;
            run.Rest.OfferLists[0].Add(TestContent.Db.Mods.Ids[0]);
            Assert.That(session.Execute(RunCommand.ChooseMod(BrotherId.Big, TestContent.Db.Mods.Ids[0])).IsDone, Is.True);

            GameSession resumed = GameSession.Resume(TestContent.Db, session.CreateSave());
            Assert.That(resumed.Phase, Is.EqualTo(SessionPhase.Rest));
            Assert.That(resumed.CreateSave().Text, Is.EqualTo(session.CreateSave().Text));
            Assert.That(resumed.Run.Rest.ChosenOf(BrotherId.Big), Is.EqualTo(TestContent.Db.Mods.Ids[0]));
            resumed.Execute(RunCommand.FinishRest());
            Assert.That(resumed.Run.LoadoutOf(BrotherId.Big).Mods, Is.EqualTo(new[] { TestContent.Db.Mods.Ids[0] }));
        }

        [TestCase("")]
        [TestCase("{ \"formatVersion\": 1 }")]
        [TestCase("kaputt")]
        public void DamagedSaveIsRefusedWithAReason(string text)
        {
            Assert.That(SaveGame.TryRead(TestContent.Db, text, out SaveGame save, out ProblemList problems), Is.False);
            Assert.That(save, Is.Null);
            Assert.That(problems.Count, Is.GreaterThan(0));
        }

        [Test]
        public void SaveWithVanishedContentIsRefused()
        {
            string text = Start().CreateSave().Text.Replace(TestContent.Club, "gibt_es_nicht");
            Assert.That(SaveGame.TryRead(TestContent.Db, text, out SaveGame _, out ProblemList problems), Is.False);
            Assert.That(problems.Format(), Does.Contain("gibt_es_nicht"));
        }

        [Test]
        public void PreviewChangesNothing()
        {
            GameSession session = Start();
            session.Step(default);
            ulong before = StateHash.Of(session.Run, session.Floor);
            uint next = session.Context.Combat.Fork(1).NextUInt();
            foreach (Player player in session.Floor.Players)
            {
                Preview.Interaction(session, player);
                Preview.AbilityRefusal(session, player);
                Preview.ItemRefusal(session, player);
                Preview.ReloadFraction(player);
                Preview.RollFraction(player);
                Preview.AbilityFraction(player);
                Preview.ExplainSpeed(session, player);
            }

            foreach (Npc npc in session.Floor.Npcs)
            {
                Preview.IsHostile(session, npc);
            }

            Assert.That(StateHash.Of(session.Run, session.Floor), Is.EqualTo(before));
            Assert.That(session.Context.Combat.Fork(1).NextUInt(), Is.EqualTo(next));
        }

        [Test]
        public void HitStopSlowsTheWorldButKeepsTheButtonPress()
        {
            var world = new TestWorld("#############", "#A..........#", "#############");
            world.Step(30, Inputs.Walk(Vec2.Right));
            world.Step(3, Inputs.AimAt(world.Big.Pos + Vec2.Right * 200f, pressed: Buttons.Fire));
            NeonFrost.Core.Systems.HitStopSystem.Request(world.Context, 0.05f);
            Vec2 pos = world.Big.Pos;
            world.Step(1, Inputs.Press(Buttons.Dodge, Vec2.Right));
            Assert.That(Vec2.Distance(world.Big.Pos, pos), Is.LessThan(1f));
            Assert.That(Vec2.Distance(world.Floor.Projectiles[0].PrevPos, world.Floor.Projectiles[0].Pos), Is.LessThan(1f));
            world.Step(4);
            Assert.That(world.CountEvents(SimEventKind.Roll), Is.EqualTo(1));
        }

        private static GameSession Start()
        {
            return GameSession.StartRun(TestContent.Db, new RunSetup(1, TestContent.Class, TestContent.Class));
        }

        private static void LeaveWith(GameSession session, FloorOutcome outcome)
        {
            session.Floor.Outcome = outcome;
            session.Step(default);
        }

        // Alle Feinde kämpfen von Anfang an; sonst liefe der Zufallsspieler nur durch leere Straßen.
        private static ulong HashAfter(int steps, ulong seed, HashSet<SimEventKind> seen)
        {
            var driver = new SimDriver(TestContent.Real, new RunSetup(seed, "runner", "ghost", level: "e01_v01"), 99);
            GameSession session = driver.Session;
            foreach (Npc npc in session.Floor.Npcs)
            {
                if (npc.Brain.Mood == NpcMood.Calm && npc.Faction != Defs.Faction.Civil)
                {
                    npc.Brain.IsProvoked = true;
                    Brains.CombatMoves.EnterCombat(session.Context, npc, session.Floor.Players[npc.Id % 2]);
                }
            }

            driver.Run(steps, current =>
            {
                foreach (SimEvent simEvent in current.Context.Events)
                {
                    seen.Add(simEvent.Kind);
                }
            });
            return StateHash.OfFloor(session.Floor);
        }

        private static void AssertFree(GameSession session, Actor actor)
        {
            float radius = MotionService.CollisionRadius(session.Context.Tuning, actor);
            float depth = Collision.Depth(session.Floor, actor.Pos, radius, actor.IsFlying);
            Assert.That(depth, Is.LessThan(0.05f), "Figur " + actor.Id + " steckt bei " + actor.Pos + " in Schritt " + session.Floor.Tick);
        }
    }
}
