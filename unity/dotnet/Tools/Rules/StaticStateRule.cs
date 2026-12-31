using System.Collections.Generic;
using System.Text.RegularExpressions;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Rules
{
    /// <summary>
    /// A4: findet veränderliche static-Werte in Core, Presentation und Host, auch readonly-Felder, deren Inhalt sich ändern lässt
    /// (List, Dictionary, Arrays).
    /// </summary>
    internal sealed class StaticStateRule : IRule
    {
        private const string Remedy = "Lege den Wert in FloorState, RunState oder das zuständige Objekt; "
            + "Festes wird const oder static readonly, eine feste Liste static readonly IReadOnlyList<...>.";

        // Von "static" bis zum ersten Zeichen, das verrät, was für ein Mitglied es ist. Was davor steht, sucht BeforeStatic:
        // Im selben Muster kostete es fünfzehn Sekunden.
        private static readonly Regex Member = new Regex(@"\bstatic\b(?<after>[^;={(]*)(?<end>=>|[;={(])",
            RegexOptions.CultureInvariant);

        private static readonly Regex Collection = new Regex(
            @"\b(?:List|Dictionary|HashSet|Queue|Stack|LinkedList|SortedDictionary|SortedList|SortedSet|StringBuilder|Rng)\b",
            RegexOptions.CultureInvariant);

        private static readonly Regex NoField = new Regex(@"\b(?:class|struct|enum|interface|operator)\b", RegexOptions.CultureInvariant);
        private static readonly Regex Setter = new Regex(@"\bset\s*(?:;|=>|\{)", RegexOptions.CultureInvariant);
        private static readonly Regex UsingStatic = new Regex(@"\busing\s*$", RegexOptions.CultureInvariant);
        private static readonly Regex ReadOnly = new Regex(@"\breadonly\b", RegexOptions.CultureInvariant);

        public string Id => "A4";

        public IEnumerable<Finding> Check(SourceSet sources)
        {
            foreach (SourceFile file in sources.Files)
            {
                if (!file.IsGameCode)
                {
                    continue;
                }

                foreach (Match match in Member.Matches(file.Code))
                {
                    if (IsMutable(file.Code, match))
                    {
                        Group after = match.Groups["after"];
                        int line = file.LineAt(after.Index);
                        yield return new Finding(Id, "veränderlicher static-Wert", file.Path, line, file.LineText(line).Trim(), Remedy);
                    }
                }
            }
        }

        private static bool IsMutable(string code, Match match)
        {
            string before = BeforeStatic(code, match.Index);
            string after = match.Groups["after"].Value;
            string end = match.Groups["end"].Value;
            if (NoField.IsMatch(after) || UsingStatic.IsMatch(before))
            {
                return false;
            }

            switch (end)
            {
                case ";":
                case "=":
                    return !(ReadOnly.IsMatch(before) || ReadOnly.IsMatch(after))
                        || Collection.IsMatch(TypePart(after)) || IsArray(after);
                case "{":
                    return Setter.IsMatch(CodeText.Block(code, match.Index + match.Length - 1));
                default:
                    return false;
            }
        }

        private static string BeforeStatic(string code, int index)
        {
            int start = index == 0 ? -1 : code.LastIndexOfAny(new[] { ';', '{', '}' }, index - 1);
            return code.Substring(start + 1, index - start - 1);
        }

        // Ein readonly-Array lässt sich weiter beschreiben: Steps[0] = 3f.
        private static bool IsArray(string after)
        {
            string trimmed = after.Trim();
            int space = trimmed.LastIndexOf(' ');
            return space > 0 && trimmed.Substring(0, space).TrimEnd().EndsWith("]", System.StringComparison.Ordinal);
        }

        // "readonly IReadOnlyList<Foo> names" bleibt erlaubt, "readonly List<Foo> names" nicht; der Feldname zählt nicht mit.
        private static string TypePart(string after)
        {
            string trimmed = after.Trim();
            int space = trimmed.LastIndexOf(' ');
            string type = space < 0 ? trimmed : trimmed.Substring(0, space);
            int generic = type.IndexOf('<');
            return generic < 0 ? type : type.Substring(0, generic);
        }
    }
}
