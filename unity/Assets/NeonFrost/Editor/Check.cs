using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace NeonFrost.EditorTools
{
    /// <summary>
    /// Startet PRUEFEN.bat aus dem Editor und schreibt den Bericht in die Console, die Schlusszeile als eigene Meldung. Der
    /// Editor wartet solange: Wer währenddessen Code ändert, bekäme ein Ergebnis für etwas anderes.
    /// </summary>
    public static class Check
    {
        private const string Script = "PRUEFEN.bat";
        private const string Title = "NEON FROST prüfen (einige Minuten)";
        private const int PollMilliseconds = 200;

        [MenuItem("NEON FROST/Prüfen")]
        public static void Run()
        {
            var lines = new List<string>();
            bool isDone = Execute(lines);
            string last = lines.FindLast(line => line.Trim().Length > 0) ?? "PRUEFEN.bat hat nichts gemeldet.";
            Debug.Log(string.Join("\n", lines));
            if (!isDone)
            {
                Debug.LogWarning("Prüfung abgebrochen. Es ist nichts geprüft.");
            }
            else if (last.StartsWith("ALLES GUT", StringComparison.Ordinal))
            {
                Debug.Log(last);
            }
            else if (last.StartsWith("TEILWEISE", StringComparison.Ordinal))
            {
                Debug.LogWarning(last);
            }
            else
            {
                Debug.LogError(last + "\nDer ganze Bericht steht in der Meldung darüber. Gib ihn deinem Agenten.");
            }
        }

        // Falsch, wenn der Mensch abbricht. Fehlt dotnet, sagt das Skript es selbst auf Deutsch.
        private static bool Execute(List<string> lines)
        {
            var arrived = new ConcurrentQueue<string>();
            var info = new ProcessStartInfo("cmd.exe", "/d /c " + Script)
            {
                WorkingDirectory = Path.GetFullPath("."), UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
            };
            using (var process = new Process { StartInfo = info })
            {
                process.OutputDataReceived += (sender, data) => arrived.Enqueue(data.Data ?? "");
                process.ErrorDataReceived += (sender, data) => arrived.Enqueue(data.Data ?? "");
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                try
                {
                    while (!process.WaitForExit(PollMilliseconds))
                    {
                        Take(arrived, lines);
                        if (EditorUtility.DisplayCancelableProgressBar(Title, lines.Count > 0 ? lines[lines.Count - 1] : "", 0.5f))
                        {
                            Stop(process);
                            return false;
                        }
                    }
                }
                finally
                {
                    EditorUtility.ClearProgressBar();
                }

                // Ohne Zeitgrenze wartet es auch auf die letzten Zeilen.
                process.WaitForExit();
                Take(arrived, lines);
                return true;
            }
        }

        private static void Take(ConcurrentQueue<string> arrived, List<string> lines)
        {
            while (arrived.TryDequeue(out string line))
            {
                if (line.Length > 0)
                {
                    lines.Add(line);
                }
            }
        }

        // Das Skript startet weitere Programme; sie sollen mit ihm enden.
        private static void Stop(Process process)
        {
            using (Process stop = Process.Start(new ProcessStartInfo("taskkill.exe", "/T /F /PID " + process.Id)
            {
                UseShellExecute = false, CreateNoWindow = true
            }))
            {
                stop.WaitForExit();
            }
        }
    }
}
