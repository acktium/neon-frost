using System;
using System.Collections.Generic;
using System.IO;
using NeonFrost.Tools.Rules;

namespace NeonFrost.Tools.Check
{
    /// <summary>Stufe 1: sucht in den Quelltexten nach Verstößen gegen die Leitplanken.</summary>
    internal sealed class RuleStage : IStage
    {
        private const string NameListVariable = "NF_NAMENSLISTE";

        public string Title => "Regeln";

        public void Run(ToolContext context, CheckReport report)
        {
            SourceSet sources = SourceSet.Load(context.UnityRoot);
            var warnings = new List<Finding>();
            foreach (IRule rule in RuleList.All(ReadNameList(report)))
            {
                foreach (Finding finding in rule.Check(sources))
                {
                    if (finding.IsWarning)
                    {
                        warnings.Add(finding);
                    }
                    else
                    {
                        report.Add(finding);
                    }
                }
            }

            report.AddAll(warnings);
            report.Note(sources.Files.Count + " Dateien durchsucht. Textsuche, kein Beweis: Was sie nicht erkennt, meldet sie nicht."
                + " A1 hält der Compiler, A14 die Stufe Inhalte.");
        }

        private static IReadOnlyList<string> ReadNameList(CheckReport report)
        {
            string path = Environment.GetEnvironmentVariable(NameListVariable);
            if (string.IsNullOrEmpty(path))
            {
                report.Note("Klarnamen: nicht geprüft (Umgebungsvariable " + NameListVariable + " ist nicht gesetzt).");
                return Array.Empty<string>();
            }

            if (!File.Exists(path))
            {
                report.Add(new Finding("A15", "private Namensliste fehlt", NameListVariable, 0,
                    "Die genannte Datei gibt es nicht.", "Berichtige den Pfad oder lösche die Umgebungsvariable."));
                return Array.Empty<string>();
            }

            var names = new List<string>();
            foreach (string line in File.ReadAllLines(path))
            {
                if (line.Trim().Length > 0)
                {
                    names.Add(line.Trim());
                }
            }

            report.Note("Klarnamen: gegen " + names.Count + " Einträge der privaten Liste geprüft.");
            return names;
        }
    }
}
