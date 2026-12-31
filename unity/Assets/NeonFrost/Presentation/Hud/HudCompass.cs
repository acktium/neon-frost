using System;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>Nennt, aus welcher Himmelsrichtung etwas kommt, vom nächsten stehenden Bruder aus gesehen.</summary>
    public static class HudCompass
    {
        private const int DirectionCount = 8;

        /// <summary>Zum Beispiel "aus Nordosten"; sehr nah heißt es "ganz in der Nähe".</summary>
        public static string From(UiTexts texts, FloorState floor, Vec2 pos, float nearbyPx)
        {
            Vec2 way = Vec2.Zero;
            float nearest = float.MaxValue;
            foreach (Player player in floor.Players)
            {
                float distance = Vec2.Distance(player.Pos, pos);
                if (distance < nearest && !player.IsDowned)
                {
                    nearest = distance;
                    way = pos - player.Pos;
                }
            }

            return way.Length < nearbyPx ? texts.Get("hud.from_nearby") : texts.Get("hud.from_direction", IndexOf(way));
        }

        /// <summary>0 Norden, dann im Uhrzeigersinn; auf dem Bildschirm zeigt Y nach unten.</summary>
        internal static int IndexOf(Vec2 way)
        {
            int fromEast = (int)MathF.Round(way.Angle / (MathUtil.TwoPi / DirectionCount));
            return (fromEast + 2 + DirectionCount) % DirectionCount;
        }
    }
}
