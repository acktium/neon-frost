using System;
using System.Collections.Generic;

namespace NeonFrost.Core.Content
{
    /// <summary>Weiß nach dem Lesen, welche Kennungen es je Zielart gibt, und prüft alle Verweise dagegen.</summary>
    internal sealed class KnownKeys
    {
        // IReadOnlyList statt Array, weil A4 jetzt auch beschreibbare static-Arrays meldet.
        private static readonly IReadOnlyList<string> LoosePickups = new[] { "ammo", "credits", "datachip", "mod" };

        private readonly Dictionary<string, IReadOnlyList<string>> byKind =
            new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);

        /// <summary>null heißt: Die Quelle dieser Art ist kaputt und schon gemeldet; Verweise dorthin werden nicht geprüft.</summary>
        public void Set(string kind, IReadOnlyList<string> ids)
        {
            if (ids != null)
            {
                byKind[kind] = ids;
            }
        }

        public void CheckReferences(ContentReadContext context)
        {
            Combine(ContentKinds.Actors, ContentKinds.Enemies, ContentKinds.Bosses);
            Combine(ContentKinds.Pickups, ContentKinds.Items, ContentKinds.Weapons);
            var pickups = new List<string>(byKind[ContentKinds.Pickups]);
            pickups.AddRange(LoosePickups);
            byKind[ContentKinds.Pickups] = pickups;

            var checkable = new KeyReferences();
            foreach (KeyReference reference in context.References.Items)
            {
                if (byKind.ContainsKey(reference.TargetKind) || !IsFromSingleFile(reference.TargetKind))
                {
                    checkable.Add(reference);
                }
            }

            checkable.Check(kind => byKind.TryGetValue(kind, out IReadOnlyList<string> ids) ? ids : null, context.Problems);
        }

        // Diese Arten stehen zusammen in einer Datei; ist sie kaputt, fehlen alle Kennungen auf einmal.
        private static bool IsFromSingleFile(string kind)
        {
            return kind == ContentKinds.Sprites || kind == ContentKinds.Characters || kind == ContentKinds.Sounds
                || kind == ContentKinds.Music || kind == ContentKinds.Tiles || kind == ContentKinds.PsychoAbilities;
        }

        private void Combine(string target, string first, string second)
        {
            var all = new List<string>(byKind[first]);
            all.AddRange(byKind[second]);
            byKind[target] = all;
        }
    }
}
