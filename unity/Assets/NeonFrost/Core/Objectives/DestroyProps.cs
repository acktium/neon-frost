using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Objectives
{
    /// <summary>Erledigt, wenn alle markierten Dinge zerstört sind; auf welchem Weg, ist gleich.</summary>
    internal sealed class DestroyProps : ObjectiveGoal
    {
        public DestroyProps(FieldReader r)
        {
            // Nur zur Prüfung der Daten: Welche Dinge gemeint sind, steht in der Karte.
            r.Key("prop", ContentKinds.Props, "Art der Ziele");
        }

        public override void Step(FloorContext c, Objective objective)
        {
            int destroyed = 0;
            for (int i = 0; i < objective.TargetList.Count; i++)
            {
                destroyed += c.Floor.FindProp(objective.TargetList[i]).IsDestroyed ? 1 : 0;
            }

            ObjectiveTargets.SetProgress(objective, destroyed);
        }

        public override bool TryFindGoal(FloorState floor, Objective objective, out Vec2 pos)
        {
            for (int i = 0; i < objective.TargetList.Count; i++)
            {
                Prop prop = floor.FindProp(objective.TargetList[i]);
                if (!prop.IsDestroyed)
                {
                    pos = prop.Pos;
                    return true;
                }
            }

            pos = default;
            return false;
        }
    }
}
