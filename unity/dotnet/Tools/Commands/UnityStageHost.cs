using System;
using System.IO;
using System.Linq;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Commands
{
    /// <summary>
    /// Prüft den Unity-Teil, soweit es auf diesem Rechner geht: Tests der Unity-freien Host-Klassen immer, Übersetzung gegen die
    /// echten Unity-DLLs nur mit Unity. Geprüft gilt er erst, wenn außerdem der letzte Bau (BAUEN.bat) bestanden ist.
    /// </summary>
    internal static class UnityStageHost
    {
        private const string TestProject = "HostCompile/Host.Tests/Host.Tests.csproj";
        private const string CompileProject = "HostCompile/HostCompile.csproj";
        private const string BuildPassed = "BAU BESTANDEN";

        /// <summary>Wahr, wenn die Tests bestanden sind und Host und Editor zu den echten DLLs passen.</summary>
        public static bool CheckCode(ToolContext context, CheckReport report)
        {
            if (!RunTests(context, report))
            {
                return false;
            }

            string managed = UnityStageFinder.FindManaged();
            if (managed == null)
            {
                report.Skip("Unity " + UnityStageFinder.Version + " wurde nicht gefunden. Installiere es im Unity Hub oder setze "
                    + "NF_UNITY auf den Pfad zu Unity.exe.");
                return false;
            }

            string packages = Path.Combine(context.UnityRoot, "Library", "ScriptAssemblies");
            if (!File.Exists(Path.Combine(packages, "Unity.InputSystem.dll")))
            {
                report.Skip("Unitys Pakete sind noch nicht geladen. Starte BAUEN.bat, das holt sie.");
                return false;
            }

            // Zweimal, weil das fertige Spiel anderen Code bekommt als der Editor (UNITY_EDITOR).
            bool compiles = Compiles(context, report, managed, packages, false) && Compiles(context, report, managed, packages, true);
            if (compiles)
            {
                report.Note("Host und Editor lassen sich gegen die echten Unity-DLLs übersetzen.");
            }

            return compiles;
        }

        private static bool RunTests(ToolContext context, CheckReport report)
        {
            ProcessResult result = ProcessRunner.RunDotnet(context.DotnetFolder, "test", TestProject, "--nologo");
            TestSummary summary = TestOutput.Parse(result.Lines);
            report.AddAll(summary.Failures);
            if (summary.Failures.Count == 0 && (result.ExitCode != 0 || summary.Assemblies != 1))
            {
                report.AddAll(BuildOutput.Parse(result.Lines, context.UnityRoot));
                return false;
            }

            report.Note(summary.Passed + " Tests der Host-Klassen ohne Unity bestanden, " + summary.Failures.Count + " gescheitert.");
            return summary.Failures.Count == 0;
        }

        private static bool Compiles(ToolContext context, CheckReport report, string managed, string packages, bool onlyPlayer)
        {
            ProcessResult result = ProcessRunner.RunDotnet(context.DotnetFolder, "build", CompileProject, "-v", "q", "--nologo",
                "-p:UnityManaged=" + managed, "-p:UnityPackages=" + packages, "-p:NurSpieler=" + (onlyPlayer ? "true" : "false"));
            if (result.ExitCode != 0)
            {
                report.AddAll(BuildOutput.Parse(result.Lines, context.UnityRoot));
            }

            return result.ExitCode == 0;
        }

        /// <summary>Wahr, wenn der letzte Bau samt Selbsttest bestanden und nicht älter als der Code ist.</summary>
        public static bool CheckBuild(ToolContext context, CheckReport report)
        {
            var protocol = new FileInfo(Path.Combine(context.UnityRoot, "Builds", "bauprotokoll.txt"));
            if (!protocol.Exists || File.ReadLines(protocol.FullName).FirstOrDefault() != BuildPassed)
            {
                report.Skip("Es gibt keinen bestandenen Bau. Starte BAUEN.bat; erst dann ist der Unity-Teil geprüft.");
                return false;
            }

            // Nur der Code zählt: Inhalte prüft Stufe 3, und AUSPROBIEREN.bat nimmt immer die aktuellen.
            string code = Path.Combine(context.UnityRoot, "Assets", "NeonFrost");
            bool isOutdated = Directory.EnumerateFiles(code, "*.*", SearchOption.AllDirectories)
                .Any(file => !file.EndsWith(".meta", StringComparison.Ordinal)
                    && File.GetLastWriteTimeUtc(file) > protocol.LastWriteTimeUtc);
            if (isOutdated)
            {
                report.Skip("Der letzte bestandene Bau ist älter als der Code. Starte BAUEN.bat.");
                return false;
            }

            report.Note("Der letzte Bau samt Selbsttest ist bestanden und aktuell. Bild, Ton und Gamepads prüft nur ein Mensch.");
            return true;
        }
    }
}
