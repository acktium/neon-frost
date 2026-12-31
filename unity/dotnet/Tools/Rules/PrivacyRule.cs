using System.Collections.Generic;
using System.Text.RegularExpressions;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Rules
{
    /// <summary>
    /// A15: findet Benutzerpfade, E-Mail-Adressen und Namen aus einer privaten Liste in allen Textdateien, auch in Kommentaren
    /// und Dateinamen. Die Meldung nennt nur die Stelle, nie den Namen.
    /// </summary>
    internal sealed class PrivacyRule : IRule
    {
        private const string NameTitle = "Klarname einer echten Person";
        private const string NameRemedy = "Ersetze den Namen; die Helden heißen Kai und Milo, die Besitzer \"die Brüder\".";

        private static readonly Regex UserPath = new Regex(@"\bUsers(?:\\\\|\\|/)+\w|/home/\w", RegexOptions.CultureInvariant);

        private static readonly Regex Mail = new Regex(@"[\w.+-]+@[\w-]+(?:\.[\w-]+)*\.[A-Za-z]{2,}", RegexOptions.CultureInvariant);

        private readonly Regex names;

        public PrivacyRule(IReadOnlyList<string> privateNames)
        {
            if (privateNames.Count > 0)
            {
                var escaped = new List<string>();
                foreach (string name in privateNames)
                {
                    escaped.Add(Regex.Escape(name));
                }

                // Unterstrich und Ziffer dürfen angrenzen (name_idle, name2), Buchstaben nicht.
                names = new Regex(@"(?<!\p{L})(?:" + string.Join("|", escaped) + @")(?!\p{L})",
                    RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
            }
        }

        public string Id => "A15";

        public IEnumerable<Finding> Check(SourceSet sources)
        {
            foreach (SourceFile file in sources.Files)
            {
                foreach (Match match in UserPath.Matches(file.Text))
                {
                    yield return new Finding(Id, "Benutzerpfad im Projekt", file.Path, file.LineAt(match.Index),
                        "ein absoluter Pfad in einen Benutzerordner", "Schreibe den Pfad relativ zum Projekt oder nimm ihn als Argument.");
                }

                foreach (Match match in Mail.Matches(file.Text))
                {
                    yield return new Finding(Id, "E-Mail-Adresse im Projekt", file.Path, file.LineAt(match.Index), "eine E-Mail-Adresse",
                        "Lösche die Adresse; Kontaktdaten gehören nicht ins Projekt.");
                }

                if (names == null)
                {
                    continue;
                }

                foreach (Match match in names.Matches(file.Text))
                {
                    yield return new Finding(Id, NameTitle, file.Path, file.LineAt(match.Index), "ein Eintrag der privaten Liste",
                        NameRemedy);
                }

                if (names.IsMatch(file.Path))
                {
                    yield return new Finding(Id, NameTitle, file.Path, 0, "ein Eintrag der privaten Liste im Dateinamen", NameRemedy);
                }
            }
        }
    }
}
