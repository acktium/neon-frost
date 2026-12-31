using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Rules
{
    /// <summary>
    /// Findet deutsche Spieltexte in Kern und Presentation; sie gehören nach Content/texts. Eine Vermutung nach Umlauten und
    /// häufigen Wörtern, deshalb nur eine Warnung. Texte von Ausnahmen und Feldbeschreibungen für den FieldReader sind erlaubt.
    /// </summary>
    internal sealed class GameTextRule : IRule
    {
        private const int WordsNeeded = 2;

        private static readonly IReadOnlyList<string> Folders = new[]
        {
            "Assets/NeonFrost/Core/", "Assets/NeonFrost/Presentation/"
        };

        // Dort stehen Beschreibungen der Felder und Meldungen der Werkzeuge; im Spiel sieht sie niemand.
        private static readonly IReadOnlyList<string> Exceptions = new[]
        {
            "Assets/NeonFrost/Core/Content/", "Assets/NeonFrost/Core/Defs/", "Assets/NeonFrost/Core/World/Level"
        };

        private static readonly Regex Umlaut = new Regex("[äöüÄÖÜß]", RegexOptions.CultureInvariant);

        private static readonly Regex GermanWord = new Regex(
            @"\b(?:der|die|das|den|dem|ein|eine|einen|und|oder|ist|sind|nicht|kein|keine|mit|von|zum|zur|auf|aus|bei|noch|euch|ihr|du"
            + @"|dein|deine|wird|hat|haben|gibt|nur|jetzt|alle|erst|weiter|Leben|Ebene|Spiel|Taste|Waffe|Ausgang|Neu|Ende|Pause|Ton)\b",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        // Der Anfang der Anweisung verrät, wofür der Text ist.
        private static readonly Regex Allowed = new Regex(
            @"\bException\s*\(|\bthrow\b|\bnameof\b|\[\s*Obsolete"
            + @"|\.\s*(?:Float|Int|Text|Key|Enum|Object|Color|Bool)\w*\s*(?:<[^>]*>)?\s*\(",
            RegexOptions.CultureInvariant);

        public string Id => "TEXT";

        public IEnumerable<Finding> Check(SourceSet sources)
        {
            foreach (SourceFile file in sources.Files)
            {
                if (!file.IsCSharp || !IsWatched(file.Path))
                {
                    continue;
                }

                foreach (TextSpan span in SourceMask.Strings(file.Text))
                {
                    string text = file.Text.Substring(span.Start, span.Length);
                    if (IsGerman(text) && !Allowed.IsMatch(StatementBefore(file.Code, span.Start)))
                    {
                        yield return new Finding(Id, "deutscher Spieltext im Code", file.Path, file.LineAt(span.Start), text,
                            "Lege den Text unter einem Schlüssel in Content/texts/ ab und hole ihn dort (rezepte/text-aendern.md).", true);
                    }
                }
            }
        }

        private static bool IsWatched(string path)
        {
            return StartsWithAny(path, Folders) && !StartsWithAny(path, Exceptions);
        }

        private static bool StartsWithAny(string path, IReadOnlyList<string> folders)
        {
            foreach (string folder in folders)
            {
                if (path.StartsWith(folder, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsGerman(string text)
        {
            return Umlaut.IsMatch(text) || GermanWord.Matches(text).Count >= WordsNeeded;
        }

        private static string StatementBefore(string code, int index)
        {
            int start = index == 0 ? -1 : code.LastIndexOfAny(new[] { ';', '{', '}' }, index - 1);
            return code.Substring(start + 1, index - start - 1);
        }
    }
}
