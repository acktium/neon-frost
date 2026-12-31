using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Malt Glut über Feuertonnen und Dampf über warmen Dingen, je Viertel an anderen. Alles folgt allein aus Zeit und Ort: Es
    /// braucht keinen Teilchenvorrat und steht in der Pause still.
    /// </summary>
    internal sealed class SmokePainter
    {
        private const float EmberStartPx = 34f;
        private const float EmberRisePx = 70f;
        private const float EmberGlowPx = 9f;
        private const float SteamRisePx = 46f;
        private const int SteamPictures = 3;

        // Nur zwei von drei Dingen dampfen.
        private const uint SilentEvery = 3;

        private readonly SceneSmoke _tuning;
        private readonly SpriteCatalog _sprites;
        private readonly PropArt _art;
        private readonly SpriteRef _dot;
        private readonly SpriteRef _glow;
        private readonly SpriteRef[] _steam = new SpriteRef[SteamPictures];

        public SmokePainter(SceneSmoke tuning, SpriteCatalog sprites, PropArt art)
        {
            _tuning = tuning;
            _sprites = sprites;
            _art = art;
            _dot = sprites.Find("fx/spark_2");
            _glow = sprites.Find("fx/light_radial");
            for (int i = 0; i < SteamPictures; i++)
            {
                _steam[i] = sprites.Find("fx/steam_" + i);
            }
        }

        public void Paint(PaintScene scene)
        {
            FloorState floor = scene.Floor;
            IReadOnlyList<string> steaming = _tuning.SteamProps[(int)floor.Def.District];
            for (int i = 0; i < floor.Props.Count; i++)
            {
                Prop prop = floor.Props[i];
                if (prop.IsDestroyed || !scene.Reach.Contains(prop.Pos))
                {
                    continue;
                }

                if (Contains(_tuning.EmberProps, prop.Def.Id))
                {
                    PaintEmbers(scene, prop);
                }

                uint roll = TileSet.Mix(floor.Map.ToTile(prop.Pos.X), floor.Map.ToTile(prop.Pos.Y));
                if (roll % SilentEvery != 0 && Contains(steaming, prop.Def.Id))
                {
                    PaintSteam(scene, prop, _sprites.SizeOf(_art.Of(i).Whole).Y);
                }
            }
        }

        private static bool Contains(IReadOnlyList<string> kinds, string kind)
        {
            for (int i = 0; i < kinds.Count; i++)
            {
                if (kinds[i] == kind)
                {
                    return true;
                }
            }

            return false;
        }

        private static float Part(float value)
        {
            return value - MathF.Floor(value);
        }

        private void PaintEmbers(PaintScene scene, Prop prop)
        {
            float foot = prop.Pos.Y + PropPainter.BaseBelowCenterPx;
            for (int i = 0; i < _tuning.EmberCount; i++)
            {
                float rise = Part(scene.Time * (0.35f + 0.05f * i) + i * 0.37f + prop.Pos.X * 0.01f);
                float left = 1f - rise;
                var at = new Vec2(prop.Pos.X + MathF.Sin(rise * 7f + i * 2.1f) * (5f + rise * 12f),
                    foot - EmberStartPx - rise * EmberRisePx);
                var color = new Rgba(255, (byte)(60f + 150f * left), (byte)(40f * left));
                Vec2 size = Vec2.One * (rise < 0.5f ? 2.5f : 1.8f);
                scene.Canvas.Add(new SpriteDraw(_dot, at, size, SpriteLayer.Standing) { SortY = foot + 0.02f, Color = color.Faded(left) });
                scene.Canvas.Add(new SpriteDraw(_glow, at, new Vec2(EmberGlowPx, EmberGlowPx), SpriteLayer.Standing)
                {
                    SortY = foot + 0.021f, Color = color.Faded(left * 0.7f)
                });
            }
        }

        private void PaintSteam(PaintScene scene, Prop prop, float height)
        {
            float foot = prop.Pos.Y + PropPainter.BaseBelowCenterPx;
            for (int i = 0; i < _tuning.SteamCount; i++)
            {
                float rise = Part(scene.Time * 0.28f + i * 0.25f + prop.Pos.Y * 0.013f);
                var at = new Vec2(prop.Pos.X + MathF.Sin(rise * 5f + i) * 7f + rise * 10f, foot - height + 6f - rise * SteamRisePx);
                SpriteRef cloud = _steam[Math.Min(SteamPictures - 1, (int)(rise * SteamPictures))];
                scene.Canvas.Add(new SpriteDraw(cloud, at, _sprites.SizeOf(cloud), SpriteLayer.Standing)
                {
                    SortY = foot + 0.02f, Color = Rgba.White.Faded(MathF.Min(1f, (1f - rise) * 1.6f))
                });
            }
        }
    }
}
