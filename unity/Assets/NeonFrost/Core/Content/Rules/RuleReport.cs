using System;
using System.Globalization;

namespace NeonFrost.Core.Content.Rules
{
    /// <summary>Meldet eine verletzte Fachregel an der richtigen Zeile, auch tief in einer Datei.</summary>
    internal sealed class RuleReport
    {
        private readonly FieldReader file;
        private readonly ProblemList problems;

        public RuleReport(FieldReader file, ProblemList problems)
        {
            this.file = file;
            this.problems = problems;
        }

        /// <param name="field">Feldpfad wie phases[0].attacks[1].recoverySeconds.</param>
        public void Broken(string field, string title, string actual, string allowed, string consequence, string remedy)
        {
            problems.Add(ProblemFactory.BrokenRule(file.File, LineOf(field), field, title, actual, allowed, consequence, remedy));
        }

        public void AtLeast(string field, float actual, float limit, string limitName, string title, string consequence)
        {
            if (actual < limit)
            {
                Broken(field, title, GermanNumber.Format(actual), "mindestens " + GermanNumber.Format(limit) + " (" + limitName + ")",
                    consequence, "Erhöhe den Wert; die Grenze selbst bleibt.");
            }
        }

        public void AtMost(string field, float actual, float limit, string limitName, string title, string consequence)
        {
            if (actual > limit)
            {
                Broken(field, title, GermanNumber.Format(actual), "höchstens " + GermanNumber.Format(limit) + " (" + limitName + ")",
                    consequence, "Verringere den Wert; die Grenze selbst bleibt.");
            }
        }

        // Folgt dem Pfad so weit wie möglich; fehlt ein Teil, zählt die Zeile des letzten gefundenen.
        private int LineOf(string field)
        {
            JsonValue current = file.Source;
            int line = current.Line;
            foreach (string part in field.Split('.'))
            {
                int bracket = part.IndexOf('[');
                JsonMember member = current.Kind == JsonKind.Object
                    ? current.Find(bracket < 0 ? part : part.Substring(0, bracket))
                    : null;
                if (member == null)
                {
                    return line;
                }

                line = member.Line;
                current = member.Value;
                if (bracket >= 0)
                {
                    int index = int.Parse(part.Substring(bracket + 1, part.IndexOf(']') - bracket - 1), CultureInfo.InvariantCulture);
                    if (current.Kind != JsonKind.List || index >= current.Items.Count)
                    {
                        return line;
                    }

                    current = current.Items[index];
                    line = current.Line;
                }
            }

            return line;
        }
    }
}
