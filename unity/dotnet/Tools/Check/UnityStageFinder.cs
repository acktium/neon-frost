using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace NeonFrost.Tools.Check
{
    /// <summary>
    /// Sucht ein installiertes Unity der Reihe nach in: NF_UNITY, dem Ordner des Unity Hub, "Programme/Unity 6000.7..." (so legt
    /// es das einzelne Installationsprogramm ab) und der Liste der Installationen in Windows. BAUEN.bat sucht genauso.
    /// </summary>
    internal static class UnityStageFinder
    {
        public const string Version = "6000.7";

        private const string InstallerKey = @"SOFTWARE\Unity Technologies\Installer";
        private const string InstallerValue = "Location x64";

        // Neuere Fassungen haben die DLLs schon einmal verschoben; darum mehrere Orte.
        private static readonly string[] ManagedFolders = { "Data/Managed/UnityEngine", "Data/Resources/Scripting/Managed/UnityEngine" };

        /// <summary>Ordner mit den DLLs von Unity; null, wenn es kein passendes Unity gibt.</summary>
        public static string FindManaged()
        {
            string chosen = Environment.GetEnvironmentVariable("NF_UNITY");
            if (!string.IsNullOrEmpty(chosen))
            {
                return ManagedIn(File.Exists(chosen) ? Path.GetDirectoryName(chosen) : chosen);
            }

            string programs = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            return InFolder(Path.Combine(programs, "Unity", "Hub", "Editor"), Version + ".*")
                .Concat(InFolder(programs, "Unity " + Version + "*"))
                .Concat(Installed())
                .Select(folder => ManagedIn(Path.Combine(folder, "Editor")))
                .FirstOrDefault(folder => folder != null);
        }

        /// <summary>Passende Unterordner, die neueste Fassung zuerst; leer, wenn es den Ordner nicht gibt.</summary>
        internal static IEnumerable<string> InFolder(string parent, string pattern)
        {
            return Directory.Exists(parent)
                ? Directory.GetDirectories(parent, pattern).OrderByDescending(Newness, StringComparer.Ordinal)
                : Enumerable.Empty<string>();
        }

        // Zahlen auf gleiche Länge gebracht: Sonst käme 6000.7.10 vor 6000.7.9.
        private static string Newness(string folder)
        {
            const int digits = 6;
            string[] parts = Path.GetFileName(folder).Split('.', 'f', ' ');
            return string.Join(".", parts.Select(part => part.PadLeft(digits, '0')));
        }

        private static IEnumerable<string> Installed()
        {
            if (!OperatingSystem.IsWindows())
            {
                yield break;
            }

            using (RegistryKey list = Registry.LocalMachine.OpenSubKey(InstallerKey))
            {
                foreach (string name in list?.GetSubKeyNames() ?? Array.Empty<string>())
                {
                    using (RegistryKey entry = name.Contains(Version + ".") ? list.OpenSubKey(name) : null)
                    {
                        if (entry?.GetValue(InstallerValue) is string folder)
                        {
                            yield return folder;
                        }
                    }
                }
            }
        }

        private static string ManagedIn(string editor)
        {
            return ManagedFolders.Select(folder => Path.Combine(editor, folder))
                .FirstOrDefault(folder => File.Exists(Path.Combine(folder, "UnityEngine.CoreModule.dll")));
        }
    }
}
