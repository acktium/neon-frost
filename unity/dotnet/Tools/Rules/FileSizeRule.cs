using System.Collections.Generic;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Rules
{
    /// <summary>A2: hält Dateien und Zeilen kurz und verbietet Mittel, mit denen man Länge versteckt.</summary>
    internal sealed class FileSizeRule : IRule
    {
        public const int MaxLines = 400;
        public const int WarnLines = 300;
        public const int MaxColumns = 140;

        private const string SplitRemedy = "Zerlege die Datei in Klassen mit je einer Aufgabe.";

        private static readonly ForbiddenPattern[] Hiding =
        {
            new ForbiddenPattern("partial", @"\bpartial\s+(?:class|struct|interface|void)\b", SplitRemedy),
            new ForbiddenPattern("#region", @"^[ \t]*#\s*region\b", SplitRemedy)
        };

        public string Id => "A2";

        public IEnumerable<Finding> Check(SourceSet sources)
        {
            foreach (SourceFile file in sources.Files)
            {
                if (!file.IsCSharp)
                {
                    continue;
                }

                if (file.LineCount > WarnLines)
                {
                    bool isWarning = file.LineCount <= MaxLines;
                    yield return new Finding(Id, isWarning ? "Datei wird lang" : "Datei zu lang", file.Path, 0,
                        file.LineCount + " Zeilen, erlaubt sind " + MaxLines, SplitRemedy, isWarning);
                }

                for (int line = 1; line <= file.LineCount; line++)
                {
                    int length = file.LineText(line).Length;
                    if (length > MaxColumns)
                    {
                        yield return new Finding(Id, "Zeile zu lang", file.Path, line,
                            length + " Zeichen, erlaubt sind " + MaxColumns, "Brich die Zeile um.");
                    }
                }

                foreach (ForbiddenPattern pattern in Hiding)
                {
                    foreach (Finding finding in pattern.Find(Id, "Länge wird versteckt", file))
                    {
                        yield return finding;
                    }
                }
            }
        }
    }
}
