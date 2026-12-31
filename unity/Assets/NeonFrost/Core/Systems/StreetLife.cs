using System.Collections.Generic;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Die friedlichen Vorfälle der Stadt: ein betrunkener Weihnachtsmann, Sternsinger, ein Brand, Sanitäter. Sie halten sich
    /// an dieselben Sperren wie alle Vorfälle (WorldEventSystem) und bringen nie jemanden mit, der angreift.
    /// </summary>
    internal static class StreetLife
    {
        // Suchläufe nach einem Platz unter freiem Himmel; jeder prüft selbst viele Orte.
        private const int SantaSearches = 6;

        // Aufstellung der Sänger vor dem Baum, von seinem Fußpunkt aus.
        private const float SingerGapPx = 44f;
        private const float SingerBelowPx = 84f;
        private const float SingerRadiusPx = 16f;
        private const float SingerMovesPx = 90f;

        /// <summary>Führt dieser Vorfall hier Regie und nicht in WorldIncidents?</summary>
        public static bool Owns(IncidentKind kind)
        {
            return kind == IncidentKind.Santa || kind == IncidentKind.Carol || kind == IncidentKind.Fire || kind == IncidentKind.Medics;
        }

        /// <summary>Beginnt diesen Vorfall; falsch, wenn es dafür gerade keinen Anlass oder Ort gibt.</summary>
        public static bool TryStart(FloorContext c, IncidentState incident, IncidentKind kind)
        {
            switch (kind)
            {
                case IncidentKind.Santa:
                    return TryPlaceSanta(c, incident);
                case IncidentKind.Carol:
                    return TryStartCarol(c, incident);
                case IncidentKind.Fire:
                    return StreetBlaze.TryStart(c, incident);
                case IncidentKind.Medics:
                    return StreetMedics.TryStart(c, incident);
                default:
                    return false;
            }
        }

        /// <summary>Führt den laufenden Vorfall einen Schritt weiter und beendet ihn.</summary>
        public static void Step(FloorContext c, IncidentState incident)
        {
            incident.WithdrawLeft -= c.Dt;
            switch (incident.Kind)
            {
                case IncidentKind.Carol:
                    StepCarol(c, incident);
                    break;
                case IncidentKind.Fire:
                    StreetBlaze.Step(c, incident);
                    break;
                case IncidentKind.Medics:
                    StreetMedics.Step(c, incident);
                    break;
            }
        }

        // Er ist kein laufender Vorfall: Er steht einfach da, bis ihm jemand hilft, und bleibt danach.
        private static bool TryPlaceSanta(FloorContext c, IncidentState incident)
        {
            if (c.Floor.Season != Season.Winter)
            {
                // Im Sommer wäre er nur ein Rätsel; dann kommt ein anderer Vorfall an die Reihe.
                return false;
            }

            CitySanta tuning = c.Tuning.City.Santa;
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.Kind == tuning.Kind && npc.IsStanding)
                {
                    return false;
                }
            }

            Vec2 near = c.World.Pick(c.Floor.PlayerList).Pos;
            for (int i = 0; i < SantaSearches; i++)
            {
                if (SpawnSpots.TryFind(c, near, tuning.DistanceMinPx, tuning.DistanceMaxPx, tuning.DistanceMinPx, out Vec2 spot)
                    && WeatherLightning.IsOpenSky(c.Floor, spot))
                {
                    Spawner.Spawn(c, tuning.Kind, new NpcOrigin(spot)).Facing = Vec2.Down;
                    WorldIncidents.Remember(c, incident, IncidentKind.Santa);
                    c.Notice("run.santa");
                    return true;
                }
            }

            return false;
        }

        private static bool TryStartCarol(FloorContext c, IncidentState incident)
        {
            CityCarol tuning = c.Tuning.City.Carol;
            Prop tree = FindTree(c.Floor);
            if (tree == null)
            {
                return false;
            }

            float distance = WorldIncidents.DistanceToBrothers(c, tree.Pos);
            if (distance < tuning.DistanceMinPx || distance > tuning.DistanceMaxPx)
            {
                return false;
            }

            var spots = new List<Vec2>();
            for (int i = 0; i < tuning.Singers; i++)
            {
                // Ein Geschenk oder Schneemann im Weg: Sie stellen sich daneben.
                Vec2 wish = SingerSpot(tree, i, tuning.Singers);
                Vec2 spot = FreeSpot.Near(c.Floor, wish, SingerRadiusPx);
                if (!WeatherLightning.IsOpenSky(c.Floor, spot) || Vec2.Distance(spot, wish) > SingerMovesPx)
                {
                    return false;
                }

                spots.Add(spot);
            }

            for (int i = 0; i < tuning.Singers; i++)
            {
                Npc singer = Spawner.Spawn(c, tuning.Singer, new NpcOrigin(spots[i], SpawnRole.Singer));
                singer.Facing = Vec2.Down;
                incident.MemberList.Add(singer.Id);
            }

            c.Floor.City.SongLeft = tuning.SongSeconds;
            WorldIncidents.Begin(c, incident, IncidentKind.Carol, tree.Pos, tuning.Seconds);
            c.Notice("run.carol");
            return true;
        }

        // Ihre Zeit läuft nur, solange jemand zuhört; sonst wären sie weg, bevor ein Bruder den Baum erreicht.
        private static void StepCarol(FloorContext c, IncidentState incident)
        {
            CityCarol tuning = c.Tuning.City.Carol;
            CityState city = c.Floor.City;
            if (WorldIncidents.DistanceToBrothers(c, incident.Center) < tuning.HearRangePx)
            {
                incident.Left -= c.Dt;
                city.SongLeft -= c.Dt;
                if (city.SongLeft <= 0f)
                {
                    city.SongLeft = tuning.SongSeconds;
                    if (c.Floor.FindNpc(c.World.Pick(incident.MemberList)) is Npc singer && singer.IsStanding)
                    {
                        Barks.TrySay(c, singer, Chatter.Singer);
                    }
                }
            }

            if (incident.Left <= 0f || incident.WithdrawLeft <= 0f || WorldIncidents.CountStanding(c, incident) == 0)
            {
                WorldIncidents.End(incident);
            }
        }

        private static Vec2 SingerSpot(Prop tree, int number, int count)
        {
            return tree.Pos + new Vec2((number - (count - 1) * 0.5f) * SingerGapPx, SingerBelowPx);
        }

        private static Prop FindTree(FloorState floor)
        {
            foreach (Prop prop in floor.PropList)
            {
                if (prop.Def.Interaction != null && prop.Def.Interaction.Kind == PropInteractionKind.ChristmasTree)
                {
                    return prop;
                }
            }

            return null;
        }
    }
}
