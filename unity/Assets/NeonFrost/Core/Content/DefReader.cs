using System.Collections.Generic;
using NeonFrost.Core.Defs.Blocks;

namespace NeonFrost.Core.Content
{
    /// <summary>Gibt dem Leser eines Inhalts alles in die Hand: Felder, Kennung, Bausteine und Beschreibungstexte.</summary>
    public sealed class DefReader
    {
        private readonly BlockReader blocks;
        private readonly Placeholders placeholders;

        internal DefReader(FieldReader fields, string id, BlockReader blocks, IReadOnlyDictionary<string, object> sharedNumbers)
        {
            Fields = fields;
            Id = id;
            this.blocks = blocks;
            placeholders = new Placeholders(sharedNumbers).WithNumbersOf(fields.Source);
        }

        public FieldReader Fields { get; }
        public string Id { get; }

        /// <summary>Spieltext mit Platzhaltern; zurück kommt der gefüllte Text. Nackte Ziffern sind Fehler (W-19).</summary>
        public string Describe(string name, string description)
        {
            return Fill(name, Fields.Text(name, description));
        }

        /// <summary>Liste von Spieltexten, in der zusätzlich ein Platzhalter erlaubt ist, den erst das Spiel füllt.</summary>
        public IReadOnlyList<string> DescribeList(string name, int minCount, int maxCount, string runtimeName, string description)
        {
            placeholders.WithRuntime(runtimeName);
            var result = new List<string>();
            foreach (string text in Fields.TextList(name, minCount, maxCount, description))
            {
                result.Add(Fill(name, text));
            }

            return result;
        }

        public BlockSpec Block(string name, BlockFamily family, string description)
        {
            return blocks.One(Fields, name, family, description);
        }

        public IReadOnlyList<BlockSpec> Blocks(string name, BlockFamily family, int maxCount, string description)
        {
            return blocks.ListOrEmpty(Fields, name, family, maxCount, description);
        }

        /// <summary>Wie Blocks, aber an einem Unterobjekt.</summary>
        public IReadOnlyList<BlockSpec> BlocksOf(FieldReader owner, string name, BlockFamily family, int minCount, int maxCount,
            string description)
        {
            return blocks.List(owner, name, family, minCount, maxCount, description);
        }

        private string Fill(string name, string text)
        {
            return TextTemplate.Fill(text, placeholders, Fields.File, Fields.LineOf(name), Fields.PathOf(name), Fields.Context.Problems);
        }
    }
}
