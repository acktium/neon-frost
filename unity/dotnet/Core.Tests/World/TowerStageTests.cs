using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Content;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.World
{
    /// <summary>Prüft die Karten der Turm-Etagen: spielbar, zwei Wege zu jedem Ziel, wenige und langsam mehr Gegner.</summary>
    public sealed class TowerStageTests
    {
        private const string Lobby = "e10_lobby_v01";
        private const string LobbyPath = "levels/" + Lobby + ".json";

        // Von unten nach oben.
        private static readonly string[] Stages = { Lobby, "e10_security_v01", "e10_panorama_v01", "e10_core_v01" };

        [TestCaseSource(nameof(Stages))]
        public void AStageIsPlayable(string id)
        {
            ContentDb content = TestContent.Real;
            Assert.That(content.Levels[id].IsStage, Is.True);
            Assert.That(LevelChecker.Check(content, content.Levels[id]).Select(problem => problem.Thing), Is.Empty);
        }

        [TestCaseSource(nameof(Stages))]
        public void NoSingleSpotCutsOffAGoal(string id)
        {
            LevelDef level = TestContent.Real.Levels[id];
            HashSet<(int X, int Y)> free = FreeTiles(level);
            (int X, int Y) start = TileOf(level.BigStart);
            foreach (KeyValuePair<string, Vec2> goal in Goals(level))
            {
                (int X, int Y) spot = TileOf(goal.Value);
                Assert.That(Reaches(free, start, spot, blocked: (-1, -1)), Is.True, goal.Key);
                foreach ((int X, int Y) tile in free)
                {
                    if (!IsNextTo(tile, start) && !IsNextTo(tile, spot))
                    {
                        Assert.That(Reaches(free, start, spot, tile), Is.True, goal.Key + " hängt an Kachel " + tile);
                    }
                }
            }
        }

        [Test]
        public void EnemiesAreFewAndGrowInNumber()
        {
            int[] counts = Stages.Select(id => TestContent.Real.Levels[id].Spawns.Count(IsEnemy)).ToArray();
            Assert.That(counts, Is.Ordered.Ascending.And.Unique, string.Join(", ", counts));

            // Auch die vollste Etage bleibt unter der leersten Karte der Spitze.
            ContentDb content = TestContent.Real;
            int top = content.Levels.All.Where(level => level.Floor == 10 && !level.IsStage)
                .Min(level => level.Spawns.Count(IsEnemy));
            Assert.That(counts.Last(), Is.LessThanOrEqualTo(top));
        }

        [TestCaseSource(nameof(Stages))]
        public void NobodyFightsOnTheBalcony(string id)
        {
            LevelDef level = TestContent.Real.Levels[id];
            LevelZone balcony = level.Zones.Single(zone => zone.Kind == ZoneKind.Balcony);
            Assert.That(level.Spawns.Where(IsEnemy).Any(spawn => spawn.Position.Y < balcony.Position.Y + balcony.HeightPx), Is.False);
            Assert.That(level.RoofedTiles.Single().Y * level.TileSizePx, Is.EqualTo(balcony.Position.Y + balcony.HeightPx));
        }

        [TestCase("\"kind\": \"locker\"", "\"kind\": \"shelf\"", "Verstecke: 0")]
        [TestCase("\"kind\": \"balcony\"", "\"kind\": \"lobby\"", "Balkon: 0")]
        [TestCase("\"kind\": \"(streetlamp|neon_sign)\"(.*?)\"variant\": \\d",
            "\"kind\": \"plant\"$2\"variant\": 0", "schaltbare Lampen: 0")]
        public void AMissingPartOfAStageIsReported(string pattern, string replacement, string expected)
        {
            ContentLoadResult changed = LoadLobby(Regex.Replace(LobbyText(), pattern, replacement));
            Assert.That(changed.Problems.Format(), Is.Empty);
            Assert.That(LevelChecker.Check(changed.Db, changed.Db.Levels[Lobby]).Select(problem => problem.Thing),
                Has.Some.StartsWith(expected));
        }

        [Test]
        public void ABossOnAStageIsReported()
        {
            string text = new Regex("\"kind\": \"cop\"").Replace(LobbyText(), "\"kind\": \"nikolaus\", \"role\": \"boss\"", 1);
            Assert.That(LoadLobby(text).Problems.Format(), Does.Contain("Boss auf einer Turm-Etage"));
        }

        [Test]
        public void WithoutTheStageMarkTheLobbyIsNoStage()
        {
            string text = LobbyText().Replace("  \"stage\": \"lobby\",\n", "");
            Assert.That(LoadLobby(text).Problems.Format(), Does.Contain("Karte und Etage passen nicht zusammen"));
        }

        private static string LobbyText()
        {
            return RealContent.InMemory().ReadText(LobbyPath).Replace("\r\n", "\n");
        }

        private static ContentLoadResult LoadLobby(string text)
        {
            return ContentLoader.Load(RealContent.InMemory().With(LobbyPath, text));
        }

        private static bool IsEnemy(LevelSpawn spawn)
        {
            return spawn.Faction != Faction.Civil && spawn.Kind != "scientist";
        }

        private static IEnumerable<KeyValuePair<string, Vec2>> Goals(LevelDef level)
        {
            LevelObjective objective = level.Objectives.Single();
            foreach (string key in objective.Props)
            {
                yield return new KeyValuePair<string, Vec2>("Ziel " + key, level.Props.Single(prop => prop.Id == key).Position);
            }

            foreach (string key in objective.Spawns)
            {
                yield return new KeyValuePair<string, Vec2>("Ziel " + key, level.Spawns.Single(spawn => spawn.Id == key).Position);
            }

            LevelZone balcony = level.Zones.Single(zone => zone.Kind == ZoneKind.Balcony);
            yield return new KeyValuePair<string, Vec2>("Aufzug", level.Elevator.Position);
            yield return new KeyValuePair<string, Vec2>("Balkon",
                balcony.Position + new Vec2(balcony.WidthPx * 0.5f, balcony.HeightPx * 0.5f));
            yield return new KeyValuePair<string, Vec2>("Laden", level.Stations.Single(entry => entry.Kind == StationKind.Shop).Position);
        }

        // Kacheln, auf denen man steht, ohne etwas zu zerstören. Türen gelten als offen, jedes Möbel sperrt seine Kachel ganz.
        private static HashSet<(int X, int Y)> FreeTiles(LevelDef level)
        {
            ContentDb content = TestContent.Real;
            var map = new TileMap(level, content.Tuning.Tiles.Kinds);
            var free = new HashSet<(int X, int Y)>();
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    string kind = map.At(x, y).Id;
                    if (!map.IsSolid(x, y) || kind == TileKeys.Door || kind == TileKeys.LockedDoor)
                    {
                        free.Add((x, y));
                    }
                }
            }

            foreach (LevelProp prop in level.Props)
            {
                PropBodyDef body = content.Props[prop.Kind].Body;
                if (body != null)
                {
                    int y = map.ToTile(prop.Position.Y);
                    free.Remove((map.ToTile(prop.Position.X + body.XPx), y));
                    free.Remove((map.ToTile(prop.Position.X + body.XPx + body.WidthPx - 1f), y));
                }
            }

            return free;
        }

        private static bool Reaches(HashSet<(int X, int Y)> free, (int X, int Y) start, (int X, int Y) goal, (int X, int Y) blocked)
        {
            var seen = new HashSet<(int X, int Y)> { start };
            var open = new Queue<(int X, int Y)>(seen);
            while (open.Count > 0)
            {
                (int X, int Y) at = open.Dequeue();
                if (IsNextTo(at, goal))
                {
                    return true;
                }

                foreach ((int X, int Y) next in new[] { (at.X + 1, at.Y), (at.X - 1, at.Y), (at.X, at.Y + 1), (at.X, at.Y - 1) })
                {
                    if (next != blocked && free.Contains(next) && seen.Add(next))
                    {
                        open.Enqueue(next);
                    }
                }
            }

            return false;
        }

        private static bool IsNextTo((int X, int Y) a, (int X, int Y) b)
        {
            return System.Math.Abs(a.X - b.X) <= 1 && System.Math.Abs(a.Y - b.Y) <= 1;
        }

        private static (int X, int Y) TileOf(Vec2 pos)
        {
            return ((int)(pos.X / Sim.TilePx), (int)(pos.Y / Sim.TilePx));
        }
    }
}
