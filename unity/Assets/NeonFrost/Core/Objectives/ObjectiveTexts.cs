using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Objectives
{
    /// <summary>
    /// Macht aus den Texten in Content/objectives Titel und Beschreibung eines Auftrags. Das ist die einzige Quelle; Karten
    /// nennen nur Art, Marke und Ziel. Welche Fassung erscheint, hängt allein von Lauf und Auftrag ab.
    /// </summary>
    internal static class ObjectiveTexts
    {
        private const string TargetPlaceholder = "{target}";
        private const string TargetNames = "names.targets";

        // Eigene Abzweigung des Zufalls, damit ein weiterer Text keinen anderen Wurf der Ebene verschiebt.
        private const ulong TextStream = 90000UL;

        /// <summary>Setzt Titel und Beschreibung und gibt namenlosen Zielpersonen einen Namen.</summary>
        public static void Fill(FloorContext c, Objective objective)
        {
            Rng rng = c.Outfit.Fork(TextStream + (ulong)objective.Id);
            string title = rng.Pick(objective.Def.TitlesOf(c.Floor.Season));
            string description = rng.Pick(objective.Def.DescriptionsOf(c.Floor.Season));
            if (title.Contains(TargetPlaceholder) || description.Contains(TargetPlaceholder))
            {
                string name = NameTarget(c, objective, rng);
                title = title.Replace(TargetPlaceholder, name);
                description = description.Replace(TargetPlaceholder, name);
            }

            objective.Title = title;
            objective.Description = description;
        }

        private static string NameTarget(FloorContext c, Objective objective, Rng rng)
        {
            Npc target = objective.TargetList.Count > 0 ? c.Floor.FindNpc(objective.TargetList[0]) : null;
            if (target == null)
            {
                return objective.Def.Name;
            }

            // Solange die Figur nur nach ihrer Art heißt ("Schütze"), bekommt sie einen Eigennamen; Bosse haben schon einen.
            if (!target.IsBoss && target.Name == target.Enemy.Name)
            {
                IReadOnlyList<string> names = c.Content.Texts.All(TargetNames);
                target.Name = rng.Pick(names);
            }

            return target.Name;
        }
    }
}
