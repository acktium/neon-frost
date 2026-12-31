using NeonFrost.Core.Math;
using UnityEngine;

namespace NeonFrost.Host
{
    /// <summary>
    /// Rechnet als einzige Stelle Weltpixel (y nach unten) in Unity-Einheiten (y nach oben) um. Die beiden Ansichten
    /// liegen weit auseinander in derselben Szene: So sieht keine Kamera Bilder oder Lichter der anderen.
    /// </summary>
    internal static class WorldUnits
    {
        public const float PixelsPerUnit = 48f;

        // Weiter als jede Karte breit ist und klein genug, dass float dort noch auf 1/100 Pixel genau rechnet.
        private const float ViewSpacingUnits = 1000f;

        public static Vector3 Point(Vec2 world, int view)
        {
            return new Vector3(view * ViewSpacingUnits + world.X / PixelsPerUnit, -world.Y / PixelsPerUnit, 0f);
        }

        public static float Length(float pixels) => pixels / PixelsPerUnit;

        /// <summary>Drehung um z: im Kern im Uhrzeigersinn und in Bogenmaß, in Unity gegen ihn und in Grad.</summary>
        public static Quaternion Rotation(float radians)
        {
            return radians == 0f ? Quaternion.identity : Quaternion.Euler(0f, 0f, -radians * Mathf.Rad2Deg);
        }

        public static Color32 Tint(Presentation.Frame.Rgba color) => new Color32(color.R, color.G, color.B, color.A);
    }
}
