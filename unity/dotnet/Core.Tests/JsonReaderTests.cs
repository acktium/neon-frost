using NeonFrost.Core.Content;
using NUnit.Framework;

namespace NeonFrost.Core.Tests
{
    /// <summary>Prüft den JSON-Leser: Werte, Fundstellen und deutsche Fehlermeldungen.</summary>
    public sealed class JsonReaderTests
    {
        private static JsonValue Read(string text)
        {
            var problems = new ProblemList();
            JsonValue value = JsonReader.Read("test.json", text, problems);
            Assert.That(problems.IsEmpty, Is.True, problems.Format());
            return value;
        }

        private static ContentProblem ReadBroken(string text)
        {
            var problems = new ProblemList();
            Assert.That(JsonReader.Read("test.json", text, problems), Is.Null);
            Assert.That(problems.Count, Is.EqualTo(1));
            Assert.AreEqual("D1", problems[0].Id);
            return problems[0];
        }

        [Test]
        public void KnowsLineAndColumnOfEveryValue()
        {
            JsonValue root = Read("{\r\n  \"a\": 1,\r\n  \"list\": [\r\n    true,  \"x\"\r\n  ]\r\n}\r\n");
            JsonMember a = root.Find("a");
            Assert.AreEqual((2, 3), (a.Line, a.Column));
            Assert.AreEqual((2, 8), (a.Value.Line, a.Value.Column));
            JsonValue x = root.Find("list").Value.Items[1];
            Assert.AreEqual((4, 12), (x.Line, x.Column));
        }

        [Test]
        public void ReadsAllKinds()
        {
            JsonValue root = Read("\uFEFF{\"n\": -12.5e1, \"t\": \"\u00c4 \\\"q\\\" \\n \\u00df\","
                + "\"b\": false, \"z\": null, \"e\": {}, \"l\": []}");
            Assert.AreEqual(-125d, root.Find("n").Value.Number);
            Assert.AreEqual("Ä \"q\" \n ß", root.Find("t").Value.Text);
            Assert.That(root.Find("b").Value.Bool, Is.False);
            Assert.AreEqual(JsonKind.Null, root.Find("z").Value.Kind);
            Assert.AreEqual(0, root.Find("e").Value.Members.Count);
            Assert.AreEqual(0, root.Find("l").Value.Items.Count);
            Assert.That(root.Find("nope"), Is.Null);
        }

        [TestCase("", 1, "leer")]
        [TestCase("{\n \"a\": 1 // Hinweis\n}", 2, "Kommentare")]
        [TestCase("{\n \"a\": 1,\n}", 3, "Feldname")]
        [TestCase("[1, 2, ]", 1, "Komma zu viel")]
        [TestCase("{\n \"a\": 1\n \"b\": 2\n}", 3, "fehlt ein Komma")]
        [TestCase("{\n \"a\" 1\n}", 2, "Doppelpunkt")]
        [TestCase("{\n \"a\": \"offen\n}", 2, "nicht mit")]
        [TestCase("{\"a\": wahr}", 1, "ohne Anführungszeichen")]
        [TestCase("{\"a\": 05}", 1, "Null")]
        [TestCase("{\"a\": 0,5}", 1, "Feldname")]
        [TestCase("{\"a\": 1.}", 1, "Dezimalpunkt")]
        [TestCase("{\"a\": 1e999}", 1, "zu groß")]
        [TestCase("{\"a\": \"\\q\"}", 1, "Rückstrich")]
        [TestCase("{\"a\": \"\\u12\"}", 1, "Hexadezimal")]
        [TestCase("{\"a\": 1} x", 1, "Nach dem Ende")]
        [TestCase("{\"a\": ", 1, "endet zu früh")]
        [TestCase("[1", 1, "schließende Klammer")]
        public void ReportsSyntaxErrorsInGerman(string text, int line, string expected)
        {
            ContentProblem problem = ReadBroken(text);
            Assert.AreEqual(line, problem.Line);
            Assert.That(problem.Actual, Does.Contain(expected));
        }

        [Test]
        public void ReportsColumnOfTheError()
        {
            Assert.That(ReadBroken("{\n  \"a\": ?\n}").Actual, Does.Contain("Spalte 8"));
        }

        [Test]
        public void ReportsDuplicateFieldButKeepsReading()
        {
            var problems = new ProblemList();
            JsonValue root = JsonReader.Read("test.json", "{\"a\": 1,\n\"a\": 2, \"b\": 3}", problems);
            Assert.AreEqual(1, problems.Count);
            Assert.AreEqual("D10", problems[0].Id);
            Assert.AreEqual(2, problems[0].Line);
            Assert.AreEqual(2, root.Members.Count);
        }

        [Test]
        public void StopsAtAbsurdDepth()
        {
            Assert.That(ReadBroken(new string('[', 5000)).Actual, Does.Contain("tief"));
        }
    }
}
