using System;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Malt die Aussicht vom Turm: die Stadt in der Leere nördlich der Balkonkante, je Etage höher und mit mehr Bränden. Es sind
    /// wenige große Bilder; sie enden an der Kante und liegen unter allen Figuren, verdecken also nie das Spielfeld.
    /// </summary>
    internal sealed class TowerView
    {
        private const string Start = "world/tower_view_";
        private const float GlowWidth = 420f;
        private const float GlowHeight = 220f;

        private readonly SceneTowerView _tuning;
        private readonly SpriteCatalog _sprites;
        private readonly SpriteRef _light;
        private readonly Rgba _tone;
        private FloorState _floor;
        private SpriteRef _back;
        private SpriteRef _front;
        private float _edge;
        private bool _isShown;

        public TowerView(SceneTowerView tuning, SpriteCatalog sprites)
        {
            _tuning = tuning;
            _sprites = sprites;
            _light = sprites.Find("fx/light_radial");
            var tone = (byte)(tuning.Tone * 255f);
            _tone = new Rgba(tone, tone, tone);
        }

        public void Paint(PaintScene scene)
        {
            Refresh(scene.Floor);
            if (!_isShown || scene.Seen.Top >= _edge)
            {
                return;
            }

            PaintRow(scene, _back, _tuning.BackFollow);
            PaintGlow(scene);
            PaintRow(scene, _front, _tuning.FrontFollow);
        }

        // Nur Etagen mit Balkon und eigenem Bild haben eine Aussicht.
        private void Refresh(FloorState floor)
        {
            if (floor == _floor)
            {
                return;
            }

            _floor = floor;
            _isShown = false;
            FloorDef def = floor.Def;
            if (def.LastStage <= 1)
            {
                return;
            }

            foreach (LevelZone zone in floor.Level.Zones)
            {
                if (zone.Kind == ZoneKind.Balcony)
                {
                    string name = Start + def.Stages[floor.Stage - 1].Id;
                    _edge = zone.Position.Y;
                    _isShown = _sprites.TryFind(name + "_back", out _back) && _sprites.TryFind(name + "_front", out _front);
                    return;
                }
            }
        }

        // Fernes wandert fast mit der Kamera mit. Ganze Pixel: Dazwischen flimmerten die Fenster.
        private void PaintRow(PaintScene scene, SpriteRef image, float follow)
        {
            Vec2 size = _sprites.SizeOf(image);
            float shift = scene.Seen.Center.X * follow;
            float left = MathF.Round(shift + MathF.Floor((scene.Seen.Left - shift) / size.X) * size.X);
            for (float x = left; x < scene.Seen.Right; x += size.X)
            {
                scene.Canvas.Add(new SpriteDraw(image, new Vec2(x, _edge - size.Y), size, SpriteLayer.GroundMark) { Color = _tone });
            }
        }

        // Ein ruhiger Feuerschein über dem Horizont; er atmet langsam und endet wie die Bilder an der Kante.
        private void PaintGlow(PaintScene scene)
        {
            float strength = _tuning.GlowPerStage * _floor.Stage;
            float shift = scene.Seen.Center.X * _tuning.BackFollow;
            int first = (int)MathF.Floor((scene.Seen.Left - shift) / GlowWidth);
            int last = (int)MathF.Floor((scene.Seen.Right - shift) / GlowWidth);
            for (int i = first; i <= last; i++)
            {
                float breath = 0.75f + 0.25f * MathF.Sin(scene.Time * MathUtil.TwoPi / _tuning.GlowSeconds + i * 2.1f);
                var place = new Vec2(MathF.Round(shift + i * GlowWidth), _edge - GlowHeight);
                scene.Canvas.Add(At(place, new Rgba(255, 96, 36).Faded(MathUtil.Clamp01(strength * breath))));
            }
        }

        private SpriteDraw At(Vec2 topLeft, Rgba color)
        {
            var size = new Vec2(GlowWidth, GlowHeight);
            Vec2 natural = _sprites.SizeOf(_light);
            Vec2 anchor = _sprites.AnchorOf(_light);
            var position = new Vec2(topLeft.X + anchor.X / natural.X * size.X, topLeft.Y + anchor.Y / natural.Y * size.Y);
            return new SpriteDraw(_light, position, size, SpriteLayer.GroundMark) { Color = color };
        }
    }
}
