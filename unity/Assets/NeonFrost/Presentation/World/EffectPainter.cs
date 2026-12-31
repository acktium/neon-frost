using System;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>Malt die kurzlebigen Dinge aus WorldEffects und die Flammen brennender Flächen.</summary>
    internal sealed class EffectPainter
    {
        // Je Feuerfläche so viele Flammen; große Flächen bekommen größere, nicht mehr.
        private const int FlamesPerFire = 14;
        private const float GoldenAngle = 2.39996f;

        private static readonly Rgba FireRim = new Rgba(255, 120, 50, 150);
        private static readonly Rgba FireGround = new Rgba(255, 90, 30, 120);

        private readonly WorldEffects _effects;
        private readonly ShapePen _pen;
        private readonly SpriteRef _ring;
        private readonly FlamePen _flame;
        private readonly SpriteRef _glow;

        public EffectPainter(SpriteCatalog sprites, WorldEffects effects)
        {
            _effects = effects;
            _pen = new ShapePen(sprites) { Layer = SpriteLayer.Effect, Glows = true };
            _ring = sprites.Find("fx/ring");
            _flame = new FlamePen(sprites);
            _glow = sprites.Find("fx/light_radial");
        }

        public void Paint(PaintScene scene)
        {
            _effects.Marks.Paint(scene);
            _effects.Tracks.Paint(scene);
            _effects.Litter.Paint(scene);
            _effects.Corpses.Paint(scene);
            PaintFires(scene);
            PaintRings(scene);
            PaintBeams(scene);
            _effects.Particles.Paint(scene);
        }

        private void PaintFires(PaintScene scene)
        {
            for (int i = 0; i < scene.Floor.Zones.Count; i++)
            {
                Zone zone = scene.Floor.Zones[i];
                if (zone.Effect != ZoneEffect.Fire || zone.Removed || !scene.Reach.Inflate(zone.Radius).Contains(zone.Pos))
                {
                    continue;
                }

                // Der Rand liegt genau auf dem Radius, in dem es brennt.
                var size = new Vec2(zone.Radius * 2f, zone.Radius * 2f);
                scene.Canvas.Add(new SpriteDraw(_glow, zone.Pos, size, SpriteLayer.GroundMark) { Color = FireGround });
                scene.Canvas.Add(new SpriteDraw(_ring, zone.Pos, size, SpriteLayer.GroundMark) { Color = FireRim });
                float fading = MathUtil.Clamp01(zone.State.SecondsLeft / 0.5f);
                for (int k = 0; k < FlamesPerFire; k++)
                {
                    PaintFlame(scene, zone, k, fading);
                }
            }
        }

        private void PaintFlame(PaintScene scene, Zone zone, int number, float fading)
        {
            // Sonnenblumenmuster: gleichmäßig verteilt, ohne Zufall und immer innerhalb der Fläche.
            float distance = zone.Radius * 0.88f * MathF.Sqrt((number + 0.5f) / FlamesPerFire);
            Vec2 foot = zone.Pos + Vec2.FromAngle(number * GoldenAngle + zone.Id, distance);
            float scale = MathUtil.Clamp(zone.Radius / 55f, 0.8f, 1.7f);
            _flame.Paint(scene.Canvas, foot, scene.Time * 1.4f + number * 0.37f, scale, fading, foot.Y);
        }

        private void PaintRings(PaintScene scene)
        {
            for (int i = 0; i < _effects.Rings.Count; i++)
            {
                ref Flash ring = ref _effects.Rings[i];
                float grown = 1f - ring.Left * ring.Left;
                float width = ring.Size * 2f * grown;
                scene.Canvas.Add(new SpriteDraw(_ring, ring.From, new Vec2(width, width), SpriteLayer.Effect)
                {
                    Color = ring.Color.Faded(ring.Left)
                });
            }
        }

        private void PaintBeams(PaintScene scene)
        {
            for (int i = 0; i < _effects.Beams.Count; i++)
            {
                ref Flash beam = ref _effects.Beams[i];
                _pen.Line(scene.Canvas, beam.From, beam.To, MathF.Max(1f, beam.Size * beam.Left), beam.Color.Faded(beam.Left));
            }
        }
    }
}
