using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Review
{
    /// <summary>Prüft: Wer speichert und lädt, spielt genau denselben Lauf weiter wie der, der sitzen bleibt.</summary>
    [Parallelizable(ParallelScope.All)]
    public sealed class RSaveTests
    {
        private const int FloorSteps = 420;
        private const int HashEvery = 60;

        private static ContentDb Content => TestContent.Real;

        [TestCase(1UL)]
        [TestCase(2UL)]
        [TestCase(3UL)]
        [TestCase(4UL)]
        public void ARunReloadedAtEveryStopStaysTheSameAsAnUnbrokenOne(ulong seed)
        {
            var setup = new RunSetup(seed, "tank", "runner");
            GameSession unbroken = GameSession.StartRun(Content, setup);
            GameSession reloaded = Reload(GameSession.StartRun(Content, setup));
            var rng = new Math.Rng(seed, 5UL);
            int stops = Content.Floors.All.Sum(floor => floor.LastStage) + 3;
            for (int i = 0; i < stops && unbroken.Phase != SessionPhase.Victory; i++)
            {
                string place = "Ebene " + unbroken.Run.Floor + " (" + unbroken.Run.Level + ")";
                PlayBoth(unbroken, reloaded, seed + (ulong)i, place);
                bool fallsBack = i == 3;
                Leave(unbroken, fallsBack);
                Leave(reloaded, fallsBack);
                Assert.That(reloaded.Phase, Is.EqualTo(unbroken.Phase), place);
                if (unbroken.Phase == SessionPhase.Rest)
                {
                    reloaded = Reload(reloaded);
                    Rest(unbroken, reloaded, rng);
                }
                else if (unbroken.Phase == SessionPhase.Elevator)
                {
                    // Geladen wird mitten in der Fahrt; danach steht der eine schon oben.
                    reloaded = Reload(reloaded);
                    unbroken.Execute(RunCommand.FinishRide());
                }
                else if (unbroken.Phase == SessionPhase.Summit)
                {
                    reloaded = Reload(reloaded);
                    unbroken.Execute(RunCommand.Decide(1, 0));
                    reloaded.Execute(RunCommand.Decide(1, 0));
                    Assert.That(reloaded.Run.Ending, Is.EqualTo(unbroken.Run.Ending));
                }
                else if (unbroken.Phase == SessionPhase.GameOver)
                {
                    break;
                }

                if (unbroken.Phase == SessionPhase.Floor)
                {
                    reloaded = Reload(reloaded);
                }
            }

            Assert.That(unbroken.Phase, Is.EqualTo(SessionPhase.Victory));
        }

        [TestCase("e01_v01", 1UL)]
        [TestCase("e03_v02", 2UL)]
        [TestCase("e06_v01", 3UL)]
        [TestCase("e08_v03", 4UL)]
        [TestCase("e10_v01", 5UL)]
        public void ASaveAtAnyMomentIsReadableAndLeadsToTheStartOfTheFloor(string level, ulong seed)
        {
            var chaos = new RChaos(level, seed);
            int highestChips = chaos.Session.Run.MaxChips;
            for (int step = 0; step < 2400 && chaos.Session.Phase == SessionPhase.Floor; step++)
            {
                chaos.Step();
                if (step % 37 != 0 || chaos.Session.Phase != SessionPhase.Floor)
                {
                    continue;
                }

                SaveGame save = chaos.Session.CreateSave();
                if (save == null)
                {
                    Assert.That(chaos.Session.Floor.Players.All(player => player.IsDowned), Is.True, "Kein Spielstand mitten im Spiel.");
                    continue;
                }

                Assert.That(SaveGame.TryRead(Content, save.Text, out SaveGame read, out ProblemList problems), Is.True, problems.Format());
                GameSession again = GameSession.Resume(Content, read);
                Assert.That(again.Phase, Is.EqualTo(SessionPhase.Floor));
                Assert.That(again.Floor.Tick, Is.EqualTo(0));
                Assert.That(again.Run.Chips, Is.LessThanOrEqualTo(highestChips), "Laden bringt Klon-Chips zurück.");
                highestChips = again.Run.Chips;
            }
        }

        private static void PlayBoth(GameSession first, GameSession second, ulong seed, string place)
        {
            // Beide bekommen dieselben Eingaben; geladen wird nur der zweite.
            var firstHands = new RHands(seed);
            var secondHands = new RHands(seed);
            for (int step = 1; step <= FloorSteps && first.Phase == SessionPhase.Floor; step++)
            {
                if (step == 1 || step % HashEvery == 0)
                {
                    Assert.That(StateHash.Of(second.Run, second.Floor), Is.EqualTo(StateHash.Of(first.Run, first.Floor)),
                        place + " vor Schritt " + step);
                }

                first.Step(firstHands.Next());
                second.Step(secondHands.Next());
            }
        }

        private static void Leave(GameSession session, bool fallsBack)
        {
            if (session.Phase != SessionPhase.Floor)
            {
                return;
            }

            int floor = session.Run.Floor;
            if (fallsBack)
            {
                session.Run.Chips = 0;
                for (int i = 0; i < 900 && session.Run.Floor == floor && session.Phase == SessionPhase.Floor; i++)
                {
                    // Mehrmals: Ein Implantat rettet einmal vor dem Tod.
                    foreach (Player player in session.Floor.Players.Where(player => !player.IsDowned))
                    {
                        player.InvulnerableLeft = 0f;
                        DamageService.Apply(session.Context, player, new HitRequest { Damage = 99999f, Side = SourceSide.World });
                    }

                    session.Step(default);
                }

                // Nach einem Rückfall schützt der Anfang etwas länger als nach dem Laden; das ist der einzige Unterschied.
                Assert.That(session.Run.Floor, Is.EqualTo(floor - 1));
                foreach (Player player in session.Floor.Players)
                {
                    player.InvulnerableLeft = Content.Tuning.Player.FloorStartInvulnerableSeconds;
                }

                return;
            }

            foreach (Player player in session.Floor.Players.Where(player => player.IsDowned))
            {
                HealService.Revive(session.Context, player, 0.5f, 0f, 0, "revive");
            }

            session.Context.Floor.HitStop.Left = 0f;
            session.Context.Floor.Outcome = FloorOutcome.Completed;
            session.Step(default);
        }

        private static void Rest(GameSession first, GameSession second, Math.Rng rng)
        {
            for (int i = 0; i < RunState.BrotherCount; i++)
            {
                var brother = (BrotherId)i;
                Assert.That(second.Run.Rest.OffersOf(brother), Is.EqualTo(first.Run.Rest.OffersOf(brother)));
                if (first.Run.Rest.OffersOf(brother).Count > 0)
                {
                    RunCommand choice = RunCommand.ChooseMod(brother, rng.Pick(first.Run.Rest.OffersOf(brother)));
                    Assert.That(first.Execute(choice).IsDone && second.Execute(choice).IsDone, Is.True);
                }
            }

            Assert.That(second.Execute(RunCommand.BuyChip()).IsDone, Is.EqualTo(first.Execute(RunCommand.BuyChip()).IsDone));
            GameSession again = Reload(second);
            Assert.That(again.CreateSave().Text, Is.EqualTo(first.CreateSave().Text));
            first.Execute(RunCommand.FinishRest());
            second.Execute(RunCommand.FinishRest());
        }

        private static GameSession Reload(GameSession session)
        {
            SaveGame save = session.CreateSave();
            Assert.That(SaveGame.TryRead(Content, save.Text, out SaveGame read, out ProblemList problems), Is.True, problems.Format());
            return GameSession.Resume(Content, read);
        }
    }
}
