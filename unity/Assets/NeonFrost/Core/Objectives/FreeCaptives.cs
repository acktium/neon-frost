using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Objectives
{
    /// <summary>
    /// Erledigt, wenn jede Geisel einmal angesprochen wurde (Brain.IsServed); Geleit ist nicht nötig. Stirbt eine vorher,
    /// ist der Auftrag gescheitert: Er bringt nichts, blockiert aber auch den Aufzug nicht.
    /// </summary>
    internal sealed class FreeCaptives : ObjectiveGoal
    {
        public FreeCaptives(FieldReader r)
        {
            r.Key("captive", ContentKinds.Enemies, "Art der Figur");
        }

        public override void Step(FloorContext c, Objective objective)
        {
            int free = 0;
            for (int i = 0; i < objective.TargetList.Count; i++)
            {
                Npc captive = c.Floor.FindNpc(objective.TargetList[i]);
                if (captive == null || !captive.IsStanding)
                {
                    objective.State.Status = ObjectiveStatus.Failed;
                    return;
                }

                free += captive.Brain.IsServed ? 1 : 0;
            }

            ObjectiveTargets.SetProgress(objective, free);
        }

        public override bool TryFindGoal(FloorState floor, Objective objective, out Vec2 pos)
        {
            for (int i = 0; i < objective.TargetList.Count; i++)
            {
                Npc captive = floor.FindNpc(objective.TargetList[i]);
                if (captive != null && !captive.Brain.IsServed)
                {
                    pos = captive.Pos;
                    return true;
                }
            }

            pos = default;
            return false;
        }
    }
}
