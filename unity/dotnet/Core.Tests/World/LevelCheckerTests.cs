using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Tests.Content;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.World
{
    /// <summary>Prüft den Kartenprüfer: Jede ausgelieferte Karte besteht, und jede Art von Mangel fällt mit Ort auf.</summary>
    public sealed class LevelCheckerTests
    {
        private const string LevelId = "e01_v01";
        private const string LevelPath = "levels/" + LevelId + ".json";

        private static string LevelText()
        {
            return RealContent.InMemory().ReadText(LevelPath);
        }

        private static IReadOnlyList<LevelProblem> CheckChanged(string text)
        {
            ContentLoadResult content = ContentLoader.Load(RealContent.InMemory().With(LevelPath, text));
            Assert.That(content.Problems.Format(), Is.Empty);
            return LevelChecker.Check(content.Db, content.Db.Levels[LevelId]);
        }

        /// <summary>Mauert die acht Kacheln um eine Stelle zu; die Kachel selbst bleibt, wie sie ist.</summary>
        private static string WallIn(string text, int tileX, int tileY)
        {
            string[] lines = text.Split('\n');
            int first = System.Array.FindIndex(lines, line => line.Contains("\"tiles\"")) + 1;
            char wall = Regex.Match(text, "\"(.)\": \"wall\"").Groups[1].Value[0];
            for (int y = tileY - 1; y <= tileY + 1; y++)
            {
                char[] row = lines[first + y].ToCharArray();
                int start = System.Array.IndexOf(row, '"') + 1;
                for (int x = tileX - 1; x <= tileX + 1; x++)
                {
                    if (x != tileX || y != tileY)
                    {
                        row[start + x] = wall;
                    }
                }

                lines[first + y] = new string(row);
            }

            return string.Join("\n", lines);
        }

        private static LevelDef Level()
        {
            return TestContent.Real.Levels[LevelId];
        }

        [Test]
        public void EveryLevelIsPlayable()
        {
            ContentDb content = TestContent.Real;
            IEnumerable<string> problems = content.Levels.All.AsParallel().AsOrdered()
                .SelectMany(level => LevelChecker.Check(content, level)).Select(problem => problem.ToString());
            Assert.That(string.Join("\n", problems), Is.Empty);
        }

        [Test]
        public void AWalledInElevatorIsNamedWithItsPlace()
        {
            LevelDef level = Level();
            int x = (int)(level.Elevator.Position.X / level.TileSizePx);
            int y = (int)(level.Elevator.Position.Y / level.TileSizePx);
            IReadOnlyList<LevelProblem> problems = CheckChanged(WallIn(LevelText(), x, y));
            LevelProblem elevator = problems.First(problem => problem.Thing.StartsWith("Aufzug"));
            Assert.That(elevator.TileX, Is.EqualTo(x));
            Assert.That(elevator.TileY, Is.EqualTo(y));
            Assert.That(elevator.Remedy, Is.Not.Empty);
        }

        [Test]
        public void AWalledInStartIsReported()
        {
            LevelDef level = Level();
            string text = WallIn(LevelText(), (int)(level.BigStart.X / level.TileSizePx), (int)(level.BigStart.Y / level.TileSizePx));
            Assert.That(CheckChanged(text), Is.Not.Empty);
        }

        [Test]
        public void AFigureInAWallIsStuck()
        {
            string text = LevelText();
            var pattern = new Regex("(\"id\": \"n1\", \"kind\": \"\\w+\", \"xPx\": )[\\d.]+(, \"yPx\": )[\\d.]+");
            Assert.That(pattern.IsMatch(text), Is.True);
            IReadOnlyList<LevelProblem> problems = CheckChanged(pattern.Replace(text, "${1}24${2}24"));
            Assert.That(problems.Any(problem => problem.Title == "Eine Figur steckt fest" && problem.Thing.Contains("(n1)")), Is.True);
        }

        [Test]
        public void ADoorMustMatchItsTile()
        {
            LevelDef level = Level();
            LevelDoor door = level.Doors[0];
            string[] lines = LevelText().Split('\n');
            int row = System.Array.FindIndex(lines, line => line.Contains("\"tiles\"")) + 1 + door.TileY;
            int start = lines[row].IndexOf('"') + 1;
            char floor = Regex.Match(LevelText(), "\"(.)\": \"floor_\\w+\"").Groups[1].Value[0];
            lines[row] = lines[row].Remove(start + door.TileX, 1).Insert(start + door.TileX, floor.ToString());
            LevelProblem problem = CheckChanged(string.Join("\n", lines)).First();
            Assert.That(problem.Title, Is.EqualTo("Tür und Kachel passen nicht zusammen"));
            Assert.That((problem.TileX, problem.TileY), Is.EqualTo((door.TileX, door.TileY)));
        }

        [Test]
        public void ATargetWithoutANameIsReported()
        {
            ContentDb content = TestContent.Real;
            LevelDef level = content.Levels.All.First(candidate => candidate.Objectives.Any(entry => entry.TargetName.Length > 0));
            string path = "levels/" + level.Id + ".json";
            string text = System.IO.File.ReadAllText(System.IO.Path.Combine(RealContent.ContentFolder, path));
            MemoryContentSource source = RealContent.InMemory().With("levels/e01_v01.json", LevelText());
            source.With(path, Regex.Replace(text, "\"target\": \"[^\"]*\", ", ""));
            ContentLoadResult changed = ContentLoader.Load(source);
            LevelDef nameless = changed.Db.Levels[level.Id];
            Assert.That(LevelChecker.Check(changed.Db, nameless).Select(problem => problem.Title),
                Does.Contain("Der Zielperson fehlt ein Name"));
        }

        [Test]
        public void AnUnknownDistrictIsReported()
        {
            IReadOnlyList<LevelProblem> problems = CheckChanged(Regex.Replace(LevelText(), "\"theme\": \"\\w+\"", "\"theme\": \"mond\""));
            Assert.That(problems.Single().Title, Is.EqualTo("Das Viertel gibt es nicht"));
        }
    }
}
