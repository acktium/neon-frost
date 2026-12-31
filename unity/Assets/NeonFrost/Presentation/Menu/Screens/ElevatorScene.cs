using System;
using System.Collections.Generic;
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
    /// Zeichnet die Fahrt im gläsernen Aufzug des End Towers: draußen die Stadt, die mit jeder Etage tiefer liegt und stärker
    /// brennt, drinnen die Brüder und die Anzeige der Etagen.
    /// </summary>
    internal sealed class ElevatorScene
    {
        /// <summary>Das Fenster; alles andere ist Kabine.</summary>
        public static readonly RectF Window = new RectF(60f, 84f, 1000f, 346f);

        private const int Fires = 18;
        private const int FlamesPerFire = 3;
        private const int BeamsPerRide = 3;
        private const float BeamHeight = 18f;
        private const float FrameWidth = 6f;
        private const float FeetY = 486f;
        private const float FigureZoom = 3f;
        private const float Horizon = 318f;
        private const float RailX = 1092f;
        private const float RailTop = 116f;
        private const float RailBottom = 398f;

        // Knapp unter den niedrigsten Dächern der drei Häuserreihen, ohne Anhebung: So schwebt kein Feuer in einer Lücke.
        private static readonly IReadOnlyList<float> Roofs = new[] { 356f, 394f, 420f };

        private readonly ScreenServices _services;
        private readonly MenuTuning _tuning;
        private readonly FloorDef _floor;
        private readonly SnowFall _snow;
        private readonly SpriteRef[] _figures = new SpriteRef[DeviceSeats.BrotherCount];
        private readonly Vec2[] _fires = new Vec2[Fires];
        private readonly int _to;

        /// <param name="to">Etage, zu der die Fahrt geht, ab 2.</param>
        public ElevatorScene(ScreenServices services, RunState run, FloorDef floor, int to)
        {
            _services = services;
            _tuning = services.Content.Tuning.Menu;
            _floor = floor;
            _to = to;
            _snow = new SnowFall(_tuning, _tuning.SnowFlakes, Rgba.White);
            for (int i = 0; i < _figures.Length; i++)
            {
                BrotherLoadout loadout = run.LoadoutOf((BrotherId)i);
                if (loadout != null)
                {
                    _figures[i] = services.Camp.Figure(i, loadout.Class, looksRight: i == 0);
                }
            }

            PlaceFires();
        }

        /// <summary>Falsch, wenn dieser Bruder in diesem Lauf nicht mitspielt.</summary>
        public bool IsHere(int brother)
        {
            return _figures[brother].Exists;
        }

        /// <summary>So viele Pixel liegt die Stadt höher als im Titel; je weiter oben die Brüder sind, desto weniger.</summary>
        /// <param name="way">Anteil der Fahrt, 0 bis 1.</param>
        public float LiftAt(float way)
        {
            return MathUtil.Lerp(_tuning.RideLiftStart, _tuning.RideLiftEnd, HeightAt(way));
        }

        /// <summary>Wie stark die Stadt brennt, 0 bis 1.</summary>
        public float FireAt(float way)
        {
            return MathUtil.Lerp(_tuning.RideFireStart, _tuning.RideFireEnd, HeightAt(way));
        }

        public void Paint(List<UiItem> ui, float way, float seconds)
        {
            // Ganze Pixel: Dazwischen flimmerten die Fenster der Häuser.
            float lift = MathF.Round(LiftAt(way));
            float fire = FireAt(way);

            // Ohne Zeit wandert die Stadt nicht zur Seite; so bleibt jedes Feuer auf seinem Dach.
            float lit = MathUtil.Clamp01(_tuning.CampLitStart + _tuning.CampLitPerFloor * (_floor.Number - 1));
            _services.City.Paint(ui, new CityLook { Lit = lit, Lift = lift, HidesTower = true });
            PaintFires(ui, lift, fire, seconds);
            _snow.Paint(ui, seconds);
            PaintBeams(ui, way);
            PaintCabin(ui, fire);
            PaintBrothers(ui, seconds);
            PaintRail(ui, way);
        }

        // Sanft anfahren, sanft halten.
        private static float Eased(float way)
        {
            float t = MathUtil.Clamp01(way);
            return t * t * (3f - 2f * t);
        }

        /// <summary>0 in der untersten Etage, 1 in der obersten.</summary>
        private float HeightAt(float way)
        {
            return (_to - 2 + Eased(way)) / MathF.Max(1f, _floor.LastStage - 1);
        }

        // Gleichmäßig über die Breite verteilt, aber nicht der Reihe nach: Die ersten brennen von Anfang an.
        private void PlaceFires()
        {
            var random = new Rng(11UL);
            for (int i = 0; i < Fires; i++)
            {
                int column = i * 7 % Fires;
                float x = Window.X + (column + 0.5f) * Window.Width / Fires + random.Range(-14f, 14f);
                _fires[i] = new Vec2(MathF.Round(x), Roofs[i % Roofs.Count] + random.Range(-8f, 8f));
            }
        }

        private void PaintFires(List<UiItem> ui, float lift, float fire, float seconds)
        {
            float horizon = Horizon - lift;
            Shine(ui, new RectF(Window.X, MathF.Max(0f, horizon - 130f), Window.Width, 300f), new Rgba(255, 84, 30), 0.5f * fire);
            for (int i = 0; i < Fires; i++)
            {
                float strength = MathUtil.Clamp01(fire * Fires - i);
                var foot = new Vec2(_fires[i].X, _fires[i].Y - lift);
                if (strength <= 0f || foot.Y > Window.Bottom + 20f)
                {
                    continue;
                }

                float flicker = 0.8f + 0.2f * MathF.Sin(seconds * 5f + i * 1.9f);
                Shine(ui, RectF.FromCenter(new Vec2(foot.X, foot.Y - 10f), 110f, 90f), new Rgba(255, 130, 44), 0.7f * strength * flicker);
                for (int k = 0; k < FlamesPerFire; k++)
                {
                    float phase = seconds * (5f + k * 1.3f) + i * 2.1f + k;
                    float height = (20f + 6f * MathF.Sin(phase)) * strength;
                    float lean = MathF.Sin(phase * 0.8f);
                    int side = lean < -0.33f ? 0 : lean > 0.33f ? 2 : 1;
                    ui.Add(UiItem.Sprite(new RectF(foot.X + (k - 1) * 8f - 6f, foot.Y - height, 12f, height),
                        _services.Camp.Flame(k, side), Rgba.White));
                }
            }
        }

        private void Shine(List<UiItem> ui, RectF place, Rgba color, float strength)
        {
            ui.Add(UiItem.Sprite(place, _services.Camp.Light, color.Faded(MathUtil.Clamp01(strength))));
        }

        // Träger der Fassade ziehen nach unten vorbei; daran sieht man, dass es aufwärts geht.
        private static void PaintBeams(List<UiItem> ui, float way)
        {
            float passed = Eased(way) * BeamsPerRide;
            float y = Window.Y - BeamHeight + (passed - MathF.Floor(passed)) * (Window.Height + BeamHeight);
            ui.Add(UiItem.Panel(new RectF(Window.X, y, Window.Width, BeamHeight), new Rgba(10, 13, 26, 235)));
            ui.Add(UiItem.Panel(new RectF(Window.X, y, Window.Width, 1f), HudStyle.Cyan.Faded(0.35f)));
        }

        private static void PaintCabin(List<UiItem> ui, float fire)
        {
            var wall = new Rgba(9, 12, 24);
            ui.Add(UiItem.Panel(new RectF(0f, 0f, ViewPlan.LogicalWidth, Window.Y), wall));
            ui.Add(UiItem.Panel(new RectF(0f, Window.Y, Window.X, Window.Height), wall));
            ui.Add(UiItem.Panel(new RectF(Window.Right, Window.Y, ViewPlan.LogicalWidth - Window.Right, Window.Height), wall));
            ui.Add(UiItem.Panel(new RectF(0f, Window.Bottom, ViewPlan.LogicalWidth, ViewPlan.LogicalHeight - Window.Bottom), wall));

            // Schein von draußen auf dem Boden der Kabine.
            ui.Add(UiItem.Panel(new RectF(Window.X, Window.Bottom, Window.Width, FeetY - Window.Bottom + 14f),
                Rgba.Lerp(new Rgba(20, 27, 48), new Rgba(82, 38, 28), fire)));
            for (int i = 1; i < 3; i++)
            {
                ui.Add(UiItem.Panel(new RectF(Window.X + i * Window.Width / 3f - FrameWidth * 0.5f, Window.Y, FrameWidth, Window.Height),
                    wall));
            }

            NeonFrame.Border(ui, Window, HudStyle.Cyan);
        }

        private void PaintBrothers(List<UiItem> ui, float seconds)
        {
            for (int i = 0; i < _figures.Length; i++)
            {
                if (!_figures[i].Exists)
                {
                    continue;
                }

                float breath = MathF.Round(MathF.Sin(seconds * 1.6f + i * 1.7f) * 1.5f);
                Vec2 size = _services.Camp.FigureSize * FigureZoom;
                float x = Window.Center.X + (i == 0 ? -90f : 90f);
                ui.Add(UiItem.Sprite(RectF.FromCenter(new Vec2(x, FeetY), 104f, 24f), _services.Camp.Shadow, Rgba.White));
                ui.Add(UiItem.Sprite(new RectF(x - size.X * 0.5f, FeetY + 4f * FigureZoom - size.Y + breath, size.X, size.Y), _figures[i],
                    Rgba.White));
            }
        }

        private void PaintRail(List<UiItem> ui, float way)
        {
            float step = (RailBottom - RailTop) / MathF.Max(1f, _floor.LastStage - 1);
            ui.Add(UiItem.Panel(new RectF(RailX - 1f, RailTop, 2f, RailBottom - RailTop), HudStyle.Dim.Faded(0.6f)));
            for (int i = 0; i < _floor.Stages.Count; i++)
            {
                float y = RailBottom - i * step;
                bool isGoal = i == _to - 1;
                Rgba color = isGoal ? HudStyle.Cyan : i < _to - 1 ? HudStyle.Text : HudStyle.Dim;
                ui.Add(UiItem.Panel(RectF.FromCenter(new Vec2(RailX, y), 10f, 4f), color));
                ui.Add(TextFit.Line(new RectF(RailX + 16f, y - 13f, ViewPlan.LogicalWidth - RailX - 28f, 26f), _floor.Stages[i].Name,
                    HudStyle.NormalFont, color, UiAlign.Left));
            }

            float at = RailBottom - (_to - 2 + Eased(way)) * step;
            ui.Add(UiItem.Panel(RectF.FromCenter(new Vec2(RailX, at), 14f, 14f), HudStyle.Amber));
        }
    }
}
