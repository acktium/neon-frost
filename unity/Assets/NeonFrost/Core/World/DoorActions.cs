using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Der einzige Weg, eine Tür zu öffnen, zu schließen oder zu entriegeln: Kachel, Zustand, Energiebarriere, Lärm und
    /// Ereignis ändern sich immer zusammen.
    /// </summary>
    internal static class DoorActions
    {
        /// <summary>
        /// Öffnet eine Tür. Eine verriegelte bleibt verriegelt und schnappt beim Zufallen wieder ein; so kann man einer Wache
        /// hinterherschlüpfen.
        /// </summary>
        /// <param name="seconds">So lange bleibt sie mindestens offen.</param>
        /// <param name="isLoud">Wahr nur, wenn sie auffliegt: Dann sehen Gegner nach, sonst drehen sie den Kopf.</param>
        public static void Open(FloorContext c, Door door, int openerId, float seconds, float noiseRadiusPx, bool isLoud)
        {
            if (door.State.IsOpen || door.State.IsDestroyed)
            {
                return;
            }

            door.State.IsOpen = true;
            door.State.CloseLeft = seconds;
            door.State.OpenedBy = openerId;
            Vec2 pos = CenterOf(c, door);
            TileService.Replace(c, door.TileX, door.TileY, TileKeys.OpenDoor, openerId);
            OpenBarrier(c, door);
            NoiseService.Make(c, pos, noiseRadiusPx, openerId, isLoud);
            c.Emit(new SimEvent(SimEventKind.DoorChanged, openerId, door.Id, pos, amount: 1f));
        }

        /// <summary>Schließt eine offene Tür; falsch, wenn jemand darin steht.</summary>
        public static bool TryClose(FloorContext c, Door door, int closerId, float noiseRadiusPx)
        {
            if (!door.State.IsOpen || door.State.IsDestroyed || IsOccupied(c.Floor, door))
            {
                return false;
            }

            door.State.IsOpen = false;
            door.State.CloseLeft = 0f;
            Vec2 pos = CenterOf(c, door);
            TileService.Replace(c, door.TileX, door.TileY, door.State.IsLocked ? TileKeys.LockedDoor : TileKeys.Door, closerId);
            NoiseService.Make(c, pos, noiseRadiusPx, closerId, isLoud: false);
            c.Emit(new SimEvent(SimEventKind.DoorChanged, closerId, door.Id, pos, amount: 0f));
            return true;
        }

        /// <summary>Entriegelt für den Rest der Ebene: Karte, Hack, Dietrich, EMP. Offen ist sie damit noch nicht.</summary>
        public static void Unlock(FloorContext c, Door door, int sourceId)
        {
            if (!door.State.IsLocked || door.State.IsDestroyed)
            {
                return;
            }

            door.State.IsLocked = false;
            if (!door.State.IsOpen)
            {
                TileService.Replace(c, door.TileX, door.TileY, TileKeys.Door, sourceId);
            }

            c.Emit(new SimEvent(SimEventKind.Unlocked, sourceId, door.Id, CenterOf(c, door)));
        }

        /// <summary>Entriegelt alle Türen, die der Kreis berührt; gibt zurück, wie viele es waren.</summary>
        public static int UnlockAround(FloorContext c, Vec2 pos, float radius, int sourceId)
        {
            int count = 0;
            List<Door> doors = c.Floor.DoorList;
            for (int i = 0; i < doors.Count; i++)
            {
                if (doors[i].State.IsLocked && !doors[i].State.IsDestroyed
                    && Geometry.CircleOverlapsRect(pos, radius, c.Map.RectOf(doors[i].TileX, doors[i].TileY)))
                {
                    Unlock(c, doors[i], sourceId);
                    count++;
                }
            }

            return count;
        }

        /// <summary>Nimmt zur Kenntnis, dass die Türkachel zerstört ist; die Zelle dahinter steht dann offen.</summary>
        public static void NoteDestroyed(FloorContext c, Door door)
        {
            door.State.IsDestroyed = true;
            door.State.IsLocked = false;
            door.State.CloseLeft = 0f;
            OpenBarrier(c, door);
        }

        /// <summary>Steht jemand in der Tür? Auch wer am Boden liegt, wird nicht eingeklemmt.</summary>
        public static bool IsOccupied(FloorState floor, Door door)
        {
            RectF rect = floor.Map.RectOf(door.TileX, door.TileY);
            foreach (Player player in floor.PlayerList)
            {
                if (Geometry.CircleOverlapsRect(player.Pos, player.Radius, rect))
                {
                    return true;
                }
            }

            foreach (Npc npc in floor.NpcList)
            {
                if (npc.IsStanding && Geometry.CircleOverlapsRect(npc.Pos, npc.Radius, rect))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Will dieser Bruder leise sein? In der Rolle und im Griff gilt er nicht als schleichend; darum zählt hier auch die
        /// gedrückte Taste.
        /// </summary>
        public static bool IsQuiet(Player player)
        {
            return player.IsHidden || player.Motion.IsSneaking || player.Input.IsHeld(Buttons.Sneak);
        }

        public static Vec2 CenterOf(FloorContext c, Door door)
        {
            return c.Map.CenterOf(door.TileX, door.TileY);
        }

        private static void OpenBarrier(FloorContext c, Door door)
        {
            Prop barrier = string.IsNullOrEmpty(door.Level.BarrierProp) ? null : c.Floor.FindProp(door.Level.BarrierProp);
            if (barrier != null)
            {
                barrier.State.IsBodyOpen = true;
            }
        }
    }
}
