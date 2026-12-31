using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace NeonFrost.Tools.Check
{
    /// <summary>Hält Exit-Code und gesamte Ausgabe eines beendeten Programms.</summary>
    internal sealed class ProcessResult
    {
        public ProcessResult(int exitCode, IReadOnlyList<string> lines, bool isTimedOut = false)
        {
            ExitCode = exitCode;
            Lines = lines;
            IsTimedOut = isTimedOut;
        }

        public int ExitCode { get; }
        public IReadOnlyList<string> Lines { get; }

        /// <summary>Wahr: Es lief länger als erlaubt und wurde beendet; Lines enthält, was es bis dahin schrieb.</summary>
        public bool IsTimedOut { get; }
    }

    /// <summary>Startet dotnet ohne Fenster und sammelt seine Ausgabe.</summary>
    internal static class ProcessRunner
    {
        private const int MillisecondsPerMinute = 60 * 1000;

        /// <summary>Wie RunLimited; ein überschrittenes Zeitlimit wirft TimeLimitException.</summary>
        public static ProcessResult RunDotnet(string folder, params string[] arguments)
        {
            int minutes = TimeLimit.Minutes;
            ProcessResult result = RunLimited(folder, minutes, arguments);
            if (result.IsTimedOut)
            {
                throw new TimeLimitException(TimeLimit.Exceeded("Schritte von dotnet " + arguments[0], minutes,
                    "cd dotnet; dotnet " + arguments[0] + (arguments.Length > 1 ? " " + arguments[1] : "")));
            }

            return result;
        }

        /// <summary>Beendet das Programm nach so vielen Minuten; das Ergebnis sagt es mit IsTimedOut.</summary>
        public static ProcessResult RunLimited(string folder, int minutes, params string[] arguments)
        {
            ProcessStartInfo info = Describe(folder, arguments);
            info.CreateNoWindow = true;
            info.RedirectStandardOutput = true;
            info.RedirectStandardError = true;
            info.StandardOutputEncoding = Encoding.UTF8;
            info.StandardErrorEncoding = Encoding.UTF8;

            var lines = new List<string>();
            using (var process = new Process { StartInfo = info })
            {
                DataReceivedEventHandler collect = (sender, data) =>
                {
                    if (data.Data != null)
                    {
                        lock (lines)
                        {
                            lines.Add(data.Data);
                        }
                    }
                };
                process.OutputDataReceived += collect;
                process.ErrorDataReceived += collect;
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                bool isTimedOut = !process.WaitForExit(minutes * MillisecondsPerMinute);
                if (isTimedOut)
                {
                    process.Kill(true);
                }

                process.WaitForExit();
                return new ProcessResult(process.ExitCode, lines, isTimedOut);
            }
        }

        /// <summary>Startet dotnet im selben Fenster: Seine Ausgabe erscheint sofort und unverändert. Ergebnis ist der Exit-Code.</summary>
        public static int RunDotnetAttached(string folder, params string[] arguments)
        {
            using (Process process = Process.Start(Describe(folder, arguments)))
            {
                process.WaitForExit();
                return process.ExitCode;
            }
        }

        private static ProcessStartInfo Describe(string folder, string[] arguments)
        {
            var info = new ProcessStartInfo("dotnet") { WorkingDirectory = folder, UseShellExecute = false };
            foreach (string argument in arguments)
            {
                info.ArgumentList.Add(argument);
            }

            // Englische Ausgabe, weil sie ausgewertet wird. Ohne Wiederverwendung hält kein Bauknoten die Ausgabe offen.
            info.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";
            info.Environment["DOTNET_NOLOGO"] = "1";
            info.Environment["MSBUILDDISABLENODEREUSE"] = "1";
            return info;
        }
    }
}
