using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Registry;
using NeonFrost.Core.Run;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft die Frage am Lagerfeuer: wann sie kommt, was jede Antwort bewirkt und dass sie nur eine Ebene lang gilt.</summary>
    public sealed class CampfireTests
    {
        private static readonly CampfireTuning Tuning = TestContent.Real.Tuning.Campfire;

        [Test]
        public void EveryRestAsksOnceAndDirectEffectsLastOneFloor()
        {
            GameSession session = AtRest(floorDone: 1);
            Assert.That(CampfirePreview.QuestionOf(session).Id, Is.EqualTo(Tuning.Questions[0].Id));
            Assert.That(session.Execute(RunCommand.Decide(0, 0)).IsDone, Is.True);
            Assert.That(CampfirePreview.QuestionOf(session), Is.Null);
            Assert.That(session.Execute(RunCommand.Decide(1, 1)).IsDone, Is.False, "Entschieden ist entschieden.");
            session.Execute(RunCommand.FinishRest());
            Assert.That(session.Execute(RunCommand.Decide(1, 1)).IsDone, Is.False, "Nur in der Rast.");
            Assert.That(StartHealth(session, 2), Is.EqualTo(Tuning.Questions[0].Answers[0].HealthFraction));

            Finish(session);
            Assert.That(CampfirePreview.QuestionOf(session).Id, Is.EqualTo(Tuning.Questions[1].Id));
            Assert.That(StartHealth(session, 3), Is.Zero, "Die alte Antwort ist verbraucht,");
            Assert.That(session.Run.City.Trust, Is.EqualTo(Tuning.Questions[0].Answers[0].Trust), "ihre Spur bleibt.");
        }

        [Test]
        public void AFloorWonAgainAsksNothing()
        {
            GameSession session = GameSession.StartRun(TestContent.Real, new RunSetup(3, "tank", "runner", startFloor: 2));
            session.Run.HighestFloorDone = 5;
            Finish(session);
            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Rest));
            Assert.That(CampfirePreview.QuestionOf(session), Is.Null);
        }

        [Test]
        public void AgreeingBuildsTrustAndAQuarrelTakesTheFirstAnswer()
        {
            GameSession agreed = AtRest(floorDone: 1);
            agreed.Execute(RunCommand.Decide(1, 1));
            Assert.That(agreed.Run.City.BrotherTrust, Is.EqualTo(Tuning.BrotherTrustStart + Tuning.AgreeTrust));
            Assert.That(agreed.Run.City.Decisions[0].Answer, Is.EqualTo(1));

            GameSession quarrel = AtRest(floorDone: 1);
            quarrel.Execute(RunCommand.Decide(1, 0));
            Assert.That(quarrel.Run.City.BrotherTrust, Is.EqualTo(Tuning.BrotherTrustStart - Tuning.QuarrelTrust));
            Assert.That(quarrel.Run.City.Quarrels, Is.EqualTo(1));
            Assert.That(quarrel.Run.City.Decisions[0].Answer, Is.Zero);
            Assert.That(quarrel.Run.City.Decisions[0].IsAgreed, Is.False);
        }

        [Test]
        public void TheMemoryIsSavedAndAnOldSaveStillAsks()
        {
            GameSession session = AtRest(floorDone: 1);
            string before = session.CreateSave().Text;
            string old = System.Text.RegularExpressions.Regex.Replace(before, "\"city\": \\{.*?\\]\\},?", "",
                System.Text.RegularExpressions.RegexOptions.Singleline);
            old = System.Text.RegularExpressions.Regex.Replace(old, "\"holidayLevel\": \\d+,", "");
            Assert.That(old, Does.Not.Contain("\"city\"").And.Not.Contain("holidayLevel"));
            Assert.That(SaveGame.TryRead(TestContent.Real, old, out SaveGame save, out ProblemList problems), Is.True, problems?.Format());
            GameSession resumed = GameSession.Resume(TestContent.Real, save);
            Assert.That(resumed.Run.HolidayLevel, Is.Zero);
            Assert.That(resumed.Run.City.BrotherTrust, Is.EqualTo(Tuning.BrotherTrustStart));
            Assert.That(CampfirePreview.QuestionOf(resumed), Is.Not.Null);

            resumed.Execute(RunCommand.Decide(1, 1));
            GameSession again = GameSession.Resume(TestContent.Real, resumed.CreateSave());
            Assert.That(CampfirePreview.QuestionOf(again), Is.Null);
            again.Execute(RunCommand.FinishRest());
            GameSession onFloor = GameSession.Resume(TestContent.Real, again.CreateSave());
            Assert.That(onFloor.CreateSave().Text, Is.EqualTo(again.CreateSave().Text));
            Assert.That(onFloor.Run.City.Decisions[0].Answer, Is.EqualTo(1));
            Assert.That(onFloor.Run.City.Gang, Is.EqualTo(Tuning.Questions[0].Answers[1].Gang));
        }

        [Test]
        public void ANewRunStartsWithAnEmptyMemory()
        {
            CityMemory city = GameSession.StartRun(TestContent.Real, new RunSetup(3, "tank", "runner")).Run.City;
            Assert.That(city.Decisions, Is.Empty);
            Assert.That(city.Trust + city.Fear + city.Gang + city.Quarrels, Is.Zero);
            Assert.That(city.BrotherTrust, Is.EqualTo(Tuning.BrotherTrustStart));
        }

        [Test]
        public void PayingNeverCostsMoreThanThereIs()
        {
            GameSession session = AtRest(floorDone: 4);
            CampfireQuestionDef question = CampfirePreview.QuestionOf(session);
            Assert.That(question.Answers[0].Credits, Is.Negative);
            session.Run.Credits = 10;
            Assert.That(CampfirePreview.OutlookOf(session, question, 0).Credits, Is.EqualTo(-10));
            session.Execute(RunCommand.Decide(0, 0));
            Assert.That(session.Run.Credits, Is.Zero);
        }

        /// <summary>Was die Karte ankündigt, gilt danach genau so: alle Fragen, beide Antworten.</summary>
        [Test]
        public void TheOutlookIsWhatHappens([Values(1, 2, 3, 4, 5, 6)] int floorDone, [Values(0, 1)] int answer)
        {
            GameSession session = AtRest(floorDone);
            session.Run.City.Fear = answer == 1 ? 3 : 0;
            session.Run.City.Trust = answer == 0 ? 3 : 0;
            foreach (BrotherId brother in new[] { BrotherId.Big, BrotherId.Small })
            {
                HealService.InitializeLoadout(session.Run.LoadoutOf(brother), 1f);
            }

            CampfireOutlook outlook = CampfirePreview.OutlookOf(session, CampfirePreview.QuestionOf(session), answer);
            int credits = session.Run.Credits;
            Assert.That(session.Run.City.Decisions, Is.Empty, "Die Vorschau ändert nichts.");
            session.Execute(RunCommand.Decide(answer, answer));
            session.Execute(RunCommand.FinishRest());
            FloorContext c = session.Context;
            Assert.That(session.Run.Credits, Is.EqualTo(credits + outlook.Credits));
            Assert.That(CampfireService.PriceFactor(c), Is.EqualTo(outlook.PriceFactor));
            Assert.That(CampfireService.CrimeHeatFactor(c), Is.EqualTo(outlook.CrimeHeatFactor));
            Assert.That(c.Floor.PlayerOf(BrotherId.Big).HealthFraction, Is.EqualTo(System.Math.Min(1f,
                c.Tuning.Player.FloorStartHealthFraction + outlook.StartHealthFraction)).Within(0.001f));
            Assert.That(outlook.HasGangTruce, Is.EqualTo(floorDone == 4 && answer == 0));
            if (outlook.HasGangTruce)
            {
                Assert.That(c.Floor.Gangs.CornerList, Is.Not.Empty.And.All.Matches<GangCorner>(corner => corner.Mood == GangMood.Friendly));
            }
        }

        [Test]
        public void ThresholdsOfTheCityWork()
        {
            CityEffectTuning effects = Tuning.Effects;
            LevelDef level = TestContent.Real.Levels["e05_v01"];
            FloorContext plain = Build(level, new CityMemory());
            FloorContext cheap = Build(level, new CityMemory { Festival = effects.CheapFromFestival });
            FloorContext dear = Build(level, new CityMemory { Festival = effects.CheapFromFestival, Fear = effects.DearFromFear });
            Assert.That(Prices.EventFactor(cheap), Is.EqualTo(Prices.EventFactor(plain) * effects.CheapFactor).Within(0.001f));
            Assert.That(Prices.EventFactor(dear), Is.EqualTo(Prices.EventFactor(plain) * effects.DearFactor).Within(0.001f));
            FloorContext gang = Build(level, new CityMemory { Gang = effects.StrongFromGang });
            Assert.That(HealthOf(plain, Faction.Gang), Is.Positive);
            Assert.That(HealthOf(gang, Faction.Gang), Is.EqualTo(HealthOf(plain, Faction.Gang) * effects.GangHealthFactor).Within(1f));
            Assert.That(HealthOf(gang, Faction.Corp), Is.EqualTo(HealthOf(plain, Faction.Corp)).Within(0.01f));
            FloorContext healed = Build(level, new CityMemory { Resistance = effects.HealFromResistance });
            Assert.That(healed.Floor.PlayerOf(BrotherId.Small).HealthFraction - plain.Floor.PlayerOf(BrotherId.Small).HealthFraction,
                Is.EqualTo(effects.HealFraction).Within(0.001f));
            Assert.That(HeatOfOneCrime(new CityMemory { Police = effects.WatchedFromPolice }),
                Is.EqualTo(HeatOfOneCrime(new CityMemory()) * effects.WatchedHeatFactor).Within(0.01f));
            Assert.That(HeatOfOneCrime(new CityMemory { Police = effects.UnknownToPolice }),
                Is.EqualTo(HeatOfOneCrime(new CityMemory()) * effects.UnknownHeatFactor).Within(0.01f));
        }

        [Test]
        public void TheCityTellsTheNewsAndThePriceReasonOnce()
        {
            GameSession session = AtRest(floorDone: 3);
            session.Execute(RunCommand.Decide(1, 1));
            session.Execute(RunCommand.FinishRest());
            var notices = new System.Collections.Generic.List<string>();
            for (int i = 0; i < 6 * Sim.TickRate; i++)
            {
                notices.AddRange(session.Step(default).Where(e => e.Kind == SimEventKind.Notice && e.Key.StartsWith("campfire."))
                    .Select(e => e.Key));
            }

            Assert.That(session.Floor.Season, Is.EqualTo(Season.Autumn));
            Assert.That(notices, Is.EqualTo(new[] { "campfire.power_second_news_mild", "campfire.power_second_price" }));
        }

        [Test]
        public void ACivilianSpeaksToTheBrothersOnce()
        {
            TestWorld world = RunWorlds.Room(floor: 2);
            world.Context.Run.City.DecisionList.Add(new CityDecision("outpost", 0, 2, isAgreed: true));
            RunWorlds.AddNpc(world, "civilian", world.Spot('1'));
            world.Step(20 * Sim.TickRate);
            Assert.That(world.Events.Count(e => e.Kind == SimEventKind.Bark && e.Key == "campfire.outpost_first_face"), Is.EqualTo(1));
        }

        [Test]
        public void EveryAnswerHasItsTexts()
        {
            foreach (CampfireQuestionDef question in Tuning.Questions)
            {
                foreach (string end in new[] { "", "_first", "_second", "_first_news", "_second_news", "_first_face", "_second_face" })
                {
                    Assert.That(TestContent.Real.Texts.Contains("campfire." + question.Id + end), Is.True, question.Id + end);
                }

                for (int i = 0; i < 2; i++)
                {
                    CampfireAnswerDef answer = question.Answers[i];
                    bool movesPrices = answer.ClosesShops || answer.Fear > 0 || answer.Gang > 0 || answer.Trust > 0 || answer.Festival > 0;
                    string key = "campfire." + question.Id + (i == 0 ? "_first" : "_second") + "_price";
                    Assert.That(TestContent.Real.Texts.Contains(key), Is.EqualTo(movesPrices), key);
                }
            }
        }

        [Test]
        public void TheFateAddsUpTheMemory()
        {
            var run = new RunState(1, new RunOptions())
            {
                City = new CityMemory { Trust = 2, Resistance = 1, Festival = 3, Fear = 7, Ruin = 5, Gang = 2, Police = 1,
                    BrotherTrust = 74 }
            };
            CityFate fate = CityFate.Of(run);
            Assert.That(fate.Rescue, Is.EqualTo(8));
            Assert.That(fate.Doom, Is.EqualTo(12));
            Assert.That(fate.Takeover, Is.EqualTo(5));
        }

        [Test]
        public void HolidayLevelToughensFightersAndBossesButNoCivilians()
        {
            LevelDef level = TestContent.Real.Levels["e10_v01"];
            FloorContext plain = Build(level, new CityMemory());
            FloorContext hard = Build(level, new CityMemory(), holiday: 2);
            float factor = 1f + 2f * TestContent.Real.Tuning.Run.HolidayHealthPerLevel;
            Npc boss = plain.Floor.Npcs.First(npc => npc.IsBoss);
            Assert.That(hard.Floor.Npcs.First(npc => npc.IsBoss).MaxHealth, Is.EqualTo(boss.MaxHealth * factor).Within(0.5f));
            Assert.That(HealthOf(hard, Faction.Corp), Is.EqualTo(HealthOf(plain, Faction.Corp) * factor).Within(1f));
            Assert.That(HealthOf(hard, Faction.Civil), Is.EqualTo(HealthOf(plain, Faction.Civil)).Within(0.01f));
        }

        [Test]
        public void HolidayLevelStaysForTheWholeRunAndIsLimited()
        {
            GameSession session = GameSession.StartRun(TestContent.Real, new RunSetup(3, "tank", "runner", holidayLevel: 99));
            Assert.That(session.Run.HolidayLevel, Is.EqualTo(TestContent.Real.Tuning.Run.HolidayMax));
            Assert.That(GameSession.Resume(TestContent.Real, session.CreateSave()).Run.HolidayLevel, Is.EqualTo(session.Run.HolidayLevel));
        }

        private static GameSession AtRest(int floorDone)
        {
            GameSession session = GameSession.StartRun(TestContent.Real, new RunSetup(11, "tank", "runner", startFloor: floorDone));
            Finish(session);
            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Rest));
            return session;
        }

        private static void Finish(GameSession session)
        {
            session.Floor.Outcome = FloorOutcome.Completed;
            session.Step(default);
        }

        private static float StartHealth(GameSession session, int floor)
        {
            return CityEffects.Of(Tuning, session.Run.City, floor).StartHealthFraction;
        }

        private static float HealthOf(FloorContext c, Faction faction)
        {
            return c.Floor.Npcs.Where(npc => npc.Faction == faction && !npc.IsBoss && npc.Enemy.CanBeElite).Sum(npc => npc.MaxHealth);
        }

        private static float HeatOfOneCrime(CityMemory city)
        {
            FloorContext c = Build(TestContent.Real.Levels["e05_v01"], city);
            Npc victim = c.Floor.Npcs.First(npc => npc.Faction == Faction.Civil);
            AlarmCrimes.Report(c, "kill", c.Floor.PlayerOf(BrotherId.Big).Id, victim.Id, victim.Pos);
            return c.Run.Wanted.Heat;
        }

        private static FloorContext Build(LevelDef level, CityMemory city, int holiday = 0)
        {
            var run = new RunState(1, new RunOptions())
            {
                Floor = level.Floor, Level = level.Id, Chips = 2, MaxChips = 2, City = city, HolidayLevel = holiday
            };
            foreach (BrotherId brother in new[] { BrotherId.Big, BrotherId.Small })
            {
                BrotherLoadout loadout = LoadoutService.CreateStart(TestContent.Real, brother, "runner");
                HealService.InitializeLoadout(loadout, 1f);
                run.SetLoadout(loadout);
            }

            return FloorBuilder.Build(TestContent.Real, new BlockLibrary(TestContent.Real), run,
                new System.Collections.Generic.List<SimEvent>());
        }
    }
}
