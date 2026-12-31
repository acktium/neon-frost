using System;
using System.Collections.Generic;

namespace NeonFrost.Presentation.App
{
    /// <summary>
    /// Bewahrt Texte über das Programmende hinaus auf. Der Host schreibt Dateien (erst daneben, dann umbenennen);
    /// was darin steht, entscheidet nur Presentation. Namen stehen in SaveNames.
    /// </summary>
    public interface ISaveStore
    {
        /// <summary>Falsch, wenn es unter diesem Namen nichts gibt oder die Datei unlesbar ist.</summary>
        bool TryLoad(string name, out string text);

        /// <summary>Falsch, wenn nicht gespeichert werden konnte; das Spiel läuft weiter und sagt es den Brüdern.</summary>
        bool TrySave(string name, string text);

        /// <summary>
        /// Der geladene Text ist unbrauchbar: Er wird beiseite gelegt, nie gelöscht, und die Sicherung davor tritt an seine Stelle.
        /// Falsch, wenn es keine gibt. Jeder Aufruf verbraucht einen Stand; endlos geht es also nicht weiter.
        /// </summary>
        bool TryRecover(string name, out string text);

        void Delete(string name);
    }

    /// <summary>Nennt die Speichertexte; ohne Endung und nur Kleinbuchstaben, damit der Host sie als Dateinamen nimmt.</summary>
    public static class SaveNames
    {
        /// <summary>Laufender Durchgang (SaveGame.Text).</summary>
        public const string Run = "lauf";

        /// <summary>Optionen und Tastenbelegung (AppSettings).</summary>
        public const string Settings = "einstellungen";

        /// <summary>Statistik über alle Läufe und die freigeschaltete Geheimklasse (PlayerProfile).</summary>
        public const string Profile = "profil";

        /// <summary>Nummer des zuletzt benutzten Protokolls (SessionLog).</summary>
        public const string LogIndex = "protokoll";

        /// <summary>Protokoll einer Partie: dieser Anfang und eine Nummer ab 1.</summary>
        public const string LogPrefix = "protokoll_";
    }

    /// <summary>Merkt Speichertexte nur bis zum Programmende: für Tests, Bot und Vorschau.</summary>
    public sealed class MemorySaveStore : ISaveStore
    {
        private readonly Dictionary<string, string> _texts = new Dictionary<string, string>(StringComparer.Ordinal);

        public bool TryLoad(string name, out string text)
        {
            return _texts.TryGetValue(name, out text);
        }

        public bool TrySave(string name, string text)
        {
            _texts[name] = text;
            return true;
        }

        /// <summary>Hier gibt es keine Sicherung.</summary>
        public bool TryRecover(string name, out string text)
        {
            _texts.Remove(name);
            text = null;
            return false;
        }

        public void Delete(string name)
        {
            _texts.Remove(name);
        }
    }
}
