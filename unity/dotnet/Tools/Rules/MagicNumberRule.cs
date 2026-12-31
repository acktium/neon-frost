using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Rules
{
    /// <summary>
    /// A7: findet Zahlen in Systemen, Diensten, World, Bausteinen und Interaktionen, die nach Content gehören.
    /// Erlaubt sind 0, 1, 2, 0,5 und -1, Konstanten mit Kommentar, Grenzen in FieldReader-Aufrufen,
    /// Werte von Aufzählungen und die Umrechnung von Winkeln (Zeile mit Pi).
    /// </summary>
    internal sealed class MagicNumberRule : IRule
    {
        private static readonly IReadOnlyList<string> Folders = new[]
        {
            "Assets/NeonFrost/Core/Systems/", "Assets/NeonFrost/Core/Services/", "Assets/NeonFrost/Core/World/",
            "Assets/NeonFrost/Core/Interactions/"
        };

        private const string Remedy = "Ist es eine Balance-Zahl, gehört sie in Content/... und wird dort gelesen. "
            + "Ist es Technik, mach daraus eine const mit einem Kommentar, der sie begründet.";

        private static readonly Regex Number = new Regex(
            @"(?<![\w.])(?:0[xXbB][0-9a-fA-F_]+|(?<value>\d[\d_]*(?:\.\d+)?(?:[eE][-+]?\d+)?|\.\d+))[fFdDmMuUlL]*(?!\w)",
            RegexOptions.CultureInvariant);

        private static readonly Regex Constant = new Regex(@"\bconst\s+[\w.]+\s+\w+\s*=[^;]*;", RegexOptions.CultureInvariant);
        private static readonly Regex EnumStart = new Regex(@"\benum\s+\w+[^{;]*\{", RegexOptions.CultureInvariant);

        // Aufrufe am FieldReader: Dort sind Zahlen Grenzen und Vorgaben, die in docs/felder.md stehen.
        private static readonly Regex ReaderCall = new Regex(
            @"\.\s*(?:Float|Int|Text|Key|KeyList|TextList|FloatList|IntList|Enum|Object|ObjectList|ObjectMap|Color|Bool)\w*"
            + @"\s*(?:<[\w.]+>\s*)?\(", RegexOptions.CultureInvariant);

        private static readonly Regex Pi = new Regex(@"\bPi\b|\bPI\b", RegexOptions.CultureInvariant);

        public string Id => "A7";

        public IEnumerable<Finding> Check(SourceSet sources)
        {
            foreach (SourceFile file in sources.Files)
            {
                if (!file.IsCSharp || !IsWatched(file.Path))
                {
                    continue;
                }

                char[] code = file.Code.ToCharArray();
                foreach (Match constant in Constant.Matches(file.Code))
                {
                    if (HasMagic(constant.Value) && !Pi.IsMatch(constant.Value) && !IsExplained(file, file.LineAt(constant.Index)))
                    {
                        yield return new Finding(Id, "Konstante ohne Begründung", file.Path, file.LineAt(constant.Index), constant.Value,
                            "Schreib darüber einen Kommentar: was die Zahl bedeutet und warum sie nicht in Content steht.");
                    }

                    Blank(code, constant.Index, constant.Length);
                }

                BlankBrackets(code, file.Code, ReaderCall);
                BlankBrackets(code, file.Code, EnumStart);
                foreach (Match number in Number.Matches(new string(code)))
                {
                    int line = file.LineAt(number.Index);
                    if (!IsHarmless(number) && !Pi.IsMatch(file.LineText(line)))
                    {
                        yield return new Finding(Id, "Zahl im Code", file.Path, line, number.Value + " in: " + file.LineText(line).Trim(),
                            Remedy);
                    }
                }
            }
        }

        private static bool IsWatched(string path)
        {
            foreach (string folder in Folders)
            {
                if (path.StartsWith(folder, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return BlockFolders.Contains(path);
        }

        private static bool HasMagic(string code)
        {
            foreach (Match number in Number.Matches(code))
            {
                if (!IsHarmless(number))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsHarmless(Match number)
        {
            string text = number.Groups["value"].Value.Replace("_", "");
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
                && (value == 0d || value == 0.5d || value == 1d || value == 2d);
        }

        // Ein Kommentar gilt für alle Konstanten, die ohne Leerzeile darunter stehen, oder steht am Zeilenende.
        private static bool IsExplained(SourceFile file, int line)
        {
            if (file.LineText(line).Contains("//"))
            {
                return true;
            }

            for (int above = line - 1; above > 0; above--)
            {
                string text = file.LineText(above).Trim();
                if (text.StartsWith("//", StringComparison.Ordinal))
                {
                    return true;
                }

                if (!text.Contains("const "))
                {
                    return false;
                }
            }

            return false;
        }

        private static void BlankBrackets(char[] target, string code, Regex start)
        {
            foreach (Match match in start.Matches(code))
            {
                int open = match.Index + match.Length - 1;
                int close = CodeText.FindClose(code, open);
                Blank(target, open, (close < 0 ? code.Length : close) - open);
            }
        }

        private static void Blank(char[] code, int start, int length)
        {
            for (int i = start; i < start + length; i++)
            {
                code[i] = code[i] == '\n' ? '\n' : ' ';
            }
        }
    }
}
