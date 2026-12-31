using System.IO;
using System.Text;
using NUnit.Framework;

namespace NeonFrost.Host.Tests
{
    /// <summary>WAV-Leser: richtige Werte aus echten und gebauten Dateien, laute Fehler bei kaputten.</summary>
    public sealed class WavFileTests
    {
        [Test]
        public void SamplesAreScaledAndUnknownChunksAreSkipped()
        {
            WavFile wav = WavFile.Parse(Build(1, 2, 16, 0, 16384, -32768, 32767), "probe");

            Assert.That(wav.Channels, Is.EqualTo(2));
            Assert.That(wav.Frames, Is.EqualTo(2));
            Assert.That(wav.SampleRate, Is.EqualTo(44100));
            Assert.That(wav.Samples, Is.EqualTo(new[] { 0f, 0.5f, -1f, 1f }).Within(0.001f));
        }

        [Test]
        public void EveryShippedSoundIsReadable()
        {
            string[] files = Directory.GetFiles(Path.Combine(TestPaths.Content, "sounds"), "*.wav", SearchOption.AllDirectories);
            Assert.That(files, Is.Not.Empty);
            foreach (string file in files)
            {
                WavFile wav = WavFile.Parse(File.ReadAllBytes(file), Path.GetFileName(file));
                Assert.That(wav.Frames, Is.GreaterThan(0), Path.GetFileName(file));
            }
        }

        [Test]
        public void BrokenFilesNameThemselves()
        {
            byte[] good = Build(1, 1, 16, 1, 2, 3, 4);
            byte[] cut = new byte[good.Length - 4];
            System.Array.Copy(good, cut, cut.Length);

            AssertFails(Encoding.ASCII.GetBytes("das ist kein Klang"));
            AssertFails(new byte[0]);
            AssertFails(cut);
            AssertFails(Build(3, 1, 32, 1, 2));
        }

        private static void AssertFails(byte[] data)
        {
            Assert.That(() => WavFile.Parse(data, "kaputt.wav"),
                Throws.TypeOf<InvalidDataException>().With.Message.Contains("kaputt.wav"));
        }

        private static byte[] Build(short format, short channels, short bits, params int[] samples)
        {
            var stream = new MemoryStream();
            var writer = new BinaryWriter(stream, Encoding.ASCII);
            writer.Write(Encoding.ASCII.GetBytes("RIFF\0\0\0\0WAVELIST"));
            writer.Write(3);

            // Ungerade Länge: Danach folgt ein Füllbyte.
            writer.Write(new byte[4]);
            writer.Write(Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write(format);
            writer.Write(channels);
            writer.Write(44100);
            writer.Write(0);
            writer.Write((short)0);
            writer.Write(bits);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(samples.Length * 2);
            foreach (int sample in samples)
            {
                writer.Write((short)sample);
            }

            return stream.ToArray();
        }
    }
}
