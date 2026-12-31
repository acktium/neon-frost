using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace NeonFrost.Tools.Rules
{
    /// <summary>Beschreibt eine im Quelltext gefundene Klasse.</summary>
    internal sealed class CodeClass
    {
        public CodeClass(SourceFile file, string name, string baseName, bool isAbstract, int index)
        {
            File = file;
            Name = name;
            BaseName = baseName;
            IsAbstract = isAbstract;
            Index = index;
        }

        public SourceFile File { get; }
        public string Name { get; }

        /// <summary>Erster Name hinter dem Doppelpunkt; leer ohne Basisklasse.</summary>
        public string BaseName { get; }

        public bool IsAbstract { get; }

        /// <summary>Stelle des Wortes class im Text.</summary>
        public int Index { get; }
    }

    /// <summary>Liest aus dem Kern, welche Klasse von welcher abstammt. Textsuche: Namensräume zählen nicht mit.</summary>
    internal sealed class CodeTypes
    {
        private static readonly Regex Declared = new Regex(
            @"(?<modifiers>(?:\b(?:public|internal|private|protected|sealed|abstract|static)\s+)*)\bclass\s+(?<name>\w+)"
            + @"(?:\s*<[^>{]*>)?(?:\s*:\s*(?<base>[\w.]+))?", RegexOptions.CultureInvariant);

        private readonly Dictionary<string, CodeClass> byName = new Dictionary<string, CodeClass>(StringComparer.Ordinal);
        private readonly List<CodeClass> all = new List<CodeClass>();

        public CodeTypes(SourceSet sources)
        {
            foreach (SourceFile file in sources.Files)
            {
                if (!file.IsCSharp || file.Layer != Layer.Core)
                {
                    continue;
                }

                foreach (Match match in Declared.Matches(file.Code))
                {
                    string parent = match.Groups["base"].Value;
                    var found = new CodeClass(file, match.Groups["name"].Value, parent.Substring(parent.LastIndexOf('.') + 1),
                        match.Groups["modifiers"].Value.Contains("abstract"), match.Index);
                    all.Add(found);
                    byName[found.Name] = found;
                }
            }
        }

        /// <summary>Alle nicht abstrakten Klassen, die über beliebig viele Zwischenstufen von baseName abstammen.</summary>
        public IReadOnlyList<CodeClass> ConcreteOf(string baseName)
        {
            return all.FindAll(type => !type.IsAbstract && DerivesFrom(type, baseName));
        }

        private bool DerivesFrom(CodeClass type, string baseName)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (string parent = type.BaseName; parent.Length > 0 && seen.Add(parent);)
            {
                if (parent == baseName)
                {
                    return true;
                }

                parent = byName.TryGetValue(parent, out CodeClass next) ? next.BaseName : "";
            }

            return false;
        }
    }
}
