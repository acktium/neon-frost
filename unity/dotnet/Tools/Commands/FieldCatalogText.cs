using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NeonFrost.Core.Content;

namespace NeonFrost.Tools.Commands
{
    /// <summary>Formt aus dem Feldkatalog eine Markdown-Liste mit einer Tabelle je Art von Inhalt.</summary>
    internal static class FieldCatalogText
    {
        public static string Write(FieldCatalog catalog)
        {
            var text = new StringBuilder();
            text.Append("# Alle Felder der Inhaltsdateien\n\n");
            text.Append("ERZEUGT mit `Tools fields`. Nicht von Hand ändern: Die Angaben stehen beim Lesen des Feldes im Code.\n");
            IEnumerable<IGrouping<string, FieldInfo>> kinds = catalog.Fields
                .GroupBy(field => field.ContentKind)
                .OrderBy(group => group.Key, StringComparer.Ordinal);
            foreach (IGrouping<string, FieldInfo> kind in kinds)
            {
                text.Append("\n## ").Append(kind.Key).Append("\n\n");
                text.Append("| Feld | Art | Erlaubt | Pflicht | Bedeutung |\n|---|---|---|---|---|\n");
                foreach (FieldInfo field in kind)
                {
                    string required = field.IsRequired ? "ja" : "nein, sonst " + field.Fallback;
                    text.Append("| `").Append(field.Name).Append("` | ").Append(Cell(field.Type)).Append(" | ")
                        .Append(Cell(field.Range)).Append(" | ").Append(Cell(required)).Append(" | ")
                        .Append(Cell(field.Description)).Append(" |\n");
                }
            }

            return text.ToString();
        }

        private static string Cell(string value)
        {
            return value.Replace("|", "\\|").Replace("\n", " ");
        }
    }
}
