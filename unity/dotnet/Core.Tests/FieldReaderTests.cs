using System;
using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Content;
using NUnit.Framework;

namespace NeonFrost.Core.Tests
{
    /// <summary>Prüft Grenzen, Pflichtfelder, Vorschläge und das Sammeln aller Fehler beim Lesen von Inhalten.</summary>
    public sealed class FieldReaderTests
    {
        private enum FireMode
        {
            Auto,
            SemiAuto
        }

        private ContentReadContext context;

        private FieldReader Open(string json, string path = "weapons/smg.json")
        {
            context = new ContentReadContext();
            FieldReader reader = ContentFile.Open(new MemoryContentSource().With(path, json), path, "weapons", context);
            Assert.That(reader, Is.Not.Null, context.Problems.Format());
            return reader;
        }

        private string[] Ids()
        {
            return context.Problems.Select(problem => problem.Id).ToArray();
        }

        [Test]
        public void FormatsTheMessageExactlyAsTheArchitectureDemands()
        {
            FieldReader reader = Open("{\n\n\n\n\n\n\n  \"reloadSeconds\": 12\n}");
            reader.Float("reloadSeconds", 0.1f, 6f, "Nachladezeit", "Die Waffe wäre im Kampf unbrauchbar.");
            const string expected = "FEHLER D3 - Wert außerhalb der Grenzen\n"
                + "  Wo:      Content/weapons/smg.json, Zeile 8, Feld reloadSeconds\n"
                + "  Ist:     12      Erlaubt: 0,1 bis 6 (Nachladezeit in Sekunden)\n"
                + "  Folge:   Die Waffe wäre im Kampf unbrauchbar.\n"
                + "  Tu das:  Setze einen Wert zwischen 0,1 und 6.\n"
                + "  Sag deinem Agenten: \"Behebe D3 bei smg.\"";
            Assert.AreEqual(expected, context.Problems.Format());
        }

        [Test]
        public void ReadsEveryKindWithoutProblems()
        {
            FieldReader reader = Open("{\"f\": 0.5, \"i\": 3, \"b\": true, \"t\": \"Text\", \"e\": \"semiAuto\", \"k\": \"shot\","
                + "\"fl\": [1, 2.5], \"tl\": [\"a\"], \"o\": {\"x\": 1}, \"ol\": [{\"y\": 2}, {\"y\": 3}]}");
            Assert.AreEqual(0.5f, reader.Float("f", 0f, 1f, "f"));
            Assert.AreEqual(3, reader.Int("i", 0, 5, "i"));
            Assert.That(reader.Bool("b", "b"), Is.True);
            Assert.AreEqual("Text", reader.Text("t", "t"));
            Assert.AreEqual(FireMode.SemiAuto, reader.Enum<FireMode>("e", "e"));
            Assert.AreEqual("shot", reader.Key("k", "sounds", "k"));
            Assert.That(reader.FloatList("fl", 0f, 5f, 1, 3, "fl"), Is.EqualTo(new[] { 1f, 2.5f }));
            Assert.That(reader.TextList("tl", 1, 1, "tl"), Is.EqualTo(new[] { "a" }));
            Assert.AreEqual(1, reader.Object("o", "o").Int("x", 0, 9, "x"));
            int[] nested = reader.ObjectList("ol", 1, 3, "ol").Select(child => child.Int("y", 0, 9, "y")).ToArray();
            Assert.That(nested, Is.EqualTo(new[] { 2, 3 }));
            reader.Finish();
            Assert.That(context.Problems.IsEmpty, Is.True, context.Problems.Format());
        }

        [TestCase("0.1", true)]
        [TestCase("6", true)]
        [TestCase("0.0999", false)]
        [TestCase("6.001", false)]
        public void LimitsIncludeBothEnds(string number, bool allowed)
        {
            Open("{\"x\": " + number + "}").Float("x", 0.1f, 6f, "x");
            Assert.AreEqual(allowed, context.Problems.IsEmpty);
        }

        [Test]
        public void CollectsAllProblemsInsteadOfStoppingAtTheFirst()
        {
            FieldReader reader = Open("{\"damage\": \"viel\", \"pellets\": 2.5, \"mode\": \"semiauto\","
                + "\"list\": [1, 99, \"x\"], \"extra\": 1}");
            reader.Float("damage", 0f, 100f, "Schaden");
            reader.Int("pellets", 1, 12, "Kugeln");
            reader.Enum<FireMode>("mode", "Feuerart");
            reader.FloatList("list", 0f, 10f, 1, 2, "Liste");
            reader.Float("missing", 0f, 1f, "Fehlt");
            reader.Finish();
            Assert.That(Ids(), Is.EqualTo(new[] { "D5", "D5", "D6", "D3", "D5", "D3", "D4", "D2" }));
            Assert.That(context.Problems[2].Remedy, Does.Contain("semiAuto"));
            Assert.AreEqual("list[1]", context.Problems[5].Field);
        }

        [Test]
        public void UnknownFieldGetsASuggestion()
        {
            FieldReader reader = Open("{\n\"reloadSecond\": 2,\n\"zzz\": 1}");
            reader.FloatOr("reloadSeconds", 0.1f, 6f, 1f, "Nachladezeit");
            reader.Finish();
            Assert.That(Ids(), Is.EqualTo(new[] { "D2", "D2" }));
            Assert.That(context.Problems[0].Remedy, Does.StartWith("Meintest du \"reloadSeconds\"?"));
            Assert.AreEqual(2, context.Problems[0].Line);
            Assert.That(context.Problems[1].Remedy, Does.Not.Contain("Meintest du"));
        }

        [Test]
        public void SuggestionSkipsFieldsThatAreAlreadyPresent()
        {
            FieldReader reader = Open("{\"damage\": 2, \"damagee\": 3}");
            reader.Float("damage", 0f, 9f, "Schaden");
            reader.Finish();
            Assert.That(context.Problems[0].Remedy, Does.Not.Contain("Meintest du"));
        }

        [Test]
        public void FinishAlsoClosesNestedObjects()
        {
            FieldReader reader = Open("{\"onHit\": [{\"type\": \"stun\", \"secnds\": 1}]}");
            FieldReader effect = reader.ObjectListOrEmpty("onHit", 4, "Trefferwirkungen")[0];
            effect.Text("type", "Art");
            effect.FloatOr("seconds", 0f, 3f, 0f, "Dauer");
            reader.Finish();
            Assert.AreEqual("onHit[0].secnds", context.Problems.Single().Field);
            Assert.That(context.Problems[0].Remedy, Does.Contain("\"seconds\""));
        }

        [Test]
        public void OptionalFieldsReturnTheirExplicitFallback()
        {
            FieldReader reader = Open("{}");
            Assert.AreEqual(2f, reader.FloatOr("a", 0f, 5f, 2f, "a"));
            Assert.AreEqual(3, reader.IntOr("b", 0, 5, 3, "b"));
            Assert.That(reader.BoolOr("c", true, "c"), Is.True);
            Assert.AreEqual("x", reader.TextOr("d", "x", "d"));
            Assert.AreEqual(FireMode.SemiAuto, reader.EnumOr("e", FireMode.SemiAuto, "e"));
            Assert.That(reader.FloatListOr("f", 0f, 1f, 0, 2, new[] { 0.5f }, "f"), Is.EqualTo(new[] { 0.5f }));
            Assert.That(reader.ObjectOrNull("g", "g"), Is.Null);
            Assert.That(reader.ObjectListOrEmpty("h", 3, "h"), Is.Empty);
            Assert.AreEqual("", reader.KeyOr("i", "sounds", "", "i"));
            reader.Finish();
            Assert.That(context.Problems.IsEmpty, Is.True, context.Problems.Format());
            Assert.That(context.References.Items, Is.Empty);
        }

        [Test]
        public void MissingObjectIsReportedOnce()
        {
            FieldReader spread = Open("{}").Object("spread", "Streuung");
            spread.Float("degrees", 0f, 90f, "Winkel");
            spread.Object("inner", "Innen").Text("name", "Name");
            Assert.That(Ids(), Is.EqualTo(new[] { "D4" }));
        }

        [Test]
        public void EmptyTextIsAProblem()
        {
            Open("{\"t\": \"  \"}").Text("t", "Name");
            Assert.That(Ids(), Is.EqualTo(new[] { "D5" }));
        }

        [Test]
        public void ReadingAfterFinishIsAProgrammingError()
        {
            FieldReader reader = Open("{}");
            reader.Finish();
            Assert.That(() => reader.BoolOr("a", false, "a"), Throws.InvalidOperationException);
        }

        [Test]
        public void CatalogListsEachFieldOnceWithUnitAndSection()
        {
            FieldReader reader = Open("{\"onHit\": [{\"seconds\": 1}, {\"seconds\": 2}]}");
            reader.FloatOr("reloadSeconds", 0.1f, 6f, 1.5f, "Nachladezeit");
            foreach (FieldReader effect in reader.ObjectList("onHit", 0, 4, "Trefferwirkungen"))
            {
                effect.Float("seconds", 0f, 3f, "Dauer");
                effect.SwitchCatalogKind("Trefferwirkung stun");
                effect.IntOr("stacks", 1, 5, 1, "Stapel");
            }

            string[] lines = context.Catalog.Fields.Select(f => f.ContentKind + "/" + f.Name + "/" + f.Range + "/" + f.Fallback).ToArray();
            Assert.That(lines, Is.EqualTo(new[]
            {
                "weapons/reloadSeconds/0,1 bis 6/1,5",
                "weapons/onHit/0 bis 4 Objekte/",
                "weapons/onHit[].seconds/0 bis 3/",
                "Trefferwirkung stun/stacks/1 bis 5/1"
            }));
            Assert.AreEqual("Nachladezeit in Sekunden", context.Catalog.Fields[0].Description);
        }

        [Test]
        public void BrokenReferencesAreFoundAfterLoading()
        {
            FieldReader reader = Open("{\"shotSound\": \"pistle\",\n\"drops\": [\"smg\", \"nichts_da\"]}");
            reader.Key("shotSound", "sounds", "Schussklang");
            reader.KeyList("drops", "weapons", 0, 5, "Beute");
            var known = new Dictionary<string, IReadOnlyCollection<string>>
            {
                ["sounds"] = new[] { "pistol", "blast" },
                ["weapons"] = new[] { "smg" }
            };
            context.References.Check(kind => known[kind], context.Problems);
            Assert.That(Ids(), Is.EqualTo(new[] { "D7", "D7" }));
            Assert.That(context.Problems[0].Remedy, Does.Contain("\"pistol\""));
            Assert.AreEqual("drops[1]", context.Problems[1].Field);
            Assert.That(() => context.References.Check(kind => null, context.Problems), Throws.InvalidOperationException);
        }

        [Test]
        public void UnreadableOrWrongFilesBecomeProblems()
        {
            var fresh = new ContentReadContext();
            MemoryContentSource source = new MemoryContentSource().With("a.json", "[1]").With("b.json", "{");
            Assert.That(ContentFile.Open(source, "a.json", "x", fresh), Is.Null);
            Assert.That(ContentFile.Open(source, "b.json", "x", fresh), Is.Null);
            Assert.That(ContentFile.Open(source, "c.json", "x", fresh), Is.Null);
            Assert.That(fresh.Problems.Select(p => p.Id), Is.EqualTo(new[] { "D5", "D1", "D11" }));
        }

        [TestCase("reload", "reload", 0)]
        [TestCase("reload", "relaod", 1)]
        [TestCase("abc", "", 3)]
        [TestCase("kitten", "sitting", 3)]
        public void EditDistance(string a, string b, int expected)
        {
            Assert.AreEqual(expected, Suggestion.Distance(a, b));
        }
    }
}
