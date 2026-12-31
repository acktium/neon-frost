using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Hängt Lichterketten zwischen Straßenlampen, in den Farben der Ebene. Ohne Strom leuchtet abwechselnd jede zweite Birne,
    /// mit Strom alle. Fällt eine der beiden Lampen, ist die Kette weg.
    /// </summary>
    internal sealed class LightStringPainter
    {
        private const string Lamp = "streetlamp";
        private const float TopAboveBasePx = 96f;
        private const float SagBasePx = 12f;
        private const float SagPerLength = 0.07f;
        private const float BulbPx = 3f;
        private const float GlowPx = 15f;
        private const float BlinksPerSecond = 1.6f;
        private const float DarkBulb = 0.35f;

        private static readonly Rgba Wire = new Rgba(26, 26, 38);

        private readonly SceneStrings _tuning;
        private readonly SceneSeasons _seasons;
        private readonly PowerLight _power;
        private readonly SpriteRef _dot;
        private readonly SpriteRef _glow;
        private readonly List<Pair> _pairs = new List<Pair>();
        private FloorState _floor;

        public LightStringPainter(SceneStrings tuning, SceneSeasons seasons, SpriteCatalog sprites, PowerLight power)
        {
            _tuning = tuning;
            _seasons = seasons;
            _power = power;
            _dot = sprites.Find("fx/spark_3");
            _glow = sprites.Find("fx/light_radial");
        }

        /// <summary>Verteilt die Ketten, wenn die Ebene wechselt.</summary>
        public void Refresh(FloorState floor)
        {
            if (floor == _floor)
            {
                return;
            }

            _floor = floor;
            _pairs.Clear();
            var lamps = new List<Prop>();
            foreach (Prop prop in floor.Props)
            {
                if (prop.Def.Id == Lamp)
                {
                    lamps.Add(prop);
                }
            }

            lamps.Sort((a, b) => a.Pos.X != b.Pos.X ? a.Pos.X.CompareTo(b.Pos.X) : a.Pos.Y.CompareTo(b.Pos.Y));
            float chance = _tuning.ChanceByDistrict[(int)floor.Def.District] * 100f * _seasons.Of(floor.Season).StringFactor;
            var taken = new bool[lamps.Count];
            for (int i = 0; i < lamps.Count && _pairs.Count < _tuning.MaxCount; i++)
            {
                uint roll = TileSet.Mix(floor.Map.ToTile(lamps[i].Pos.X), floor.Map.ToTile(lamps[i].Pos.Y)) % 100u;
                int partner = roll < chance ? PartnerOf(lamps, i, taken) : -1;
                if (partner >= 0)
                {
                    taken[partner] = true;
                    _pairs.Add(new Pair { First = lamps[i], Second = lamps[partner] });
                }
            }
        }

        public void Paint(PaintScene scene)
        {
            IReadOnlyList<ColorRgb> colors = scene.Floor.Def.BulbColors;
            int phase = (int)(scene.Time * BlinksPerSecond) % 2;
            for (int i = 0; i < _pairs.Count; i++)
            {
                Pair pair = _pairs[i];
                if (!pair.First.IsDestroyed && !pair.Second.IsDestroyed)
                {
                    PaintString(scene, TopOf(pair.First), TopOf(pair.Second), colors, phase);
                }
            }
        }

        private static Vec2 TopOf(Prop lamp)
        {
            return lamp.Pos + new Vec2(0f, PropPainter.BaseBelowCenterPx - TopAboveBasePx);
        }

        // Nächste Lampe weiter rechts, an der noch keine Kette endet.
        private int PartnerOf(List<Prop> lamps, int from, bool[] taken)
        {
            int best = -1;
            float nearest = float.MaxValue;
            for (int i = from + 1; i < lamps.Count; i++)
            {
                float right = (lamps[i].Pos.X - lamps[from].Pos.X) / Sim.TilePx;
                float down = MathF.Abs(lamps[i].Pos.Y - lamps[from].Pos.Y) / Sim.TilePx;
                bool fits = right >= _tuning.MinTiles && right <= _tuning.MaxTiles && down <= _tuning.MaxTilesUpDown;
                if (fits && !taken[i] && right + down < nearest)
                {
                    nearest = right + down;
                    best = i;
                }
            }

            return best;
        }

        private void PaintString(PaintScene scene, Vec2 from, Vec2 to, IReadOnlyList<ColorRgb> colors, int phase)
        {
            float length = Vec2.Distance(from, to);
            float sag = SagBasePx + length * SagPerLength;
            int count = Math.Max(4, (int)(length / _tuning.BulbGapPx));
            Vec2 last = from;
            for (int i = 1; i <= count; i++)
            {
                float t = (float)i / count;
                Vec2 at = Vec2.Lerp(from, to, t) + new Vec2(0f, sag * 4f * t * (1f - t));
                Vec2 middle = (last + at) * 0.5f;
                if (scene.Reach.Contains(middle))
                {
                    Vec2 way = at - last;
                    scene.Canvas.Add(new SpriteDraw(_dot, middle, new Vec2(way.Length + 1f, 1.5f), SpriteLayer.Overhead)
                    {
                        Rotation = way.Angle, Color = Wire
                    });
                    if (i < count)
                    {
                        ColorRgb color = colors[i % colors.Count];
                        PaintBulb(scene, at, new Rgba(color.R, color.G, color.B), _power.IsOn || i % 2 == phase);
                    }
                }

                last = at;
            }
        }

        private void PaintBulb(PaintScene scene, Vec2 at, Rgba color, bool isLit)
        {
            scene.Canvas.Add(new SpriteDraw(_dot, at, new Vec2(BulbPx, BulbPx), SpriteLayer.Overhead)
            {
                Color = isLit ? color : Rgba.Lerp(Wire, color, DarkBulb)
            });
            if (isLit)
            {
                scene.Canvas.Add(new SpriteDraw(_glow, at, new Vec2(GlowPx, GlowPx), SpriteLayer.Overhead) { Color = color.Faded(0.8f) });
            }
        }

        /// <summary>Nennt die beiden Lampen einer Kette.</summary>
        private struct Pair
        {
            public Prop First;
            public Prop Second;
        }
    }
}
