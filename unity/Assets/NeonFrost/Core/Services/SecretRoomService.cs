using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>Verrät den Geheimraum der Ebene auf der kleinen Karte und merkt, wenn ihn ein Bruder betreten hat.</summary>
    internal static class SecretRoomService
    {
        /// <summary>Gibt es einen Geheimraum, von dem die Brüder noch nichts wissen?</summary>
        public static bool CanReveal(FloorState floor)
        {
            return !floor.IsSecretKnown && !floor.IsSecretFound && RoomOf(floor) != null;
        }

        /// <summary>Markiert ihn und meldet es; falsch, wenn es nichts Neues zu verraten gibt.</summary>
        public static bool TryReveal(FloorContext c)
        {
            if (!CanReveal(c.Floor))
            {
                return false;
            }

            c.Floor.IsSecretKnown = true;
            c.Notice("stations.secret_marked");
            return true;
        }

        public static void Step(FloorContext c)
        {
            if (c.Floor.IsSecretFound)
            {
                return;
            }

            foreach (Player player in c.Floor.PlayerList)
            {
                LevelRoom room = c.Floor.RoomAt(player.Pos);
                if (room != null && room.Kind == RoomKind.Secret)
                {
                    c.Floor.IsSecretFound = true;
                    c.Notice("stations.secret_found");
                    return;
                }
            }
        }

        /// <summary>Der Geheimraum der Karte; null, wenn sie keinen hat.</summary>
        public static LevelRoom RoomOf(FloorState floor)
        {
            foreach (LevelRoom room in floor.Level.Rooms)
            {
                if (room.Kind == RoomKind.Secret)
                {
                    return room;
                }
            }

            return null;
        }
    }
}
