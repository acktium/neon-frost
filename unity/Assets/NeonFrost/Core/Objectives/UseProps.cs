using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Objectives
{
    /// <summary>
    /// Erledigt, wenn alle markierten Dinge benutzt sind: Safe offen, Mainframe gehackt. Karte, Hack, Knacken und Sprengung
    /// zählen gleich, denn gefragt wird nur nach Prop.State.IsUsed.
    /// </summary>
    internal sealed class UseProps : ObjectiveGoal
    {
        private readonly bool raisesAlarm;

        public UseProps(FieldReader r)
        {
            r.Key("prop", ContentKinds.Props, "Art des Ziels");
            raisesAlarm = r.Bool("raisesAlarm", "löst beim Abschluss Alarm aus");
        }

        public override void Step(FloorContext c, Objective objective)
        {
            int used = 0;
            for (int i = 0; i < objective.TargetList.Count; i++)
            {
                used += c.Floor.FindProp(objective.TargetList[i]).State.IsUsed ? 1 : 0;
            }

            ObjectiveTargets.SetProgress(objective, used);
            if (raisesAlarm && objective.State.Status == ObjectiveStatus.Done)
            {
                Prop last = c.Floor.FindProp(objective.TargetList[objective.TargetList.Count - 1]);
                AlarmService.Raise(c, last.Pos, last.Id, AlarmReasons.Hack);
            }
        }

        public override bool TryFindGoal(FloorState floor, Objective objective, out Vec2 pos)
        {
            for (int i = 0; i < objective.TargetList.Count; i++)
            {
                Prop prop = floor.FindProp(objective.TargetList[i]);
                if (!prop.State.IsUsed)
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
