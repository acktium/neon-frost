using System;
using System.Text;

namespace NeonFrost.Core.Content
{
    /// <summary>Nennt die Fehlerarten bei Inhalten; die Zahl ist die Kennung in der Meldung (D1, D2 ...).</summary>
    public enum ProblemCode
    {
        BadJson = 1,
        UnknownField = 2,
        OutOfRange = 3,
        MissingField = 4,
        WrongType = 5,
        UnknownValue = 6,
        MissingReference = 7,
        NakedDigit = 8,
        BadPlaceholder = 9,
        DuplicateField = 10,
        UnreadableFile = 11,
        BrokenRule = 12
    }

    /// <summary>Beschreibt genau einen Fehler in einer Inhaltsdatei so, dass man ihn ohne Programmierkenntnisse beheben kann.</summary>
    public sealed class ContentProblem
    {
        public ContentProblem(ProblemCode code, string title, string file, int line, string field,
            string actual, string allowed, string consequence, string remedy)
        {
            Code = code;
            Title = title ?? throw new ArgumentNullException(nameof(title));
            File = file ?? throw new ArgumentNullException(nameof(file));
            Line = line;
            Field = field ?? "";
            Actual = actual ?? "";
            Allowed = allowed ?? "";
            Consequence = consequence ?? throw new ArgumentNullException(nameof(consequence));
            Remedy = remedy ?? throw new ArgumentNullException(nameof(remedy));
        }

        public ProblemCode Code { get; }

        /// <summary>Kennung der Fehlerart: D1 bis D12.</summary>
        public string Id => "D" + (int)Code;

        public string Title { get; }

        /// <summary>Pfad unterhalb von Content, mit Schrägstrichen: weapons/smg.json.</summary>
        public string File { get; }

        /// <summary>Zeile ab 1; 0 heißt: die ganze Datei.</summary>
        public int Line { get; }

        public string Field { get; }
        public string Actual { get; }
        public string Allowed { get; }
        public string Consequence { get; }
        public string Remedy { get; }

        /// <summary>Kennung des Inhalts: der Dateiname ohne Ordner und Endung.</summary>
        public string Subject
        {
            get
            {
                string name = File.Substring(File.LastIndexOf('/') + 1);
                int dot = name.LastIndexOf('.');
                return dot > 0 ? name.Substring(0, dot) : name;
            }
        }

        /// <summary>Die überall gleiche Meldungsform aus ARCHITEKTUR.md, Abschnitt 5; Zeilenende ist immer LF.</summary>
        public string Format()
        {
            var text = new StringBuilder();
            text.Append("FEHLER ").Append(Id).Append(" - ").Append(Title).Append('\n');
            text.Append("  Wo:      Content/").Append(File);
            if (Line > 0)
            {
                text.Append(", Zeile ").Append(Line);
            }

            if (Field.Length > 0)
            {
                text.Append(", Feld ").Append(Field);
            }

            text.Append('\n');
            if (Actual.Length > 0 || Allowed.Length > 0)
            {
                text.Append("  Ist:     ").Append(Actual.Length > 0 ? Actual : "nicht vorhanden");
                if (Allowed.Length > 0)
                {
                    text.Append("      Erlaubt: ").Append(Allowed);
                }

                text.Append('\n');
            }

            text.Append("  Folge:   ").Append(Consequence).Append('\n');
            text.Append("  Tu das:  ").Append(Remedy).Append('\n');
            text.Append("  Sag deinem Agenten: \"Behebe ").Append(Id).Append(" bei ").Append(Subject).Append(".\"");
            return text.ToString();
        }

        public override string ToString()
        {
            return Format();
        }
    }
}
