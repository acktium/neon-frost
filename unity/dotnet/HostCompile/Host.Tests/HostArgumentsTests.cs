using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Presentation.App;
using NUnit.Framework;

namespace NeonFrost.Host.Tests
{
    /// <summary>Startparameter: Richtiges kommt an, Falsches wird gemeldet und nie still ersetzt.</summary>
    public sealed class HostArgumentsTests
    {
        private ContentDb _content;

        [OneTimeSetUp]
        public void LoadContent()
        {
            ContentLoadResult loaded = ContentLoader.Load(new DirectoryContentSource(TestPaths.Content));
            Assert.That(loaded.IsLoaded, Is.True, loaded.Problems.Format());
            _content = loaded.Db;
        }

        [Test]
        public void WithoutArgumentsTheGameStartsNormally()
        {
            HostArguments arguments = Parse();
            var start = new StartOptions { Seed = 77UL };

            Assert.That(arguments.Apply(start, _content), Is.Empty);
            Assert.That(start.SkipsMenus, Is.False);
            Assert.That(start.Seed, Is.EqualTo(77UL));
            Assert.That(arguments.IsTrial, Is.False);
        }

        [Test]
        public void FloorAndSeedReachTheRun()
        {
            var start = new StartOptions();

            Assert.That(Parse("-ebene", "2", "-seed", "42").Apply(start, _content), Is.Empty);
            Assert.That(start.StartFloor, Is.EqualTo(2));
            Assert.That(start.Seed, Is.EqualTo(42UL));
            Assert.That(start.SkipsMenus, Is.True, "Wer eine Ebene nennt, will keine Menüs.");
        }

        [Test]
        public void StageOfTheTowerReachesTheRun()
        {
            var start = new StartOptions();

            Assert.That(Parse("-ebene", "10", "-etage", "3").Apply(start, _content), Is.Empty);
            Assert.That(start.StartStage, Is.EqualTo(3));
            Assert.That(Parse("-ebene", "10", "-etage", "6").Apply(new StartOptions(), _content), Has.Count.EqualTo(1));
        }

        [Test]
        public void KnownRoomIsChosen()
        {
            string room = FirstId(_content.Levels);
            var start = new StartOptions();

            Assert.That(Parse("-raum", room).Apply(start, _content), Is.Empty);
            Assert.That(start.Level, Is.EqualTo(room));
        }

        [TestCase("-ebene", "0")]
        [TestCase("-ebene", "9999")]
        [TestCase("-ebene", "zwei")]
        [TestCase("-ebene", null)]
        [TestCase("-ebene", "-fenster")]
        [TestCase("-etage", "2")]
        [TestCase("-etage", "0")]
        [TestCase("-seed", "1.5")]
        [TestCase("-raum", "gibtesnicht")]
        [TestCase("-bildtest", null)]
        public void WrongValueIsReported(string name, string value)
        {
            HostArguments arguments = value == null ? Parse(name) : Parse(name, value);

            Assert.That(arguments.Apply(new StartOptions(), _content), Has.Count.EqualTo(1));
        }

        [Test]
        public void UnityOwnArgumentsAreIgnored()
        {
            HostArguments arguments = Parse("-batchmode", "-logFile", "x.log", "-selbsttest", "-vsync");

            Assert.That(arguments.Apply(new StartOptions(), _content), Is.Empty);
            Assert.That(arguments.IsSelfTest, Is.True);
            Assert.That(arguments.UsesVSync, Is.True);
            Assert.That(arguments.Windowed, Is.False);
        }

        [Test]
        public void PictureTestRunsUnattended()
        {
            HostArguments arguments = Parse("-bildtest", "ordner", "-szene", "titel");

            Assert.That(arguments.Apply(new StartOptions(), _content), Is.Empty);
            Assert.That(arguments.PictureFolder, Is.EqualTo("ordner"));
            Assert.That(arguments.PictureScene, Is.EqualTo("titel"));
            Assert.That(arguments.IsUnattended, Is.True);
            Assert.That(Parse().IsUnattended, Is.False);
        }

        private static HostArguments Parse(params string[] given)
        {
            var all = new List<string> { "NEON FROST.exe" };
            all.AddRange(given);
            return new HostArguments(all);
        }

        private static string FirstId<T>(DefTable<T> table) where T : Def
        {
            return table.All[0].Id;
        }
    }
}
