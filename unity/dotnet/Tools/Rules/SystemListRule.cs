using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Rules
{
    /// <summary>A13, zweiter Teil: Jedes System steht in docs/systeme.md und wird von der Pipeline aufgerufen.</summary>
    internal sealed class SystemListRule : IRule
    {
        public const string ListPath = "docs/systeme.md";

        private const string SystemsFolder = "Assets/NeonFrost/Core/Systems/";
        private const string PipelinePath = SystemsFolder + "Pipeline.cs";
        private static readonly Regex Declared = new Regex(@"\bstatic\s+class\s+(?<name>\w+)System\b", RegexOptions.CultureInvariant);

        public string Id => "A13-Liste";

        public IEnumerable<Finding> Check(SourceSet sources)
        {
            string firstColumn = "";
            string pipeline = "";
            foreach (SourceFile file in sources.Files)
            {
                firstColumn = file.Path == ListPath ? FirstColumn(file.Text) : firstColumn;
                pipeline = file.Path == PipelinePath ? file.Code : pipeline;
            }

            foreach (SourceFile file in sources.Files)
            {
                if (!file.IsCSharp || !file.Path.StartsWith(SystemsFolder, StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (Match match in Declared.Matches(file.Code))
                {
                    string name = match.Groups["name"].Value;
                    if (!Regex.IsMatch(firstColumn, @"\b" + name + @"(?:System)?\b"))
                    {
                        yield return new Finding(Id, "System steht nicht in der Liste", file.Path, file.LineAt(match.Index),
                            name + " fehlt in " + ListPath,
                            "Ergänze dort eine Zeile: gebaut, geprüft durch, in Unity gesehen, gespielt. Ein neues System braucht "
                            + "außerdem eine Wunsch-Nummer der Brüder (A13): erst fragen.");
                    }

                    if (!Regex.IsMatch(pipeline, @"\b" + name + @"System\s*\."))
                    {
                        yield return new Finding(Id, "System läuft nie", file.Path, file.LineAt(match.Index),
                            name + "System wird in Pipeline.cs nicht aufgerufen",
                            "Trage den Aufruf an der richtigen Stelle der Reihenfolge ein oder lösche das System.");
                    }
                }
            }
        }

        // Nur die erste Spalte der Tabellen zählt: Im Fließtext erwähnt ist nicht eingetragen.
        private static string FirstColumn(string markdown)
        {
            var names = new List<string>();
            foreach (string line in markdown.Split('\n'))
            {
                string[] cells = line.Split('|');
                if (cells.Length > 2)
                {
                    names.Add(cells[1]);
                }
            }

            return string.Join("\n", names);
        }
    }
}
