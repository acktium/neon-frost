using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonFrost.Core.Content;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Content
{
    /// <summary>Prüft, dass docs/felder.md zu den Feldern passt, die der Lader wirklich liest.</summary>
    public sealed class FieldListTests
    {
        [Test]
        public void FieldListIsUpToDate()
        {
            var catalog = new FieldCatalog();
            RealContent.Load(catalog);
            string[] expected = catalog.Fields.Select(field => field.ContentKind + " " + Row(field)).ToArray();
            string[] written = Rows(File.ReadAllLines(Path.Combine(RealContent.UnityRoot, "docs", "felder.md"))).ToArray();
            Assert.That(expected.Except(written).Concat(written.Except(expected)).Take(10), Is.Empty,
                "docs/felder.md ist veraltet. Erzeuge sie neu: dotnet run --project unity/dotnet/Tools -- fields");
        }

        private static IEnumerable<string> Rows(IEnumerable<string> lines)
        {
            string kind = "";
            foreach (string line in lines)
            {
                if (line.StartsWith("## "))
                {
                    kind = line.Substring(3);
                }
                else if (line.StartsWith("| `"))
                {
                    yield return kind + " " + line;
                }
            }
        }

        private static string Row(FieldInfo field)
        {
            string required = field.IsRequired ? "ja" : "nein, sonst " + field.Fallback;
            string[] cells = { field.Type, field.Range, required, field.Description };
            return "| `" + field.Name + "` | "
                + string.Join(" | ", cells.Select(cell => cell.Replace("|", "\\|").Replace("\n", " "))) + " |";
        }
    }
}
