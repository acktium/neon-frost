using System.Collections.Generic;
using System.IO;
using System.Globalization;

namespace NeonFrost.Tools.Check
{
    /// <summary>Druckt den Verlauf der Prüfung, zählt Fehler und bildet daraus die Ergebniszeile.</summary>
    internal sealed class CheckReport
    {
        public const string AllGood = "ALLES GUT";
        public const string PartlyGood = "TEILWEISE GEPRÜFT: Spielregeln gut, Unity-Teil NICHT geprüft";
        private const string PartlyPrefix = "TEILWEISE GEPRÜFT: ohne Fehler, aber NICHT geprüft: ";

        private const int MaxShownPerStage = 20;
        private const int MaxShownWarnings = 6;

        private readonly TextWriter output;
        private readonly List<string> skippedStages = new List<string>();
        private readonly SortedDictionary<string, int> hiddenWarnings = new SortedDictionary<string, int>(System.StringComparer.Ordinal);
        private Finding firstError;
        private string stageTitle;
        private int errors;
        private int stageErrors;
        private int stageFindings;
        private int stageWarnings;
        private bool stageSkipped;

        public CheckReport(TextWriter output)
        {
            this.output = output;
        }

        /// <summary>Setzt die Unity-Stufe erst, wenn sie wirklich gelaufen und bestanden ist.</summary>
        public bool UnityChecked { get; set; }

        public int ErrorCount => errors;

        public void Begin(string title)
        {
            stageTitle = title;
            stageErrors = 0;
            stageFindings = 0;
            stageWarnings = 0;
            hiddenWarnings.Clear();
            stageSkipped = false;
            output.WriteLine("== " + title);
        }

        public void Note(string text)
        {
            output.WriteLine("   " + text);
        }

        /// <summary>Übernimmt Fehlerzahl und ersten Fehler eines früheren Programms, damit die letzte Zeile alles zählt.</summary>
        public void Continue(int earlierErrors, string id, string file)
        {
            errors += earlierErrors;
            firstError = firstError ?? new Finding(id, "", file, 0, "", "");
        }

        /// <summary>Nennt den ersten Fehler; null, solange es keinen gibt.</summary>
        public Finding FirstError => firstError;

        /// <summary>
        /// Nimmt Baufehler auf: Der erste von ihnen kommt in die letzte Zeile, auch wenn vorher schon Regeln verletzt waren.
        /// </summary>
        public void AddBlocking(IReadOnlyList<Finding> findings)
        {
            firstError = findings.Count > 0 ? findings[0] : firstError;
            AddAll(findings);
        }

        /// <summary>Wie Note; die Stufe gilt danach als nicht geprüft und nicht als fehlerfrei.</summary>
        public void Skip(string text)
        {
            if (!stageSkipped && stageTitle != null)
            {
                skippedStages.Add(stageTitle);
            }

            stageSkipped = true;
            Note(text);
        }

        public void Add(Finding finding)
        {
            if (finding.IsWarning)
            {
                AddWarning(finding);
                return;
            }

            errors++;
            stageErrors++;
            firstError = firstError ?? finding;
            Show(finding.Format());
        }

        /// <summary>Nimmt einen Fehler auf, der seine Meldung schon fertig formuliert mitbringt.</summary>
        public void Add(Finding summary, string formatted)
        {
            errors++;
            stageErrors++;
            firstError = firstError ?? summary;
            Show(formatted);
        }

        public void AddAll(IEnumerable<Finding> findings)
        {
            foreach (Finding finding in findings)
            {
                Add(finding);
            }
        }

        public void End(double seconds)
        {
            if (stageFindings > MaxShownPerStage)
            {
                Note("... und " + (stageFindings - MaxShownPerStage) + " weitere Funde.");
            }

            foreach (KeyValuePair<string, int> hidden in hiddenWarnings)
            {
                Note("... und " + hidden.Value + " weitere Warnungen zu " + hidden.Key + ".");
            }

            string time = seconds.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');
            string result = stageErrors > 0 ? stageErrors + " Fehler" : stageSkipped ? "NICHT geprüft" : "ohne Fehler";
            output.WriteLine("   " + stageTitle + ": " + result + " (" + time + " s)");
            output.WriteLine();
        }

        /// <summary>Schreibt die letzte Zeile und liefert den Exit-Code.</summary>
        public int Finish()
        {
            if (errors > 0)
            {
                output.WriteLine("FEHLER (" + errors + ") - zuerst: " + firstError.Id + " in " + firstError.File);
                return 1;
            }

            output.WriteLine(LastLine());
            return 0;
        }

        // Gelogen wäre es, eine ausgelassene Stufe zu verschweigen, nur weil Unity geprüft wurde.
        private string LastLine()
        {
            if (skippedStages.Count == 0)
            {
                return UnityChecked ? AllGood : PartlyGood;
            }

            return PartlyPrefix + string.Join(", ", skippedStages);
        }

        // Warnungen haben ihren eigenen Platz, damit sie keinen Fehler aus der Anzeige verdrängen.
        private void AddWarning(Finding finding)
        {
            stageWarnings++;
            if (stageWarnings <= MaxShownWarnings)
            {
                Print(finding.Format());
                return;
            }

            hiddenWarnings.TryGetValue(finding.Id, out int count);
            hiddenWarnings[finding.Id] = count + 1;
        }

        private void Show(string text)
        {
            stageFindings++;
            if (stageFindings <= MaxShownPerStage)
            {
                Print(text);
            }
        }

        private void Print(string text)
        {
            output.WriteLine(text.Replace("\r", ""));
            output.WriteLine();
        }
    }
}
