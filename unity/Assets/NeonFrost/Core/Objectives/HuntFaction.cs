using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Objectives
{
    /// <summary>
    /// Erledigt, wenn die Brüder genug Figuren einer Seite ausgeschaltet haben; welche, ist gleich. Der Auftrag der Fixerin.
    /// Gezählt wird im selben Schritt wie der Tod: DeathSystem läuft davor, CleanupSystem danach.
    /// </summary>
    internal sealed class HuntFaction : ObjectiveGoal
    {
        private readonly Faction faction;
        private readonly int count;
        private readonly int floorsPerExtra;

        public HuntFaction(FieldReader r)
        {
            faction = r.Enum<Faction>("faction", "gesuchte Seite");
            count = r.Int("count", 1, 50, "so viele auf jeden Fall");
            floorsPerExtra = r.Int("floorsPerExtra", 1, 10, "je so viele Ebenen einer mehr");
        }

        public override void Prepare(FloorContext c, Objective objective)
        {
            base.Prepare(c, objective);

            objective.State.Total = CountOn(c);
        }

        // Nie mehr verlangen, als es auf der Ebene gibt: Sonst wäre der Auftrag ein leeres Versprechen.
        public override int CountOn(FloorContext c)
        {
            int wanted = count + c.Floor.Number / floorsPerExtra;
            return System.Math.Max(1, System.Math.Min(wanted, CountStanding(c.Floor)));
        }

        public override bool IsPrey(Objective objective, Npc npc)
        {
            return npc.Faction == faction && !npc.IsAlly;
        }

        public override void Step(FloorContext c, Objective objective)
        {
            int progress = objective.State.Progress;
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.Faction == faction && npc.Removed && npc.Health <= 0f && c.Floor.FindActor(npc.KilledBy) is Player)
                {
                    progress++;
                }
            }

            ObjectiveTargets.SetProgress(objective, progress);
        }

        public override bool TryFindGoal(FloorState floor, Objective objective, out Vec2 pos)
        {
            foreach (Npc npc in floor.NpcList)
            {
                if (npc.Faction == faction && npc.IsStanding && !npc.IsAlly)
                {
                    pos = npc.Pos;
                    return true;
                }
            }

            pos = default;
            return false;
        }

        private int CountStanding(FloorState floor)
        {
            int standing = 0;
            foreach (Npc npc in floor.NpcList)
            {
                standing += npc.Faction == faction && npc.IsStanding && !npc.IsAlly ? 1 : 0;
            }

            return standing;
        }
    }
}
