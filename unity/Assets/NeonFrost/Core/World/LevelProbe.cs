using System.Collections.Generic;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>Hält die aufgebaute Karte und die gefundenen Mängel; sagt den Teilen der Kartenprüfung, was erreichbar ist.</summary>
    internal sealed class LevelProbe
    {
        /// <summary>So nah muss man an Ziele und Stationen herankommen; das Spiel erlaubt etwas mehr.</summary>
        public const float ReachPx = 40f;

        public const string BlockedRemedy = "Stelle das Ding um oder entferne das Möbelstück oder die Wand davor.";

        public LevelProbe(LevelDef level, FloorState floor, ReachMap reach)
        {
            Level = level;
            Floor = floor;
            Reach = reach;
        }

        public LevelDef Level { get; }
        public FloorState Floor { get; }
        public ReachMap Reach { get; }
        public List<LevelProblem> Problems { get; } = new List<LevelProblem>();

        public bool IsNear(Vec2 pos, float distance)
        {
            return Reach.Touches(PointRect(pos), distance);
        }

        public static RectF PointRect(Vec2 pos)
        {
            return new RectF(pos.X, pos.Y, 0f, 0f);
        }

        public bool IsInSecretRoom(Vec2 pos)
        {
            LevelRoom room = Floor.RoomAt(pos);
            return room != null && room.Kind == RoomKind.Secret;
        }

        public void Need(bool isReachable, string thing, Vec2 pos)
        {
            if (!isReachable)
            {
                Report("Nicht zu Fuß erreichbar", thing, pos, BlockedRemedy);
            }
        }

        public void Report(string title, string thing, Vec2 pos, string remedy, bool isWarning = false)
        {
            Problems.Add(new LevelProblem(Level.Id, title, thing, Floor.Map.ToTile(pos.X), Floor.Map.ToTile(pos.Y), remedy, isWarning));
        }
    }
}
