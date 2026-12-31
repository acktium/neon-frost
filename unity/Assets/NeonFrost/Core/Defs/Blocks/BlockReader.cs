using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Blocks
{
    /// <summary>Liest Baustein-Verweise und prüft Typname und Felder gegen einen Katalog.</summary>
    public sealed class BlockReader
    {
        private readonly IBlockCatalog catalog;

        public BlockReader(IBlockCatalog catalog)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        /// <summary>Pflicht-Baustein; null nur nach einem gemeldeten Fehler.</summary>
        public BlockSpec One(FieldReader owner, string name, BlockFamily family, string description)
        {
            FieldReader reader = owner.Object(name, description);
            return owner.Has(name) ? Read(reader, owner.PathOf(name), family) : null;
        }

        /// <summary>Liste von Bausteinen; fehlt das Feld, ist sie leer.</summary>
        public IReadOnlyList<BlockSpec> ListOrEmpty(FieldReader owner, string name, BlockFamily family, int maxCount, string description)
        {
            return ReadAll(owner, name, family, owner.ObjectListOrEmpty(name, maxCount, description));
        }

        public IReadOnlyList<BlockSpec> List(FieldReader owner, string name, BlockFamily family, int minCount, int maxCount,
            string description)
        {
            return ReadAll(owner, name, family, owner.ObjectList(name, minCount, maxCount, description));
        }

        /// <summary>Liest einen Baustein, dessen Objekt schon geöffnet ist.</summary>
        public BlockSpec Read(FieldReader reader, string field, BlockFamily family)
        {
            // Das leere Ersatzobjekt eines fehlenden oder falschen Feldes ist schon gemeldet.
            if (reader.Access.IsMuted)
            {
                return null;
            }

            string typeName = reader.Text(BlockSpec.TypeField, "Art des Bausteins (" + BlockFamilyNames.Of(family) + ")");
            BlockCheck check = catalog.FindCheck(family, typeName);
            if (check == null)
            {
                ReportUnknown(reader, family, typeName);
                return null;
            }

            reader.SwitchCatalogKind(BlockSpec.KindName(family, typeName));
            check(reader);
            return new BlockSpec(family, typeName, reader.Source, reader.File, field);
        }

        private IReadOnlyList<BlockSpec> ReadAll(FieldReader owner, string name, BlockFamily family, IReadOnlyList<FieldReader> readers)
        {
            var result = new List<BlockSpec>();
            for (int i = 0; i < readers.Count; i++)
            {
                BlockSpec block = Read(readers[i], owner.PathOf(name) + "[" + i + "]", family);
                if (block != null)
                {
                    result.Add(block);
                }
            }

            return result;
        }

        private void ReportUnknown(FieldReader reader, BlockFamily family, string typeName)
        {
            foreach (JsonMember member in reader.Source.Members)
            {
                // Ohne Typ ist nicht bekannt, welche Felder richtig wären: nur den Typ melden, nicht jedes Feld.
                reader.Access.Accept(member.Name);
            }

            if (string.IsNullOrWhiteSpace(typeName))
            {
                return;
            }

            IReadOnlyList<string> names = catalog.TypeNames(family);
            reader.Context.Problems.Add(ProblemFactory.UnknownValue(reader.File, reader.LineOf(BlockSpec.TypeField),
                reader.PathOf(BlockSpec.TypeField), typeName, string.Join(", ", names), BlockFamilyNames.Of(family),
                Suggestion.Find(typeName, names)));
        }
    }
}
