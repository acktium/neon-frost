using System;
using System.Collections.Generic;

namespace NeonFrost.Core.Content
{
    /// <summary>Hält einen Listeneintrag mit seinem vollen Feldpfad und seiner Stelle in der Liste.</summary>
    internal readonly struct FieldEntry
    {
        public readonly JsonValue Value;
        public readonly string Path;
        public readonly int Index;

        public FieldEntry(JsonValue value, string path, int index)
        {
            Value = value;
            Path = path;
            Index = index;
        }
    }

    /// <summary>
    /// Holt für den FieldReader rohe Werte aus einem JSON-Objekt, prüft Vorhandensein und Art, führt den Katalog
    /// und weiß am Ende, nach welchen Feldern niemand gefragt hat.
    /// </summary>
    internal sealed class FieldAccess
    {
        private readonly JsonValue source;
        private readonly HashSet<string> known = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> knownInOrder = new List<string>();
        private bool finished;

        public FieldAccess(JsonValue source, string file, string contentKind, ContentReadContext context,
            string path, string catalogPath, bool muted)
        {
            if (source.Kind != JsonKind.Object)
            {
                throw new ArgumentException("FieldReader braucht ein JSON-Objekt, bekam " + source.Kind + ".");
            }

            this.source = source;
            File = file;
            ContentKind = contentKind;
            Context = context;
            Path = path;
            CatalogPath = catalogPath;
            IsMuted = muted;
        }

        public string File { get; }
        public ContentReadContext Context { get; }
        public string Path { get; }

        /// <summary>Wahr: Das ganze Objekt fehlt und ist schon gemeldet; seine Felder melden nichts mehr.</summary>
        public bool IsMuted { get; }

        public string ContentKind { get; set; }
        public string CatalogPath { get; set; }

        public bool Has(string name)
        {
            return source.Find(name) != null;
        }

        /// <summary>Wahr, wenn das Feld da ist und ausdrücklich null enthält. Meldet nichts an; danach Take aufrufen oder Accept.</summary>
        public bool IsNull(string name)
        {
            JsonMember member = source.Find(name);
            return member != null && member.Value.Kind == JsonKind.Null;
        }

        /// <summary>Nimmt ein Feld ohne weitere Prüfung an; für Felder, in denen null erlaubt ist.</summary>
        public void Accept(string name)
        {
            if (known.Add(name))
            {
                knownInOrder.Add(name);
            }
        }

        public string PathOf(string name)
        {
            return Path + name;
        }

        /// <summary>Meldet jedes ungelesene Feld; falsch, wenn das schon geschehen ist.</summary>
        public bool Finish()
        {
            if (finished)
            {
                return false;
            }

            finished = true;
            foreach (JsonMember member in source.Members)
            {
                if (known.Contains(member.Name))
                {
                    continue;
                }

                // Felder, die schon in der Datei stehen, sind als Vorschlag sinnlos: Sie stünden dann doppelt da.
                List<string> free = knownInOrder.FindAll(candidate => !Has(candidate));
                Context.Problems.Add(ProblemFactory.UnknownField(File, member.Line, PathOf(member.Name),
                    Suggestion.Find(member.Name, free), string.Join(", ", knownInOrder)));
            }

            return true;
        }

        // Einziger Zugang zu einem Feld: meldet es beim Katalog an, prüft Vorhandensein und Art.
        // Ergebnis null heißt: nicht benutzbar (Fehler ist gemeldet) oder freiwillig und nicht da.
        public JsonValue Take(string name, JsonKind kind, string type, string range, string fallbackText, string description)
        {
            if (finished)
            {
                throw new InvalidOperationException("Feld " + PathOf(name) + " wird nach Finish() gelesen (" + File + ").");
            }

            if (known.Add(name))
            {
                knownInOrder.Add(name);
            }

            Context.Catalog.Register(new FieldInfo(ContentKind, CatalogPath + name, type, range, fallbackText, description));
            JsonMember member = source.Find(name);
            if (member == null)
            {
                if (fallbackText == null && !IsMuted)
                {
                    Context.Problems.Add(ProblemFactory.MissingField(File, source.Line, PathOf(name), range, description));
                }

                return null;
            }

            return CheckKind(member.Value, kind, PathOf(name), description);
        }

        public List<FieldEntry> TakeList(string name, JsonKind itemKind, string type, string range, string fallbackText,
            int minCount, int maxCount, string description)
        {
            var result = new List<FieldEntry>();
            JsonValue list = Take(name, JsonKind.List, type, range, fallbackText, description);
            if (list == null)
            {
                return result;
            }

            if (list.Items.Count < minCount || list.Items.Count > maxCount)
            {
                Context.Problems.Add(ProblemFactory.BadCount(File, list.Line, PathOf(name), list.Items.Count,
                    Count(minCount, maxCount), description));
            }

            for (int i = 0; i < list.Items.Count; i++)
            {
                string itemPath = PathOf(name) + "[" + i + "]";
                JsonValue item = CheckKind(list.Items[i], itemKind, itemPath, description);
                if (item != null)
                {
                    result.Add(new FieldEntry(item, itemPath, i));
                }
            }

            return result;
        }

        public JsonValue CheckKind(JsonValue value, JsonKind kind, string fieldPath, string description)
        {
            if (value.Kind == kind)
            {
                return value;
            }

            Context.Problems.Add(ProblemFactory.WrongType(File, value.Line, fieldPath, value.Describe(), FieldRange.KindName(kind),
                description));
            return null;
        }

        public float CheckFloat(JsonValue value, float min, float max, string fieldPath, string range, string description,
            string consequence)
        {
            // Erst runden, dann vergleichen: 0.1 aus der Datei ist als double kleiner als die Grenze 0.1f.
            float number = (float)value.Number;
            if (number >= min && number <= max)
            {
                return number;
            }

            Context.Problems.Add(ProblemFactory.OutOfRange(File, value.Line, fieldPath, value.Describe(), range, description, consequence));
            return min;
        }

        public string CheckNotEmpty(JsonValue value, string fieldPath, string description)
        {
            if (value == null)
            {
                return "";
            }

            if (string.IsNullOrWhiteSpace(value.Text))
            {
                Context.Problems.Add(ProblemFactory.WrongType(File, value.Line, fieldPath, "leerer Text", "ein nicht leerer Text",
                    description));
            }

            return value.Text;
        }

        public string AddReference(JsonValue value, string targetKind, string fieldPath, string description)
        {
            string key = CheckNotEmpty(value, fieldPath, description);
            if (!string.IsNullOrWhiteSpace(key))
            {
                Context.References.Add(new KeyReference(targetKind, key, File, value.Line, fieldPath));
            }

            return key;
        }

        public static string Count(int min, int max)
        {
            return min == max ? min.ToString() : min + " bis " + max;
        }
    }
}
