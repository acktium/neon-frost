using System;
using System.IO;
using System.Text;
using NeonFrost.Presentation.App;

namespace NeonFrost.Host
{
    /// <summary>
    /// Speichert Texte als Dateien: erst vollständig daneben schreiben, dann tauschen. Der vorige Stand bleibt als .bak liegen,
    /// und nach einem Stromausfall ist immer eine der beiden Dateien ganz. Beschädigtes wird zu .bad, .bad2 und so fort.
    /// </summary>
    internal sealed class SaveFiles : ISaveStore
    {
        private const string TrialPrefix = "probe_";

        // Streng: Eine beschädigte Datei soll auffallen, statt halb gelesen zu werden.
        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);

        private readonly string _folder;
        private readonly bool _isTrial;
        private readonly Action<string> _report;

        /// <param name="isTrial">Wahr: Lauf, Statistik und Protokolle bekommen eigene Dateien; die der Brüder bleiben unberührt.</param>
        /// <param name="report">Nimmt Fehlertexte an; Speichern darf das Spiel nicht beenden, aber auch nicht still scheitern.</param>
        public SaveFiles(string folder, bool isTrial, Action<string> report)
        {
            _folder = folder;
            _isTrial = isTrial;
            _report = report;
        }

        public bool TryLoad(string name, out string text)
        {
            string file = FileOf(name);
            string found = null;
            bool isDamaged = false;
            foreach (string candidate in new[] { file, file + ".bak" })
            {
                if (found == null && !isDamaged && File.Exists(candidate))
                {
                    Guard("Lesen", name, () =>
                    {
                        byte[] bytes = File.ReadAllBytes(candidate);
                        isDamaged = true;
                        found = Utf8.GetString(bytes);
                        isDamaged = false;
                    });
                }
            }

            text = found;
            return found != null || (isDamaged && TryRecover(name, out text));
        }

        public bool TryRecover(string name, out string text)
        {
            string file = FileOf(name);
            string backup = file + ".bak";
            bool isBackup = !File.Exists(file);
            bool isAside = Guard("Beiseitelegen", name, () => File.Move(isBackup ? backup : file, FreeName(file)));
            bool isBack = isAside && !isBackup && File.Exists(backup)
                && Guard("Zurückholen", name, () => File.Move(backup, file));
            text = null;
            return isBack && TryLoad(name, out text);
        }

        public bool TrySave(string name, string text)
        {
            string file = FileOf(name);
            string fresh = file + ".neu";
            return Guard("Speichern", name, () =>
            {
                Directory.CreateDirectory(_folder);
                using (var stream = new FileStream(fresh, FileMode.Create, FileAccess.Write))
                {
                    byte[] bytes = Utf8.GetBytes(text);
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }

                if (File.Exists(file))
                {
                    File.Replace(fresh, file, file + ".bak");
                }
                else
                {
                    File.Move(fresh, file);
                }
            });
        }

        public void Delete(string name)
        {
            string file = FileOf(name);
            if (Directory.Exists(_folder))
            {
                // Die Sicherung zuerst: Bricht es dazwischen ab, lebt kein gelöschter Lauf aus ihr wieder auf.
                Guard("Löschen", name, () => File.Delete(file + ".bak"));
                Guard("Löschen", name, () => File.Delete(file));
            }
        }

        private static string FreeName(string file)
        {
            string free = file + ".bad";
            for (int i = 2; File.Exists(free); i++)
            {
                free = file + ".bad" + i;
            }

            return free;
        }

        private bool Guard(string what, string name, Action work)
        {
            try
            {
                work();
                return true;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException
                || error is DecoderFallbackException)
            {
                _report(what + " von \"" + name + "\" ist gescheitert: " + error.Message);
                return false;
            }
        }

        private string FileOf(string name)
        {
            return Path.Combine(_folder, (_isTrial && name != SaveNames.Settings ? TrialPrefix : "") + name + ".txt");
        }
    }
}
