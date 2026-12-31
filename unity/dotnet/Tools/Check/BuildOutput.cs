using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace NeonFrost.Tools.Check
{
    /// <summary>Macht aus der Ausgabe von "dotnet build" einzelne Funde.</summary>
    internal static class BuildOutput
    {
        private static readonly Regex Line = new Regex(
            @"^\s*(?:(?<file>.+?)(?:\((?<line>\d+)(?:,\d+)*\))?\s*:\s*)?error\s+"
            + @"(?<id>\w+)\s*:\s*(?<text>.*?)(?:\s*\[[^\]]*proj[^\]]*\])?\s*$",
            RegexOptions.CultureInvariant);

        // Laufwerk oder /home, /Users, /tmp am Anfang; Ordner mit Leerzeichen zählen bis zum letzten Schrägstrich mit.
        private static readonly Regex Absolute = new Regex(
            @"(?<![\w/])(?:[A-Za-z]:|/(?:home|Users|root|tmp|var|usr|opt|mnt))/(?!/)(?:[^/'"":*?<>|\n]+/)*(?<name>[^/\s'"":*?<>|]*)",
            RegexOptions.CultureInvariant);

        /// <summary>Jeder Fehler einmal; ohne erkennbaren Fehler ein Sammelfund, denn der Bau ist ja gescheitert.</summary>
        public static IReadOnlyList<Finding> Parse(IReadOnlyList<string> output, string unityRoot)
        {
            var findings = new List<Finding>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string raw in output)
            {
                Match match = Line.Match(raw);
                if (!match.Success)
                {
                    continue;
                }

                string file = Relative(match.Groups["file"].Value, unityRoot);
                string text = HidePaths(match.Groups["text"].Value, unityRoot);
                int line = match.Groups["line"].Success ? int.Parse(match.Groups["line"].Value) : 0;
                string id = match.Groups["id"].Value;
                if (seen.Add(id + file + line + text))
                {
                    findings.Add(new Finding(id, "Code lässt sich nicht übersetzen", file, line, text,
                        CompilerHints.For(id, text)));
                }
            }

            if (findings.Count == 0)
            {
                string tail = output.Count == 0 ? "keine Ausgabe" : HidePaths(output[output.Count - 1].Trim(), unityRoot);
                findings.Add(new Finding("BAU", "Bau gescheitert", "dotnet/NeonFrost.sln", 0, tail,
                    "Führe \"dotnet build\" in unity/dotnet aus und lies die ganze Ausgabe."));
            }

            return findings;
        }

        private static string Relative(string file, string unityRoot)
        {
            string shown = HidePaths(file.Trim(), unityRoot).TrimStart('/');
            return shown.Length == 0 ? "dotnet" : shown;
        }

        /// <summary>
        /// Kürzt Pfade auf den Teil ab dem Projekt; von Pfaden außerhalb bleibt nur der Dateiname. Volle Benutzerpfade gehören
        /// nicht in Meldungen, die weitergereicht werden (W-29).
        /// </summary>
        public static string HidePaths(string text, string unityRoot)
        {
            string folder = unityRoot.Replace('\\', '/').TrimEnd('/');
            string shown = text.Replace('\\', '/').Replace(folder + "/", "", StringComparison.OrdinalIgnoreCase)
                .Replace(folder, "", StringComparison.OrdinalIgnoreCase);
            return Absolute.Replace(shown, "${name}");
        }
    }
}
