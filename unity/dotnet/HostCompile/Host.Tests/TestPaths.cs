using System.IO;
using NUnit.Framework;

namespace NeonFrost.Host.Tests
{
    /// <summary>Findet den Ordner Content vom Ort der Testdatei aus und legt Wegwerf-Ordner an.</summary>
    internal static class TestPaths
    {
        public static string Content
        {
            get
            {
                for (var folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); folder != null; folder = folder.Parent)
                {
                    string content = Path.Combine(folder.FullName, "Content");
                    if (Directory.Exists(Path.Combine(content, "weapons")))
                    {
                        return content;
                    }
                }

                throw new DirectoryNotFoundException("Der Ordner Content wurde nicht gefunden.");
            }
        }

        public static string NewFolder()
        {
            string folder = Path.Combine(Path.GetTempPath(), "neonfrost-test-" + Path.GetRandomFileName());
            Directory.CreateDirectory(folder);
            return folder;
        }
    }
}
