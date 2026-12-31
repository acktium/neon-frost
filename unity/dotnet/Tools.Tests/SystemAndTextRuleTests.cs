using System.Linq;
using NeonFrost.Tools.Check;
using NeonFrost.Tools.Rules;
using NUnit.Framework;

namespace NeonFrost.Tools.Tests
{
    /// <summary>Prüft die Liste der Systeme und die Suche nach deutschen Spieltexten im Code.</summary>
    public sealed class SystemAndTextRuleTests
    {
        private const string Folder = "Assets/NeonFrost/Core/Systems/";
        private const string Table = "| System | gebaut |\n|---|---|\n| Door, Weather | ja |\n";

        [TestCase(Table, "DoorSystem.Step(c);", 0)]
        [TestCase("| Weather | ja |\nDoor kommt später.", "DoorSystem.Step(c);", 1)]
        [TestCase(Table, "WeatherSystem.Step(c);", 1)]
        [TestCase("", "", 2)]
        public void EverySystemIsListedAndCalled(string list, string pipeline, int expected)
        {
            Finding[] findings = RuleProbe.Check(new SystemListRule(), (Folder + "DoorSystem.cs", "static class DoorSystem { }"),
                (Folder + "Pipeline.cs", pipeline), (SystemListRule.ListPath, list));
            Assert.AreEqual(expected, findings.Length);
        }

        [TestCase("string s = \"Tür öffnen\";", 1)]
        [TestCase("Show(\"Das ist die Rast\");", 1)]
        [TestCase("Show(\"Rast\", 3); // die Rast ist kurz", 0)]
        [TestCase("Show(\"notices.door_open\");", 0)]
        [TestCase("throw new InvalidOperationException(\"Die Tür gibt es nicht: \" + id);", 0)]
        [TestCase("x = r.Float(\"seconds\", 0f, 1f, \"Dauer der Öffnung\");", 0)]
        [TestCase("throw new Exception(\"die Tür\"); Show(\"die Tür\");", 1)]
        public void GermanTextBelongsIntoContent(string text, int expected)
        {
            Finding[] findings = RuleProbe.Check(new GameTextRule(), ("Assets/NeonFrost/Presentation/Hud/A.cs", text));
            Assert.AreEqual(expected, findings.Length);
            Assert.That(findings.All(finding => finding.IsWarning), Is.True);
            Assert.AreEqual(0, RuleProbe.Check(new GameTextRule(), ("dotnet/Tools/A.cs", text)).Length);
        }
    }
}
