using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>Malt Geschosse in Flugrichtung und in ihrer Farbe, mit einem kleinen Schatten an dem Ort, an dem sie wirken.</summary>
    internal sealed class ProjectilePainter
    {
        /// <summary>So hoch über dem Boden fliegt ein Geschoss am Bild (Brusthöhe).</summary>
        public const float HeightPx = 16f;

        // Bis zu dieser Bildbreite gilt ein Geschossbild als Kugel; sein Bild wächst mit dem Trefferradius.
        private const float SmallRadiusPx = 4f;
        private const float MaxGrowth = 2.2f;
        private static readonly Rgba ShadowTint = new Rgba(255, 255, 255, 120);

        private readonly SpriteCatalog _sprites;
        private readonly SpriteRef _shadow;

        public ProjectilePainter(SpriteCatalog sprites)
        {
            _sprites = sprites;
            _shadow = sprites.Find("fx/shadow");
        }

        public void Paint(PaintScene scene)
        {
            for (int i = 0; i < scene.Floor.Projectiles.Count; i++)
            {
                Projectile projectile = scene.Floor.Projectiles[i];
                Vec2 pos = scene.Between(projectile.PrevPos, projectile.Pos);
                if (projectile.Removed || !scene.Reach.Contains(pos))
                {
                    continue;
                }

                SpriteRef sprite = _sprites.FindOrMissing(projectile.Sprite);
                float growth = MathUtil.Clamp(projectile.Radius / SmallRadiusPx, 1f, MaxGrowth);
                ColorRgb color = projectile.Color;
                scene.Canvas.Add(new SpriteDraw(_shadow, pos, new Vec2(14f, 6f) * growth, SpriteLayer.Shadow) { Color = ShadowTint });
                scene.Canvas.Add(new SpriteDraw(sprite, pos - new Vec2(0f, HeightPx), _sprites.SizeOf(sprite) * growth,
                    SpriteLayer.Effect) { Rotation = projectile.Velocity.Angle, Color = new Rgba(color.R, color.G, color.B) });
            }
        }
    }
}
