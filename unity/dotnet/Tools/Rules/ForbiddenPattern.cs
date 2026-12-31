using System.Collections.Generic;
using System.Text.RegularExpressions;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Rules
{
    /// <summary>Verbindet ein verbotenes Textmuster mit seinem Namen und dem Lösungsweg.</summary>
    internal sealed class ForbiddenPattern
    {
        private readonly Regex pattern;

        public ForbiddenPattern(string name, string regex, string remedy)
        {
            Name = name;
            Remedy = remedy;
            pattern = new Regex(regex, RegexOptions.CultureInvariant | RegexOptions.Multiline);
        }

        public string Name { get; }
        public string Remedy { get; }

        /// <summary>Alle Fundstellen im Code der Datei (ohne Kommentare und Zeichenketten).</summary>
        public IEnumerable<Finding> Find(string ruleId, string title, SourceFile file)
        {
            foreach (Match match in pattern.Matches(file.Code))
            {
                yield return new Finding(ruleId, title, file.Path, file.LineAt(match.Index), Name, Remedy);
            }
        }
    }
}
