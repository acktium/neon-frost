using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Rules
{
    /// <summary>
    /// A10: Bausteine kennen einander nicht. Gesucht wird die Benutzung als Typ (new X, X.Methode, is X); ein gleichnamiges
    /// Feld oder ein Wert einer Aufzählung zählt nicht. Abstrakte Zwischenklassen sind erlaubt.
    /// </summary>
    internal sealed class BlockNeighborRule : IRule
    {
        public string Id => "A10";

        public IEnumerable<Finding> Check(SourceSet sources)
        {
            var types = new CodeTypes(sources);
            var blocks = new List<CodeClass>();
            foreach (BlockFolder family in BlockFolders.All)
            {
                blocks.AddRange(types.ConcreteOf(family.BaseName));
            }

            foreach (CodeClass block in blocks)
            {
                foreach (CodeClass other in blocks)
                {
                    Match use = other.File == block.File ? Match.Empty : UseOf(other.Name, block.File.Code);
                    if (use.Success)
                    {
                        yield return new Finding(Id, "Baustein kennt einen anderen", block.File.Path, block.File.LineAt(use.Index),
                            block.Name + " benutzt " + other.Name,
                            "Lege das Gemeinsame in einen Dienst (Core/Services) und rufe ihn aus beiden auf.");
                    }
                }
            }
        }

        private static Match UseOf(string name, string code)
        {
            string n = Regex.Escape(name);
            return Regex.Match(code, @"\bnew\s+" + n + @"\s*[({]|\b(?:is|as)\s+" + n + @"\b|[<(]\s*" + n + @"\s*[>)]"
                + @"|\btypeof\s*\(\s*" + n + @"\s*\)|:\s*" + n + @"\b(?=\s*\{)|(?<![.\w]\s*)\b" + n + @"\s*\.\s*[A-Z]\w*"
                + @"|(?<![.\w])" + n + @"\s+[a-z]\w*\s*[=;,)]", RegexOptions.CultureInvariant);
        }
    }
}
