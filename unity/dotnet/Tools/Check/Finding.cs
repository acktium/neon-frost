using System.Text;

namespace NeonFrost.Tools.Check
{
    /// <summary>Beschreibt einen Fund der Prüfung: Kennung, Ort, was da steht und was zu tun ist.</summary>
    internal sealed class Finding
    {
        public Finding(string id, string title, string file, int line, string actual, string remedy, bool isWarning = false)
        {
            Id = id;
            Title = title;
            File = file;
            Line = line;
            Actual = actual;
            Remedy = remedy;
            IsWarning = isWarning;
        }

        public string Id { get; }
        public string Title { get; }

        /// <summary>Pfad ab dem Ordner unity, mit Schrägstrichen.</summary>
        public string File { get; }

        /// <summary>Zeile ab 1; 0 heißt: die ganze Datei.</summary>
        public int Line { get; }

        public string Actual { get; }
        public string Remedy { get; }
        public bool IsWarning { get; }

        public string Format()
        {
            var text = new StringBuilder();
            text.Append(IsWarning ? "WARNUNG " : "FEHLER ").Append(Id).Append(" - ").Append(Title).Append('\n');
            text.Append("  Wo:      ").Append(File);
            if (Line > 0)
            {
                text.Append(", Zeile ").Append(Line);
            }

            text.Append("\n  Ist:     ").Append(Actual);
            text.Append("\n  Tu das:  ").Append(Remedy);
            return text.ToString();
        }
    }
}
