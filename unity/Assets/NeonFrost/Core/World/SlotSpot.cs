using System.Collections.Generic;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Stellt den Glücksautomaten auf: in einen Club, sonst in eine Bar. Er steht an der Nordwand, und was ringsum frei ist,
    /// hängt weiter zusammen; ist es dafür zu eng, tauscht er mit einem Möbelstück. So versperrt er nie einen Weg. Der Platz
    /// folgt allein aus der Karte und verbraucht keinen Zufall.
    /// </summary>
    internal static class SlotSpot
    {
        private const string Key = "slot";

        // Möbel, deren Kachel er übernehmen darf; alle nehmen etwa so viel Platz ein wie er.
        private static readonly IReadOnlyList<string> Swapped = new[] { "plant", "chair", "table" };

        // Kleinster Abstand zu Figuren und Funden: von der Mitte der Kachel aus, beim Tausch vom Rand des neuen Körpers.
        private const float ClearPx = 44f;
        private const float SwapClearPx = 17f;
        private const float BodyPx = 14f;

        // So viele Knoten reichen für einen Weg im Raum; eine ganze Karte abzusuchen, wäre beim Laden zu spüren.
        private const int RoomNodes = 800;

        // Die acht Nachbarn im Uhrzeigersinn; jeder grenzt an den nächsten. Nummer 4 liegt davor.
        private const int Below = 4;
        private static readonly IReadOnlyList<int> RingX = new[] { 0, 1, 1, 1, 0, -1, -1, -1 };
        private static readonly IReadOnlyList<int> RingY = new[] { -1, -1, 0, 1, 1, 1, 0, -1 };

        public static void Place(FloorContext c)
        {
            if (!string.IsNullOrEmpty(c.Floor.Def.Boss))
            {
                return;
            }

            if (!TryPlaceIn(c, RoomUse.Club))
            {
                TryPlaceIn(c, RoomUse.Bar);
            }

            // Die Suchen von eben sollen nicht im Wegenetz der Ebene liegen bleiben.
            RenewGrid(c);
        }

        private static bool TryPlaceIn(FloorContext c, RoomUse use)
        {
            if (TryFind(c.Floor, use, out Vec2 pos, out int room))
            {
                c.Floor.PropList.Add(Create(c, c.Floor.NextId(), Key, pos, room));
                return true;
            }

            for (int i = 0; i < Swapped.Count; i++)
            {
                if (TrySwap(c, use, Swapped[i]))
                {
                    return true;
                }
            }

            return false;
        }

        // Gleiche Kennung, gleiche Kachel: Für alles andere auf der Ebene ändert sich nichts. Er ist aber breiter als manches
        // Möbel; käme deshalb jemand nicht mehr heraus, bleibt es stehen, und das nächste ist dran.
        private static bool TrySwap(FloorContext c, RoomUse use, string kind)
        {
            Defs.PropBodyDef body = c.Content.Props[c.Tuning.City.Slot.Prop].Body;
            var refused = new List<int>();
            while (TryFindSwap(c.Floor, use, kind, body, refused, out int index))
            {
                Prop old = c.Floor.PropList[index];
                LevelRoom room = c.Floor.RoomAt(old.Pos);
                int before = CountWays(c.Floor, room);
                c.Floor.PropList[index] = Create(c, old.Id, old.Key, old.Pos, old.Room);
                RenewGrid(c);
                if (CountWays(c.Floor, room) >= before)
                {
                    return true;
                }

                c.Floor.PropList[index] = old;
                RenewGrid(c);
                refused.Add(index);
            }

            return false;
        }

        // Das Verzeichnis kennt nur, was beim Bauen da war.
        private static void RenewGrid(FloorContext c)
        {
            c.Floor.PropGrid = new PropGrid(c.Map, c.Floor.PropList);
        }

        // Wie viele Wege von Figuren und Funden dieses Raums zu seinen Türen führen.
        private static int CountWays(FloorState floor, LevelRoom room)
        {
            int count = 0;
            foreach (Npc npc in floor.NpcList)
            {
                count += floor.RoomAt(npc.Pos) == room ? CountDoorsFrom(floor, room, npc.Pos) : 0;
            }

            foreach (Pickup pickup in floor.PickupList)
            {
                count += floor.RoomAt(pickup.Pos) == room ? CountDoorsFrom(floor, room, pickup.Pos) : 0;
            }

            return count;
        }

        // Dass die Türen selbst vom Start aus erreichbar sind, prüft schon die Kartenprüfung.
        private static int CountDoorsFrom(FloorState floor, LevelRoom room, Vec2 pos)
        {
            TileRect tiles = room.Tiles;
            int count = 0;
            foreach (Door door in floor.DoorList)
            {
                if (door.TileX >= tiles.X - 1 && door.TileX <= tiles.X + tiles.Width && door.TileY >= tiles.Y - 1
                    && door.TileY <= tiles.Y + tiles.Height && PathFinder.TryFind(floor, new PathQuery
                    {
                        From = pos,
                        To = floor.Map.CenterOf(door.TileX, door.TileY),
                        CanOpenLocked = true,
                        NodeBudget = RoomNodes
                    }, new List<Vec2>()))
                {
                    count++;
                }
            }

            return count;
        }

        private static Prop Create(FloorContext c, int id, string key, Vec2 pos, int room)
        {
            string kind = c.Tuning.City.Slot.Prop;
            Defs.PropDef def = c.Content.Props[kind];
            return new Prop(id, new LevelProp(key, kind, pos, room), def) { Health = def.Health };
        }

        private static RectF BodyAt(Defs.PropBodyDef body, Vec2 pos)
        {
            return new RectF(pos.X + body.XPx, pos.Y + body.YPx, body.WidthPx, body.HeightPx);
        }

        // Das Möbelstück, das am weitesten von einer Tür weg steht und an das man herankommt.
        private static bool TryFindSwap(FloorState floor, RoomUse use, string kind, Defs.PropBodyDef body, List<int> refused,
            out int index)
        {
            index = -1;
            float best = 0f;
            for (int i = 0; i < floor.PropList.Count; i++)
            {
                Prop prop = floor.PropList[i];
                LevelRoom room = prop.Def.Id == kind && prop.Tag.Length == 0 && !refused.Contains(i) ? floor.RoomAt(prop.Pos) : null;
                if (room == null || UseOf(room) != use || room.IsRestricted || !IsClear(floor, BodyAt(body, prop.Pos), SwapClearPx))
                {
                    continue;
                }

                float distance = DoorDistance(floor, prop.Pos);
                if (distance > best && IsReachable(floor, room, prop.Pos))
                {
                    best = distance;
                    index = i;
                }
            }

            return index >= 0;
        }

        // Davor, links oder rechts muss ein Bruder stehen können, und zwar einer, der durch eine Tür dorthin kommt.
        private static bool IsReachable(FloorState floor, LevelRoom room, Vec2 spot)
        {
            float side = floor.Map.TileSize;
            return CanStandAt(floor, room, spot + new Vec2(0f, side)) || CanStandAt(floor, room, spot - new Vec2(side, 0f))
                || CanStandAt(floor, room, spot + new Vec2(side, 0f));
        }

        private static bool CanStandAt(FloorState floor, LevelRoom room, Vec2 pos)
        {
            return Collision.IsFree(floor, pos, BodyPx) && CountDoorsFrom(floor, room, pos) > 0;
        }

        private static bool TryFind(FloorState floor, RoomUse use, out Vec2 pos, out int room)
        {
            pos = default;
            room = -1;
            float best = 0f;
            foreach (LevelRoom place in floor.Level.Rooms)
            {
                if (UseOf(place) != use || place.IsRestricted)
                {
                    continue;
                }

                TileRect tiles = place.Tiles;
                for (int x = tiles.X; x < tiles.X + tiles.Width; x++)
                {
                    Vec2 spot = floor.Map.CenterOf(x, tiles.Y);
                    float distance = DoorDistance(floor, spot);
                    if (distance > best && IsFree(floor, x, tiles.Y) && IsReachable(floor, place, spot))
                    {
                        best = distance;
                        pos = spot;
                        room = place.Id;
                    }
                }
            }

            return room >= 0;
        }

        // Nicht jede Bar ist als solche genutzt eingetragen; ihre Art genügt.
        private static RoomUse UseOf(LevelRoom room)
        {
            return room.Use == RoomUse.None && room.Kind == RoomKind.Bar ? RoomUse.Bar : room.Use;
        }

        // Wand im Rücken, davor frei, und die freien Nachbarn bilden eine einzige Kette: Dann trennt er nichts voneinander.
        private static bool IsFree(FloorState floor, int x, int y)
        {
            if (!floor.Map.IsSolid(x, y - 1) || !IsOpen(floor, x, y) || !IsOpen(floor, x + RingX[Below], y + RingY[Below]))
            {
                return false;
            }

            int chains = 0;
            for (int i = 0; i < RingX.Count; i++)
            {
                int next = (i + 1) % RingX.Count;
                chains += IsOpen(floor, x + RingX[i], y + RingY[i]) && !IsOpen(floor, x + RingX[next], y + RingY[next]) ? 1 : 0;
            }

            if (chains != 1)
            {
                return false;
            }

            Vec2 spot = floor.Map.CenterOf(x, y);
            return !IsBesideDoor(floor, x, y) && IsClear(floor, new RectF(spot.X, spot.Y, 0f, 0f), ClearPx) && !IsOnDanceFloor(floor, spot);
        }

        private static bool IsBesideDoor(FloorState floor, int x, int y)
        {
            foreach (Door door in floor.DoorList)
            {
                if (System.Math.Abs(door.TileX - x) <= 1 && System.Math.Abs(door.TileY - y) <= 1)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsClear(FloorState floor, RectF area, float clearPx)
        {
            foreach (Npc npc in floor.NpcList)
            {
                if (Vec2.Distance(npc.Pos, area.ClosestPoint(npc.Pos)) < clearPx)
                {
                    return false;
                }
            }

            foreach (Pickup pickup in floor.PickupList)
            {
                if (Vec2.Distance(pickup.Pos, area.ClosestPoint(pickup.Pos)) < clearPx)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsOpen(FloorState floor, int x, int y)
        {
            if (floor.Map.IsSolid(x, y))
            {
                return false;
            }

            RectF tile = floor.Map.RectOf(x, y);
            foreach (Prop prop in floor.PropList)
            {
                if (floor.Map.ToTile(prop.Pos.X) == x && floor.Map.ToTile(prop.Pos.Y) == y
                    || prop.Def.Body != null && prop.Body.Overlaps(tile))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsOnDanceFloor(FloorState floor, Vec2 spot)
        {
            foreach (LevelZone zone in floor.Level.Zones)
            {
                if (zone.Kind == ZoneKind.DanceFloor
                    && new RectF(zone.Position.X, zone.Position.Y, zone.WidthPx, zone.HeightPx).Contains(spot))
                {
                    return true;
                }
            }

            return false;
        }

        private static float DoorDistance(FloorState floor, Vec2 spot)
        {
            float nearest = float.MaxValue;
            foreach (Door door in floor.DoorList)
            {
                nearest = System.MathF.Min(nearest, Vec2.Distance(floor.Map.CenterOf(door.TileX, door.TileY), spot));
            }

            return nearest;
        }
    }
}
