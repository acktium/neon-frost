using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Tools.Audio;
using NeonFrost.Tools.Check;
using NUnit.Framework;

namespace NeonFrost.Tools.Tests
{
    /// <summary>Prüft Klangprüfung und Pegelmessung an gerechneten Wellen und an den echten Dateien.</summary>
    public sealed class AudioTests
    {
        private const int Rate = 8000;

        private static float[] Tone(float seconds, float peak, float hertz = 440f)
        {
            var wave = new float[(int)(seconds * Rate)];
            for (int i = 0; i < wave.Length; i++)
            {
                wave[i] = peak * MathF.Sin(2f * MathF.PI * hertz * i / Rate);
            }

            return wave;
        }

        private static string Judge(float[] wave, bool isLoop = false)
        {
            var findings = new List<Finding>();
            SoundCheck.Judge("probe.wav", new WaveMeasure(wave, 1, Rate), isLoop, false, findings);
            Assert.That(findings.All(finding => finding.Id == SoundCheck.FindingId && finding.File.EndsWith("probe.wav")), Is.True);
            return string.Join("\n", findings.Select(finding => finding.Actual));
        }

        [Test]
        public void AGoodSoundPasses()
        {
            float[] shot = Tone(0.5f, 0.6f);
            shot[shot.Length - 1] = 0f;
            Assert.That(Judge(shot), Is.Empty);
            Assert.That(Judge(Tone(10f, 0.6f), true), Is.Empty);
        }

        [Test]
        public void EveryDefectIsNamed()
        {
            Assert.That(Judge(Tone(0.5f, 0.001f)), Does.Contain("Fast still"));
            Assert.That(Judge(Tone(20f, 0.5f)), Does.Contain("Länge"));
            Assert.That(Judge(Tone(0.5f, 0.99f)), Does.Contain("Übersteuert"));
            float[] clipped = Tone(0.5f, 0.9f, 50f).Select(value => Math.Clamp(value, -0.6f, 0.6f)).ToArray();
            Assert.That(Judge(clipped), Does.Contain("Übersteuert"));
            float[] click = Tone(0.5f, 0.6f);
            click[click.Length - 1] = 0.4f;
            Assert.That(Judge(click), Does.Contain("Randklick"));
        }

        [Test]
        public void ALoopNeedsASmoothSeamAndNoHole()
        {
            float[] jump = Tone(10f, 0.6f, 50f);
            Assert.That(Judge(jump.Take(jump.Length - 40).ToArray(), true), Does.Contain("Naht"));
            float[] hole = Tone(10f, 0.6f);
            Array.Clear(hole, 2 * Rate, 2 * Rate);
            Assert.That(Judge(hole, true), Does.Contain("Loch"));
        }

        [Test]
        public void TheRealSoundsPass()
        {
            string folder = Path.Combine(ToolContext.FindUnityRoot(AppContext.BaseDirectory), "Content");
            ContentDb content = ContentLoader.Load(new DirectoryContentSource(folder)).Db;
            List<Finding> findings = SoundCheck.Run(content, folder, out int count);
            Assert.That(findings.Select(finding => finding.Format()), Is.Empty);
            Assert.That(count, Is.EqualTo(content.Sounds.All.Sum(sound => sound.Files.Count)));
        }

        [Test]
        public void AnUnreadableFileIsAFindingAndNoCrash()
        {
            var broken = new InvalidDataException("Der Klang a.wav ist unlesbar: kein WAV-Kopf.");
            Assert.That(SoundCheck.BrokenFile(broken), Does.Contain("a.wav"));
            Assert.That(SoundCheck.BrokenFile(new AggregateException(broken)), Does.Contain("a.wav"));
            Assert.That(SoundCheck.BrokenFile(new InvalidOperationException("x")), Is.Null);
        }

        [TestCase(0.1f, 0.1f, 1f)]
        [TestCase(0.2f, 0.1f, 0.5f)]
        [TestCase(1f, 0.1f, 0.35f)]
        [TestCase(0f, 0.1f, 1f)]
        public void TheGainFollowsTheQuietestTrack(float rms, float quietest, float expected)
        {
            Assert.That(MusicLevels.GainOf(rms, quietest), Is.EqualTo(expected).Within(0.0001f));
        }

        [Test]
        public void AnMp3IsMeasuredWithoutSound()
        {
            string music = Path.Combine(ToolContext.FindUnityRoot(AppContext.BaseDirectory), "..", "music");
            string file = Directory.Exists(music) ? Directory.GetFiles(music, "*.mp3").OrderBy(path => path).FirstOrDefault() : null;
            if (file == null || !OperatingSystem.IsWindows())
            {
                Assert.Ignore("Ohne Musikordner oder außerhalb von Windows gibt es hier nichts zu messen.");
            }

            MusicLevels track = MusicLevels.Measure(file, out string problem);
            Assert.That(problem, Is.Empty);
            Assert.That(track.Seconds, Is.GreaterThan(1f));
            Assert.That(track.Rms, Is.InRange(0.01f, 1f));
            Assert.That(track.Peak, Is.GreaterThan(track.Rms));
        }

        [Test]
        public void NoMusicFileIsReportedInWords()
        {
            string path = Path.Combine(Path.GetTempPath(), "neonfrost-" + Guid.NewGuid().ToString("N") + ".mp3");
            File.WriteAllText(path, "kein Ton");
            MusicLevels track = MusicLevels.Measure(path, out string problem);
            File.Delete(path);
            Assert.That(track, Is.Null);
            Assert.That(problem, Is.Not.Empty.And.Not.Contain(Path.GetTempPath()));
        }
    }
}
