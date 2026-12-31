using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace NeonFrost.Tools.Check
{
    /// <summary>Fasst zusammen, was "dotnet test" über alle Testprojekte gemeldet hat.</summary>
    internal sealed class TestSummary
    {
        public TestSummary(int assemblies, int passed, int skipped, IReadOnlyList<Finding> failures)
        {
            Assemblies = assemblies;
            Passed = passed;
            Skipped = skipped;
            Failures = failures;
        }

        /// <summary>Testprojekte mit Ergebniszeile und mindestens einem Test.</summary>
        public int Assemblies { get; }

        public int Passed { get; }
        public int Skipped { get; }
        public IReadOnlyList<Finding> Failures { get; }
    }

    /// <summary>Liest die (englische) Ausgabe von "dotnet test".</summary>
    internal static class TestOutput
    {
        private static readonly Regex Total = new Regex(
            @"(Passed|Failed|Skipped)!\s+- Failed:\s*(?<failed>\d+), Passed:\s*(?<passed>\d+), "
            + @"Skipped:\s*(?<skipped>\d+), Total:\s*(?<total>\d+)",
            RegexOptions.CultureInvariant);

        private static readonly Regex Failure = new Regex(@"^\s*Failed (?<name>\S.*?) \[[^\]]+\]\s*$", RegexOptions.CultureInvariant);
        // Der Bau kürzt Pfade (PathMap): /dotnet/... und /unity/Assets/...
        private static readonly Regex Location = new Regex(@"\sin (?:/unity)?/(?<file>\S+\.cs):line (?<line>\d+)",
            RegexOptions.CultureInvariant);

        public static TestSummary Parse(IReadOnlyList<string> output)
        {
            int assemblies = 0;
            int passed = 0;
            int skipped = 0;
            var failures = new List<Finding>();
            for (int i = 0; i < output.Count; i++)
            {
                Match total = Total.Match(output[i]);
                if (total.Success)
                {
                    assemblies += total.Groups["total"].Value == "0" ? 0 : 1;
                    passed += int.Parse(total.Groups["passed"].Value);
                    skipped += int.Parse(total.Groups["skipped"].Value);
                }

                Match failure = Failure.Match(output[i]);
                if (failure.Success)
                {
                    failures.Add(Describe(failure.Groups["name"].Value, output, i + 1));
                }
            }

            return new TestSummary(assemblies, passed, skipped, failures);
        }

        // Unter der Kopfzeile stehen "Error Message:", der Text und der Aufrufweg; der nächste Test beendet den Block.
        private static Finding Describe(string name, IReadOnlyList<string> output, int start)
        {
            var message = new List<string>();
            string file = "";
            int line = 0;
            bool inMessage = false;
            for (int i = start; i < output.Count && !Failure.IsMatch(output[i]) && !Total.IsMatch(output[i]); i++)
            {
                string text = output[i].Trim();
                Match location = Location.Match(text);
                if (location.Success && file.Length == 0)
                {
                    file = location.Groups["file"].Value;
                    line = int.Parse(location.Groups["line"].Value);
                }

                if (text.StartsWith("Error Message:", StringComparison.Ordinal))
                {
                    inMessage = true;
                }
                else if (text.StartsWith("Stack Trace:", StringComparison.Ordinal))
                {
                    inMessage = false;
                }
                else if (inMessage && text.Length > 0)
                {
                    message.Add(text);
                }
            }

            return new Finding("TEST", "Test gescheitert: " + name, file.Length > 0 ? file : name, line,
                message.Count > 0 ? string.Join("\n           ", message) : "keine Meldung",
                "Behebe die Ursache im Code. Ändere den Test nur, wenn sich die Regel wirklich geändert hat.");
        }
    }
}
