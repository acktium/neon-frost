using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Content;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.World
{
    /// <summary>Prüft die Pflichtinhalte einer Karte und dass eine von Hand gebaute Karte ohne Angaben des Generators auskommt.</summary>
    public sealed class LevelContentCheckTests
    {
        private const string LevelId = "e01_v01";
        private const string LevelPath = "levels/" + LevelId + ".json";

        private static string Text()
        {
            return RealContent.InMemory().ReadText(LevelPath);
        }

        private static ContentLoadResult Load(string text)
        {
            return ContentLoader.Load(RealContent.InMemory().With(LevelPath, text));
        }

        private static IReadOnlyList<LevelProblem> Check(string text)
        {
            ContentLoadResult content = Load(text);
            Assert.That(content.Problems.Format(), Is.Empty);
            return LevelChecker.Check(content.Db, content.Db.Levels[LevelId]);
        }

        [Test]
        public void ALevelWithoutAShopIsReported()
        {
            // Raum und Haus bekommen eine andere Art; die Station bleibt, und alles bleibt erreichbar.
            string text = Regex.Replace(Text(), "\"kind\": \"shop\"(?=.*\"owner\")", "\"kind\": \"office\"");
            LevelProblem problem = Check(text).Single();
            Assert.That(problem.Thing, Does.StartWith("Laden: 0"));
            Assert.That(problem.Remedy, Is.Not.Empty);
        }

        [TestCase("xmas_tree", "Weihnachtsbaum: 0")]
        [TestCase("snowman", "Schneemänner: 0")]
        [TestCase("gift", "Geschenke: 0")]
        public void MissingWinterThingsAreReported(string kind, string expected)
        {
            string text = Regex.Replace(Text(), "\"kind\": \"" + kind + "\"(.*?)\"variant\": \\d+", "\"kind\": \"plant\"$1\"variant\": 0");
            Assert.That(Check(text).Select(problem => problem.Thing), Has.Some.StartsWith(expected));
        }

        [TestCase("lights", "Lichter: 0")]
        [TestCase("pickups", "Fundstücke: 0")]
        public void AnEmptyListIsAWarning(string field, string expected)
        {
            var list = new Regex("\"" + field + "\": \\[.*?\\n  \\]", RegexOptions.Singleline);
            string text = list.Replace(Text(), "\"" + field + "\": []", 1);
            LevelProblem warning = Check(text).Single(problem => problem.IsWarning);
            Assert.That(warning.Thing, Is.EqualTo(expected));
        }

        [Test]
        public void AnEnemyAtTheStartIsReportedButACivilianIsNot()
        {
            ContentLoadResult content = Load(Text());
            var level = content.Db.Levels[LevelId];
            var enemy = level.Spawns.First(spawn => spawn.Faction != Faction.Civil);
            var civilian = level.Spawns.First(spawn => spawn.Faction == Faction.Civil);
            Assert.That(Check(Moved(enemy.Id, level.BigStart)).Select(problem => problem.Title), Has.Some.Contains("zu nah am Start"));
            Assert.That(Check(Moved(civilian.Id, level.BigStart)).Select(problem => problem.Title), Has.None.Contains("zu nah am Start"));
        }

        private static string Moved(string id, Vec2 pos)
        {
            var place = new Regex("(\"id\": \"" + id + "\".*?\"xPx\": )[\\d.]+(,\\s*\"yPx\": )[\\d.]+", RegexOptions.Singleline);
            return place.Replace(Text(), "${1}" + (int)pos.X + "${2}" + (int)pos.Y, 1);
        }

        [Test]
        public void TheMeasureCountsWhatIsThere()
        {
            ContentLoadResult content = Load(Text());
            LevelMeasure measure = LevelChecker.Measure(content.Db, content.Db.Levels[LevelId]);
            Assert.That(measure.Rooms, Is.EqualTo(content.Db.Levels[LevelId].Rooms.Count));
            Assert.That(measure.Shops + measure.Homes + measure.Bars + measure.SecretRooms, Is.InRange(1, measure.Rooms));
            Assert.That(measure.WalkableTiles, Is.GreaterThan(0));
            Assert.That(measure.ElevatorDistanceTiles, Is.GreaterThan(0f));
        }

        [Test]
        public void AHandBuiltLevelNeedsNothingFromTheGenerator()
        {
            string text = Text();
            foreach (string field in new[]
            {
                "\"seed\": \\d+, ?", "\"checked\": true,\\s*", "\"check\": \\{.*?\\},\\s*", "\"repairs\": \\[.*?\\],\\s*",
                "\"movedSpawns\": \\d+, ?", "\"droppedSpawns\": \\d+,\\s*"
            })
            {
                string shorter = new Regex(field, RegexOptions.Singleline).Replace(text, "", 1);
                Assert.That(shorter.Length, Is.LessThan(text.Length), field);
                text = shorter;
            }

            Assert.That(Check(text), Is.Empty);
        }

        [Test]
        public void AnUnfinishedLevelStaysLocked()
        {
            string locked = Text().Replace("\"checked\": true", "\"checked\": false");
            Assert.That(Load(locked).Problems.Format(), Does.Contain("ungeprüfte Karte"));
        }
    }
}
