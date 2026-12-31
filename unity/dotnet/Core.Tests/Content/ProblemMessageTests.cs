using System;
using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Content;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Content
{
    /// <summary>Beschädigt je Fehlerart eine echte Datei und prüft die deutsche Meldung samt Ort, Grenze und Rat.</summary>
    public sealed class ProblemMessageTests
    {
        private const string Smg = "weapons/smg.json";

        private static ContentProblem Single(IContentSource source)
        {
            ContentLoadResult result = ContentLoader.Load(source);
            Assert.That(result.Db, Is.Null);
            Assert.That(result.Problems.Count, Is.EqualTo(1), result.Problems.Format());
            return result.Problems.Single();
        }

        private static void AssertMessage(ContentProblem problem, string id, params string[] parts)
        {
            Assert.That(problem.Id, Is.EqualTo(id), problem.Format());
            foreach (string part in parts)
            {
                Assert.That(problem.Format(), Does.Contain(part));
            }
        }

        [Test]
        public void UndamagedCopyLoads()
        {
            ContentLoadResult result = ContentLoader.Load(RealContent.InMemory());
            Assert.That(result.Problems.Format(), Is.Empty);
            Assert.That(result.IsLoaded, Is.True);
        }

        [Test]
        public void D1BadJson()
        {
            ContentProblem problem = Single(RealContent.Damaged(Smg, "\"kind\": \"gun\",", "\"kind\": \"gun\""));
            AssertMessage(problem, "D1", "Datei ist kein gültiges JSON", "Content/" + Smg + ", Zeile 5", "Spalte");
        }

        [Test]
        public void D2UnknownField()
        {
            ContentProblem problem = Single(RealContent.Damaged(Smg, "\"kind\": \"gun\",",
                "\"kind\": \"gun\", \"feelsHevy\": true,"));
            AssertMessage(problem, "D2", "unbekanntes Feld", "Feld feelsHevy", "Meintest du \"feelsHeavy\"?");
        }

        [Test]
        public void D3OutOfRange()
        {
            ContentProblem problem = Single(RealContent.WithField(Smg, "reloadSeconds", "12"));
            AssertMessage(problem, "D3", "Wert außerhalb der Grenzen", "Feld reloadSeconds", "Ist:     12", "0,1 bis 6 (Nachladezeit",
                "Setze einen Wert zwischen 0,1 und 6.", "Sag deinem Agenten: \"Behebe D3 bei smg.\"");
        }

        [Test]
        public void D4MissingField()
        {
            ContentProblem problem = Single(RealContent.Damaged(Smg, "  \"kind\": \"gun\",\n", ""));
            AssertMessage(problem, "D4", "Pflichtfeld fehlt", "Feld kind", "Ergänze das Feld \"kind\".");
        }

        [Test]
        public void D5WrongType()
        {
            ContentProblem problem = Single(RealContent.WithField(Smg, "damage", "\"acht\""));
            AssertMessage(problem, "D5", "falsche Art von Wert", "Feld damage", "Schreibe hier");
        }

        [Test]
        public void D6UnknownValue()
        {
            ContentProblem problem = Single(RealContent.Damaged(Smg, "\"kinetic\"", "\"kinetik\""));
            AssertMessage(problem, "D6", "unbekannter Wert", "Feld damageType", "Meintest du \"kinetic\"?");
        }

        [Test]
        public void D6UnknownBlockType()
        {
            ContentProblem problem = Single(RealContent.Damaged(Smg, "\"projectile\"", "\"projektil\""));
            AssertMessage(problem, "D6", "unbekannter Wert", "Feld behavior.type", "Meintest du \"projectile\"?");
        }

        [TestCase("sound", "\"shoot_smg\"", "\"shoot_smk\"", "Meintest du \"shoot_smg\"?")]
        [TestCase("icon", "\"icons/smg\"", "\"icons/smk\"", "Kennung aus sprites")]
        public void D7MissingReference(string field, string original, string replacement, string advice)
        {
            ContentProblem problem = Single(RealContent.Damaged(Smg, original, replacement));
            AssertMessage(problem, "D7", "Verweis zeigt ins Leere", "Feld " + field, advice);
        }

        [TestCase("enemies/gunner.json", "\"weapon\": \"pistol\"", "\"weapon\": \"pistole\"", "attack.weapon")]
        [TestCase("enemies/gunner.json", "\"barks.gang\"", "\"barks.gangg\"", "barks")]
        [TestCase("levels/e01_v01.json", "\"kind\": \"thug\"", "\"kind\": \"thugg\"", "spawns[")]
        [TestCase("levels/e01_v01.json", "\"kind\": \"crate\"", "\"kind\": \"cratte\"", "props[")]
        public void D7CoversEveryKindOfReference(string path, string original, string replacement, string field)
        {
            ContentLoadResult result = ContentLoader.Load(RealContent.Damaged(path, original, replacement));
            Assert.That(result.IsLoaded, Is.False);
            Assert.That(result.Problems.Any(p => p.Id == "D7" && p.File == path && p.Field.StartsWith(field, StringComparison.Ordinal)),
                Is.True, result.Problems.Format());
        }

        [Test]
        public void D8NakedDigit()
        {
            ContentProblem problem = Single(RealContent.WithField(Smg, "description", "\"Spuckt 10 Kugeln.\""));
            AssertMessage(problem, "D8", "nackte Ziffer im Beschreibungstext", "Feld description", "Ersetze die Zahl");
        }

        [Test]
        public void D9BadPlaceholder()
        {
            ContentProblem problem = Single(RealContent.WithField(Smg, "description", "\"Macht {damgae} Schaden.\""));
            AssertMessage(problem, "D9", "Platzhalter lässt sich nicht füllen", "Feld description", "Meintest du {damage}?");
        }

        [Test]
        public void D10DuplicateField()
        {
            ContentProblem problem = Single(RealContent.Damaged(Smg, "\"kind\": \"gun\",",
                "\"kind\": \"gun\",\n  \"kind\": \"melee\","));
            AssertMessage(problem, "D10", "Feld steht doppelt", "Feld kind", "Lösche einen der beiden Einträge.");
        }

        [Test]
        public void D11UnreadableFile()
        {
            ContentProblem problem = Single(new LockedFileSource(RealContent.InMemory(), Smg));
            AssertMessage(problem, "D11", "Datei lässt sich nicht lesen", "Content/" + Smg, "gesperrt");
        }

        [Test]
        public void D12CalmLimitForEnemyBullets()
        {
            ContentProblem problem = Single(RealContent.WithField("enemies/gunner.json", "projectileSpeedPxPerSecond", "400"));
            AssertMessage(problem, "D12", "Gegnerkugel zu schnell", "Feld attack.shot.projectileSpeedPxPerSecond", "Ist:     400",
                "höchstens 285", "calm.maxProjectileSpeedPxPerSecond", "W-10");
        }

        [Test]
        public void D12CalmLimitComesFromTheTuningFile()
        {
            ContentLoadResult result = ContentLoader.Load(
                RealContent.WithField("tuning/calm.json", "maxProjectileSpeedPxPerSecond", "100"));
            Assert.That(result.Problems.Count(p => p.Id == "D12" && p.Allowed.Contains("100")), Is.GreaterThan(1));
        }

        [TestCase("enemies/thug.json", "windupSeconds", "0.2", "Ansage zu kurz")]
        [TestCase("bosses/krampus.json", "recoverySeconds", "0.5", "Erholung zu kurz")]
        [TestCase("tuning/psycho.json", "windupSeconds", "0.3", "Ansage zu kurz")]
        [TestCase("floors/01.json", "district", "\"corporate\"", "Viertel")]
        public void D12CoversEveryAttacker(string path, string field, string value, string title)
        {
            ContentLoadResult result = ContentLoader.Load(RealContent.WithField(path, field, value));
            Assert.That(result.Problems.Any(p => p.Id == "D12" && p.File == path && p.Title.Contains(title)), Is.True,
                result.Problems.Format());
        }

        [Test]
        public void AllProblemsAreCollected()
        {
            MemoryContentSource source = RealContent.WithField(Smg, "damage", "9999");
            source.With("mods/crit.json", "{");
            source.With("enemies/thug.json", source.ReadText("enemies/thug.json").Replace("\"bat\"", "\"batt\""));
            IEnumerable<string> ids = ContentLoader.Load(source).Problems.Select(p => p.Id + " " + p.Subject);
            Assert.That(ids, Is.EquivalentTo(new[] { "D3 smg", "D1 crit", "D7 thug" }));
        }

        /// <summary>Tut so, als wäre eine Datei gesperrt.</summary>
        private sealed class LockedFileSource : IContentSource
        {
            private readonly IContentSource inner;
            private readonly string locked;

            public LockedFileSource(IContentSource inner, string locked)
            {
                this.inner = inner;
                this.locked = locked;
            }

            public IReadOnlyList<string> ListFiles(string folder, string extension) => inner.ListFiles(folder, extension);

            public bool Exists(string path) => inner.Exists(path);

            public string ReadText(string path)
            {
                return path == locked ? throw new ContentReadException(path, "Ein anderes Programm benutzt sie.") : inner.ReadText(path);
            }
        }
    }
}
