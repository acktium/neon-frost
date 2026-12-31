using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NeonFrost.Core.Content;
using NeonFrost.Tools.Authoring;
using NUnit.Framework;

namespace NeonFrost.Tools.Tests
{
    /// <summary>
    /// Spielt die Rezepte waffe, gegner, item, wert-aendern, level und karte-neu an einer Kopie der Inhalte nach und prüft die
    /// feste Form aller Rezepte.
    /// Scheitert ein Test hier, stimmt das Rezept nicht mehr mit den Werkzeugen überein.
    /// </summary>
    public sealed class RecipeTests : IDisposable
    {
        private const int MaxLines = 60;

        private static readonly IReadOnlyList<string> Sections = new[]
        {
            "## Wann", "## Dateien", "## Schritte", "## Prüfen", "## Ansehen", "## Häufige Fehler"
        };

        private readonly TempProject project = new TempProject();

        public void Dispose()
        {
            project.Dispose();
        }

        [Test]
        public void WeaponRecipeLeadsToAWeaponWithoutErrors()
        {
            RunCleanly("new weapon test_rifle");
            RunCleanly("new weapon test_club melee");
            Replace("weapons/test_rifle.json", "\"name\": \"[^\"]*\"", "\"name\": \"Testgewehr\"");
            Replace("classes/medic.json", "\"guns\": \\[[^\\]]*\\]", "\"guns\": [\"test_rifle\"]");
            string text = RunCleanly("explain weapon test_rifle");
            Assert.That(text, Does.Contain("Testgewehr").And.Contain("Schaden je Sekunde samt Nachladen"));
            Assert.That(text, Does.Contain("Content/classes/medic.json"));
        }

        [Test]
        public void EnemyRecipePutsTheEnemyOnAFloor()
        {
            RunCleanly("new enemy test_brute");
            RunCleanly("new enemy test_sniper shooter");
            Replace("floors/03.json", "\"enemyMix\": \\{", "\"enemyMix\": {\n    \"test_brute\": 10,");
            string level = Regex.Match(project.Read("floors/03.json"), "\"levels\": \\[\\s*\"([^\"]+)\"").Groups[1].Value;
            Replace("levels/" + level + ".json", "(\"kind\": )\"thug\"(?![^}]*\"role\")", "$1\"test_brute\"");
            string text = RunCleanly("explain enemy test_brute");
            Assert.That(text, Does.Contain("Content/floors/03.json").And.Contain("Content/levels/" + level + ".json"));
        }

        [Test]
        public void ItemRecipeAcceptsAnotherUse()
        {
            RunCleanly("new item test_soup");
            Replace("items/test_soup.json", "\"use\": \\{[^}]*\\}", "\"use\": { \"type\": \"add_shield\", \"shield\": "
                + "20, \"maxShield\": 40 }");
            (int code, string broken) = project.Run("explain item test_soup");
            Assert.AreEqual(1, code, "Der alte Platzhalter {use.health} muss auffallen, so wie es das Rezept ankündigt.");
            Assert.That(broken, Does.Contain("items/test_soup.json").And.Contain("use.health"));
            Replace("items/test_soup.json", "\"description\": \"[^\"]*\"", "\"description\": \"Gibt {use.shield} Schild.\"");
            Assert.That(RunCleanly("explain item test_soup"), Does.Contain("So steht es im Spiel: Gibt 20 Schild."));
        }

        [Test]
        public void ChangedValueShowsUpInTheCalculation()
        {
            RunCleanly("new weapon test_value");
            Replace("weapons/test_value.json", "\"damage\": [0-9.]+", "\"damage\": 11");
            string before = RunCleanly("explain weapon test_value");
            Replace("weapons/test_value.json", "\"damage\": 11", "\"damage\": 13");
            string after = RunCleanly("explain weapon test_value");
            Assert.That(after, Does.Contain("Schaden je Angriff: 13").And.Not.Contain("Schaden je Angriff: 11"));
            Assert.That(before, Does.Contain("Schaden je Angriff: 11"));
        }

        [Test]
        public void LevelRecipesLeadToAMapOnItsFloor()
        {
            RunCleanly("new level e02_v06 e02_v01");
            Assert.That(RunCleanly("levels e02_v06"), Does.Contain("1 geprüft, 0 Fehler"));
            RunCleanly("new level e02_v07");
            Assert.That(project.Read("floors/02.json"), Does.Contain("\"e02_v06\", \"e02_v07\"]"));
            (int code, string started) = project.Run("levels e02_v07");
            Assert.AreEqual(1, code, "Die kleine Vorlage ist ein Anfang; was fehlt, muss die Prüfung nennen.");
            Assert.That(started, Does.Contain("Pflichtinhalt").And.Not.Contain("laden nicht fehlerfrei"));
        }

        // Dass jede Vorlage fehlerfrei lädt, prüft schon TemplateTests in Core.Tests.
        [Test]
        public void EveryKindFindsItsTemplate()
        {
            foreach (ContentTemplate template in ContentKindList.All.SelectMany(kind => kind.Templates))
            {
                Assert.That(() => project.Read("_vorlagen/" + template.File + ".json"), Throws.Nothing);
            }
        }

        [Test]
        public void EveryRecipeHasTheSameShortForm()
        {
            string folder = Path.Combine(ToolContext.FindUnityRoot(AppContext.BaseDirectory), "rezepte");
            string[] files = Directory.GetFiles(folder, "*.md");
            Assert.That(files, Is.Not.Empty);
            foreach (string file in files)
            {
                string[] lines = File.ReadAllLines(file);
                string name = Path.GetFileName(file);
                Assert.That(lines.Length, Is.LessThanOrEqualTo(MaxLines), name + " ist zu lang; teile es in zwei Rezepte.");
                Assert.That(lines.Where(line => line.StartsWith("## ", StringComparison.Ordinal)), Is.EqualTo(Sections), name);
            }
        }

        [Test]
        public void EveryRecipeNamedByAToolExists()
        {
            string folder = Path.Combine(ToolContext.FindUnityRoot(AppContext.BaseDirectory), "rezepte");
            foreach (ContentKind kind in ContentKindList.All.Where(kind => kind.Recipe.Length > 0))
            {
                Assert.That(File.Exists(Path.Combine(folder, kind.Recipe + ".md")), Is.True, "rezepte/" + kind.Recipe + ".md fehlt.");
            }
        }

        private string RunCleanly(string command)
        {
            (int code, string output) = project.Run(command);
            Assert.AreEqual(0, code, command + "\n" + output);
            return output;
        }

        // Ersetzt nur den ersten Treffer, so wie es das Rezept verlangt.
        private void Replace(string contentPath, string pattern, string replacement)
        {
            string text = project.Read(contentPath);
            Assert.That(Regex.IsMatch(text, pattern), Is.True, "In Content/" + contentPath + " fehlt die Stelle, die das Rezept nennt.");
            project.Write(contentPath, new Regex(pattern).Replace(text, replacement, 1));
        }
    }
}
