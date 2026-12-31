using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Content;
using NUnit.Framework;

namespace NeonFrost.Core.Tests
{
    /// <summary>Prüft, dass Beschreibungstexte ihre Zahlen nur aus Platzhaltern bekommen (W-19).</summary>
    public sealed class TextTemplateTests
    {
        private static readonly IReadOnlyDictionary<string, object> Values = new Dictionary<string, object>
        {
            ["damage"] = 12,
            ["reloadSeconds"] = 1.1f,
            ["rate"] = 6.666d,
            ["name"] = "Eisnadel"
        };

        private ProblemList problems;

        private string Fill(string template)
        {
            problems = new ProblemList();
            return TextTemplate.Fill(template, Values, "weapons/smg.json", 4, "description", problems);
        }

        [Test]
        public void FillsNumbersInGermanNotation()
        {
            string text = Fill("{name}: {damage} Schaden, {rate} je Sekunde, lädt in {reloadSeconds} s. {key:interact} hebt auf.");
            Assert.AreEqual("Eisnadel: 12 Schaden, 6,67 je Sekunde, lädt in 1,1 s. {key:interact} hebt auf.", text);
            Assert.That(problems.IsEmpty, Is.True, problems.Format());
        }

        [Test]
        public void NakedDigitIsReportedOncePerText()
        {
            Fill("Macht 12 Schaden und 3 Brand.");
            Assert.AreEqual("D8", problems.Single().Id);
            Assert.AreEqual(4, problems[0].Line);
        }

        [Test]
        public void UnknownPlaceholderGetsASuggestion()
        {
            Assert.AreEqual("{damge} Schaden", Fill("{damge} Schaden"));
            Assert.AreEqual("D9", problems.Single().Id);
            Assert.That(problems[0].Remedy, Does.Contain("{damage}"));
        }

        [TestCase("Offen {damage")]
        [TestCase("Zu viel }")]
        [TestCase("Leer {}")]
        [TestCase("Taste {key:}")]
        public void BrokenBracesAreReported(string template)
        {
            Fill(template);
            Assert.That(problems.Select(p => p.Id), Is.EqualTo(new[] { "D9" }));
        }

        [TestCase(0.1f, "0,1")]
        [TestCase(1234f, "1234")]
        [TestCase(-0.0001f, "0")]
        [TestCase(2.5f, "2,5")]
        public void GermanNumbers(float value, string expected)
        {
            Assert.AreEqual(expected, GermanNumber.Format(value));
        }
    }
}
