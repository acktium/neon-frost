using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Malt das Licht der Häuser: leuchtende Fensterscheiben mit Lichtfleck davor und über jeder Tür einen Streifen, dessen
    /// Farbe sagt, ob sie offen, zu oder verriegelt ist. Hat die Ebene wieder Strom, leuchten mehr Fenster.
    /// </summary>
    internal sealed class DistrictLightPainter
    {
        // Oberkante der sichtbaren Wandfläche über der Unterkante der Kachel.
        private const float FaceHeightPx = 30f;
        private const float PaneWidthPx = 38f;
        private const float PaneHeightPx = 18f;
        private const float PaneBelowFacePx = 5f;
        private const float BarPx = 2f;
        private const float LintelAboveFacePx = 3f;
        private const float LockDotPx = 6f;

        private static readonly Vec2 WindowPatch = new Vec2(84f, 60f);
        private static readonly Vec2 DoorPatch = new Vec2(76f, 46f);
        private static readonly Vec2 LintelBar = new Vec2(38f, 5f);
        private static readonly Vec2 LintelStrip = new Vec2(34f, 3f);
        private static readonly Rgba FrameColor = new Rgba(12, 14, 26, 210);
        private static readonly Rgba LintelColor = new Rgba(10, 12, 24);
        private static readonly Rgba LockDot = new Rgba(255, 70, 60);

        private readonly SceneWindows _windows;
        private readonly SceneDoors _doors;
        private readonly PowerLight _power;
        private readonly SpriteRef _dot;
        private readonly SpriteRef _glow;
        private readonly SpriteRef _pool;
        private readonly List<Spot> _spots = new List<Spot>();
        private TileMap _map;
        private int _version = -1;

        public DistrictLightPainter(SceneTuning tuning, SpriteCatalog sprites, PowerLight power)
        {
            _windows = tuning.Windows;
            _doors = tuning.Doors;
            _power = power;
            _dot = sprites.Find("fx/spark_2");
            _glow = sprites.Find("fx/light_radial");
            _pool = sprites.Find("fx/light_pool");
        }

        /// <summary>Sucht Fenster und Türen neu, sobald sich eine Kachel geändert hat.</summary>
        public void Refresh(FloorState floor)
        {
            TileMap map = floor.Map;
            if (map == _map && map.Version == _version)
            {
                return;
            }

            _map = map;
            _version = map.Version;
            _spots.Clear();
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    SpotKind kind = KindOf(map.At(x, y));
                    bool showsFace = !map.At(x, y + 1).IsTall;
                    if (kind != SpotKind.None && (showsFace || kind != SpotKind.Window))
                    {
                        _spots.Add(new Spot
                        {
                            Kind = kind, ShowsFace = showsFace, Rect = map.RectOf(x, y),
                            Chance = (int)(TileSet.Mix(x / 2, y) % 100u)
                        });
                    }
                }
            }
        }

        public void Paint(PaintScene scene)
        {
            float litPercent = _power.IsOn ? _windows.LitPercentPowered : _windows.LitPercentDark;
            for (int i = 0; i < _spots.Count; i++)
            {
                Spot spot = _spots[i];
                if (!scene.Reach.Contains(spot.Rect.Center))
                {
                    continue;
                }

                if (spot.Kind != SpotKind.Window)
                {
                    PaintDoor(scene, spot);
                }
                else if (spot.Chance < litPercent)
                {
                    PaintWindow(scene, spot.Rect);
                }
            }
        }

        private static SpotKind KindOf(TileDef tile)
        {
            switch (tile.Id)
            {
                case "window":
                    return SpotKind.Window;
                case "door":
                    return SpotKind.Closed;
                case "door_locked":
                    return SpotKind.Locked;
                case "door_open":
                    return SpotKind.Open;
                default:
                    return SpotKind.None;
            }
        }

        private static Rgba ToRgba(ColorRgb color)
        {
            return new Rgba(color.R, color.G, color.B);
        }

        private void PaintWindow(PaintScene scene, RectF tile)
        {
            Rgba color = ToRgba(scene.Floor.Def.WindowColor);
            float sortY = tile.Bottom + 0.01f;
            float strength = MathUtil.Lerp(_windows.PaneDark, _windows.PanePowered, _power.Share);
            var pane = new Vec2(tile.Center.X, tile.Bottom - FaceHeightPx + PaneBelowFacePx + PaneHeightPx * 0.5f);
            Stand(scene, _dot, pane, new Vec2(PaneWidthPx, PaneHeightPx), color.Faded(strength), sortY);
            Stand(scene, _glow, pane, new Vec2(PaneWidthPx, PaneHeightPx) * 1.5f, color.Faded(strength), sortY + 0.001f);
            Stand(scene, _dot, pane, new Vec2(BarPx, PaneHeightPx), FrameColor, sortY + 0.002f);
            Stand(scene, _dot, pane, new Vec2(PaneWidthPx, BarPx), FrameColor, sortY + 0.002f);
            Stand(scene, _dot, pane + new Vec2(0f, PaneHeightPx * 0.5f), new Vec2(PaneWidthPx + 2f, BarPx), FrameColor, sortY + 0.002f);
            float patch = MathUtil.Lerp(_windows.PatchDark, _windows.PatchPowered, _power.Share);
            scene.Canvas.Add(new SpriteDraw(_pool, new Vec2(tile.Center.X, tile.Bottom + WindowPatch.Y * 0.5f - 4f), WindowPatch,
                SpriteLayer.Decal) { Color = color.Faded(patch) });
        }

        private void PaintDoor(PaintScene scene, in Spot spot)
        {
            RectF tile = spot.Rect;
            Rgba color = ToRgba(spot.Kind == SpotKind.Open ? _doors.OpenColor
                : spot.Kind == SpotKind.Locked ? _doors.LockedColor : _doors.ClosedColor);
            scene.Canvas.Add(new SpriteDraw(_pool, new Vec2(tile.Center.X, tile.Bottom + 1f), DoorPatch, SpriteLayer.Decal)
            {
                Color = color.Faded(_doors.PatchStrength)
            });
            if (!spot.ShowsFace)
            {
                return;
            }

            // Über Dachkante und Vordach: Ob eine Tür offen ist, muss man immer sehen.
            float sortY = tile.Bottom + 0.6f;
            var lintel = new Vec2(tile.Center.X, tile.Bottom - FaceHeightPx - LintelAboveFacePx + LintelBar.Y * 0.5f);
            Stand(scene, _dot, lintel, LintelBar, LintelColor, sortY);
            Stand(scene, _dot, lintel, LintelStrip, color, sortY + 0.001f);
            Stand(scene, _glow, lintel, LintelStrip * 2.4f + new Vec2(0f, 6f), color.Faded(0.8f), sortY + 0.002f);
            if (spot.Kind == SpotKind.Locked)
            {
                Vec2 dot = lintel + new Vec2(0f, FaceHeightPx * 0.5f + LintelAboveFacePx);
                Stand(scene, _dot, dot, new Vec2(LockDotPx, LockDotPx), LockDot, sortY + 0.001f);
                Stand(scene, _glow, dot, new Vec2(LockDotPx, LockDotPx) * 3f, LockDot, sortY + 0.002f);
            }
        }

        private static void Stand(PaintScene scene, SpriteRef sprite, Vec2 at, Vec2 size, Rgba color, float sortY)
        {
            scene.Canvas.Add(new SpriteDraw(sprite, at, size, SpriteLayer.Standing) { SortY = sortY, Color = color });
        }

        /// <summary>Nennt, was an einer Kachel leuchtet.</summary>
        private enum SpotKind
        {
            None,
            Window,
            Closed,
            Locked,
            Open
        }

        /// <summary>Merkt sich ein Fenster oder eine Tür der Karte.</summary>
        private struct Spot
        {
            public SpotKind Kind;

            /// <summary>Wahr: Die Vorderseite ist zu sehen, darunter steht keine Wand.</summary>
            public bool ShowsFace;

            public RectF Rect;

            /// <summary>Fester Wurf 0 bis 99; zwei benachbarte Fenster teilen ihn.</summary>
            public int Chance;
        }
    }
}
