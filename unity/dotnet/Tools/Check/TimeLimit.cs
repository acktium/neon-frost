using System;
using System.Globalization;

namespace NeonFrost.Tools.Check
{
    /// <summary>
    /// Bestimmt, wie lange ein gestartetes dotnet laufen darf, und formuliert die Meldung, wenn es länger braucht. Ein Zeitlimit
    /// sagt nichts über das Projekt: Meist ist nur der Rechner ausgelastet.
    /// </summary>
    internal static class TimeLimit
    {
        /// <summary>Umgebungsvariable mit der Grenze in Minuten.</summary>
        public const string Variable = "NF_ZEITLIMIT_MINUTEN";

        public const int DefaultMinutes = 20;
        public const int MaxMinutes = 240;

        /// <summary>Kennung in Meldung und Schlusszeile.</summary>
        public const string FindingId = "ZEITLIMIT";

        public const string Help = "Umgebungsvariable " + Variable + "=60: So viele Minuten darf ein Schritt der Prüfung dauern.";

        public static int Minutes => Read(Environment.GetEnvironmentVariable(Variable));

        /// <summary>Liest die Angabe; Unsinn und Werte außerhalb von 1 bis 240 ergeben die Vorgabe.</summary>
        public static int Read(string text)
        {
            return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int minutes) && minutes >= 1
                && minutes <= MaxMinutes ? minutes : DefaultMinutes;
        }

        /// <param name="what">Was zu lange lief, in der Mehrzahl: "Tests".</param>
        /// <param name="byHand">Befehle, mit denen man es ohne Grenze nachholt.</param>
        public static Finding Exceeded(string what, int minutes, string byHand)
        {
            return new Finding(FindingId, what + " nicht fertig geworden", "dotnet", 0,
                what + " liefen länger als " + minutes + " Minuten und wurden beendet. Der Rechner ist vermutlich ausgelastet; "
                    + "ein Fehler im Projekt ist damit nicht gefunden, aber auch nichts bestätigt.",
                "Warte, bis der Rechner frei ist, setze " + Variable + "=60 oder fahre es einzeln ohne Grenze (im Ordner unity): "
                    + byHand);
        }
    }

    /// <summary>Meldet, dass ein gestartetes Programm sein Zeitlimit überschritt; Program macht daraus die Schlusszeile.</summary>
    internal sealed class TimeLimitException : TimeoutException
    {
        public TimeLimitException(Finding finding) : base(finding.Format())
        {
            Finding = finding;
        }

        public Finding Finding { get; }
    }
}
