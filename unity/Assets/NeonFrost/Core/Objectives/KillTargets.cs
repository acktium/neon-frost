using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Objectives
{
    /// <summary>Erledigt, wenn alle Zielpersonen ausgeschaltet sind. Sie sind zäher und tragen ein Implantat.</summary>
    internal sealed class KillTargets : ObjectiveGoal
    {
        private readonly float healthFactor;
        private readonly IReadOnlyList<string> affixes;

        public KillTargets(FieldReader r)
        {
            healthFactor = r.Float("targetHealthFactor", 1f, 5f, "Lebensfaktor des Ziels");
            affixes = r.KeyList("targetAffixes", ContentKinds.Affixes, 1, 7, "mögliche Implantate des Ziels");
        }

        public override void Prepare(FloorContext c, Objective objective)
        {
            base.Prepare(c, objective);
            foreach (int id in objective.TargetList)
            {
                Npc target = c.Floor.FindNpc(id);
                if (target.AffixList.Count == 0)
                {
                    AffixDef affix = c.Content.Affixes[c.Outfit.Pick(affixes)];
                    target.AffixList.Add(affix.Id);
                    PassiveService.Install(c, target, affix.Id, affix.Name, affix.Passives, isNew: true);
                }

                float health = target.MaxHealth * healthFactor;
                HealService.Initialize(target, health, health, target.Shield, target.MaxShield);
            }
        }

        public override bool IsPrey(Objective objective, Npc npc)
        {
            return objective.TargetList.Contains(npc.Id);
        }

        public override void Step(FloorContext c, Objective objective)
        {
            ObjectiveTargets.SetProgress(objective, ObjectiveTargets.CountFallen(c.Floor, objective));
        }

        public override bool TryFindGoal(FloorState floor, Objective objective, out Vec2 pos)
        {
            return ObjectiveTargets.TryFindStanding(floor, objective, out pos);
        }
    }
}
