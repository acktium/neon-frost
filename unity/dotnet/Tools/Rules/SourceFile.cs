using System;
using System.Collections.Generic;

namespace NeonFrost.Tools.Rules
{
    /// <summary>Nennt die Schicht, zu der eine Datei nach ihrem Ordner gehört.</summary>
    internal enum Layer
    {
        Core,
        Presentation,
        Host,
        Editor,
        Tools,
        Tests,
        Other
    }

    /// <summary>Hält eine Datei des Projekts: Rohtext und (bei C#) dieselbe Fassung ohne Kommentare und Zeichenketten.</summary>
    internal sealed class SourceFile
    {
        private readonly int[] lineStarts;

        public SourceFile(string path, string text)
        {
            Path = path;
            Text = text;
            IsCSharp = path.EndsWith(".cs", StringComparison.Ordinal);
            Layer = LayerOf(path);
            Code = IsCSharp ? SourceMask.Hide(text) : "";
            var starts = new List<int> { 0 };
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '\n')
                {
                    starts.Add(i + 1);
                }
            }

            lineStarts = starts.ToArray();
        }

        /// <summary>Pfad ab dem Ordner unity, mit Schrägstrichen.</summary>
        public string Path { get; }

        public string Text { get; }

        /// <summary>Gleich lang wie Text; Kommentare, Zeichenketten und Zeichen sind durch Leerzeichen ersetzt.</summary>
        public string Code { get; }

        public bool IsCSharp { get; }
        public Layer Layer { get; }

        /// <summary>Zahl der Zeilen; ein Zeilenende am Dateiende eröffnet keine neue Zeile.</summary>
        public int LineCount => Text.Length == 0 ? 0 : lineStarts.Length - (Text[Text.Length - 1] == '\n' ? 1 : 0);

        public bool IsGameCode => IsCSharp && (Layer == Layer.Core || Layer == Layer.Presentation || Layer == Layer.Host);

        /// <summary>Zeile (ab 1) zu einer Stelle im Text.</summary>
        public int LineAt(int index)
        {
            int found = Array.BinarySearch(lineStarts, index);
            return found >= 0 ? found + 1 : ~found;
        }

        public string LineText(int line)
        {
            int start = lineStarts[line - 1];
            int end = line < lineStarts.Length ? lineStarts[line] : Text.Length;
            return Text.Substring(start, end - start).TrimEnd('\r', '\n');
        }

        private static Layer LayerOf(string path)
        {
            if (path.StartsWith("Assets/NeonFrost/Core/", StringComparison.Ordinal))
            {
                return Layer.Core;
            }

            if (path.StartsWith("Assets/NeonFrost/Presentation/", StringComparison.Ordinal))
            {
                return Layer.Presentation;
            }

            if (path.StartsWith("Assets/NeonFrost/Host/", StringComparison.Ordinal))
            {
                return Layer.Host;
            }

            if (path.StartsWith("Assets/NeonFrost/Editor/", StringComparison.Ordinal))
            {
                return Layer.Editor;
            }

            if (path.StartsWith("dotnet/Tools/", StringComparison.Ordinal) || path.StartsWith("dotnet/Start/", StringComparison.Ordinal))
            {
                return Layer.Tools;
            }

            return path.StartsWith("dotnet/", StringComparison.Ordinal) && path.Contains(".Tests/") ? Layer.Tests : Layer.Other;
        }
    }
}
