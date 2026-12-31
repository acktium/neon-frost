using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>
    /// Zeichnet das Lagerfeuer (W-37): die Brüder an der brennenden Tonne, daneben der geschmückte Baum, dahinter die
    /// Stadt, in der mit jeder geschafften Ebene mehr Fenster leuchten. Es ist die Jahreszeit der eben
    /// geschafften Ebene. Spielt einer allein, bleibt der andere Platz leer.
    /// </summary>
    internal sealed class CampScene
    {
        /// <summary>Oberkante des verschneiten Bodens; darüber liegt die Stadt.</summary>
        public const float GroundTop = 470f;

        /// <summary>Um so viel sind Figuren und Gegenstände gegenüber dem Spiel vergrößert.</summary>
        private const float Zoom = 2f;
        private const float CityLift = 150f;
        private const float FireX = 640f;
        private const float FireFoot = 618f;
        private const float FlameFoot = 552f;
        private const float TreeX = 960f;
        private const float TreeFoot = 604f;
        private const float FeetY = 612f;
        private const int TreeLights = 12;
        private const int Flames = 6;
        private const int Sparks = 9;
        private const float SparkRise = 170f;

        private static readonly IReadOnlyList<Rgba> LightColors = new[]
        {
            new Rgba(255, 70, 200), new Rgba(80, 230, 255), new Rgba(255, 200, 80), new Rgba(120, 255, 160), new Rgba(255, 90, 90)
        };

        private readonly ScreenServices _services;
        private readonly CampPictures _pictures;
        private readonly MenuTuning _tuning;
        private readonly SnowFall _snow;
        private readonly SpriteRef[] _figures = new SpriteRef[DeviceSeats.BrotherCount];
        private readonly Vec2[] _lights = new Vec2[TreeLights];
        private readonly float _lit;
        private readonly Season _season;
        private readonly Rgba _ground;

        /// <param name="floorDone">Nummer der eben geschafften Ebene.</param>
        public CampScene(ScreenServices services, RunState run, int floorDone)
        {
            _services = services;
            _pictures = services.Camp;
            _tuning = services.Content.Tuning.Menu;
            _season = SeasonAfter(services.Content, run, floorDone);
            SceneSeason look = services.Content.Tuning.Scene.Seasons.Of(_season);
            _ground = ToRgba(look.CampGround);
            _snow = new SnowFall(_tuning, _tuning.CampSnowFlakes, ToRgba(look.CampFlakes));
            _lit = MathUtil.Clamp01(_tuning.CampLitStart + _tuning.CampLitPerFloor * floorDone);
            for (int i = 0; i < _figures.Length; i++)
            {
                BrotherLoadout loadout = run.LoadoutOf((BrotherId)i);
                if (loadout != null)
                {
                    _figures[i] = _pictures.Figure(i, loadout.Class, looksRight: i == 0);
                }
            }

            HangLights();
        }

        /// <summary>Kai steht links vom Feuer, Milo rechts.</summary>
        public static float PlaceOf(int brother)
        {
            return brother == 0 ? 540f : 742f;
        }

        /// <summary>Jahreszeit der eben geschafften Ebene.</summary>
        public Season Season => _season;

        /// <summary>Falsch, wenn dieser Bruder in diesem Lauf nicht mitspielt.</summary>
        public bool IsHere(int brother)
        {
            return _figures[brother].Exists;
        }

        public void Paint(List<UiItem> ui, float seconds)
        {
            float flicker = 0.5f + 0.25f * MathF.Sin(seconds * 11f) * MathF.Sin(seconds * 7.3f) + 0.25f * MathF.Sin(seconds * 3.1f);
            float glow = 0.72f + 0.28f * flicker;
            _services.City.Paint(ui, new CityLook { Seconds = seconds, Lit = _lit, Lift = CityLift });
            ui.Add(UiItem.Sprite(new RectF(0f, GroundTop, ViewPlan.LogicalWidth, ViewPlan.LogicalHeight - GroundTop), _pictures.Ground,
                _ground));
            Shine(ui, new RectF(230f, 484f, 820f, 236f), new Rgba(255, 132, 44), 0.5f * glow);
            PaintTree(ui, seconds);
            PaintBrothers(ui, seconds);
            PaintFire(ui, seconds);
            Shine(ui, new RectF(420f, 364f, 440f, 356f), new Rgba(255, 150, 56), 0.45f * glow);
            Shine(ui, new RectF(570f, 456f, 140f, 160f), new Rgba(255, 226, 130), 0.55f * glow);
            _snow.Paint(ui, seconds);
        }

        private static Season SeasonAfter(ContentDb content, RunState run, int floorDone)
        {
            foreach (FloorDef floor in content.Floors.All)
            {
                if (floor.Number == floorDone)
                {
                    return run.SeasonOf(floor);
                }
            }

            return Season.Winter;
        }

        private static Rgba ToRgba(ColorRgb color)
        {
            return new Rgba(color.R, color.G, color.B);
        }

        private void Shine(List<UiItem> ui, RectF place, Rgba color, float strength)
        {
            ui.Add(UiItem.Sprite(place, _pictures.Light, color.Faded(strength)));
        }

        // Feste Plätze im Dreieck des Tannenbaums, oben schmal und unten breit, oder in der runden Krone des Laubbaums.
        private void HangLights()
        {
            var random = new Rng(5UL);
            Vec2 size = _pictures.TreeSize * Zoom;
            for (int i = 0; i < _lights.Length; i++)
            {
                float part = (float)i / _lights.Length;
                float down = _season == Season.Winter ? 0.18f + 0.62f * part : 0.12f + 0.48f * part;
                float reach = size.X * (_season == Season.Winter ? down * 0.4f : 0.3f);
                _lights[i] = new Vec2(MathF.Round(TreeX + random.Range(-reach, reach)), MathF.Round(TreeFoot - size.Y + down * size.Y));
            }
        }

        private void PaintTree(List<UiItem> ui, float seconds)
        {
            Vec2 size = _pictures.TreeSize * Zoom;
            Shadow(ui, TreeX, TreeFoot - 4f, 130f);
            Shine(ui, RectF.FromCenter(new Vec2(TreeX, TreeFoot - size.Y * 0.5f), 300f, 300f), new Rgba(255, 190, 90), 0.2f);
            ui.Add(UiItem.Sprite(new RectF(TreeX - size.X * 0.5f, TreeFoot - size.Y, size.X, size.Y), _pictures.Tree(_season), Rgba.White));
            for (int i = 0; i < _lights.Length; i++)
            {
                // Jedes Licht hat sein eigenes Tempo, sonst blinkte der Baum wie eine Ampel.
                float pace = MathUtil.TwoPi / _tuning.TreeBlinkSeconds * (1f + 0.25f * i);
                float bright = 0.5f + 0.5f * MathF.Sin(seconds * pace + i);
                Rgba color = LightColors[i % LightColors.Count];
                Shine(ui, RectF.FromCenter(_lights[i], 30f, 30f), color, 0.15f + 0.65f * bright);
                ui.Add(UiItem.Panel(RectF.FromCenter(_lights[i], 4f, 4f), Rgba.Lerp(color, Rgba.White, 0.5f * bright)));
            }
        }

        private void PaintBrothers(List<UiItem> ui, float seconds)
        {
            for (int i = 0; i < _figures.Length; i++)
            {
                if (!_figures[i].Exists)
                {
                    continue;
                }

                // Leises Atmen; beide nicht im Takt. Der Fußpunkt liegt vier Bildpunkte über der Unterkante.
                float breath = MathF.Round(MathF.Sin(seconds * 1.6f + i * 1.7f) * 1.5f);
                Vec2 size = _pictures.FigureSize * Zoom;
                float x = PlaceOf(i);
                Shadow(ui, x, FeetY, 76f);
                ui.Add(UiItem.Sprite(new RectF(x - size.X * 0.5f, FeetY + 8f - size.Y + breath, size.X, size.Y), _figures[i], Rgba.White));
                ui.Add(UiItem.Text(new RectF(x - 60f, 626f, 120f, 20f), _services.Texts.Get(HudStyle.NameKey(i)), 15f, HudStyle.Dim,
                    UiAlign.Center));
            }
        }

        private void Shadow(List<UiItem> ui, float x, float y, float width)
        {
            ui.Add(UiItem.Sprite(RectF.FromCenter(new Vec2(x, y), width, width * 0.25f), _pictures.Shadow, Rgba.White));
        }

        private void PaintFire(List<UiItem> ui, float seconds)
        {
            Vec2 size = _pictures.BarrelSize * Zoom;
            Shadow(ui, FireX, FireFoot - 3f, 90f);
            ui.Add(UiItem.Sprite(new RectF(FireX - size.X * 0.5f, FireFoot - size.Y, size.X, size.Y), _pictures.Barrel, Rgba.White));
            for (int i = 0; i < Flames; i++)
            {
                float phase = seconds * (7f + i * 1.3f) + i * 2.1f;
                float height = 24f + 7f * MathF.Sin(phase) + 5f * MathF.Sin(phase * 2.3f);
                float x = FireX + (i - 2.5f) * 5f + MathF.Sin(phase * 0.7f) * 2f;
                float lean = MathF.Sin(phase * 1.7f);
                int side = lean < -0.33f ? 0 : lean > 0.33f ? 2 : 1;
                ui.Add(UiItem.Sprite(new RectF(x - 7.5f, FlameFoot - height, 15f, height), _pictures.Flame(i, side), Rgba.White));
            }

            for (int i = 0; i < Sparks; i++)
            {
                float rise = seconds / _tuning.SparkRiseSeconds + (float)i / Sparks;
                rise -= MathF.Floor(rise);
                float x = FireX + MathF.Sin(i * 12.9f + seconds * 1.7f) * (6f + 30f * rise);
                ui.Add(UiItem.Panel(new RectF(x, FlameFoot - 20f - rise * SparkRise, 3f, 2f), new Rgba(255, 200, 100).Faded(1f - rise)));
            }
        }
    }
}
