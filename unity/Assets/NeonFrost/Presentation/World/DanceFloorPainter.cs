using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Malt Tanzflächen: farbige Felder, die im Takt die Farbe tauschen, und drei ruhige Lichtringe darüber. Er malt nur; was
    /// auf der Fläche geschieht, regelt der Kern.
    /// </summary>
    internal sealed class DanceFloorPainter
    {
        private const float FieldPx = 48f;
        private const float RingFlatten = 0.6f;
        private const float RingTurnsPerSecond = 0.35f;

        // Farben der Vorlage: dunkel und satt, damit Figuren darauf lesbar bleiben.
        private static readonly IReadOnlyList<Rgba> Colors = new[]
        {
            new Rgba(180, 32, 140), new Rgba(32, 152, 180), new Rgba(180, 128, 32),
            new Rgba(80, 180, 80), new Rgba(180, 48, 48), new Rgba(112, 72, 184)
        };

        private static readonly IReadOnlyList<float> RingShares = new[] { 1f, 0.72f, 0.45f };
        private static readonly Rgba RingColor = new Rgba(255, 90, 200);

        private readonly SceneGround _tuning;
        private readonly SpriteRef _field;
        private readonly SpriteRef _ring;

        public DanceFloorPainter(SceneGround tuning, SpriteCatalog sprites)
        {
            _tuning = tuning;
            _field = sprites.Find("fx/dance_field");
            _ring = sprites.Find("fx/ring");
        }

        public void Paint(PaintScene scene)
        {
            IReadOnlyList<LevelZone> zones = scene.Floor.Level.Zones;
            for (int i = 0; i < zones.Count; i++)
            {
                LevelZone zone = zones[i];
                var area = new RectF(zone.Position.X, zone.Position.Y, zone.WidthPx, zone.HeightPx);
                if (zone.Kind == ZoneKind.DanceFloor && zone.RadiusPx <= 0f && scene.Reach.Overlaps(area))
                {
                    PaintFields(scene, area);
                    PaintRings(scene, area);
                }
            }
        }

        private void PaintFields(PaintScene scene, RectF area)
        {
            int columns = Math.Max(1, (int)MathF.Round(area.Width / FieldPx));
            int rows = Math.Max(1, (int)MathF.Round(area.Height / FieldPx));
            var size = new Vec2(area.Width / columns, area.Height / rows);
            int beat = (int)(scene.Time * _tuning.DanceBeatsPerSecond);
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    float strength = 0.72f + 0.2f * MathF.Sin(scene.Time * 2.2f + x + y);
                    var at = new Vec2(area.X + (x + 0.5f) * size.X, area.Y + (y + 0.5f) * size.Y);
                    scene.Canvas.Add(new SpriteDraw(_field, at, size, SpriteLayer.Decal)
                    {
                        Color = Colors[(x * 3 + y * 5 + beat) % Colors.Count].Faded(strength * _tuning.DanceStrength)
                    });
                }
            }
        }

        private void PaintRings(PaintScene scene, RectF area)
        {
            for (int i = 0; i < RingShares.Count; i++)
            {
                float pulse = 0.6f + 0.4f * MathF.Sin((scene.Time * RingTurnsPerSecond - i / 3f) * MathUtil.TwoPi);
                float width = area.Width * RingShares[i];
                scene.Canvas.Add(new SpriteDraw(_ring, area.Center, new Vec2(width, MathF.Min(width * RingFlatten, area.Height)),
                    SpriteLayer.Decal) { Color = RingColor.Faded(pulse * _tuning.DanceRingStrength) });
            }
        }
    }
}
