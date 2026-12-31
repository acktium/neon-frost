using System;
using System.IO;
using System.Text;
using NeonFrost.Core.Content;
using NUnit.Framework;

namespace NeonFrost.Core.Tests
{
    /// <summary>Prüft, dass Ordner- und Speicherquelle sich gleich verhalten.</summary>
    public sealed class ContentSourceTests
    {
        private string folder;

        [SetUp]
        public void CreateFolder()
        {
            folder = Path.Combine(Path.GetTempPath(), "neonfrost-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
        }

        [TearDown]
        public void DeleteFolder()
        {
            Directory.Delete(folder, true);
        }

        private void Write(string path, byte[] bytes)
        {
            string full = Path.Combine(folder, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllBytes(full, bytes);
        }

        [Test]
        public void BothSourcesListAndReadTheSame()
        {
            string[] paths =
            {
                "weapons/smg.json", "weapons/axt/b.json", "weapons/_entwurf.json", "weapons/lies.md", "_vorlagen/waffe.json",
                "weapons2/x.json"
            };
            var memory = new MemoryContentSource();
            foreach (string path in paths)
            {
                memory.With(path, "ä " + path);
                Write(path, Encoding.UTF8.GetBytes("ä " + path));
            }

            foreach (IContentSource source in new IContentSource[] { memory, new DirectoryContentSource(folder) })
            {
                Assert.That(source.ListFiles("weapons", ".json"), Is.EqualTo(new[] { "weapons/axt/b.json", "weapons/smg.json" }));
                Assert.That(source.ListFiles("", ".json").Count, Is.EqualTo(3));
                Assert.AreEqual("ä weapons/smg.json", source.ReadText("weapons/smg.json"));
                Assert.That(source.Exists("weapons/SMG.json"), Is.False);
                Assert.That(() => source.ReadText("weapons/SMG.json"), Throws.TypeOf<ContentReadException>());
            }
        }

        [Test]
        public void PackedImagesReadLikeLooseOnes()
        {
            Write("sprites/fx/funke.png", new byte[] { 1, 2, 3 });
            Write("sprites/ä.png", new byte[] { 4 });
            Write("sprites/sprites.json", new byte[] { (byte)'1' });
            Assert.That(ImagePack.Replace(folder), Is.EqualTo(2));
            Assert.That(Directory.GetFiles(folder, "*.png", SearchOption.AllDirectories), Is.Empty);

            var source = new DirectoryContentSource(folder);
            Assert.That(source.ReadImage("sprites/fx/funke.png"), Is.EqualTo(new byte[] { 1, 2, 3 }));
            Assert.That(source.Exists("sprites/ä.png"));
            Assert.That(source.ReadText("sprites/sprites.json"), Is.EqualTo("1"));
            Assert.That(() => source.ReadImage("sprites/fehlt.png"), Throws.TypeOf<ContentReadException>());
        }

        [Test]
        public void BrokenPackIsNamed()
        {
            Write(ImagePack.FileName, new byte[] { 5, 0, 0, 0 });
            Assert.That(() => new DirectoryContentSource(folder), Throws.TypeOf<ContentReadException>().With.Message.Contains("neu bauen"));
        }

        [Test]
        public void WrongEncodingAndMissingFolderAreNamed()
        {
            Write("a.json", new byte[] { (byte)'"', 0xE4, (byte)'"' });
            var source = new DirectoryContentSource(folder);
            Assert.That(() => source.ReadText("a.json"), Throws.TypeOf<ContentReadException>().With.Message.Contains("UTF-8"));
            Assert.That(() => new DirectoryContentSource(Path.Combine(folder, "fehlt")), Throws.TypeOf<ContentReadException>());
        }
    }
}
