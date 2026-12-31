using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Lässt die Brüder beim ersten Betreten eines besonderen Raums zwei Sätze wechseln: je Raumart und Ebene einmal, nie im
    /// Kampf und mit langen Pausen. Wer allein spielt, bekommt keine Antwort.
    /// </summary>
    internal static class RoomTalk
    {
        private const string AnswerSuffix = "_answer";

        public static void Step(FloorContext c)
        {
            CityRooms tuning = c.Tuning.City.Rooms;
            CityState city = c.Floor.City;
            city.QuietSeconds = WorldEventSystem.IsCalm(c) ? city.QuietSeconds + c.Dt : 0f;
            city.TalkPauseLeft = MathF.Max(0f, city.TalkPauseLeft - c.Dt);
            if (city.AnswerKey.Length > 0)
            {
                StepAnswer(c, tuning, city);
                return;
            }

            if (c.Floor.Time < tuning.FirstSeconds || city.QuietSeconds < tuning.QuietSeconds || city.TalkPauseLeft > 0f)
            {
                return;
            }

            foreach (Player player in c.Floor.PlayerList)
            {
                LevelRoom room = c.Floor.RoomAt(player.Pos);
                string key = room == null ? "" : KeyOf(room);
                if (key.Length > 0 && !city.ToldList.Contains(key))
                {
                    Begin(c, tuning, city, player, room, key);
                    return;
                }
            }
        }

        /// <summary>Textschlüssel zu einem Raum; leer, wenn die Brüder zu dieser Art nichts zu sagen haben.</summary>
        public static string KeyOf(LevelRoom room)
        {
            switch (room.Use)
            {
                case RoomUse.Club:
                    return "rooms.club";
                case RoomUse.Clinic:
                    return "rooms.clinic";
                case RoomUse.WeaponShop:
                    return "rooms.weapon_shop";
                case RoomUse.Shop:
                    return "rooms.shop";
                case RoomUse.Bar:
                    return "rooms.bar";
            }

            switch (room.Kind)
            {
                case RoomKind.Home:
                    return "rooms.home";
                case RoomKind.Bar:
                    return "rooms.bar";
                case RoomKind.Shop:
                    return "rooms.shop";
                case RoomKind.Office:
                    return "rooms.office";
                case RoomKind.Factory:
                    return "rooms.factory";
                case RoomKind.Hideout:
                    return "rooms.hideout";
                case RoomKind.Vault:
                    return "rooms.vault";
                case RoomKind.Secret:
                    return "rooms.secret";
                case RoomKind.Arena:
                    return "rooms.arena";
                default:
                    return "";
            }
        }

        private static void Begin(FloorContext c, CityRooms tuning, CityState city, Player speaker, LevelRoom room, string key)
        {
            city.ToldList.Add(key);
            city.TalkPauseLeft = tuning.PauseSeconds;

            // Kein Zufall nötig: Raum und Ebene wechseln die Fassung oft genug.
            int variant = (room.Id + c.Floor.Number) % c.Content.Texts.All(key).Count;
            Say(c, tuning, speaker, key, variant);
            foreach (Player other in c.Floor.PlayerList)
            {
                if (other != speaker)
                {
                    city.AnswerKey = key + AnswerSuffix;
                    city.AnswerVariant = variant;
                    city.AnswerSpeakerId = other.Id;
                    city.AnswerLeft = tuning.AnswerSeconds;
                }
            }
        }

        private static void StepAnswer(FloorContext c, CityRooms tuning, CityState city)
        {
            city.AnswerLeft -= c.Dt;
            bool isCalm = city.QuietSeconds > 0f;
            if (isCalm && city.AnswerLeft > 0f)
            {
                return;
            }

            // Bricht dazwischen ein Kampf los, bleibt die Antwort aus.
            if (isCalm && c.Floor.FindActor(city.AnswerSpeakerId) is Player speaker)
            {
                Say(c, tuning, speaker, city.AnswerKey, city.AnswerVariant);
            }

            city.AnswerKey = "";
        }

        private static void Say(FloorContext c, CityRooms tuning, Player speaker, string key, int variant)
        {
            c.Emit(new SimEvent(SimEventKind.Bark, speaker.Id, pos: speaker.Pos, amount: variant, amount2: tuning.LineSeconds,
                key: c.TextOfSeason(key)));
        }
    }
}
