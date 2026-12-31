using System.Collections.Generic;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Sucht den Ort eines Bandenkriegs: am liebsten eine Kreuzung, sonst ein Stück Straße, sonst freies Gelände. Nah genug, um
    /// davon zu hören, und weit genug, um daran vorbeizugehen.
    /// </summary>
    internal static class GangWarSite
    {
        /// <summary>So weit von der Mitte entfernt steht die erste Reihe jeder Seite.</summary>
        public const float StartPx = 300f;

        // Versuche je Bahn und auf freiem Gelände.
        private const int TriesPerLane = 8;
        private const int OpenTries = 40;
        private const float BodyPx = 20f;

        /// <param name="axis">Richtung von der ersten zur zweiten Seite, Länge 1.</param>
        public static bool TryFind(FloorContext c, out Vec2 site, out Vec2 axis)
        {
            return TryCrossroads(c, out site, out axis) || TryStreet(c, out site, out axis) || TryOpenGround(c, out site, out axis);
        }

        private static bool TryCrossroads(FloorContext c, out Vec2 site, out Vec2 axis)
        {
            site = default;
            axis = default;
            float nearest = float.MaxValue;
            IReadOnlyList<StreetLane> lanes = c.Floor.Traffic.Lanes;
            foreach (StreetLane row in lanes)
            {
                foreach (StreetLane column in lanes)
                {
                    if (!row.IsHorizontal || column.IsHorizontal || column.Center < row.Start || column.Center > row.End
                        || row.Center < column.Start || row.Center > column.End)
                    {
                        continue;
                    }

                    var crossing = new Vec2(column.Center, row.Center);
                    float distance = WorldIncidents.DistanceToBrothers(c, crossing);
                    if (distance < nearest && TryAxis(c, crossing, Vec2.Right, out Vec2 found))
                    {
                        nearest = distance;
                        site = crossing;
                        axis = found;
                    }
                }
            }

            return nearest < float.MaxValue;
        }

        private static bool TryStreet(FloorContext c, out Vec2 site, out Vec2 axis)
        {
            foreach (StreetLane lane in c.Floor.Traffic.Lanes)
            {
                bool isLong = lane.End - lane.Start > StartPx * 2f;
                for (int i = 0; i < TriesPerLane; i++)
                {
                    float along = isLong ? c.World.Range(lane.Start + StartPx, lane.End - StartPx) : (lane.Start + lane.End) * 0.5f;
                    site = lane.At(along);
                    if (TryAxis(c, site, lane.IsHorizontal ? Vec2.Right : Vec2.Down, out axis))
                    {
                        return true;
                    }
                }
            }

            site = default;
            axis = default;
            return false;
        }

        private static bool TryOpenGround(FloorContext c, out Vec2 site, out Vec2 axis)
        {
            GangTuning tuning = c.Tuning.Gangs;
            for (int i = 0; i < OpenTries; i++)
            {
                site = c.World.Pick(c.Floor.PlayerList).Pos
                    + Vec2.FromAngle(c.World.Range(0f, MathUtil.TwoPi), c.World.Range(tuning.WarDistanceMinPx, tuning.WarDistanceMaxPx));
                if (TryAxis(c, site, Vec2.Right, out axis))
                {
                    return true;
                }
            }

            site = default;
            axis = default;
            return false;
        }

        // Zuerst längs der gewünschten Richtung, sonst quer dazu; beide Seiten müssen zur Mitte laufen können.
        private static bool TryAxis(FloorContext c, Vec2 site, Vec2 wish, out Vec2 axis)
        {
            GangTuning tuning = c.Tuning.Gangs;
            float distance = WorldIncidents.DistanceToBrothers(c, site);
            axis = wish;
            if (distance < tuning.WarDistanceMinPx || distance > tuning.WarDistanceMaxPx || !IsUsable(c, site))
            {
                return false;
            }

            if (HasRoom(c, site, axis))
            {
                return true;
            }

            axis = new Vec2(wish.Y, wish.X);
            return HasRoom(c, site, axis);
        }

        private static bool HasRoom(FloorContext c, Vec2 site, Vec2 axis)
        {
            var path = new List<Vec2>();
            Vec2 first = site - axis * StartPx;
            Vec2 second = site + axis * StartPx;
            return IsUsable(c, first) && IsUsable(c, second) && PathFinder.TryFind(c.Floor, first, site, path)
                && PathFinder.TryFind(c.Floor, second, site, path);
        }

        private static bool IsUsable(FloorContext c, Vec2 pos)
        {
            return WeatherLightning.IsOpenSky(c.Floor, pos) && Collision.IsFree(c.Floor, pos, BodyPx);
        }
    }
}
