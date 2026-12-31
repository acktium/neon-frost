using System;
using System.Collections.Generic;

namespace NeonFrost.Core.Content
{
    /// <summary>Hält einen gelesenen Verweis auf anderen Inhalt samt Fundstelle, bis alles geladen ist.</summary>
    public sealed class KeyReference
    {
        public KeyReference(string targetKind, string key, string file, int line, string field)
        {
            TargetKind = targetKind;
            Key = key;
            File = file;
            Line = line;
            Field = field;
        }

        /// <summary>Art des Ziels, zugleich Ordnername unter Content: weapons, sprites, sounds ...</summary>
        public string TargetKind { get; }

        public string Key { get; }
        public string File { get; }
        public int Line { get; }
        public string Field { get; }
    }

    /// <summary>Sammelt Verweise beim Lesen und prüft sie nach dem Laden gegen die vorhandenen Kennungen.</summary>
    public sealed class KeyReferences
    {
        private readonly List<KeyReference> items = new List<KeyReference>();

        public IReadOnlyList<KeyReference> Items => items;

        public void Add(KeyReference reference)
        {
            items.Add(reference);
        }

        /// <summary>
        /// Meldet jeden Verweis ohne Ziel. knownKeys liefert zu einer Zielart alle Kennungen;
        /// null heißt "diese Art gibt es nicht" und ist ein Programmierfehler.
        /// </summary>
        public void Check(Func<string, IReadOnlyCollection<string>> knownKeys, ProblemList problems)
        {
            var sets = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (KeyReference reference in items)
            {
                IReadOnlyCollection<string> known = knownKeys(reference.TargetKind);
                if (known == null)
                {
                    throw new InvalidOperationException("Unbekannte Zielart \"" + reference.TargetKind + "\" bei Feld "
                        + reference.Field + " in " + reference.File + ".");
                }

                if (!sets.TryGetValue(reference.TargetKind, out HashSet<string> set))
                {
                    set = new HashSet<string>(known, StringComparer.Ordinal);
                    sets.Add(reference.TargetKind, set);
                }

                if (!set.Contains(reference.Key))
                {
                    problems.Add(ProblemFactory.MissingReference(reference.File, reference.Line, reference.Field,
                        reference.TargetKind, reference.Key, Suggestion.Find(reference.Key, known)));
                }
            }
        }
    }
}
