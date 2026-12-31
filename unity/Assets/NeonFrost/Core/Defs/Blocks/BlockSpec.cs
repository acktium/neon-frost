using System;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Blocks
{
    /// <summary>
    /// Hält den geprüften Verweis eines Inhalts auf einen Baustein: Familie, Typname, Felder und Fundstelle.
    /// Ein Baustein liest seine Zahlen über OpenReader() mit denselben Feldnamen wie bei der Prüfung.
    /// </summary>
    public sealed class BlockSpec
    {
        public const string TypeField = "type";

        private readonly JsonValue source;

        internal BlockSpec(BlockFamily family, string typeName, JsonValue source, string file, string field)
        {
            Family = family;
            TypeName = typeName;
            this.source = source;
            File = file;
            Field = field;
        }

        public BlockFamily Family { get; }
        public string TypeName { get; }
        public string File { get; }
        public int Line => source.Line;

        /// <summary>Feldpfad in der Datei, zum Beispiel onHit[0].</summary>
        public string Field { get; }

        /// <summary>Neuer Leser für die Felder dieses Bausteins; "type" ist schon gelesen.</summary>
        public FieldReader OpenReader()
        {
            var reader = new FieldReader(source, File, KindName(Family, TypeName), new ContentReadContext());
            reader.Text(TypeField, "Art des Bausteins");
            return reader;
        }

        public bool Has(string name)
        {
            return source.Find(name) != null;
        }

        /// <summary>Zahl aus der Datei; fehlt sie, ist das ein Programmierfehler (vorher Has fragen).</summary>
        public float Number(string name)
        {
            JsonMember member = source.Find(name)
                ?? throw new InvalidOperationException(File + ": Baustein " + TypeName + " hat kein Feld " + name + ".");
            return (float)member.Value.Number;
        }

        public float NumberOr(string name, float fallback)
        {
            return Has(name) ? Number(name) : fallback;
        }

        /// <summary>Überschrift in der Feldliste: "Trefferwirkung stun".</summary>
        internal static string KindName(BlockFamily family, string typeName)
        {
            return BlockFamilyNames.Of(family) + " " + typeName;
        }
    }
}
