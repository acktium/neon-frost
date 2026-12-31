using System.Collections.Generic;
using System.IO;
using NeonFrost.Presentation.App;
using NUnit.Framework;

namespace NeonFrost.Host.Tests
{
    /// <summary>Spielstand auf der Platte: übersteht Abbruch und Beschädigung, scheitert nie still.</summary>
    public sealed class SaveFilesTests
    {
        private readonly List<string> _reports = new List<string>();
        private string _folder;
        private SaveFiles _saves;

        [SetUp]
        public void CreateFolder()
        {
            _reports.Clear();
            _folder = TestPaths.NewFolder();
            _saves = new SaveFiles(_folder, false, _reports.Add);
        }

        private string PathOf(string name, string ending) => Path.Combine(_folder, name + ".txt" + ending);

        [TearDown]
        public void DeleteFolder()
        {
            Directory.Delete(_folder, true);
        }

        [Test]
        public void SavedTextComesBackUnchanged()
        {
            Assert.That(_saves.TrySave(SaveNames.Run, "Grüße\naus Ebene 3"), Is.True);
            Assert.That(_saves.TrySave(SaveNames.Run, "Grüße\naus Ebene 4"), Is.True);

            Assert.That(_saves.TryLoad(SaveNames.Run, out string text), Is.True);
            Assert.That(text, Is.EqualTo("Grüße\naus Ebene 4"));
            Assert.That(_reports, Is.Empty);
        }

        [Test]
        public void MissingFileIsNoError()
        {
            Assert.That(_saves.TryLoad(SaveNames.Run, out _), Is.False);
            Assert.That(_reports, Is.Empty);
        }

        [Test]
        public void DamagedFileFallsBackToThePreviousOneAndIsReported()
        {
            _saves.TrySave(SaveNames.Run, "alt");
            _saves.TrySave(SaveNames.Run, "neu");
            File.WriteAllBytes(Path.Combine(_folder, SaveNames.Run + ".txt"), new byte[] { 0xFF, 0xFE, 0xFF });

            Assert.That(_saves.TryLoad(SaveNames.Run, out string text), Is.True);
            Assert.That(text, Is.EqualTo("alt"));
            Assert.That(_reports, Has.Count.EqualTo(1));
            Assert.That(File.Exists(PathOf(SaveNames.Run, ".bad")), Is.True, "Das Beschädigte bleibt zum Nachsehen liegen.");
        }

        [Test]
        public void UnusableTextIsSetAsideAndTheBackupTakesItsPlace()
        {
            _saves.TrySave(SaveNames.Run, "alt");
            _saves.TrySave(SaveNames.Run, "Unsinn");

            Assert.That(_saves.TryRecover(SaveNames.Run, out string text), Is.True);
            Assert.That(text, Is.EqualTo("alt"));
            Assert.That(File.ReadAllText(PathOf(SaveNames.Run, ".bad")), Is.EqualTo("Unsinn"));

            // Auch die Sicherung taugt nichts: Beides bleibt liegen, und es ist wirklich nichts mehr da.
            Assert.That(_saves.TryRecover(SaveNames.Run, out _), Is.False);
            Assert.That(File.ReadAllText(PathOf(SaveNames.Run, ".bad2")), Is.EqualTo("alt"));
            Assert.That(_saves.TryLoad(SaveNames.Run, out _), Is.False);
            Assert.That(_reports, Is.Empty);
        }

        [Test]
        public void SavingAfterDamageNeverReplacesTheGoodBackupWithIt()
        {
            _saves.TrySave(SaveNames.Run, "eins");
            _saves.TrySave(SaveNames.Run, "zwei");
            File.WriteAllBytes(PathOf(SaveNames.Run, ""), new byte[] { 0xFF, 0xFE, 0xFF });
            _saves.TryLoad(SaveNames.Run, out _);
            _saves.TrySave(SaveNames.Run, "drei");

            Assert.That(File.ReadAllText(PathOf(SaveNames.Run, ".bak")), Is.EqualTo("eins"));
        }

        [Test]
        public void ALoneUnusableBackupIsSetAsideToo()
        {
            File.WriteAllText(PathOf(SaveNames.Run, ".bak"), "Unsinn");

            Assert.That(_saves.TryLoad(SaveNames.Run, out _), Is.True);
            Assert.That(_saves.TryRecover(SaveNames.Run, out _), Is.False);
            Assert.That(_saves.TryLoad(SaveNames.Run, out _), Is.False);
        }

        [TestCase(SaveNames.Settings)]
        [TestCase(SaveNames.Profile)]
        [TestCase(SaveNames.LogIndex)]
        [TestCase(SaveNames.LogPrefix + "1")]
        [TestCase(SaveNames.LogPrefix + "20")]
        public void EveryNameOfTheGameBecomesAFileOfItsOwn(string name)
        {
            Assert.That(_saves.TrySave(name, name), Is.True);
            Assert.That(File.Exists(PathOf(name, "")), Is.True);
            Assert.That(_saves.TryLoad(name, out string text), Is.True);
            Assert.That(text, Is.EqualTo(name));
        }

        [Test]
        public void DeletedRunDoesNotComeBackFromTheBackup()
        {
            _saves.TrySave(SaveNames.Run, "alt");
            _saves.TrySave(SaveNames.Run, "neu");
            _saves.Delete(SaveNames.Run);

            Assert.That(_saves.TryLoad(SaveNames.Run, out _), Is.False);
        }

        [Test]
        public void TrialRunLeavesTheRealOneAlone()
        {
            _saves.TrySave(SaveNames.Run, "echt");
            var trial = new SaveFiles(_folder, true, _reports.Add);

            Assert.That(trial.TryLoad(SaveNames.Run, out _), Is.False);
            trial.TrySave(SaveNames.Run, "probe");
            _saves.TryLoad(SaveNames.Run, out string text);
            Assert.That(text, Is.EqualTo("echt"));
        }

        /// <summary>Wer etwas ausprobiert, verfälscht weder Statistik noch Protokolle; nur die Einstellungen gelten für beides.</summary>
        [TestCase(SaveNames.Profile, false)]
        [TestCase(SaveNames.LogIndex, false)]
        [TestCase(SaveNames.LogPrefix + "1", false)]
        [TestCase(SaveNames.Settings, true)]
        public void TrialRunSharesOnlyTheSettings(string name, bool isShared)
        {
            _saves.TrySave(name, "echt");
            var trial = new SaveFiles(_folder, true, _reports.Add);

            Assert.That(trial.TryLoad(name, out _), Is.EqualTo(isShared));
            trial.TrySave(name, "probe");
            _saves.TryLoad(name, out string text);
            Assert.That(text, Is.EqualTo(isShared ? "probe" : "echt"));
        }

        [Test]
        public void FailedSaveIsReportedAndKeepsTheOldFile()
        {
            _saves.TrySave(SaveNames.Run, "alt");
            using (File.Open(Path.Combine(_folder, SaveNames.Run + ".txt"), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                Assert.That(_saves.TrySave(SaveNames.Run, "neu"), Is.False);
            }

            _saves.TryLoad(SaveNames.Run, out string text);
            Assert.That(text, Is.EqualTo("alt"));
            Assert.That(_reports, Has.Count.EqualTo(1));
        }
    }
}
