using System;
using System.Collections.Generic;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Rules
{
    /// <summary>A3: Der Spielzustand ist von außen nur lesbar; findet öffentliche Setter, Felder, Listen und Arrays im Model.</summary>
    internal sealed class ModelAccessRule : IRule
    {
        private const string ModelFolder = "Assets/NeonFrost/Core/Model/";
        private const string ListRemedy = "Halte die Liste internal (Name mit List am Ende) und zeige sie als IReadOnlyList.";

        private static readonly ForbiddenPattern[] Patterns =
        {
            new ForbiddenPattern("öffentlicher Setter",
                @"\bpublic\s+[^;{}()=]*\{\s*(?:get\s*(?:;|\{[^{}]*\}|=>[^;{}]*;)\s*)?(?:protected\s+)?set\s*(?:;|\{|=>)",
                "Schreibe { get; internal set; }."),
            new ForbiddenPattern("öffentliche Liste",
                @"\bpublic\s+(?:readonly\s+)?(?:[\w.]+\.)?"
                + @"(?:I?List|I?Dictionary|HashSet|ISet|ICollection|Queue|Stack|LinkedList|Sorted\w+)\s*<", ListRemedy),
            new ForbiddenPattern("öffentliches Array",
                @"\bpublic\s+(?:readonly\s+)?[\w.<>]+\s*\[[\s,]*\]\s+\w+\s*(?:\{|=>|;|=)", ListRemedy),
            new ForbiddenPattern("öffentliches Feld", @"\bpublic\s+(?!readonly\b|const\b|static\b)[\w.<>]+\s+\w+\s*(?:;|,|=(?![=>]))",
                "Mach daraus eine Eigenschaft mit { get; internal set; }.")
        };

        public string Id => "A3";

        public IEnumerable<Finding> Check(SourceSet sources)
        {
            foreach (SourceFile file in sources.Files)
            {
                if (!file.IsCSharp || !file.Path.StartsWith(ModelFolder, StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (ForbiddenPattern pattern in Patterns)
                {
                    foreach (Finding finding in pattern.Find(Id, "Spielzustand von außen änderbar", file))
                    {
                        yield return finding;
                    }
                }
            }
        }
    }
}
