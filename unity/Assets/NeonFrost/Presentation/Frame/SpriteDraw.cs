using System;
using NeonFrost.Core.Math;

namespace NeonFrost.Presentation.Frame
{
    /// <summary>Ordnet Bilder von unten nach oben; innerhalb von Standing entscheidet SortY.</summary>
    public enum SpriteLayer
    {
        Floor,
        Decal,
        GroundMark,
        Shadow,
        Standing,
        Overhead,
        Effect,
        Weather
    }

    /// <summary>Spiegelt ein Bild an seinem Ankerpunkt.</summary>
    [Flags]
    public enum SpriteFlip
    {
        None = 0,
        Horizontal = 1,
        Vertical = 2
    }

    /// <summary>Beschreibt ein zu zeichnendes Bild der Welt für genau ein Bild.</summary>
    public struct SpriteDraw
    {
        public SpriteRef Sprite;

        /// <summary>Weltpixel, an denen der Ankerpunkt des Bildes liegt.</summary>
        public Vec2 Position;

        /// <summary>Gezeichnete Größe in Weltpixeln.</summary>
        public Vec2 Size;

        /// <summary>Bogenmaß, positiv im Uhrzeigersinn am Bild.</summary>
        public float Rotation;

        public Rgba Color;
        public SpriteLayer Layer;

        /// <summary>Größeres Sortier-y liegt weiter vorn (meist der Fußpunkt).</summary>
        public float SortY;

        /// <summary>Stärke der Leuchtebene: 0 aus, 1 normal.</summary>
        public float Glow;

        /// <summary>Weiße Silhouette bei Treffern: 0 keine, 1 voll.</summary>
        public float HitFlash;

        public SpriteFlip Flip;

        /// <summary>Üblicher Fall: weiß getönt, ungedreht, sortiert nach dem eigenen Fußpunkt, Leuchtebene normal.</summary>
        public SpriteDraw(SpriteRef sprite, Vec2 position, Vec2 size, SpriteLayer layer)
        {
            Sprite = sprite;
            Position = position;
            Size = size;
            Rotation = 0f;
            Color = Rgba.White;
            Layer = layer;
            SortY = position.Y;
            Glow = 1f;
            HitFlash = 0f;
            Flip = SpriteFlip.None;
        }
    }

    /// <summary>Beschreibt ein Licht der Welt für genau ein Bild: rundum oder als Kegel.</summary>
    public struct LightDraw
    {
        public Vec2 Position;

        /// <summary>Reichweite in Weltpixeln.</summary>
        public float Radius;

        public Rgba Color;
        public float Intensity;

        /// <summary>Ganzer Öffnungswinkel in Bogenmaß; 0 heißt: leuchtet rundum.</summary>
        public float ConeAngle;

        /// <summary>Blickrichtung des Kegels in Bogenmaß; ohne Kegel ohne Bedeutung.</summary>
        public float Direction;

        public bool CastsShadows;

        public LightDraw(Vec2 position, float radius, Rgba color, float intensity, bool castsShadows = false)
        {
            Position = position;
            Radius = radius;
            Color = color;
            Intensity = intensity;
            ConeAngle = 0f;
            Direction = 0f;
            CastsShadows = castsShadows;
        }

        public bool IsCone => ConeAngle > 0f;
    }
}
