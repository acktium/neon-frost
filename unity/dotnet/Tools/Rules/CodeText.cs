using System.Collections.Generic;

namespace NeonFrost.Tools.Rules
{
    /// <summary>Ein Mitglied einer Klasse: Kopf bis zum Strichpunkt oder zur geschweiften Klammer, dazu der Rumpf.</summary>
    internal readonly struct CodeMember
    {
        public CodeMember(int start, string head, string body)
        {
            Start = start;
            Head = head;
            Body = body;
        }

        /// <summary>Stelle des ersten Zeichens, das kein Leerraum ist, im Rumpf der Klasse.</summary>
        public int Start { get; }

        public string Head { get; }

        /// <summary>Inhalt der geschweiften Klammern; leer bei Feldern und bei "=>".</summary>
        public string Body { get; }
    }

    /// <summary>Hilft beim Lesen von ausgeblendetem Code (siehe SourceMask).</summary>
    internal static class CodeText
    {
        /// <summary>Der Inhalt zwischen der { an Stelle open und ihrer }; ohne schließende Klammer der ganze Rest.</summary>
        public static string Block(string code, int open)
        {
            int close = FindClose(code, open);
            return close < 0 ? code.Substring(open + 1) : code.Substring(open + 1, close - open - 1);
        }

        /// <summary>Stelle der Klammer, die zu der an Stelle open gehört, gleich welcher Art; -1, wenn sie fehlt.</summary>
        public static int FindClose(string code, int open)
        {
            char opening = code[open];
            char closing = opening == '{' ? '}' : opening == '(' ? ')' : ']';
            int depth = 0;
            for (int i = open; i < code.Length; i++)
            {
                if (code[i] == opening)
                {
                    depth++;
                }
                else if (code[i] == closing && --depth == 0)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Zerlegt einen Klassenrumpf in seine Mitglieder; verschachtelte Klammern bleiben im Kopf oder Rumpf.</summary>
        public static IReadOnlyList<CodeMember> Members(string body)
        {
            var members = new List<CodeMember>();
            int start = 0;
            int round = 0;
            for (int i = 0; i < body.Length; i++)
            {
                char c = body[i];
                round += c == '(' || c == '[' ? 1 : c == ')' || c == ']' ? -1 : 0;
                if (round > 0 || c != ';' && c != '{')
                {
                    continue;
                }

                string head = body.Substring(start, i - start);
                if (c == '{' && IsInitializer(head))
                {
                    int end = FindClose(body, i);
                    i = end < 0 ? body.Length : end;
                    continue;
                }

                string inner = c == '{' ? Block(body, i) : "";
                members.Add(new CodeMember(start + head.Length - head.TrimStart().Length, head, c == '{' ? inner + " " : ""));
                i = c == '{' ? i + inner.Length + 1 : i;
                start = i + 1;
            }

            return members;
        }

        // "= new[] { 1 }" und "=> new X { }" gehören zum Kopf und enden erst am Strichpunkt.
        private static bool IsInitializer(string head)
        {
            int assign = head.IndexOf('=');
            return assign >= 0 && head.IndexOf("operator", System.StringComparison.Ordinal) < 0;
        }
    }
}
