using System.IO;
using NUnit.Framework;

namespace NeonFrost.Host.Tests
{
    /// <summary>Orte der Inhalte: im Editor, im fertigen Spiel und mit eigenem Ordner.</summary>
    public sealed class ContentFolderTests
    {
        private string _project;

        [SetUp]
        public void CreateFolder()
        {
            _project = TestPaths.NewFolder();
        }

        [TearDown]
        public void DeleteFolder()
        {
            Directory.Delete(_project, true);
        }

        [Test]
        public void EditorReadsTheProjectAndTheMusicBesideIt()
        {
            string track = Touch("music", "a.mp3");
            var folder = new ContentFolder(null, true, Path.Combine(_project, "unity", "Assets"), "unbenutzt");

            Assert.That(folder.Root, Is.EqualTo(Path.Combine(_project, "unity", "Content")));
            Assert.That(folder.FindMusic("a.mp3"), Is.EqualTo(track));
            Assert.That(folder.FindMusic("fehlt.mp3"), Is.Null);
        }

        [Test]
        public void FinishedGameReadsItsOwnCopy()
        {
            string track = Touch("StreamingAssets", "music", "a.mp3");
            var folder = new ContentFolder(null, false, "unbenutzt", Path.Combine(_project, "StreamingAssets"));

            Assert.That(folder.Root, Is.EqualTo(Path.Combine(_project, "StreamingAssets", "Content")));
            Assert.That(folder.FindMusic("a.mp3"), Is.EqualTo(track));
        }

        [Test]
        public void ChosenFolderWins()
        {
            var folder = new ContentFolder(Path.Combine(_project, "eigen"), false, "x", "y");

            Assert.That(folder.SoundFile("a.wav"), Does.StartWith(Path.Combine(_project, "eigen")));
        }

        private string Touch(params string[] parts)
        {
            string file = Path.Combine(_project, Path.Combine(parts));
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file, "");
            return file;
        }
    }
}
