using System;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Abilities
{
    /// <summary>Hält ein mögliches Ziel des Fernhacks.</summary>
    internal readonly struct HackTarget
    {
        public readonly HackTargetKind Kind;
        public readonly int Id;
        public readonly Vec2 Pos;

        public HackTarget(HackTargetKind kind, int id, Vec2 pos)
        {
            Kind = kind;
            Id = id;
            Pos = pos;
        }
    }

    /// <summary>Hält, wie weit und wie breit der Fernhack sucht.</summary>
    internal readonly struct HackReach
    {
        public HackReach(float rangePx, float coneRadians, float closeRangePx)
        {
            RangePx = rangePx;
            ConeRadians = coneRadians;
            CloseRangePx = closeRangePx;
        }

        public float RangePx { get; }

        /// <summary>Halber Öffnungswinkel um die Blickrichtung.</summary>
        public float ConeRadians { get; }

        /// <summary>Näher muss man nicht genau hinsehen.</summary>
        public float CloseRangePx { get; }
    }

    /// <summary>
    /// Sucht das eine Ziel, das der Fernhack jetzt träfe: am nächsten an der Blickrichtung, bei Gleichstand das nähere,
    /// Auftragsziele leicht bevorzugt. Reine Lesefunktion für Ausführung, Ablehnung und die Klammer im Bild.
    /// </summary>
    internal static class HackTargeting
    {
        // Ein Bogenmaß daneben wiegt so viel wie das 2,2-Fache der Reichweite.
        private const float AngleWeight = 2.2f;
        private const float ObjectiveBonus = 0.12f;
        private const float PropRadiusPx = 16f;
        private const float DoorRadiusPx = 24f;

        // Die Sichtlinie endet knapp vor dem Ding, sonst stünde es sich selbst im Weg.
        private const float SightGapPx = 2f;

        public static bool TryFind(FloorState floor, Player player, in HackReach reach, out HackTarget best)
        {
            best = default;
            float bestScore = float.MaxValue;
            foreach (Npc npc in floor.NpcList)
            {
                if (IsTarget(npc) && TryScore(floor, player, npc.Pos, npc.Radius, npc.Id, reach, out float score) && score < bestScore
                    && LineOfSight.IsClear(floor, player.Pos, npc.Pos))
                {
                    bestScore = score;
                    best = new HackTarget(IsConvertible(npc) ? HackTargetKind.Robot : HackTargetKind.Person, npc.Id, npc.Pos);
                }
            }

            foreach (Prop prop in floor.PropList)
            {
                HackTargetKind kind = KindOf(prop);
                if (kind != HackTargetKind.None && TryScore(floor, player, prop.Pos, PropRadiusPx, prop.Id, reach, out float score)
                    && score < bestScore && IsVisible(floor, player.Pos, prop.Body))
                {
                    bestScore = score;
                    best = new HackTarget(kind, prop.Id, prop.Pos);
                }
            }

            foreach (Door door in floor.DoorList)
            {
                Vec2 center = floor.Map.CenterOf(door.TileX, door.TileY);
                if (door.State.IsLocked && !door.State.IsDestroyed
                    && TryScore(floor, player, center, DoorRadiusPx, door.Id, reach, out float score) && score < bestScore
                    && IsVisible(floor, player.Pos, floor.Map.RectOf(door.TileX, door.TileY)))
                {
                    bestScore = score;
                    best = new HackTarget(HackTargetKind.Door, door.Id, center);
                }
            }

            return best.Kind != HackTargetKind.None;
        }

        /// <summary>Art eines Dings für den Hack; None, wenn es nichts (mehr) hergibt.</summary>
        public static HackTargetKind KindOf(Prop prop)
        {
            if (prop.IsDestroyed)
            {
                return HackTargetKind.None;
            }

            if (prop.Def.Turret != null)
            {
                return prop.State.AllyLeft > 0f ? HackTargetKind.None : HackTargetKind.Turret;
            }

            if (prop.Def.Camera != null)
            {
                return prop.State.OffLeft > 0f ? HackTargetKind.None : HackTargetKind.Camera;
            }

            if (prop.Def.Interaction == null || prop.State.IsUsed)
            {
                return HackTargetKind.None;
            }

            switch (prop.Def.Interaction.Kind)
            {
                case PropInteractionKind.Safe:
                    return HackTargetKind.Safe;
                case PropInteractionKind.Terminal:
                case PropInteractionKind.Atm:
                    return HackTargetKind.Terminal;
                case PropInteractionKind.Vending:
                    return HackTargetKind.Vending;
                case PropInteractionKind.Mainframe:
                    return HackTargetKind.Mainframe;
                default:
                    return HackTargetKind.None;
            }
        }

        private static bool IsTarget(Npc npc)
        {
            return npc.IsStanding && !npc.IsAlly && (npc.IsBoss || npc.Faction != Faction.Civil || npc.Brain.IsProvoked);
        }

        /// <summary>Bosse und Cyberpsychos lassen sich nicht übernehmen; sie bekommen den Schock wie ein Mensch.</summary>
        private static bool IsConvertible(Npc npc)
        {
            return npc.Body == BodyKind.Robot && !npc.IsBoss && npc.Faction != Faction.Psycho;
        }

        private static bool TryScore(FloorState floor, Player player, Vec2 pos, float radius, int id, in HackReach reach, out float score)
        {
            Vec2 offset = pos - player.Pos;
            float distance = MathF.Max(1f, offset.Length);
            float edge = MathF.Max(0f, distance - radius);
            float bodyAngle = MathF.Asin(MathF.Min(1f, radius / distance));
            float angle = MathF.Abs(MathUtil.WrapAngle(offset.Angle - player.Facing.Angle));
            score = MathF.Max(0f, angle - bodyAngle) * AngleWeight + edge / reach.RangePx - (IsObjective(floor, id) ? ObjectiveBonus : 0f);
            return edge <= reach.RangePx && (angle <= reach.ConeRadians + bodyAngle || distance <= reach.CloseRangePx);
        }

        private static bool IsObjective(FloorState floor, int id)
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

        private static bool IsVisible(FloorState floor, Vec2 from, RectF body)
        {
            Vec2 point = body.ClosestPoint(from);
            Vec2 back = from - point;
            return back.Length <= SightGapPx || LineOfSight.IsClear(floor, from, point + back.Normalized * SightGapPx);
        }
    }
}
