using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Beschreibt, wie die Stadt gerade aussehen soll.</summary>
    public struct CityLook
    {
        /// <summary>Laufende Zeit; sie bewegt Häuser, Schnee und Turmlicht.</summary>
        public float Seconds;

        /// <summary>Anteil der zusätzlich erleuchteten Fenster, 0 bis 1.</summary>
        public float Lit;

        /// <summary>Wie weit der Morgen ist, 0 bis 1.</summary>
        public float Sun;

        /// <summary>So viele Pixel liegt die Stadt höher als im Titel.</summary>
        public float Lift;

        /// <summary>Wahr, wenn der Betrachter selbst im Turm steht und ihn darum nicht sieht.</summary>
        public bool HidesTower;
    }

    /// <summary>
    /// Zeichnet Neu-Nordheim hinter den Menüs: Nachthimmel, Polaris-Turm mit blinkendem Licht, drei Häuserreihen, verschneite
    /// Dächer davor, Schneefall. Nahe Reihen wandern weiter als ferne; nichts ragt aus dem Bild.
    /// </summary>
    public sealed class CityBackdrop
    {
        private const float TowerDrift = 7f;
        private const float LampX = 90f;
        private const float LampY = 4f;

        // Anteil des Überstands einer Reihe, um den sie nach beiden Seiten wandert; ein Rest bleibt, damit nie eine Lücke entsteht.
        private const float DriftShare = 0.9f;

        private readonly CityPictures _pictures;
        private readonly MenuTuning _tuning;
        private readonly SnowFall _snow;

        public CityBackdrop(CityPictures pictures, MenuTuning tuning)
        {
            _pictures = pictures;
            _tuning = tuning;
            _snow = new SnowFall(tuning, tuning.SnowFlakes, Rgba.White);
        }

        /// <summary>Die Stadt, wie Titel, Heldenwahl und Statistik sie zeigen, unter einem Schleier.</summary>
        public void PaintNight(List<UiItem> ui, float seconds, byte darkness)
        {
            PaintWithSnow(ui, new CityLook { Seconds = seconds }, darkness);
        }

        public void PaintWithSnow(List<UiItem> ui, in CityLook look, byte darkness)
        {
            PaintWithSnow(ui, look, darkness, _snow);
        }

        internal void PaintWithSnow(List<UiItem> ui, in CityLook look, byte darkness, SnowFall snow)
        {
            Paint(ui, look);
            PaintRow(ui, _pictures.Front, look, Sway(look.Seconds), 1f);
            snow.Paint(ui, look.Seconds);
            if (darkness > 0)
            {
                ui.Add(UiItem.Panel(ScreenArt.Whole, new Rgba(6, 8, 20, darkness)));
            }
        }

        /// <summary>Nur Himmel, Turm und Häuser, ohne Vordergrund und Schnee.</summary>
        public void Paint(List<UiItem> ui, in CityLook look)
        {
            float sway = Sway(look.Seconds);
            ui.Add(UiItem.Sprite(ScreenArt.Whole, _pictures.NightSky, Rgba.White));
            if (look.Sun > 0f)
            {
                ui.Add(UiItem.Sprite(ScreenArt.Whole, _pictures.Dawn, Rgba.White.Faded(look.Sun)));
            }

            if (!look.HidesTower)
            {
                PaintTower(ui, look, sway);
            }

            for (int i = 0; i < _pictures.Dark.Count; i++)
            {
                PaintRow(ui, _pictures.Dark[i], look, sway, 1f);
                if (look.Lit > 0f)
                {
                    PaintRow(ui, _pictures.Lit[i], look, sway, look.Lit);
                }
            }
        }

        private float Sway(float seconds)
        {
            return MathF.Sin(seconds * MathUtil.TwoPi / _tuning.CityDriftSeconds);
        }

        private void PaintTower(List<UiItem> ui, in CityLook look, float sway)
        {
            float x = MathF.Round(sway * TowerDrift);
            AddInside(ui, _pictures.TowerTop, x, look.Lift, 1f);
            AddInside(ui, _pictures.Tower, x, look.Lift, 1f);
            var lamp = new Vec2(_pictures.TowerTop.Place.X + x + LampX, _pictures.TowerTop.Place.Y - look.Lift + LampY);
            if (lamp.Y < 0f)
            {
                return;
            }

            float blink = 0.5f + 0.5f * MathF.Sin(look.Seconds * MathUtil.TwoPi / _tuning.TowerBlinkSeconds);
            ui.Add(UiItem.Sprite(RectF.FromCenter(lamp, 64f, 64f), _pictures.Light, new Rgba(255, 40, 40).Faded(0.1f + 0.5f * blink)));
            ui.Add(UiItem.Sprite(RectF.FromCenter(lamp, 14f, 14f), _pictures.Light, new Rgba((byte)(120f + 135f * blink), 40, 40)));
        }

        // Ganze Pixel: Dazwischen flimmerten die Fenster beim Wandern.
        private static void PaintRow(List<UiItem> ui, IReadOnlyList<CityPiece> row, in CityLook look, float sway, float strength)
        {
            float margin = -row[0].Place.X;
            float x = MathF.Round(sway * margin * DriftShare);
            for (int i = 0; i < row.Count; i++)
            {
                AddInside(ui, row[i], x, look.Lift, strength);
            }
        }

        // Ein Bild lässt sich nicht beschneiden. Der schmale Streifen am Rand wird darum gestaucht, was darüber hinausgeht, entfällt.
        private static void AddInside(List<UiItem> ui, in CityPiece piece, float x, float lift, float strength)
        {
            float left = MathF.Max(0f, piece.Place.Left + x);
            float right = MathF.Min(ViewPlan.LogicalWidth, piece.Place.Right + x);
            float top = piece.Place.Top - lift;
            if (right > left && top >= 0f)
            {
                ui.Add(UiItem.Sprite(new RectF(left, top, right - left, piece.Place.Height), piece.Image, Rgba.White.Faded(strength)));
            }
        }
    }
}
