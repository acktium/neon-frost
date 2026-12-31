using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Rules
{
    /// <summary>A9: jeder Baustein hat seine eigene Datei, steht in der Registry seiner Familie und merkt sich nichts.</summary>
    internal sealed class BlockRule : IRule
    {
        private const string StateRemedy = "Laufender Zustand gehört an Player, Npc oder Objective (Core/Model/State). "
            + "Feste Werte werden readonly, Listen IReadOnlyList.";

        // Felder und Eigenschaften, wie sie eine Klasse auf oberster Ebene deklariert.
        private static readonly Regex Field = new Regex(
            @"^\s*(?:\[[^\]]*\]\s*)*(?<before>(?:(?:public|internal|private|protected|static|readonly|const|volatile|new)\s+)*)"
            + @"(?<type>[\w.]+(?:<[^;={}()]*>)?(?:\[[\s,]*\])?\??)\s+(?<name>\w+)\s*(?:=[^>].*)?$",
            RegexOptions.CultureInvariant | RegexOptions.Singleline);

        private static readonly Regex AutoSetter = new Regex(@"\bset\s*;", RegexOptions.CultureInvariant);

        private static readonly Regex Changeable = new Regex(
            @"^(?:[\w.]*\.)?(?:List|Dictionary|HashSet|Queue|Stack|LinkedList|SortedList|SortedDictionary|StringBuilder)\s*<|\]$",
            RegexOptions.CultureInvariant);

        public string Id => "A9";

        public IEnumerable<Finding> Check(SourceSet sources)
        {
            var types = new CodeTypes(sources);
            foreach (BlockFolder family in BlockFolders.All)
            {
                string registry = "";
                foreach (SourceFile file in sources.Files)
                {
                    registry = file.Path == family.RegistryPath ? file.Code : registry;
                }

                foreach (CodeClass block in types.ConcreteOf(family.BaseName))
                {
                    if (!Regex.IsMatch(registry, @"\bnew\s+(?:[\w.]+\.)?" + block.Name + @"\s*\("))
                    {
                        yield return At(block, block.Index, "Baustein nicht eingetragen", block.Name + " fehlt in " + family.Registry,
                            "Ergänze in " + family.RegistryPath + ": .Register(\"name_in_json\", r => new " + block.Name + "(r))");
                    }

                    if (!block.File.Path.EndsWith("/" + block.Name + ".cs", StringComparison.Ordinal))
                    {
                        yield return At(block, block.Index, "Baustein ohne eigene Datei", block.Name + " steht in einer fremden Datei",
                            "Verschiebe die Klasse nach " + family.FullFolder + block.Name + ".cs.");
                    }

                    foreach (Finding finding in CheckState(block))
                    {
                        yield return finding;
                    }
                }
            }
        }

        private IEnumerable<Finding> CheckState(CodeClass block)
        {
            string code = block.File.Code;
            int open = code.IndexOf('{', block.Index);
            if (open < 0)
            {
                yield break;
            }

            string body = CodeText.Block(code, open);
            foreach (CodeMember member in CodeText.Members(body))
            {
                int index = open + 1 + member.Start;
                if (member.Body.Length > 0)
                {
                    if (AutoSetter.IsMatch(member.Body) && !member.Head.Contains("("))
                    {
                        yield return At(block, index, "Baustein merkt sich etwas", member.Head.Trim() + " hat einen Setter", StateRemedy);
                    }

                    continue;
                }

                Match field = Field.Match(member.Head);
                string before = field.Groups["before"].Value;
                if (!field.Success || before.Contains("const"))
                {
                    continue;
                }

                if (!before.Contains("readonly") || Changeable.IsMatch(field.Groups["type"].Value))
                {
                    yield return At(block, index, "Baustein merkt sich etwas", "Das Feld " + field.Groups["name"].Value + " ist änderbar",
                        StateRemedy);
                }
            }
        }

        private Finding At(CodeClass block, int index, string title, string actual, string remedy)
        {
            return new Finding(Id, title, block.File.Path, block.File.LineAt(index), actual, remedy);
        }
    }
}
