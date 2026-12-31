using System.Collections.Generic;
using System.Text.RegularExpressions;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Rules
{
    /// <summary>
    /// A16: findet Namen von Arbeitsrunden, Arbeitspaketen und Besitzern im Code, auch in Kommentaren. Wer etwas wann gebaut
    /// hat, hilft beim Lesen nicht.
    /// </summary>
    internal sealed class RoundNameRule : IRule
    {
        private static readonly Regex Round = new Regex(
            @"\b(?:Runde|Polishing|Lücke)[ _-]?\d+|\bPaket [a-z]?\d+\b|\bBesitzer: Paket\b|\bVERTRAG-ERG",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        public string Id => "A16";

        public IEnumerable<Finding> Check(SourceSet sources)
        {
            foreach (SourceFile file in sources.Files)
            {
                if (!file.IsCSharp)
                {
                    continue;
                }

                foreach (Match match in Round.Matches(file.Text))
                {
                    yield return new Finding(Id, "Rundenname im Code", file.Path, file.LineAt(match.Index), match.Value,
                        "Beschreibe, was der Code tut. Wann er entstand, steht in Git.");
                }
            }
        }
    }
}
