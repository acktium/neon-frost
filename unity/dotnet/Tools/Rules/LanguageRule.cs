using System.Collections.Generic;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Rules
{
    /// <summary>Hält die Sprachgrenze: nichts, was über C# 9 und .NET Standard 2.1 (und damit über Unity) hinausgeht.</summary>
    internal sealed class LanguageRule : IRule
    {
        private const string Title = "Sprachmittel, das Unity nicht kann";

        private static readonly ForbiddenPattern[] Patterns =
        {
            new ForbiddenPattern("record", @"\brecord\s+(?:class\s+|struct\s+)?[A-Z]\w*\s*[<({;:]",
                "Schreibe eine \"public sealed class\" oder \"readonly struct\" mit Konstruktor."),
            new ForbiddenPattern("init-Setter", @"\binit\s*(?:;|=>|\{)", "Nimm nur \"get;\" und setze den Wert im Konstruktor."),
            new ForbiddenPattern("namespace ohne Klammern", @"^\s*namespace\s+[\w.]+\s*;", "Schreibe namespace X { ... } mit Klammern."),
            new ForbiddenPattern("global using", @"\bglobal\s+using\b", "Schreibe das using in jede Datei, die es braucht."),
            new ForbiddenPattern("required", @"\brequired\s+(?:public|internal|protected)\b|\b(?:public|internal|protected)\s+required\b",
                "Verlange den Wert im Konstruktor."),
            new ForbiddenPattern("System.Text.Json", @"\bSystem\s*\.\s*Text\s*\.\s*Json\b",
                "Nimm JsonReader und FieldReader aus Core/Content."),
            new ForbiddenPattern("PriorityQueue", @"\bPriorityQueue\s*<", "Nimm eine sortierte Liste oder einen eigenen kleinen Heap."),
            new ForbiddenPattern("Random.Shared", @"\bRandom\s*\.\s*Shared\b", "Nimm den passenden Strom von Rng.")
        };

        // Erzeugt bei jedem Aufruf Speichermüll; in Tests und Werkzeugen stört das nicht.
        private static readonly ForbiddenPattern Linq = new ForbiddenPattern("LINQ im Spielcode", @"\bSystem\s*\.\s*Linq\b",
            "Schreibe eine Schleife. LINQ legt je Aufruf Speicher an und lässt das Bild ruckeln.");

        public string Id => "C#9";

        public IEnumerable<Finding> Check(SourceSet sources)
        {
            foreach (SourceFile file in sources.Files)
            {
                foreach (ForbiddenPattern pattern in Patterns)
                {
                    foreach (Finding finding in pattern.Find(Id, Title, file))
                    {
                        yield return finding;
                    }
                }

                if (!file.IsGameCode)
                {
                    continue;
                }

                foreach (Finding finding in Linq.Find(Id, "Speichermüll im Spiel", file))
                {
                    yield return finding;
                }
            }
        }
    }
}
