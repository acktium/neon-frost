using System.IO;
using System.Linq;
using NeonFrost.Core.Content;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Content
{
    /// <summary>Prüft, dass jede Vorlage aus Content/_vorlagen, an ihren Platz kopiert, ohne Fehler lädt.</summary>
    public sealed class TemplateTests
    {
        private const string Folder = "_vorlagen";

        // Ebenen und Karten hängen aneinander; ihre Vorlagen ersetzen deshalb eine vorhandene Datei.
        [TestCase("weapons_gun", "weapons/neu.json")]
        [TestCase("weapons_melee", "weapons/neu.json")]
        [TestCase("enemies_brawler", "enemies/neu.json")]
        [TestCase("enemies_shooter", "enemies/neu.json")]
        [TestCase("bosses", "bosses/neu.json")]
        [TestCase("classes", "classes/neu.json")]
        [TestCase("mods", "mods/neu.json")]
        [TestCase("affixes", "affixes/neu.json")]
        [TestCase("items", "items/neu.json")]
        [TestCase("props", "props/neu.json")]
        [TestCase("objectives", "objectives/neu.json")]
        [TestCase("options", "options/neu.json")]
        [TestCase("texts", "texts/neu.json")]
        [TestCase("floors", "floors/01.json")]
        [TestCase("levels", "levels/e01_v01.json")]
        public void TemplateLoads(string template, string target)
        {
            MemoryContentSource source = RealContent.InMemory();
            source.With(target, source.ReadText(Folder + "/" + template + ".json"));
            Assert.That(ContentLoader.Load(source).Problems.Format(), Is.Empty);
        }

        [Test]
        public void EveryTemplateIsTested()
        {
            string[] tested = GetType().GetMethod(nameof(TemplateLoads)).GetCustomAttributes(typeof(TestCaseAttribute), false)
                .Cast<TestCaseAttribute>().Select(test => (string)test.Arguments[0]).ToArray();
            string[] files = Directory.GetFiles(Path.Combine(RealContent.ContentFolder, Folder)).Select(Path.GetFileNameWithoutExtension)
                .ToArray();
            Assert.That(tested, Is.EquivalentTo(files));
        }
    }
}
