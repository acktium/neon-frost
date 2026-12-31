using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Blocks;

namespace NeonFrost.Core.Registry
{
    /// <summary>Beantwortet für eine Familie, welche Bausteine programmiert sind, ohne ihren Typ zu kennen.</summary>
    internal interface IBlockRegistry
    {
        BlockFamily Family { get; }

        /// <summary>Typnamen in der Reihenfolge der Registrierung.</summary>
        IReadOnlyList<string> TypeNames { get; }

        /// <summary>C#-Klasse zu einem Typnamen; nur für den Vertragstest.</summary>
        IReadOnlyList<Type> BlockTypes { get; }

        bool Contains(string typeName);

        /// <summary>Liest die Felder zur Prüfung: baut den Baustein und wirft ihn weg.</summary>
        void Check(string typeName, FieldReader reader);
    }

    /// <summary>
    /// Baut die Bausteine einer Familie aus ihren JSON-Feldern. Je Baustein genau eine Zeile in der Registry-Datei:
    /// Register("stun", r => new Stun(r)).
    /// </summary>
    internal sealed class BlockRegistry<T> : IBlockRegistry where T : class
    {
        private readonly Dictionary<string, Func<FieldReader, T>> factories =
            new Dictionary<string, Func<FieldReader, T>>(StringComparer.Ordinal);

        private readonly List<string> names = new List<string>();
        private readonly List<Type> types = new List<Type>();

        public BlockRegistry(BlockFamily family)
        {
            Family = family;
        }

        public BlockFamily Family { get; }
        public IReadOnlyList<string> TypeNames => names;
        public IReadOnlyList<Type> BlockTypes => types;

        /// <summary>Trägt einen Baustein ein. Der Konstruktor von TBlock liest alle seine Felder, außer "type".</summary>
        public BlockRegistry<T> Register<TBlock>(string typeName, Func<FieldReader, TBlock> create) where TBlock : T
        {
            factories.Add(typeName, r => create(r));
            names.Add(typeName);
            types.Add(typeof(TBlock));
            return this;
        }

        public bool Contains(string typeName)
        {
            return factories.ContainsKey(typeName);
        }

        public void Check(string typeName, FieldReader reader)
        {
            factories[typeName](reader);
        }

        /// <summary>Baut den Baustein; null, wenn sein Typ noch nicht programmiert ist.</summary>
        public T CreateOrNull(BlockSpec spec)
        {
            if (!factories.TryGetValue(spec.TypeName, out Func<FieldReader, T> create))
            {
                return null;
            }

            FieldReader reader = spec.OpenReader();
            T block = create(reader);
            reader.Finish();
            if (reader.Context.Problems.Count > 0)
            {
                // Beim Laden war alles in Ordnung: Dann liest der Konstruktor anders als bei der Prüfung.
                throw new InvalidOperationException(reader.Context.Problems.Format());
            }

            return block;
        }
    }
}
