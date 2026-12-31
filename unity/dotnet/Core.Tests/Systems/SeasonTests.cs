using System.Linq;
using System.Text.RegularExpressions;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Systems
{
    /// <summary>Prüft die Reise durchs Jahr: Jahreszeit je Ebene, eigene Wetterlagen ohne Schnee, "Immer Winter", Spielstand.</summary>
    [Parallelizable(ParallelScope.All)]
    public sealed class SeasonTests
    {
        private static readonly string[] WinterStates = { "schnee", "bewoelkt", "sonne", "klar", "regen", "sturm", "blizzard" };

        private const string WinterWords = "Schnee|schnei|Eis|Weihnacht|[Ff]rier|Glühwein|Bescherung|Stille Nacht|Advent|Wunschzettel";

        private static WeatherTuning Weather => TestContent.Real.Tuning.Weather;

        [TestCase(1, Season.Winter)]
        [TestCase(2, Season.Spring)]
        [TestCase(3, Season.Summer)]
        [TestCase(4, Season.Autumn)]
        [TestCase(5, Season.Spring)]
        [TestCase(6, Season.Summer)]
        [TestCase(7, Season.Autumn)]
        [TestCase(8, Season.Winter)]
        [TestCase(9, Season.Winter)]
        [TestCase(10, Season.Winter)]
        public void EveryFloorHasItsSeasonAndStartsWithItsWeather(int floor, Season season)
        {
            GameSession session = Start(floor, isAlwaysWinter: false);
            Assert.That(session.Floor.Season, Is.EqualTo(season));
            Assert.That(session.Floor.Weather.Current, Is.EqualTo(Weather.StartOf(season)));
        }

        [Test]
        public void AlwaysWinterIsWinterOnEveryFloor([Range(1, 10)] int floor)
        {
            GameSession session = Start(floor, isAlwaysWinter: true);
            Assert.That(session.Floor.Season, Is.EqualTo(Season.Winter));
            Assert.That(session.Floor.Weather.Current, Is.EqualTo(Weather.StartState));
        }

        [Test]
        public void WinterKeepsItsSevenStatesAndTheOthersNeverSnow()
        {
            Assert.That(Weather.StatesOf(Season.Winter), Is.EquivalentTo(WinterStates));
            foreach (Season season in new[] { Season.Spring, Season.Summer, Season.Autumn })
            {
                WeatherStateDef[] states = Weather.StatesOf(season).Select(id => Weather.States[id]).ToArray();
                Assert.That(states.Length, Is.GreaterThanOrEqualTo(5), season.ToString());
                Assert.That(states.Max(state => state.Snow), Is.Zero, season.ToString());
                Assert.That(states.Select(state => state.Id).Intersect(WinterStates), Is.Empty, season.ToString());
            }
        }

        [Test]
        public void EveryStateBelongsToASeason()
        {
            var used = new[] { Season.Winter, Season.Spring, Season.Summer, Season.Autumn }.SelectMany(Weather.StatesOf);
            Assert.That(Weather.States.Ids, Is.EquivalentTo(used));
        }

        [Test]
        public void EveryPromiseOfTheWeatherIsTrue()
        {
            foreach (WeatherStateDef state in Weather.States.All)
            {
                bool hasSun = state.Sun >= 0.5f;
                bool hasLightning = state.Storm >= Weather.IntenseStormFrom && state.Rain > state.Snow;
                Assert.That(state.Hint.Contains("billiger"), Is.EqualTo(hasSun), state.Id + ": Ladenpreis");
                Assert.That(state.Hint.Contains("Blitz"), Is.EqualTo(hasLightning), state.Id + ": Blitz");
                if (state.Hint.Contains("weniger weit"))
                {
                    Assert.That(state.SightGain, Is.LessThan(0f), state.Id + ": Sicht der Gegner");
                }
            }
        }

        [Test]
        public void TheChoiceIsPartOfTheSaveAndOldSavesStayInWinter([Values] bool isAlwaysWinter)
        {
            GameSession session = Start(3, isAlwaysWinter);
            SaveGame save = session.CreateSave();
            GameSession resumed = GameSession.Resume(TestContent.Real, save);
            Assert.That(resumed.Run.IsAlwaysWinter, Is.EqualTo(isAlwaysWinter));
            Assert.That(resumed.Floor.Season, Is.EqualTo(isAlwaysWinter ? Season.Winter : Season.Summer));

            string old = Regex.Replace(save.Text, "\"alwaysWinter\": (true|false),?", "");
            Assert.That(old, Does.Not.Contain("alwaysWinter"));
            Assert.That(SaveGame.TryRead(TestContent.Real, old, out SaveGame read, out ProblemList problems), Is.True, problems?.Format());
            Assert.That(GameSession.Resume(TestContent.Real, read).Floor.Season, Is.EqualTo(Season.Winter),
                "Ein Lauf von vor der Reise durchs Jahr geht weiter, wie er begann.");
        }

        [Test]
        public void MildTextsNeverMentionSnowOrChristmas()
        {
            foreach (string key in TestContent.Real.Texts.Keys.Where(key => key.EndsWith("_mild", System.StringComparison.Ordinal)))
            {
                Assert.That(TestContent.Real.Texts.Contains(key.Substring(0, key.Length - 5)),
                    key + ": Den Text ohne _mild gibt es nicht.");
                foreach (string line in TestContent.Real.Texts.All(key).Where(line => !line.Contains("kein Schnee")))
                {
                    Assert.That(line, Does.Not.Match(WinterWords), key);
                }
            }
        }

        [Test]
        public void JobsOutsideWinterNeverMentionSnowOrChristmas([Values(Season.Spring, Season.Summer, Season.Autumn)] Season season)
        {
            foreach (ObjectiveDef objective in TestContent.Real.Objectives.All)
            {
                foreach (string line in objective.TitlesOf(season).Concat(objective.DescriptionsOf(season)))
                {
                    Assert.That(line, Does.Not.Match(WinterWords), objective.Id);
                }

                Assert.That(objective.TitlesOf(season).Count, Is.EqualTo(objective.TitlesOf(Season.Winter).Count));
            }
        }

        [TestCase("menu.over_text")]
        [TestCase("menu.over_title")]
        [TestCase("stations.wine")]
        [TestCase("stations.tip_bar")]
        [TestCase("stations.donate_singers")]
        [TestCase("rooms.vault")]
        [TestCase("barks.hobo")]
        [TestCase("barks.barkeeper")]
        [TestCase("campfire.power_second_news")]
        [TestCase("dialogs.campfire_5")]
        public void WinterTextsHaveAMildVersion(string key)
        {
            Assert.That(TestContent.Real.Texts.Contains(key), Is.True, key);
            Assert.That(TestContent.Real.Texts.Contains(key + "_mild"), Is.True, key);
        }

        private static GameSession Start(int floor, bool isAlwaysWinter)
        {
            return GameSession.StartRun(TestContent.Real, new RunSetup(4, "tank", "runner", startFloor: floor,
                isAlwaysWinter: isAlwaysWinter));
        }
    }
}
