using System;
using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Run;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft die Abstimmung auf der Spitze und dass jedes Ende mit den Fragen des Laufs wirklich erreichbar ist.</summary>
    public sealed class EndingTests
    {
        private const int Quarrel = 2;

        private static readonly ContentDb Content = TestContent.Real;
        private static readonly EndingTuning Endings = Content.Tuning.Endings;

        // Neun Lagerfeuer und die Spitze: 0 heißt einig links, 1 einig rechts, 2 Streit.
        private static int Questions => Content.Tuning.Run.FloorCount;

        [Test]
        public void EveryEndingCanBeReachedWithTheQuestionsOfARun()
        {
            var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
            var ways = new SortedDictionary<string, string>(StringComparer.Ordinal);
            int all = (int)System.Math.Pow(3, Questions);
            for (int number = 0; number < all; number++)
            {
                int[] votes = VotesOf(number);
                foreach (int secrets in new[] { 0, Questions - 1 })
                {
                    string ending = EndingRules.Of(Endings, After(votes, secrets)).Id;
                    counts[ending] = counts.GetValueOrDefault(ending) + 1;
                    string way = string.Join(",", votes) + " Geheimräume " + secrets;
                    ways[ending] = ways.TryGetValue(ending, out string known) && known.Count(c => c == '2') <= way.Count(c => c == '2')
                        ? known : way;
                }
            }

            foreach (KeyValuePair<string, int> count in counts)
            {
                TestContext.Out.WriteLine(count.Key + ": " + count.Value + ", zum Beispiel " + ways[count.Key]);
            }

            Assert.That(counts.Keys, Is.EquivalentTo(Endings.All.Select(ending => ending.Id)));
        }
        [TestCase("remembered", "0000000000")]
        [TestCase("rescued", "0000000020")]
        [TestCase("taken_over", "1110111100")]
        [TestCase("doomed", "1010011001")]
        [TestCase("two_ways", "2212211001")]
        [TestCase("spring", "1110011110")]
        public void AWholeRunLeadsToItsEnding(string ending, string votes)
        {
            GameSession session = GameSession.StartRun(Content, new RunSetup(7, "tank", "runner"));
            for (int i = 0; i < votes.Length; i++)
            {
                for (int stage = 1; stage < Content.Floors.All[i].LastStage; stage++)
                {
                    Finish(session);
                    session.Execute(RunCommand.FinishRide());
                }

                session.Run.Statistics.SecretRooms++;
                Finish(session);
                Assert.That(session.Run.Ending, Is.Empty);
                Assert.That(session.Execute(RunCommand.Decide(Big(votes[i] - '0'), Small(votes[i] - '0'))).IsDone, Is.True);
                session.Execute(RunCommand.FinishRest());
            }

            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Victory));
            Assert.That(session.Run.Ending, Is.EqualTo(ending));
        }

        [Test]
        public void TheSummitAsksAfterTheLastBossAndSurvivesSaving()
        {
            GameSession session = AtSummit();
            Assert.That(session.Step(default), Is.Empty);
            Assert.That(session.Execute(RunCommand.FinishRest()).IsDone, Is.False);
            Assert.That(session.Execute(RunCommand.Decide(0, 5)).IsDone, Is.False);

            Assert.That(SaveGame.TryRead(Content, session.CreateSave().Text, out SaveGame save, out ProblemList problems), Is.True,
                problems.Format());
            GameSession again = GameSession.Resume(Content, save);
            Assert.That(again.Phase, Is.EqualTo(SessionPhase.Summit));
            Assert.That(CampfirePreview.QuestionOf(again), Is.SameAs(Endings.Summit));
            Assert.That(again.Execute(RunCommand.Decide(1, 0)).IsDone, Is.True);
            CityDecision decision = again.Run.City.Decisions.Last();
            Assert.That(decision.Question, Is.EqualTo(Endings.Summit.Id));
            Assert.That(decision.Answer, Is.Zero, "Bei Streit gilt die linke Karte.");
            Assert.That(decision.IsAgreed, Is.False);
            Assert.That(again.Phase, Is.EqualTo(SessionPhase.Victory));
            Assert.That(again.Run.Ending, Is.Not.Empty);
            Assert.That(again.CreateSave(), Is.Null);
            Assert.That(again.Execute(RunCommand.Decide(0, 0)).IsDone, Is.False);
        }

        [Test]
        public void EveryEndingHasItsTextsAndTheEvilOnesWishNoMerryChristmas()
        {
            foreach (EndingDef ending in Endings.All)
            {
                foreach (string part in new[] { "", "_name", "_title", "_line" })
                {
                    Assert.That(Content.Texts.Contains("endings." + ending.Id + part), Is.True, ending.Id + part);
                }

                Assert.That(Content.Music.StateByMoment.ContainsKey("ending_" + ending.Id), Is.True, ending.Id);
                bool isMerry = Content.Texts.All("endings." + ending.Id).Any(line => line.Contains("Weihnachten"));
                bool isDark = !ending.IsForAnyPath && ending.Path != CityPath.Rescue || ending.MinQuarrels > 0;
                Assert.That(isMerry, Is.EqualTo(!isDark), ending.Id);
            }
        }

        [Test]
        public void AStandoffBetweenRescueAndEvilStaysOpen()
        {
            Assert.That(PathWith(city => city.Trust = 5), Is.EqualTo(CityPath.Open), "noch nicht weit genug");
            Assert.That(PathWith(city => city.Trust = 6), Is.EqualTo(CityPath.Rescue));
            Assert.That(PathWith(city => city.Fear = 9), Is.EqualTo(CityPath.Doom));
            Assert.That(PathWith(city => city.Gang = 9), Is.EqualTo(CityPath.Takeover));
            Assert.That(PathWith(city => city.Trust = city.Fear = 9), Is.EqualTo(CityPath.Open), "beide gleich weit");
        }

        private static CityPath PathWith(Action<CityMemory> change)
        {
            var run = new RunState(1, new RunOptions());
            change(run.City);
            return CityFate.Of(run).PathFrom(Endings.PathFrom);
        }

        private static GameSession AtSummit()
        {
            int last = Content.Tuning.Run.FloorCount;
            GameSession session = GameSession.StartRun(Content, new RunSetup(3, "tank", "runner", startFloor: last,
                startStage: Content.Floors.All[last - 1].LastStage));
            Finish(session);
            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Summit));
            return session;
        }

        private static void Finish(GameSession session)
        {
            session.Floor.Outcome = FloorOutcome.Completed;
            session.Step(default);
        }

        private static int[] VotesOf(int number)
        {
            var votes = new int[Questions];
            for (int i = 0; i < votes.Length; i++)
            {
                votes[i] = number % 3;
                number /= 3;
            }

            return votes;
        }

        // Dieselbe Reihe von Fragen wie im Lauf, ohne die Ebenen dazwischen zu spielen.
        private static RunState After(int[] votes, int secretRooms)
        {
            var run = new RunState(1, new RunOptions()) { City = { BrotherTrust = Content.Tuning.Campfire.BrotherTrustStart } };
            for (int i = 0; i < votes.Length; i++)
            {
                run.HighestFloorDone = i + 1;
                run.Floor = System.Math.Min(i + 2, Questions);
                Assert.That(CampfireService.Decide(Content, run, Big(votes[i]), Small(votes[i])).IsDone, Is.True);
            }

            run.Statistics.SecretRooms = secretRooms;
            return run;
        }

        private static int Big(int vote)
        {
            return vote == Quarrel ? 0 : vote;
        }

        private static int Small(int vote)
        {
            return vote == Quarrel ? 1 : vote;
        }
    }
}
