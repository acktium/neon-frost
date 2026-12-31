using System;
using System.Diagnostics;
using System.IO;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Assets;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace NeonFrost.EditorTools
{
    /// <summary>
    /// Baut das Spiel nach Builds/pruefung, startet es dort ohne Fenster und Ton und kopiert es nur nach bestandenem Selbsttest
    /// nach Builds/spielen (W-26). Was geschah, steht in Builds/bauprotokoll.txt; die erste Zeile ist das Ergebnis.
    /// </summary>
    public static class Build
    {
        private const string GameName = "NEON FROST";
        private const string Root = "Builds";
        private const string TestFolder = Root + "/pruefung";
        private const string PlayFolder = Root + "/spielen";
        private const string LogFile = Root + "/bauprotokoll.txt";
        private const string SelfTestLog = Root + "/selbsttest.log";

        // Laden und 300 Bilder dauern wenige Sekunden; danach hängt das Spiel.
        // Üblich ist unter einer Minute; auf einem ausgelasteten Rechner dauert es ein Mehrfaches.
        private const int SelfTestMilliseconds = 480000;

        [MenuItem("NEON FROST/Bauen und prüfen")]
        public static void Run()
        {
            Directory.CreateDirectory(Root);
            File.Delete(LogFile);
            DateTime started = DateTime.UtcNow;
            string problem = Execute();
            string result = problem == null ? "BAU BESTANDEN" : "BAU GESCHEITERT";
            File.WriteAllText(LogFile, result + "\n" + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ", Unity " + Application.unityVersion
                + "\n" + (problem ?? "Selbsttest bestanden, Kopie liegt in " + PlayFolder) + "\n");

            // PRUEFEN vergleicht diese Zeit mit dem Code: Was während des Baus geändert wurde, ist nicht im Spiel.
            File.SetLastWriteTimeUtc(LogFile, started);
            if (problem == null)
            {
                Debug.Log(result);
            }
            else
            {
                Debug.LogError(result + ": " + problem);
            }

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(problem == null ? 0 : 1);
            }
        }

        /// <summary>Null bei Erfolg, sonst der Grund auf Deutsch.</summary>
        private static string Execute()
        {
            if (!Setup.IsDone())
            {
                return "Das Projekt ist nicht eingerichtet. Menü NEON FROST > Projekt einrichten.";
            }

            if (IsGameRunning())
            {
                return "Das Spiel läuft gerade. Beende es und baue dann noch einmal.";
            }

            ContentLoadResult content = ContentLoader.Load(new DirectoryContentSource("Content"));
            if (!content.IsLoaded)
            {
                return "Die Inhalte haben Fehler:\n" + content.Problems.Format();
            }

            DeleteFolder(TestFolder);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Setup.ScenePath },
                locationPathName = TestFolder + "/" + GameName + ".exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors > 0)
            {
                return "Unity meldet " + report.summary.totalErrors + " Fehler; Einzelheiten im Protokoll des Editors.";
            }

            string brokenShader = FindBrokenShader();
            if (brokenShader != null)
            {
                return brokenShader;
            }

            // Unity legt Beigaben zur Fehlersuche daneben; ihr Name sagt selbst, dass sie nicht zum Spiel gehören.
            foreach (string extra in Directory.GetDirectories(TestFolder, "*DontShip*"))
            {
                Directory.Delete(extra, true);
            }

            return AddContent(content.Db) ?? RunSelfTest() ?? Publish();
        }

        // Nur ein Spiel aus diesem Projekt stört; Kopien in anderen Ordnern dürfen weiterlaufen.
        private static bool IsGameRunning()
        {
            string own = Path.GetFullPath(Root) + Path.DirectorySeparatorChar;
            foreach (Process game in Process.GetProcessesByName(GameName))
            {
                using (game)
                {
                    if (!game.HasExited && game.MainModule.FileName.StartsWith(own, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Für Unity gelingt ein Bau auch mit kaputtem Shader; im Spiel wäre dann alles rosa, und der Selbsttest sieht nichts.
        private static string FindBrokenShader()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Shader", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                foreach (ShaderMessage message in ShaderUtil.GetShaderMessages(AssetDatabase.LoadAssetAtPath<Shader>(path)))
                {
                    if (message.severity == ShaderCompilerMessageSeverity.Error)
                    {
                        return "Der Shader " + path + " hat einen Fehler in Zeile " + message.line + ": " + message.message;
                    }
                }
            }

            return null;
        }

        // Erst nach dem Bau kopiert: So importiert Unity die Dateien nicht und legt keine .meta-Dateien dafür an.
        private static string AddContent(ContentDb content)
        {
            string streaming = TestFolder + "/" + GameName + "_Data/StreamingAssets";
            CopyFolder("Content", streaming + "/Content");
            ImagePack.Replace(streaming + "/Content");
            Directory.CreateDirectory(streaming + "/music");
            foreach (MusicTrackDef track in content.Music.Tracks.All)
            {
                string source = "../music/" + track.File;
                if (!File.Exists(source))
                {
                    return "Das Musikstück " + track.File + " fehlt im Ordner music neben unity.";
                }

                File.Copy(source, streaming + "/music/" + track.File, true);
            }

            return null;
        }

        private static string RunSelfTest()
        {
            File.Delete(SelfTestLog);
            var start = new ProcessStartInfo(Path.GetFullPath(TestFolder + "/" + GameName + ".exe"),
                "-batchmode -nographics -selbsttest -logFile \"" + Path.GetFullPath(SelfTestLog) + "\"") { UseShellExecute = false };
            using (Process game = Process.Start(start))
            {
                if (!game.WaitForExit(SelfTestMilliseconds))
                {
                    game.Kill();
                    return "Der Selbsttest wurde nicht fertig. Protokoll: " + SelfTestLog;
                }

                bool isGood = game.ExitCode == 0 && File.Exists(SelfTestLog) && File.ReadAllText(SelfTestLog).Contains("SELBSTTEST OK");
                return isGood ? null : "Das gebaute Spiel hat den Selbsttest nicht bestanden. Protokoll: " + SelfTestLog;
            }
        }

        // Erst vollständig daneben, dann tauschen: Bricht das Kopieren ab, bleibt der alte Stand spielbar.
        private static string Publish()
        {
            string fresh = PlayFolder + "_neu";
            DeleteFolder(fresh);
            CopyFolder(TestFolder, fresh);
            DeleteFolder(PlayFolder);
            Directory.Move(fresh, PlayFolder);
            return null;
        }

        private static void DeleteFolder(string folder)
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }

        private static void CopyFolder(string source, string target)
        {
            Directory.CreateDirectory(target);
            foreach (string file in Directory.GetFiles(source))
            {
                File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);
            }

            foreach (string child in Directory.GetDirectories(source))
            {
                string name = Path.GetFileName(child);

                // Ein Unterstrich am Anfang heißt: Vorlage zum Kopieren, gehört nicht ins Spiel.
                if (!name.StartsWith("_", StringComparison.Ordinal))
                {
                    CopyFolder(child, target + "/" + name);
                }
            }
        }
    }
}
