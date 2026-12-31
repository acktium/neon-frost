using System;
using System.Collections.Generic;
using System.IO;
using NeonFrost.Core.Content;

namespace NeonFrost.Tools.Authoring
{
    /// <summary>
    /// Druckt jedes Feld einer Inhaltsdatei mit Wert, Bedeutung und Grenzen. Bedeutung und Grenzen kommen aus dem Feldkatalog,
    /// den der Lader beim Lesen gefüllt hat: Es gibt keine zweite Beschreibung.
    /// </summary>
    internal sealed class FieldSheet
    {
        private const int NameWidth = 34;
        private const int ValueWidth = 26;

        // Karten haben Hunderte Figuren und Möbel; nach so vielen Einträgen weiß man, wie die Liste aussieht.
        private const int MaxShownEntries = 8;

        private readonly TextWriter output;
        private readonly Dictionary<string, List<FieldInfo>> byKind = new Dictionary<string, List<FieldInfo>>(StringComparer.Ordinal);

        public FieldSheet(FieldCatalog catalog, TextWriter output)
        {
            this.output = output;
            foreach (FieldInfo field in catalog.Fields)
            {
                if (!byKind.TryGetValue(field.ContentKind, out List<FieldInfo> fields))
                {
                    fields = new List<FieldInfo>();
                    byKind.Add(field.ContentKind, fields);
                }

                fields.Add(field);
            }
        }

        /// <param name="kind">Überschrift in der Feldliste: weapons, tuning/combat ...</param>
        public void Write(JsonValue root, string kind)
        {
            WriteObject(root, kind, "", "  ");
        }

        private void WriteObject(JsonValue source, string kind, string path, string indent)
        {
            foreach (JsonMember member in source.Members)
            {
                WriteMember(member, kind, path + member.Name, indent);
            }

            WriteMissing(source, kind, path, indent);
        }

        private void WriteMember(JsonMember member, string kind, string path, string indent)
        {
            JsonValue value = member.Value;
            bool isBlock = BlockType(value) != null;
            bool hasObjects = value.Kind == JsonKind.List && value.Items.Count > 0 && value.Items[0].Kind == JsonKind.Object;
            if (value.Kind != JsonKind.Object && !hasObjects)
            {
                WriteLine(indent + member.Name, Show(value), Find(kind, path));
                return;
            }

            WriteLine(indent + member.Name, isBlock ? BlockType(value) : "", Find(kind, path));
            if (!hasObjects)
            {
                WriteChild(value, kind, path, indent + "  ");
                return;
            }

            for (int i = 0; i < value.Items.Count && i < MaxShownEntries; i++)
            {
                output.WriteLine(indent + "  Eintrag " + (i + 1) + (BlockType(value.Items[i]) is string type ? ": " + type : ""));
                WriteChild(value.Items[i], kind, path + "[]", indent + "    ");
            }

            if (value.Items.Count > MaxShownEntries)
            {
                output.WriteLine(indent + "  ... und " + (value.Items.Count - MaxShownEntries) + " weitere Einträge");
            }
        }

        // Bausteine haben in der Feldliste einen eigenen Abschnitt "<Familie> <type>", gewöhnliche Objekte einen Pfad.
        private void WriteChild(JsonValue value, string kind, string path, string indent)
        {
            string type = BlockType(value);
            string family = type == null ? null : FamilyOf(Find(kind, path + ".type"));
            if (family != null && byKind.ContainsKey(family + " " + type))
            {
                WriteObject(value, family + " " + type, "", indent);
                return;
            }

            WriteObject(value, kind, path + ".", indent);
        }

        private void WriteMissing(JsonValue source, string kind, string path, string indent)
        {
            if (!byKind.TryGetValue(kind, out List<FieldInfo> fields))
            {
                return;
            }

            foreach (FieldInfo field in fields)
            {
                string name = field.Name.StartsWith(path, StringComparison.Ordinal) ? field.Name.Substring(path.Length) : "";
                bool isDirect = name.Length > 0 && name.IndexOf('.') < 0 && name.IndexOf('[') < 0;
                if (isDirect && !field.IsRequired && source.Find(name) == null)
                {
                    WriteLine(indent + name, "(fehlt: " + field.Fallback + ")", field);
                }
            }
        }

        private FieldInfo Find(string kind, string path)
        {
            return byKind.TryGetValue(kind, out List<FieldInfo> fields) ? fields.Find(field => field.Name == path) : null;
        }

        // Das Feld type ist beschrieben als "Art des Bausteins (Waffenverhalten)".
        private static string FamilyOf(FieldInfo type)
        {
            int open = type == null ? -1 : type.Description.IndexOf('(');
            return open < 0 ? null : type.Description.Substring(open + 1).TrimEnd(')');
        }

        private static string BlockType(JsonValue value)
        {
            JsonMember type = value.Kind == JsonKind.Object ? value.Find("type") : null;
            return type != null && type.Value.Kind == JsonKind.Text ? type.Value.Text : null;
        }

        private static string Show(JsonValue value)
        {
            if (value.Kind == JsonKind.Text)
            {
                return "\"" + value.Text + "\"";
            }

            if (value.Kind != JsonKind.List)
            {
                return value.Kind == JsonKind.Bool ? (value.Bool ? "ja (true)" : "nein (false)") : value.Describe();
            }

            var items = new List<string>();
            foreach (JsonValue item in value.Items)
            {
                items.Add(Show(item));
            }

            return "[" + string.Join("; ", items) + "]";
        }

        private void WriteLine(string name, string value, FieldInfo field)
        {
            string left = name.PadRight(NameWidth) + " " + value;
            string text = field == null ? "" : field.Description;
            bool hasRange = field != null && field.Type != "Objekt" && field.Type != "Text" && field.Type != "Ja/Nein";
            text += hasRange ? ". Erlaubt: " + field.Range : "";
            if (value.Length > ValueWidth)
            {
                output.WriteLine(left);
                left = "";
            }

            output.WriteLine(text.Length == 0 ? left : left.PadRight(NameWidth + ValueWidth + 2) + " " + text);
        }
    }
}
