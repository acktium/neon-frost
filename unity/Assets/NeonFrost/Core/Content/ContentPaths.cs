using System;
using System.Collections.Generic;
using System.IO;

namespace NeonFrost.Core.Content
{
    /// <summary>Filtert Pfadlisten für alle Inhaltsquellen gleich.</summary>
    internal static class ContentPaths
    {
        public static IReadOnlyList<string> Select(IEnumerable<string> paths, string folder, string extension)
        {
            string prefix = folder.Trim('/');
            prefix = prefix.Length == 0 ? "" : prefix + "/";
            var result = new List<string>();
            foreach (string path in paths)
            {
                if (path.StartsWith(prefix, StringComparison.Ordinal)
                    && path.EndsWith(extension, StringComparison.Ordinal)
                    && !IsTemplate(path.Substring(prefix.Length)))
                {
                    result.Add(path);
                }
            }

            result.Sort(StringComparer.Ordinal);
            return result;
        }

        /// <summary>Pfad einer Datei ab dem Inhaltsordner, mit "/" als Trenner.</summary>
        public static string Inside(string root, string file)
        {
            int prefix = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Length + 1;
            return file.Substring(prefix).Replace(Path.DirectorySeparatorChar, '/');
        }

        private static bool IsTemplate(string relative)
        {
            return relative.StartsWith("_", StringComparison.Ordinal) || relative.Contains("/_");
        }
    }
}
