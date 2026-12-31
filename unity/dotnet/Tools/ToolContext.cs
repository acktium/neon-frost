using System;
using System.IO;

namespace NeonFrost.Tools
{
    /// <summary>Gibt Befehlen den Projektordner und den Ausgabekanal.</summary>
    internal sealed class ToolContext
    {
        public ToolContext(string unityRoot, TextWriter output)
        {
            UnityRoot = unityRoot;
            Out = output;
        }

        /// <summary>Voller Pfad des Ordners unity; nur zum Lesen von Dateien, nie ausgeben (W-29).</summary>
        public string UnityRoot { get; }

        public TextWriter Out { get; }

        public string DotnetFolder => Path.Combine(UnityRoot, "dotnet");
        public string ContentFolder => Path.Combine(UnityRoot, "Content");

        /// <summary>Sucht vom Startordner aufwärts den Ordner, der die dotnet-Lösung und die Unity-Quellen enthält.</summary>
        public static string FindUnityRoot(string start)
        {
            for (DirectoryInfo folder = new DirectoryInfo(start); folder != null; folder = folder.Parent)
            {
                if (File.Exists(Path.Combine(folder.FullName, "dotnet", "NeonFrost.sln"))
                    && Directory.Exists(Path.Combine(folder.FullName, "Assets", "NeonFrost")))
                {
                    return folder.FullName;
                }
            }

            throw new InvalidOperationException("Der Projektordner unity wurde nicht gefunden (gesucht: dotnet/NeonFrost.sln).");
        }
    }
}
