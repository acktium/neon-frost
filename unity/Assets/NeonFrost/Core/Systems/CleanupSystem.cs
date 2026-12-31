using System.Collections.Generic;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Systems
{
    /// <summary>Entfernt am Ende des Schritts alles Markierte und reiht die Zugänge ein. Nur hier ändern sich die Listen.</summary>
    internal static class CleanupSystem
    {
        internal static void Step(FloorContext c)
        {
            FloorState floor = c.Floor;
            floor.NpcList.RemoveAll(npc => npc.Removed);
            floor.ProjectileList.RemoveAll(projectile => projectile.Removed);
            floor.PickupList.RemoveAll(pickup => pickup.Removed);
            floor.ZoneList.RemoveAll(zone => zone.Removed);
            Admit(floor.NewNpcs, floor.NpcList);
            Admit(floor.NewProjectiles, floor.ProjectileList);
            Admit(floor.NewPickups, floor.PickupList);
            Admit(floor.NewZones, floor.ZoneList);
        }

        private static void Admit<T>(List<T> arrivals, List<T> list)
        {
            list.AddRange(arrivals);
            arrivals.Clear();
        }
    }
}
