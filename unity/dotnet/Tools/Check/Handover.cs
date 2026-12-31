using System.Globalization;

namespace NeonFrost.Tools.Check
{
    /// <summary>
    /// Reicht das Zwischenergebnis des Startprogramms (Regeln, Bau) als eine Angabe an "Tools check" weiter:
    /// --nach-start=2|A7|Assets/.../X.cs heißt zwei Fehler, der erste in dieser Datei.
    /// </summary>
    internal static class Handover
    {
        public const string Prefix = "--nach-start=";

        /// <summary>Der eine Zusatz, den der Prüfbefehl kennt.</summary>
        public const string Full = "voll";

        public static string Write(CheckReport report)
        {
            Finding first = report.FirstError;
            string count = report.ErrorCount.ToString(CultureInfo.InvariantCulture);
            return Prefix + count + "|" + (first == null ? "|" : first.Id + "|" + first.File);
        }

        public static void Read(string argument, CheckReport report)
        {
            string[] parts = argument.Substring(Prefix.Length).Split('|');
            int errors = int.Parse(parts[0], CultureInfo.InvariantCulture);
            if (errors > 0)
            {
                report.Continue(errors, parts[1], parts[2]);
            }
        }
    }
}
