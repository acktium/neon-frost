using System;
using System.Collections.Generic;
using System.IO;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Registry;

namespace NeonFrost.Tools.Authoring
{
    /// <summary>Warnt, wenn eine Inhaltsdatei einen Baustein nennt, den es im Programm noch nicht gibt: Er bliebe ohne Wirkung.</summary>
    internal static class UnfinishedBlocks
    {
        // In welchem Feld welche Familie steht; derselbe Typname kann in zwei Familien vorkommen (charge).
        private static readonly IReadOnlyDictionary<string, BlockFamily> FamilyByField =
            new Dictionary<string, BlockFamily>(StringComparer.Ordinal)
            {
                { "behavior", BlockFamily.Attack },
                { "onHit", BlockFamily.HitEffect },
                { "onImpact", BlockFamily.HitEffect },
                { "ability", BlockFamily.Ability },
                { "use", BlockFamily.ItemUse },
                { "goal", BlockFamily.Objective },
                { "brain", BlockFamily.Brain },
                { "attacks", BlockFamily.BossAttack },
                { "passives", BlockFamily.Passive }
            };

        public static void Write(JsonValue root, TextWriter output)
        {
            var missing = new SortedSet<string>(StringComparer.Ordinal);
            Collect(root, "", new GameBlocks(), missing);
            foreach (string name in missing)
            {
                output.WriteLine("  ACHTUNG: Der Baustein \"" + name + "\" ist noch nicht programmiert. Im Spiel wirkt er noch nicht.");
            }
        }

        private static void Collect(JsonValue value, string field, GameBlocks blocks, SortedSet<string> missing)
        {
            JsonMember type = value.Find(BlockSpec.TypeField);
            if (type != null && type.Value.Kind == JsonKind.Text && FamilyByField.TryGetValue(field, out BlockFamily family)
                && !blocks.IsProgrammed(family, type.Value.Text))
            {
                missing.Add(type.Value.Text);
            }

            foreach (JsonMember member in value.Members)
            {
                Collect(member.Value, member.Name, blocks, missing);
            }

            foreach (JsonValue item in value.Items)
            {
                Collect(item, field, blocks, missing);
            }
        }
    }
}
