using System;
using System.Collections.Generic;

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

        private static bool IsTemplate(string relative)
        {
            return relative.StartsWith("_", StringComparison.Ordinal) || relative.Contains("/_");
        }
    }
}
