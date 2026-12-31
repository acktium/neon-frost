using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Content
{
    /// <summary>Prüft, dass jede Figur aus Content/enemies irgendwo vorkommt; sonst fehlt sie still.</summary>
    public sealed class EnemyUseTests
    {
        // Bewusst ohne Auftritt. Wer hier etwas einträgt, nennt den Grund.
        private static readonly IReadOnlyDictionary<string, string> Unused = new Dictionary<string, string>
        {
            { "maxtac", "käme erst ab vier Fahndungssternen; das Remake hat höchstens drei (ABWEICHUNGEN.md)" },
            { "terminator", "gehört zu maxtac, siehe dort" }
        };

        [Test]
        public void EveryFigureAppearsSomewhere()
        {
            ContentDb content = TestContent.Real;
            var seen = new HashSet<string>(content.Levels.All.SelectMany(level => level.Spawns).Select((LevelSpawn spawn) => spawn.Kind));
            foreach (string file in Directory.GetFiles(Path.Combine(RealContent.UnityRoot, "Content", "tuning"), "*.json"))
            {
                Add(seen, content, File.ReadAllText(file));
            }

            foreach (string file in Directory.GetFiles(Path.Combine(RealContent.UnityRoot, "Content", "bosses"), "*.json"))
            {
                Add(seen, content, File.ReadAllText(file));
            }

            // Wen die Polizei schickt, steht im Code der Streifen.
            string systems = Path.Combine(RealContent.UnityRoot, "Assets", "NeonFrost", "Core", "Systems");
            Add(seen, content, File.ReadAllText(Path.Combine(systems, "AlarmPatrol.cs")));

            string[] missing = content.Enemies.All.Select(enemy => enemy.Id).Where(id => !seen.Contains(id)).ToArray();
            Assert.That(missing, Is.EquivalentTo(Unused.Keys), "Fehlt eine Figur, braucht sie einen Auftritt; kommt eine wieder vor, "
                + "streiche sie aus der Liste.");
        }

        [Test]
        public void TheCityBringsItsOwnPeople()
        {
            CityTuning city = TestContent.Real.Tuning.City;
            Assert.That(new[] { city.Santa.Kind, city.Fire.Fireman, city.Medics.Medic },
                Is.EqualTo(new[] { "drunk_santa", "fireman", "sani" }));
        }

        // Tuning und Bosse nennen Figuren als Text in Anführungszeichen.
        private static void Add(HashSet<string> seen, ContentDb content, string json)
        {
            seen.UnionWith(content.Enemies.All.Select(enemy => enemy.Id).Where(id => json.Contains("\"" + id + "\"")));
        }
    }
}
