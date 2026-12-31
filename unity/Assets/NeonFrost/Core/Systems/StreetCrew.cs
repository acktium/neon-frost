using System.Collections.Generic;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Ruft Helfer zu Fuß: Sie tauchen außer Sicht der Brüder auf und gehen zu Plätzen im Kreis um ein Ziel. Ihr Platz ist ihr
    /// Zuhause (NpcOrigin.Home), darum führt sie das gewöhnliche Verhalten dorthin.
    /// </summary>
    internal static class StreetCrew
    {
        // Geprüfte Plätze im Kreis, Körperplatz und kleinster Abstand zweier Helfer.
        private const int Directions = 16;
        private const int Searches = 4;
        private const float BodyPx = 18f;
        private const float ApartPx = 40f;

        /// <summary>Stellt alle oder keinen auf.</summary>
        /// <param name="avoidPx">So weit bleibt ihr Weg vom Ziel weg (Feuer); 0, wenn es egal ist.</param>
        public static bool TryCall(FloorContext c, string kind, int count, Vec2 target, float standPx, float avoidPx, List<int> members)
        {
            CityCrew tuning = c.Tuning.City.Crew;
            List<Vec2> places = PlacesAround(c, target, standPx);
            if (places.Count == 0 || !TryFindEntry(c, tuning, places[0], out Vec2 entry))
            {
                return false;
            }

            // Die nächsten Plätze auf ihrer Seite, und nur solche, zu denen ein Weg am Feuer vorbeiführt. Wegsuchen sind
            // teuer: nur so viele, bis genug Plätze gefunden sind.
            var path = new List<Vec2>();
            var chosen = new List<Vec2>();
            while (chosen.Count < count && TryTakeNearest(places, chosen, entry, out Vec2 place))
            {
                if (PathFinder.TryFind(c.Floor, new PathQuery { From = entry, To = place }, path)
                    && KeepsAway(path, entry, target, avoidPx))
                {
                    chosen.Add(place);
                }
                else
                {
                    places.Remove(place);
                }
            }

            if (chosen.Count < count)
            {
                return false;
            }

            for (int i = 0; i < count; i++)
            {
                Npc helper = Spawner.Spawn(c, kind, new NpcOrigin(chosen[i]));
                MotionService.Teleport(helper, SpawnSpots.Beside(c, entry, i));
                members.Add(helper.Id);
            }

            return true;
        }

        /// <summary>Stehen alle, die noch leben, an ihrem Platz? Falsch, wenn keiner mehr lebt.</summary>
        public static bool HasArrived(FloorContext c, IncidentState incident)
        {
            int arrived = 0;
            foreach (int id in incident.MemberList)
            {
                Npc helper = c.Floor.FindNpc(id);
                if (helper == null || !helper.IsStanding)
                {
                    continue;
                }

                if (Vec2.Distance(helper.Pos, helper.Origin.Home) > c.Tuning.City.Crew.ArrivedPx)
                {
                    return false;
                }

                arrived++;
            }

            return arrived > 0;
        }

        // Weit weg von den Brüdern denkt keine Figur; dort bliebe ein Helfer einfach stehen.
        private static bool TryFindEntry(FloorContext c, CityCrew tuning, Vec2 place, out Vec2 entry)
        {
            entry = place;
            for (int i = 0; i < Searches && Activity.IsNearBrothers(c, place); i++)
            {
                if (SpawnSpots.TryFind(c, place, tuning.EntryMinPx, tuning.EntryMaxPx, tuning.BrotherMinPx, out entry)
                    && Activity.IsNearBrothers(c, entry))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool KeepsAway(List<Vec2> path, Vec2 from, Vec2 target, float avoidPx)
        {
            foreach (Vec2 corner in path)
            {
                Vec2 way = corner - from;
                float share = way.LengthSquared > 0f ? MathUtil.Clamp01(Vec2.Dot(target - from, way) / way.LengthSquared) : 0f;
                if (Vec2.Distance(from + way * share, target) < avoidPx)
                {
                    return false;
                }

                from = corner;
            }

            return true;
        }

        private static List<Vec2> PlacesAround(FloorContext c, Vec2 target, float standPx)
        {
            var places = new List<Vec2>();
            for (int i = 0; i < Directions; i++)
            {
                Vec2 place = target + Vec2.FromAngle(MathUtil.TwoPi * i / Directions, standPx);
                if (WeatherLightning.IsOpenSky(c.Floor, place) && Collision.IsFree(c.Floor, place, BodyPx)
                    && LineOfSight.IsClear(c.Floor, place, target, ignoresProps: true))
                {
                    places.Add(place);
                }
            }

            return places;
        }

        private static bool TryTakeNearest(List<Vec2> places, List<Vec2> chosen, Vec2 entry, out Vec2 nearest)
        {
            nearest = default;
            float best = float.MaxValue;
            foreach (Vec2 place in places)
            {
                bool isApart = true;
                foreach (Vec2 other in chosen)
                {
                    isApart &= Vec2.Distance(place, other) >= ApartPx;
                }

                float distance = Vec2.Distance(place, entry);
                if (isApart && distance < best)
                {
                    best = distance;
                    nearest = place;
                }
            }

            return best < float.MaxValue;
        }
    }
}
