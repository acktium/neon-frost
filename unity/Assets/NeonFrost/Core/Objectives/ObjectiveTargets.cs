using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Objectives
{
    /// <summary>Zählt und findet die Ziele eines Auftrags; gemeinsame Lesehilfe aller Auftragsarten.</summary>
    internal static class ObjectiveTargets
    {
        /// <summary>So viele der gemeinten Figuren stehen nicht mehr.</summary>
        public static int CountFallen(FloorState floor, Objective objective)
        {
            int fallen = 0;
            for (int i = 0; i < objective.TargetList.Count; i++)
            {
                fallen += IsStanding(floor, objective.TargetList[i]) ? 0 : 1;
            }

            return fallen;
        }

        /// <summary>Ort der ersten gemeinten Figur, die noch steht.</summary>
        public static bool TryFindStanding(FloorState floor, Objective objective, out Vec2 pos)
        {
            for (int i = 0; i < objective.TargetList.Count; i++)
            {
                if (IsStanding(floor, objective.TargetList[i]))
                {
                    pos = floor.FindNpc(objective.TargetList[i]).Pos;
                    return true;
                }
            }

            pos = default;
            return false;
        }

        /// <summary>Gehört dieses Ding oder diese Figur zu einem offenen Auftrag?</summary>
        public static bool IsOpen(FloorState floor, int id)
        {
            foreach (Objective objective in floor.ObjectiveList)
            {
                if (!objective.IsResolved && objective.TargetList.Contains(id))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Verlangt ein offener Auftrag, diese Figur auszuschalten?</summary>
        public static bool IsPrey(FloorContext c, Npc npc)
        {
            foreach (Objective objective in c.Floor.ObjectiveList)
            {
                if (!objective.IsResolved && c.Blocks.Goal(objective.Def.Id).IsPrey(objective, npc))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Meldet Fortschritt und Erfolg, sobald alle Ziele erreicht sind.</summary>
        public static void SetProgress(Objective objective, int progress)
        {
            objective.State.Progress = System.Math.Min(progress, objective.State.Total);
            if (progress >= objective.State.Total)
            {
                objective.State.Status = ObjectiveStatus.Done;
            }
        }

        private static bool IsStanding(FloorState floor, int id)
        {
            Npc npc = floor.FindNpc(id);
            return npc != null && npc.IsStanding;
        }
    }
}
