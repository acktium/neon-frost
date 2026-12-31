using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Run
{
    /// <summary>
    /// Sucht dem Bot einen Weg. Versperrt ein Schloss ihn, führt der Weg zum ersten Schloss, das er dafür öffnen muss.
    /// </summary>
    internal sealed class BotRoute
    {
        private const float BodyRadiusPx = 12f;
        private const float HalfWidthPx = 6f;
        private const int NodeBudget = 60000;

        // So dicht werden Wege abgetastet; feiner als jede Kachel.
        private const float SamplePx = 12f;

        // Spur für den Rückweg aus einer Nische: so dicht und so viele Punkte.
        private const float TrailStepPx = 8f;
        private const int TrailLength = 120;

        private readonly List<Vec2> points = new List<Vec2>();
        private readonly List<Vec2> trail = new List<Vec2>();

        public IReadOnlyList<Vec2> Points => points;

        /// <summary>Das Schloss, zu dem der Weg führt; null, wenn er bis ans Ziel reicht.</summary>
        public Door LockedDoor { get; private set; }

        /// <summary>Gab es zum letzten Ziel einen Weg, wenn auch durch ein Schloss?</summary>
        public bool Exists { get; private set; } = true;

        public void Clear()
        {
            points.Clear();
            trail.Clear();
            LockedDoor = null;
            Exists = true;
        }

        public void Find(FloorContext c, Player player, Vec2 goal)
        {
            Find(c, player.Pos, goal);
        }

        private void Find(FloorContext c, Vec2 from, Vec2 goal)
        {
            LockedDoor = null;
            Exists = TryFindWayTo(c, from, goal, canOpenLocked: false);
            if (Exists)
            {
                return;
            }

            if (!TryFindWayTo(c, from, goal, canOpenLocked: true))
            {
                // Hinter einer Zellenbarriere endet jede Suche; dann geht es zum Schloss, das dem Ziel am nächsten liegt.
                Door nearest = NearestLock(c, goal);
                if (nearest == null || !TryFindWayTo(c, from, CenterOf(c, nearest), canOpenLocked: true))
                {
                    return;
                }
            }

            LockedDoor = CutAtFirstLock(c, from);
            Exists = LockedDoor != null;
        }

        /// <summary>
        /// Klemmt er zwischen zwei Dingen, wo er selbst gerade hindurchpasst, die Wegsuche mit ihrem Abstand aber nicht?
        /// </summary>
        public static bool IsWedged(FloorContext c, Vec2 pos)
        {
            return !Collision.IsFree(c.Floor, pos, BodyRadiusPx);
        }

        /// <summary>Merkt sich, wo er langgelaufen ist; einmal je Schritt.</summary>
        public void NoteStep(Vec2 pos)
        {
            if (trail.Count > 0 && Vec2.Distance(trail[trail.Count - 1], pos) < TrailStepPx)
            {
                return;
            }

            if (trail.Count >= TrailLength)
            {
                trail.RemoveAt(0);
            }

            trail.Add(pos);
        }

        /// <summary>
        /// Weg aus einer Nische, in die nur der eigene Körper passt: Die Wegsuche rechnet breiter und findet dort keinen Anfang.
        /// Er geht die eigene Spur zurück bis zum ersten Platz außerhalb und von dort weiter.
        /// </summary>
        public void FindFromNook(FloorContext c, Player player, Vec2 goal)
        {
            for (int i = trail.Count - 1; i >= 0; i--)
            {
                if (TryFind(c, trail[i], player.Pos, canOpenLocked: true))
                {
                    continue;
                }

                Find(c, trail[i], goal);
                for (int k = i; k < trail.Count && Exists; k++)
                {
                    points.Insert(0, trail[k]);
                }

                return;
            }
        }

        public static Vec2 CenterOf(FloorContext c, Door door)
        {
            return c.Floor.Map.CenterOf(door.TileX, door.TileY);
        }

        // Große Dinge verstellen ihre eigene Mitte; dann genügt ein freier Platz daneben mit Sicht darauf.
        private bool TryFindWayTo(FloorContext c, Vec2 from, Vec2 goal, bool canOpenLocked)
        {
            const int Directions = 8;
            if (TryFind(c, from, goal, canOpenLocked))
            {
                return true;
            }

            Prop device = DeviceAt(c, goal);
            for (int ring = 1; ring <= 2; ring++)
            {
                for (int i = 0; i < Directions; i++)
                {
                    Vec2 spot = goal + Vec2.FromAngle(MathUtil.TwoPi * i / Directions) * ring * c.Floor.Map.TileSize;
                    if (IsInReach(c, device, spot) && IsPlace(c, goal, spot) && TryFind(c, from, spot, canOpenLocked))
                    {
                        return true;
                    }
                }
            }

            return device != null && TryFindPlaceAt(c, from, goal, device, canOpenLocked);
        }

        /// <summary>Tastet rings um ein Gerät jeden Platz ab: Zugestellte lassen sich oft nur von einer schmalen Stelle bedienen.</summary>
        private bool TryFindPlaceAt(FloorContext c, Vec2 from, Vec2 goal, Prop device, bool canOpenLocked)
        {
            RectF body = device.Body;
            float reach = c.Tuning.Interaction.PropRangePx;
            for (float y = body.Top - reach; y <= body.Bottom + reach; y += SamplePx)
            {
                for (float x = body.Left - reach; x <= body.Right + reach; x += SamplePx)
                {
                    var spot = new Vec2(x, y);
                    if (IsInReach(c, device, spot) && IsPlace(c, goal, spot) && TryFind(c, from, spot, canOpenLocked))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool IsPlace(FloorContext c, Vec2 goal, Vec2 spot)
        {
            return Collision.IsFree(c.Floor, spot, BodyRadiusPx) && !IsWallBetween(c, goal, spot);
        }

        /// <summary>Käme man von hier an das Gerät heran? Sonst endete der Weg auf der falschen Seite seiner Möbel.</summary>
        private static bool IsInReach(FloorContext c, Prop device, Vec2 spot)
        {
            return device == null || Vec2.Distance(device.Body.ClosestPoint(spot), spot) <= c.Tuning.Interaction.PropRangePx;
        }

        private static Prop DeviceAt(FloorContext c, Vec2 goal)
        {
            foreach (Prop prop in c.Floor.PropList)
            {
                if (prop.Pos == goal && prop.Def.Interaction != null && prop.HasBody)
                {
                    return prop;
                }
            }

            return null;
        }

        private bool TryFind(FloorContext c, Vec2 from, Vec2 to, bool canOpenLocked)
        {
            return PathFinder.TryFind(c.Floor, new PathQuery
            {
                From = from, To = to, Radius = BodyRadiusPx, CanOpenLocked = canOpenLocked, NodeBudget = NodeBudget
            }, points);
        }

        /// <summary>Kürzt den gefundenen Weg bis vor sein erstes Schloss und nennt es; null, wenn er durch keines führt.</summary>
        private Door CutAtFirstLock(FloorContext c, Vec2 from)
        {
            Vec2 at = from;
            for (int i = 0; i < points.Count; i++)
            {
                Vec2 next = points[i];
                int samples = 1 + (int)(Vec2.Distance(at, next) / SamplePx);
                for (int k = 0; k <= samples; k++)
                {
                    Vec2 spot = Vec2.Lerp(at, next, k / (float)samples);
                    Door door = LockAt(c.Floor, c.Floor.Map.ToTile(spot.X), c.Floor.Map.ToTile(spot.Y));
                    if (door != null)
                    {
                        points.RemoveRange(i, points.Count - i);
                        points.Add(CenterOf(c, door));
                        return door;
                    }
                }

                at = next;
            }

            return null;
        }

        private static Door NearestLock(FloorContext c, Vec2 goal)
        {
            Door nearest = null;
            foreach (Door door in c.Floor.DoorList)
            {
                if (IsLock(c.Floor, door) && (nearest == null
                    || Vec2.Distance(CenterOf(c, door), goal) < Vec2.Distance(CenterOf(c, nearest), goal)))
                {
                    nearest = door;
                }
            }

            return nearest;
        }

        private static Door LockAt(FloorState floor, int x, int y)
        {
            foreach (Door door in floor.DoorList)
            {
                if (door.TileX == x && door.TileY == y && IsLock(floor, door))
                {
                    return door;
                }
            }

            return null;
        }

        /// <summary>Muss man diese Tür erst öffnen, damit ein Weg entsteht? Verriegelte und solche mit Energiebarriere.</summary>
        private static bool IsLock(FloorState floor, Door door)
        {
            if (door.State.IsDestroyed || door.State.IsOpen)
            {
                return false;
            }

            Prop barrier = string.IsNullOrEmpty(door.Level.BarrierProp) ? null : floor.FindProp(door.Level.BarrierProp);
            return door.State.IsLocked || barrier != null && !barrier.State.IsBodyOpen;
        }

        private static bool IsWallBetween(FloorContext c, Vec2 from, Vec2 to)
        {
            // Drei Linien nebeneinander: Eine allein schlüpft genau zwischen zwei Mauerecken hindurch, ein Schuss nicht.
            Vec2 way = (to - from).Normalized;
            var aside = new Vec2(-way.Y, way.X) * HalfWidthPx;
            return IsWallOn(c, from, to) || IsWallOn(c, from + aside, to + aside) || IsWallOn(c, from - aside, to - aside);
        }

        private static bool IsWallOn(FloorContext c, Vec2 from, Vec2 to)
        {
            const int Samples = 6;
            for (int i = 1; i < Samples; i++)
            {
                Vec2 point = Vec2.Lerp(from, to, i / (float)Samples);
                if (c.Floor.Map.IsSolid(c.Floor.Map.ToTile(point.X), c.Floor.Map.ToTile(point.Y)))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
