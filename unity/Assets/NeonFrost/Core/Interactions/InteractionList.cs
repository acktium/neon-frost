using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Interactions
{
    /// <summary>
    /// Nennt alle Handlungen der Aktionstaste in der Reihenfolge ihres Vorrangs: Aufhelfen zuerst, Türen zuletzt. Eine
    /// Ausnahme: Steht man näher an der Tür als am Ding, gilt die Tür; sonst wäre ein Schloss neben einem Automaten nie zu öffnen.
    /// </summary>
    internal static class InteractionList
    {
        private static readonly DoorInteraction Doors = new DoorInteraction();

        private static readonly IReadOnlyList<Interaction> ByPriority = new Interaction[]
        {
            new ReviveInteraction(),
            new PickupInteraction(),
            new PropInteraction(),
            new PersonInteraction(),
            Doors
        };

        public static bool TryFind(FloorContext c, Player player, out InteractionTarget target)
        {
            for (int i = 0; i < ByPriority.Count; i++)
            {
                if (ByPriority[i].TryFind(c, player, out target))
                {
                    if (ByPriority[i] is PropInteraction && Doors.TryFind(c, player, out InteractionTarget door)
                        && IsDoorNearer(c, player, door, target))
                    {
                        target = door;
                    }

                    return true;
                }
            }

            target = default;
            return false;
        }

        private static bool IsDoorNearer(FloorContext c, Player player, in InteractionTarget door, in InteractionTarget thing)
        {
            Vec2 doorEdge = c.Map.RectOf(c.Map.ToTile(door.Pos.X), c.Map.ToTile(door.Pos.Y)).ClosestPoint(player.Pos);
            Vec2 thingEdge = PropInteraction.EdgeOf(c.Floor.FindProp(thing.Id), player);
            return Vec2.Distance(doorEdge, player.Pos) < Vec2.Distance(thingEdge, player.Pos);
        }
    }
}
