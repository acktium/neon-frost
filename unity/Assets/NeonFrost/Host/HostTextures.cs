using System;
using UnityEngine;

namespace NeonFrost.Host
{
    /// <summary>Rechnet die wenigen Bilder aus, die nur der Zeichner braucht; alle sind weiß bis auf die Trennlinie.</summary>
    internal static class HostTextures
    {
        private static readonly Color32 LineStart = new Color32(0, 229, 255, 255);
        private static readonly Color32 LineEnd = new Color32(255, 43, 214, 255);

        public static Sprite Plain() => Make(4, 4, (u, v) => Color.white);

        /// <summary>Rand für Treffer: innen frei, außen voll; Maße aus der Vorlage.</summary>
        public static Sprite Vignette() => Make(128, 72, (u, v) => new Color(1f, 1f, 1f, EdgeAt(u, v, 1.15f, 0.34f, 0.8f)));

        /// <summary>Lichtschein, der wie in der Vorlage mit (1 - d²)² zum Rand hin ausläuft.</summary>
        public static Sprite Light() => Make(128, 128, (u, v) =>
            new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Max(0f, 1f - 4f * new Vector2(u - 0.5f, v - 0.5f).sqrMagnitude), 2f)));

        /// <summary>Verlauf Cyan nach Magenta von links oben nach rechts unten; passt für beide Richtungen der Linie.</summary>
        public static Sprite Divider() => Make(32, 32, (u, v) => Color.Lerp(LineStart, LineEnd, (u + 1f - v) * 0.5f));

        // Weicher Übergang von 0 nach 1 zwischen zwei Abständen von der Bildmitte.
        private static float EdgeAt(float u, float v, float stretchY, float from, float to)
        {
            float distance = new Vector2(u - 0.5f, (v - 0.5f) * stretchY).magnitude;
            return Mathf.SmoothStep(0f, 1f, (distance - from) / (to - from));
        }

        private static Sprite Make(int width, int height, Func<float, float, Color> colorAt)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < width * height; i++)
            {
                texture.SetPixel(i % width, i / width, colorAt((i % width + 0.5f) / width, (i / width + 0.5f) / height));
            }

            texture.Apply(false, true);

            // Genau eine Unity-Einheit breit: Die Größe des Objekts ist dann die gezeichnete Größe.
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), width, 0, SpriteMeshType.FullRect);
        }
    }
}
