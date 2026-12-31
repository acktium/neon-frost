using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>Nennt, worüber jemand Bescheid weiß.</summary>
    internal enum HintKind
    {
        /// <summary>Straßendoc, Waffenhändler und Gang-Boss; erzählt der Barkeeper.</summary>
        Service,

        /// <summary>Geheimraum; Informantin und Obdachloser.</summary>
        Secret,

        /// <summary>Gesuchte Person, ohne eine der Mann mit der Schlüsselkarte; verkauft die Informantin.</summary>
        Target
    }

    /// <summary>
    /// Erzählt den Brüdern etwas, das auf dieser Ebene stimmt, mit der Himmelsrichtung dazu. Jeder Hinweis hat in
    /// texts/stations.json vier Fassungen in fester Reihenfolge: Norden, Osten, Süden, Westen.
    /// </summary>
    internal static class StationHints
    {
        // Vier Himmelsrichtungen, wie die Fassungen in texts/stations.json.
        private const int DirectionCount = 4;

        /// <summary>Gibt es dazu überhaupt etwas zu erzählen?</summary>
        public static bool IsAnyKnown(FloorContext c, HintKind kind)
        {
            return kind == HintKind.Secret ? FindSecretRoom(c.Floor, out Vec2 _)
                : kind == HintKind.Target ? FindTarget(c.Floor, out Vec2 _) || FindKeyholder(c.Floor, out Vec2 _)
                : FindStation(c.Floor, StationKind.Doc, out Vec2 _) || FindStation(c.Floor, StationKind.WeaponDealer, out Vec2 _)
                || FindGangBoss(c.Floor, out Vec2 _);
        }

        /// <summary>Textschlüssel, der vor dem Kauf sagt, worüber die Informantin Bescheid weiß.</summary>
        public static string OfferKey(FloorContext c)
        {
            bool isSecret = SecretRoomService.CanReveal(c.Floor);
            if (FindTarget(c.Floor, out Vec2 _))
            {
                return isSecret ? "stations.info_target_secret" : "stations.info_target";
            }

            if (FindKeyholder(c.Floor, out Vec2 _))
            {
                return isSecret ? "stations.info_keycard_secret" : "stations.info_keycard";
            }

            return "stations.info_secret";
        }

        /// <summary>Erzählt einen zufälligen Hinweis dieser Art; falsch, wenn es nichts zu erzählen gibt.</summary>
        public static bool TryTell(FloorContext c, Npc speaker, HintKind kind)
        {
            var known = new List<KeyValuePair<string, Vec2>>();
            if (kind == HintKind.Secret)
            {
                Add(known, FindSecretRoom(c.Floor, out Vec2 secret), "stations.hint_secret", secret);
            }
            else if (kind == HintKind.Target)
            {
                bool isWanted = FindTarget(c.Floor, out Vec2 target);
                Add(known, isWanted, "stations.hint_target", target);
                Add(known, FindKeyholder(c.Floor, out Vec2 holder) && !isWanted, "stations.hint_keycard", holder);
            }
            else
            {
                Add(known, FindStation(c.Floor, StationKind.Doc, out Vec2 doc), "stations.hint_doc", doc);
                Add(known, FindStation(c.Floor, StationKind.WeaponDealer, out Vec2 dealer), "stations.hint_dealer", dealer);
                Add(known, FindGangBoss(c.Floor, out Vec2 boss), "stations.hint_gang", boss);
            }

            if (known.Count == 0)
            {
                return false;
            }

            KeyValuePair<string, Vec2> hint = c.World.Pick(known);
            c.Emit(new SimEvent(SimEventKind.Bark, speaker.Id, pos: speaker.Pos, amount: DirectionOf(hint.Value - speaker.Pos),
                amount2: c.Tuning.Behavior.HintSeconds, key: hint.Key));
            return true;
        }

        /// <summary>0 Norden, 1 Osten, 2 Süden, 3 Westen; auf dem Bildschirm zeigt Y nach unten.</summary>
        internal static int DirectionOf(Vec2 offset)
        {
            float quarter = offset.Angle / (MathUtil.TwoPi / DirectionCount);
            int fromEast = (int)MathF.Round(quarter);
            return ((fromEast + 1) % DirectionCount + DirectionCount) % DirectionCount;
        }

        private static void Add(List<KeyValuePair<string, Vec2>> known, bool isFound, string key, Vec2 pos)
        {
            if (isFound)
            {
                known.Add(new KeyValuePair<string, Vec2>(key, pos));
            }
        }

        private static bool FindStation(FloorState floor, StationKind kind, out Vec2 pos)
        {
            foreach (Station station in floor.Stations.StationList)
            {
                Npc npc = floor.FindNpc(station.NpcId);
                if (station.Level.Kind == kind && npc != null && npc.IsStanding)
                {
                    pos = npc.Pos;
                    return true;
                }
            }

            pos = default;
            return false;
        }

        private static bool FindSecretRoom(FloorState floor, out Vec2 pos)
        {
            LevelRoom room = SecretRoomService.RoomOf(floor);
            pos = room == null ? default
                : new Vec2(room.Tiles.X + room.Tiles.Width / 2f, room.Tiles.Y + room.Tiles.Height / 2f) * floor.Map.TileSize;
            return room != null;
        }

        private static bool FindTarget(FloorState floor, out Vec2 pos)
        {
            foreach (Npc npc in floor.NpcList)
            {
                if (npc.IsStanding && npc.Origin.Role == SpawnRole.Target)
                {
                    pos = npc.Pos;
                    return true;
                }
            }

            pos = default;
            return false;
        }

        // Nur wer noch mit sich reden lässt, ist einen Hinweis wert.
        private static bool FindGangBoss(FloorState floor, out Vec2 pos)
        {
            foreach (Npc npc in floor.NpcList)
            {
                if (npc.IsStanding && npc.Origin.Role == SpawnRole.GangLeader
                    && floor.Gangs.CornerOf(npc.Origin.Group)?.Mood == GangMood.Neutral)
                {
                    pos = npc.Pos;
                    return true;
                }
            }

            pos = default;
            return false;
        }

        private static bool FindKeyholder(FloorState floor, out Vec2 pos)
        {
            foreach (Npc npc in floor.NpcList)
            {
                if (npc.IsStanding && npc.Origin.Drops == PickupKeys.Keycard)
                {
                    pos = npc.Pos;
                    return true;
                }
            }

            pos = default;
            return false;
        }
    }
}
