using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Blocks
{
    /// <summary>
    /// Beschreibt ein Feld eines geplanten Bausteins: Name mit Einheit, Grenzen und deutsche Bedeutung.
    /// Beim Programmieren des Bausteins wird daraus der gleichnamige Aufruf am FieldReader.
    /// </summary>
    public sealed class PlannedField
    {
        private readonly Action<FieldReader> read;

        private PlannedField(string name, string description, Action<FieldReader> read)
        {
            Name = name;
            Description = description;
            this.read = read;
        }

        public string Name { get; }
        public string Description { get; }

        public static PlannedField Number(string name, float min, float max, string description)
        {
            return new PlannedField(name, description, r => r.Float(name, min, max, description));
        }

        public static PlannedField NumberOr(string name, float min, float max, float fallback, string description)
        {
            return new PlannedField(name, description, r => r.FloatOr(name, min, max, fallback, description));
        }

        public static PlannedField Count(string name, int min, int max, string description)
        {
            return new PlannedField(name, description, r => r.Int(name, min, max, description));
        }

        public static PlannedField CountOr(string name, int min, int max, int fallback, string description)
        {
            return new PlannedField(name, description, r => r.IntOr(name, min, max, fallback, description));
        }

        public static PlannedField Flag(string name, string description)
        {
            return new PlannedField(name, description, r => r.Bool(name, description));
        }

        public static PlannedField FlagOr(string name, bool fallback, string description)
        {
            return new PlannedField(name, description, r => r.BoolOr(name, fallback, description));
        }

        public static PlannedField Choice<T>(string name, string description) where T : struct, Enum
        {
            return new PlannedField(name, description, r => r.Enum<T>(name, description));
        }

        public static PlannedField Key(string name, string targetKind, string description)
        {
            return new PlannedField(name, description, r => r.Key(name, targetKind, description));
        }

        public static PlannedField Keys(string name, string targetKind, int minCount, int maxCount, string description)
        {
            return new PlannedField(name, description, r => r.KeyList(name, targetKind, minCount, maxCount, description));
        }

        public void Read(FieldReader reader)
        {
            read(reader);
        }
    }

    /// <summary>Beschreibt einen geplanten Baustein: Typname, deutscher Zweck und Felder.</summary>
    public sealed class PlannedBlock
    {
        public PlannedBlock(string typeName, string description, params PlannedField[] fields)
        {
            TypeName = typeName;
            Description = description;
            Fields = fields;
        }

        public string TypeName { get; }
        public string Description { get; }
        public IReadOnlyList<PlannedField> Fields { get; }

        public void Check(FieldReader reader)
        {
            foreach (PlannedField field in Fields)
            {
                field.Read(reader);
            }
        }
    }
}
