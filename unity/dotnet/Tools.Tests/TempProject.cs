using System;
using System.IO;
using System.Text.RegularExpressions;
using NeonFrost.Tools.Commands;

namespace NeonFrost.Tools.Tests
{
    /// <summary>
    /// Kopie der Inhalte in einem Wegwerf-Ordner. Bilder und Klänge sind dort leere Dateien: Der Lader prüft nur, ob es sie gibt.
    /// </summary>
    internal sealed class TempProject : IDisposable
    {
        private static readonly Regex FirstLevels = new Regex("\"levels\": \\[\\s*\"([^\"]+)\"[^\\]]*\\]");

        private readonly string root = Path.Combine(Path.GetTempPath(), "neonfrost-" + Guid.NewGuid().ToString("N"));

        public TempProject()
        {
            string source = Path.Combine(ToolContext.FindUnityRoot(AppContext.BaseDirectory), "Content");
            foreach (string file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
            {
                if (Path.GetDirectoryName(file).EndsWith("levels", StringComparison.Ordinal))
                {
                    continue;
                }

                string target = Path.Combine(root, "Content", Path.GetRelativePath(source, file));
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                if (file.EndsWith(".json", StringComparison.Ordinal))
                {
                    File.Copy(file, target);
                }
                else
                {
                    File.Create(target).Dispose();
                }
            }

            KeepOneLevelPerFloor(source);
        }

        // Die 50 Karten kosten fast die ganze Ladezeit. Je Ebene und Etage genügt hier die erste; die übrigen prüft die Stufe Inhalte.
        private void KeepOneLevelPerFloor(string source)
        {
            Directory.CreateDirectory(Path.Combine(root, "Content", "levels"));
            foreach (string file in Directory.GetFiles(Path.Combine(root, "Content", "floors"), "*.json"))
            {
                string text = File.ReadAllText(file);
                File.WriteAllText(file, FirstLevels.Replace(text, "\"levels\": [\"$1\"]"));
                foreach (Match match in FirstLevels.Matches(text))
                {
                    string name = match.Groups[1].Value + ".json";
                    File.Copy(Path.Combine(source, "levels", name), Path.Combine(root, "Content", "levels", name));
                }
            }
        }

        /// <summary>Führt einen Befehl der Werkzeuge aus, so wie ihn ein Rezept nennt.</summary>
        public (int ExitCode, string Output) Run(string command)
        {
            var output = new StringWriter();
            int exitCode = CommandList.Run(command.Split(' '), new ToolContext(root, output));
            return (exitCode, output.ToString());
        }

        public string Read(string contentPath)
        {
            return File.ReadAllText(Path.Combine(root, "Content", contentPath));
        }

        public void Write(string contentPath, string text)
        {
            File.WriteAllText(Path.Combine(root, "Content", contentPath), text);
        }

        public void Dispose()
        {
            Directory.Delete(root, true);
        }
    }
}
