using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Rules
{
    /// <summary>
    /// A11: findet im Kern (außer beim Lesen der Inhalte) Schleifen über Dictionary und HashSet, deren Reihenfolge nicht festliegt.
    /// </summary>
    internal sealed class UnorderedLoopRule : IRule
    {
        private const string CoreFolder = "Assets/NeonFrost/Core/";
        private const string ContentFolder = CoreFolder + "Content/";
        private const string ModelFolder = CoreFolder + "Model/";

        // Name hinter dem Typ: "Dictionary<int, List<Npc>> byTile"; bis zu zwei Ebenen spitzer Klammern.
        private static readonly Regex Declared = new Regex(
            @"\b(?:I(?:ReadOnly)?Dictionary|Dictionary|HashSet|ISet)\s*<(?:[^<>;{}]|<(?:[^<>;{}]|<[^<>;{}]*>)*>)*>\s+(?<name>\w+)",
            RegexOptions.CultureInvariant);

        private static readonly Regex Inferred = new Regex(
            @"\bvar\s+(?<name>\w+)\s*=\s*new\s+(?:Dictionary|HashSet)\s*<", RegexOptions.CultureInvariant);

        private static readonly Regex Loop = new Regex(
            @"\bforeach\s*\(\s*(?:(?:\w+\s*)?\([^()]*\)|[^()]*?)\s*\bin\s+(?<source>(?:[^()]|\([^()]*\))*)\)",
            RegexOptions.CultureInvariant);

        private static readonly Regex LastName = new Regex(@"(?<name>\w+)(?:\s*\.\s*(?:Keys|Values))?\s*$", RegexOptions.CultureInvariant);

        public string Id => "A11";

        public IEnumerable<Finding> Check(SourceSet sources)
        {
            var shared = new HashSet<string>(StringComparer.Ordinal);
            foreach (SourceFile file in sources.Files)
            {
                if (file.IsCSharp && file.Path.StartsWith(ModelFolder, StringComparison.Ordinal))
                {
                    CollectNames(file, shared);
                }
            }

            foreach (SourceFile file in sources.Files)
            {
                if (!file.IsCSharp || !file.Path.StartsWith(CoreFolder, StringComparison.Ordinal)
                    || file.Path.StartsWith(ContentFolder, StringComparison.Ordinal))
                {
                    continue;
                }

                var unordered = new HashSet<string>(shared, StringComparer.Ordinal);
                CollectNames(file, unordered);
                foreach (Match loop in Loop.Matches(file.Code))
                {
                    string source = loop.Groups["source"].Value.Trim();
                    Match last = LastName.Match(source);
                    if (last.Success && unordered.Contains(last.Groups["name"].Value))
                    {
                        yield return new Finding(Id, "Schleife ohne feste Reihenfolge", file.Path, file.LineAt(loop.Index),
                            "foreach über " + source, "Halte die Einträge in einer nach Id sortierten Liste und laufe über diese.");
                    }
                }
            }
        }

        // Typen kennt eine Textsuche nicht: Ungeordnet ist, was in derselben Datei oder im Model so angelegt wurde.
        private static void CollectNames(SourceFile file, HashSet<string> names)
        {
            foreach (Regex regex in new[] { Declared, Inferred })
            {
                foreach (Match match in regex.Matches(file.Code))
                {
                    names.Add(match.Groups["name"].Value);
                }
            }
        }
    }
}
