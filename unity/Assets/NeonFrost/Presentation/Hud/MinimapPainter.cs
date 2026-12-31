using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Zeichnet die kleine Karte oben rechts: begehbare Flächen, Türen, Brüder, offene Ziele, Läden mit Schild, der verratene
    /// Geheimraum und der Aufzug. Die Flächen
    /// werden zu wenigen großen Rechtecken zusammengefasst und nur bei einer geänderten Karte neu gerechnet.
    /// </summary>
    public sealed class MinimapPainter
    {
        private const float MaxWidth = 184f;
        private const float MaxHeight = 128f;
        private const float DoorSize = 3f;
        private const float DotSize = 5f;
        private const float FrameWidth = 1.5f;

        // Ziele und Brüder sind größer als Läden und stehen auf einem dunklen Rand, damit sie sich vom Boden abheben.
        private const float GoalSize = 7f;
        private const float RimWidth = 1.5f;
        private const int Wall = -1;

        private static Rgba Rim => new Rgba(5, 7, 16, 230);
        private static Rgba SecretColor => new Rgba(255, 120, 220);

        private readonly List<UiItem> _tiles = new List<UiItem>(256);
        private TileMap _map;
        private int _version = -1;
        private bool _isMild;
        private float _pxPerTile;
        private RectF _area;

        /// <summary>Fläche der Karte dieser Ebene, auf einer Etage samt der Zeile darunter; rechts oben liegt sie fest.</summary>
        public RectF AreaOf(FloorState floor)
        {
            return StageLabel.Around(floor, MapOf(floor));
        }

        public void Paint(List<UiItem> ui, FramePlan plan, FloorState floor)
        {
            if (floor.Map != _map || floor.Map.Version != _version)
            {
                Rebuild(floor);
            }

            ui.Add(UiItem.Panel(_area, new Rgba(6, 9, 20, 215)));
            NeonFrame.Border(ui, _area, HudStyle.Cyan);
            for (int i = 0; i < _tiles.Count; i++)
            {
                ui.Add(_tiles[i]);
            }

            foreach (Door door in floor.Doors)
            {
                if (!door.State.IsDestroyed)
                {
                    var at = new Vec2(_area.X + (door.TileX + 0.5f) * _pxPerTile, _area.Y + (door.TileY + 0.5f) * _pxPerTile);
                    ui.Add(UiItem.Panel(RectF.FromCenter(at, DoorSize, DoorSize), door.State.IsLocked ? HudStyle.Danger : HudStyle.Good));
                }
            }

            PaintSecret(ui, floor);
            foreach (Station station in floor.Stations.All)
            {
                if (ServiceSigns.TryColor(station.Level.Kind, out string _, out Rgba color)
                    && ServiceSigns.TryLocate(floor, station, out Vec2 pos))
                {
                    Dot(ui, floor.Map, pos, color);
                }
            }

            PaintGoals(ui, plan, floor);
            foreach (Player player in floor.Players)
            {
                Goal(ui, floor.Map, player.Pos, player.IsDowned ? HudStyle.Danger : HudStyle.OfBrother((int)player.Brother));
            }
        }

        // Rahmen um den verratenen Geheimraum, bis ihn jemand betreten hat.
        private void PaintSecret(List<UiItem> ui, FloorState floor)
        {
            foreach (LevelRoom room in floor.Level.Rooms)
            {
                if (room.Kind != RoomKind.Secret || !floor.IsSecretKnown || floor.IsSecretFound)
                {
                    continue;
                }

                float left = _area.X + room.Tiles.X * _pxPerTile;
                float top = _area.Y + room.Tiles.Y * _pxPerTile;
                float width = room.Tiles.Width * _pxPerTile;
                float height = room.Tiles.Height * _pxPerTile;
                ui.Add(UiItem.Panel(new RectF(left, top, width, FrameWidth), SecretColor));
                ui.Add(UiItem.Panel(new RectF(left, top + height - FrameWidth, width, FrameWidth), SecretColor));
                ui.Add(UiItem.Panel(new RectF(left, top, FrameWidth, height), SecretColor));
                ui.Add(UiItem.Panel(new RectF(left + width - FrameWidth, top, FrameWidth, height), SecretColor));
            }
        }

        private void PaintGoals(List<UiItem> ui, FramePlan plan, FloorState floor)
        {
            // Der Aufzug steht immer auf der Karte: geschlossen als dunkler Kern im hellen Rahmen, offen ganz grün.
            Goal(ui, floor.Map, floor.Elevator.Pos, HudStyle.Good);
            if (floor.Elevator.IsOpen)
            {
                return;
            }

            Vec2 lift = PlaceOf(floor.Map, floor.Elevator.Pos);
            ui.Add(UiItem.Panel(RectF.FromCenter(lift, GoalSize - 4f, GoalSize - 4f), Rim));

            foreach (Objective objective in floor.Objectives)
            {
                for (int i = 0; i < objective.Targets.Count && !objective.IsResolved; i++)
                {
                    if (HudBlockers.TryLocate(floor, objective.Targets[i], out Vec2 pos))
                    {
                        Goal(ui, floor.Map, plan.PlaceToShow(floor, objective.Targets[i], pos), HudStyle.Amber);
                    }
                }
            }
        }

        private void Dot(List<UiItem> ui, TileMap map, Vec2 pos, Rgba color)
        {
            ui.Add(UiItem.Panel(RectF.FromCenter(PlaceOf(map, pos), DotSize, DotSize), color));
        }

        private void Goal(List<UiItem> ui, TileMap map, Vec2 pos, Rgba color)
        {
            Vec2 place = PlaceOf(map, pos);
            ui.Add(UiItem.Panel(RectF.FromCenter(place, GoalSize + RimWidth * 2f, GoalSize + RimWidth * 2f), Rim));
            ui.Add(UiItem.Panel(RectF.FromCenter(place, GoalSize, GoalSize), color));
        }

        private static RectF MapOf(FloorState floor)
        {
            float perTile = MathF.Min(MaxWidth / floor.Map.Width, MaxHeight / floor.Map.Height);
            float width = perTile * floor.Map.Width;
            return new RectF(ViewPlan.LogicalWidth - HudStyle.Margin - width, HudLayout.Run.Bottom + 6f, width,
                perTile * floor.Map.Height);
        }

        private Vec2 PlaceOf(TileMap map, Vec2 pos)
        {
            float scale = _pxPerTile / map.TileSize;
            return new Vec2(_area.X + pos.X * scale, _area.Y + pos.Y * scale);
        }

        private void Rebuild(FloorState floor)
        {
            _map = floor.Map;
            _isMild = floor.Season != Season.Winter;
            _version = floor.Map.Version;
            _area = MapOf(floor);
            _pxPerTile = _area.Width / _map.Width;
            _tiles.Clear();
            var taken = new bool[_map.Width * _map.Height];
            for (int y = 0; y < _map.Height; y++)
            {
                for (int x = 0; x < _map.Width; x++)
                {
                    int kind = KindOf(_map.At(x, y));
                    if (kind != Wall && !taken[y * _map.Width + x])
                    {
                        AddArea(x, y, kind, taken);
                    }
                }
            }
        }

        // Begehbare Kacheln gleicher Farbe (tiles.json, minimapColor) wachsen zu einer Fläche zusammen.
        private int KindOf(TileDef tile)
        {
            ColorRgb color = _isMild ? tile.MinimapColorMild : tile.MinimapColor;
            return tile.IsSolid ? Wall : color.R << 16 | color.G << 8 | color.B;
        }

        // Wächst von einer Ecke erst nach rechts, dann nach unten, solange alles dieselbe Art hat.
        private void AddArea(int left, int top, int kind, bool[] taken)
        {
            int right = left + 1;
            while (right < _map.Width && IsFree(right, top, kind, taken))
            {
                right++;
            }

            int bottom = top + 1;
            while (bottom < _map.Height && IsRowFree(left, right, bottom, kind, taken))
            {
                bottom++;
            }

            for (int y = top; y < bottom; y++)
            {
                Array.Fill(taken, true, y * _map.Width + left, right - left);
            }

            var rect = new RectF(_area.X + left * _pxPerTile, _area.Y + top * _pxPerTile, (right - left) * _pxPerTile,
                (bottom - top) * _pxPerTile);
            _tiles.Add(UiItem.Panel(rect, new Rgba((byte)(kind >> 16), (byte)(kind >> 8), (byte)kind)));
        }

        private bool IsRowFree(int left, int right, int y, int kind, bool[] taken)
        {
            for (int x = left; x < right; x++)
            {
                if (!IsFree(x, y, kind, taken))
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsFree(int x, int y, int kind, bool[] taken)
        {
            return !taken[y * _map.Width + x] && KindOf(_map.At(x, y)) == kind;
        }
    }
}
