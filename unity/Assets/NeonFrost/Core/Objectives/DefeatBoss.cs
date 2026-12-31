using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Objectives
{
    /// <summary>Erledigt, wenn der Boss der Ebene besiegt ist.</summary>
    internal sealed class DefeatBoss : ObjectiveGoal
    {
        public DefeatBoss(FieldReader r)
        {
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
