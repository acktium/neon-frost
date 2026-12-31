using System;
using System.Collections.Generic;

namespace NeonFrost.Core.Content
{
    /// <summary>Beschreibt ein lesbares JSON-Feld für die erzeugte Feldliste docs/felder.md.</summary>
    public sealed class FieldInfo
    {
        public FieldInfo(string contentKind, string name, string type, string range, string fallback, string description)
        {
            ContentKind = contentKind;
            Name = name;
            Type = type;
            Range = range;
            Fallback = fallback;
            Description = description;
        }

        /// <summary>Art des Inhalts: Ordnername (weapons) oder Baustein (Trefferwirkung stun).</summary>
        public string ContentKind { get; }

        /// <summary>Feldname; Listen tragen eckige Klammern: onHit[].seconds.</summary>
        public string Name { get; }

        public string Type { get; }
        public string Range { get; }

        /// <summary>Vorgabewert eines freiwilligen Feldes; null heißt Pflichtfeld.</summary>
        public string Fallback { get; }

        public string Description { get; }
        public bool IsRequired => Fallback == null;

        internal bool SameAs(FieldInfo other)
        {
            return Type == other.Type && Range == other.Range && Fallback == other.Fallback && Description == other.Description;
        }
    }

    /// <summary>Merkt sich jedes Feld, das ein FieldReader gelesen hat, in der Reihenfolge des ersten Lesens.</summary>
    public sealed class FieldCatalog
    {
        private readonly List<FieldInfo> fields = new List<FieldInfo>();
        private readonly Dictionary<string, List<FieldInfo>> byKey = new Dictionary<string, List<FieldInfo>>(StringComparer.Ordinal);

        public IReadOnlyList<FieldInfo> Fields => fields;

        /// <summary>
        /// Trägt ein Feld ein. Gleiche Angaben zählen einmal; liest anderer Code dasselbe Feld mit anderen Grenzen,
        /// stehen beide Fassungen in der Liste, damit der Widerspruch auffällt.
        /// </summary>
        public void Register(FieldInfo field)
        {
            string key = field.ContentKind + "\n" + field.Name;
            if (!byKey.TryGetValue(key, out List<FieldInfo> known))
            {
                known = new List<FieldInfo>();
                byKey.Add(key, known);
            }

            foreach (FieldInfo other in known)
            {
                if (other.SameAs(field))
                {
                    return;
                }
            }

            known.Add(field);
            fields.Add(field);
        }
    }
}
