using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs
{
    /// <summary>Gemeinsamer Teil aller Inhalte: die Kennung, die zugleich der Dateiname ist.</summary>
    public abstract class Def
    {
        protected Def(string id)
        {
            Id = id;
        }

        public string Id { get; }

        public override string ToString()
        {
            return GetType().Name + " " + Id;
        }
    }

    /// <summary>Hält alle Inhalte einer Art, nach Kennung sortiert und schnell auffindbar.</summary>
    public sealed class DefTable<T> where T : Def
    {
        private readonly Dictionary<string, T> byId = new Dictionary<string, T>(StringComparer.Ordinal);
        private readonly List<string> ids = new List<string>();

        /// <param name="kind">Ordnername der Art, nur für Fehlermeldungen.</param>
        public DefTable(string kind, IEnumerable<T> defs)
        {
            Kind = kind;
            var sorted = new List<T>(defs);
            sorted.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            foreach (T def in sorted)
            {
                byId.Add(def.Id, def);
                ids.Add(def.Id);
            }

            All = sorted;
        }

        public string Kind { get; }
        public int Count => All.Count;

        /// <summary>Aufsteigend nach Kennung.</summary>
        public IReadOnlyList<T> All { get; }

        public IReadOnlyList<string> Ids => ids;

        /// <summary>Inhalt zu einer Kennung; eine unbekannte Kennung ist ein Programmierfehler.</summary>
        public T this[string id] => byId.TryGetValue(id, out T def)
            ? def
            : throw new KeyNotFoundException("\"" + id + "\" gibt es unter " + Kind + " nicht."
                + (Suggestion.Find(id, ids) is string near ? " Meintest du \"" + near + "\"?" : ""));

        public bool Contains(string id)
        {
            return byId.ContainsKey(id);
        }
    }
}
