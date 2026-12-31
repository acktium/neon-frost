using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Malt, was die lebende Stadt bewegt: die leuchtenden Felder der Tanzflächen, die ruhig die Farbe wechseln, und den
    /// Wasserstrahl der Feuerwehr.
    /// </summary>
    internal sealed class CityPainter
    {
        // Ein Farbwechsel dauert länger als eine Sekunde, und die Helligkeit atmet nur (W-10).
        private const float BeatsPerSecond = 0.8f;
        private const float PulsePerSecond = 2.2f;
        private const float MiddleBrightness = 0.72f;
        private const float PulseBrightness = 0.2f;
        private const float InsetPx = 3f;

        // Diese Schritte streuen die Farben so, dass nie zwei Nachbarn gleich sind.
        private const int ColumnStep = 3;
        private const int RowStep = 5;

        private const float HoseUpPx = 22f;
        private const float JetPx = 4f;
        private const float DropsPerSecond = 24f;

        private static readonly IReadOnlyList<Rgba> Colors = new[]
        {
            new Rgba(90, 16, 70), new Rgba(16, 76, 90), new Rgba(90, 64, 16), new Rgba(40, 90, 40), new Rgba(90, 24, 24),
            new Rgba(56, 36, 90)
        };

        private static readonly Rgba Water = new Rgba(150, 210, 255, 190);

        private readonly WorldEffects _effects;
        private readonly SpriteRef _dot;
        private readonly ShapePen _pen;

        public CityPainter(SpriteCatalog sprites, WorldEffects effects)
        {
            _effects = effects;
            _dot = sprites.Find("fx/spark_2");
            _pen = new ShapePen(sprites) { Layer = SpriteLayer.Effect };
        }

        /// <summary>Lässt Tropfen vom Strahl spritzen; einmal je Bild, egal wie viele Ansichten.</summary>
        public void Update(FloorState floor, float deltaSeconds)
        {
            CityState city = floor.City;
            if (city.Fire != null && city.Sprayers.Count > 0 && _effects.Particles.Random.Chance(DropsPerSecond * deltaSeconds))
            {
                _effects.Particles.Spray(city.Fire.Pos, -MathUtil.Pi / 2f, 1.2f, 1, 80f, 0.5f, 3f, Water);
            }
        }

        public void Paint(PaintScene scene)
        {
            IReadOnlyList<LevelZone> zones = scene.Floor.Level.Zones;
            for (int i = 0; i < zones.Count; i++)
            {
                if (zones[i].Kind == ZoneKind.DanceFloor)
                {
                    PaintDanceFloor(scene, zones[i]);
                }
            }

            CityState city = scene.Floor.City;
            for (int i = 0; city.Fire != null && i < city.Sprayers.Count; i++)
            {
                if (scene.Floor.FindNpc(city.Sprayers[i]) is Npc fireman && scene.Reach.Contains(fireman.Pos))
                {
                    _pen.Line(scene.Canvas, fireman.Pos - new Vec2(0f, HoseUpPx), city.Fire.Pos, JetPx, Water);
                }
            }
        }

        private void PaintDanceFloor(PaintScene scene, LevelZone zone)
        {
            TileMap map = scene.Floor.Map;
            var area = new RectF(zone.Position.X, zone.Position.Y, zone.WidthPx, zone.HeightPx);
            int right = map.ToTile(area.Right);
            int bottom = map.ToTile(area.Bottom);
            int beat = (int)(scene.Time * BeatsPerSecond);
            for (int y = map.ToTile(area.Top); y <= bottom; y++)
            {
                for (int x = map.ToTile(area.Left); x <= right; x++)
                {
                    Vec2 center = map.CenterOf(x, y);
                    if (map.IsSolid(x, y) || !area.Contains(center) || !scene.Reach.Contains(center))
                    {
                        continue;
                    }

                    Rgba color = Colors[(x * ColumnStep + y * RowStep + beat) % Colors.Count];
                    float light = MiddleBrightness + PulseBrightness * MathF.Sin(scene.Time * PulsePerSecond + x + y);
                    float side = map.TileSize - InsetPx * 2f;
                    scene.Canvas.Add(new SpriteDraw(_dot, center, new Vec2(side, side), SpriteLayer.Decal)
                    {
                        Color = new Rgba((byte)(color.R * light), (byte)(color.G * light), (byte)(color.B * light))
                    });
                }
            }
        }
    }
}
