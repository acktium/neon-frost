using System;
using System.Collections.Generic;
using System.IO;

namespace NeonFrost.Tools.Rules
{
    /// <summary>Hält alle Textdateien des Projekts, die die Regeln durchsuchen.</summary>
    internal sealed class SourceSet
    {
        private static readonly string[] SkippedFolders =
        {
            "Library", "Temp", "Logs", "Builds", "UserSettings", "obj", "bin", ".build", ".git", ".vs", ".idea", "TestResults",
            "__pycache__"
        };

        private static readonly string[] TextEndings =
        {
            ".cs", ".json", ".md", ".txt", ".py", ".bat", ".sh", ".asmdef", ".csproj", ".props", ".sln", ".slnf", ".yml", ".xml",
            ".csv", ".html", ".unity", ".asset", ".shader", ".meta", ".uxml", ".uss", ".gitignore", ".gitattributes", ".editorconfig"
        };

        public SourceSet(IReadOnlyList<SourceFile> files)
        {
            Files = files;
        }

        public IReadOnlyList<SourceFile> Files { get; }

        /// <summary>Liest den Ordner unity in fester Reihenfolge; Erzeugtes von Unity und dotnet bleibt außen vor.</summary>
        public static SourceSet Load(string unityRoot)
        {
            var files = new List<SourceFile>();
            Collect(unityRoot, "", files);
            files.Sort((a, b) => string.CompareOrdinal(a.Path, b.Path));
            return new SourceSet(files);
        }

        private static void Collect(string folder, string relative, List<SourceFile> files)
        {
            foreach (string file in Directory.GetFiles(folder))
            {
                string name = Path.GetFileName(file);
                if (Array.Exists(TextEndings, ending => name.EndsWith(ending, StringComparison.OrdinalIgnoreCase)))
                {
                    files.Add(new SourceFile(relative + name, File.ReadAllText(file)));
                }
            }

            foreach (string child in Directory.GetDirectories(folder))
            {
                string name = Path.GetFileName(child);
                if (Array.IndexOf(SkippedFolders, name) < 0)
                {
                    Collect(child, relative + name + "/", files);
                }
            }
        }
    }
}
