using System;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Hält Boden, Straßenzeichnung, Bodenkanten, Schattenkanten und Wände der ganzen Karte fertig berechnet. Neu gerechnet
    /// wird nur, wenn sich eine Kachel ändert oder die Ebene wechselt; Version sagt dem Zeichner, ob er etwas neu hochladen muss.
    /// </summary>
    internal sealed class TileLayer
    {
        private readonly FloorPainter _floors;
        private readonly StreetPainter _streets;
        private readonly WallPainter _walls;
        private readonly TileRows _ground = new TileRows();
        private readonly TileRows _street = new TileRows();
        private readonly TileRows _edges = new TileRows();
        private readonly TileRows _shades = new TileRows();
        private readonly TileRows _standing = new TileRows();
        private FloorState _floor;
        private int _mapVersion;

        public TileLayer(FloorPainter floors, StreetPainter streets, WallPainter walls)
        {
            _floors = floors;
            _streets = streets;
            _walls = walls;
        }

        /// <summary>Wächst mit jedem Neurechnen.</summary>
        public int Version { get; private set; }

        /// <summary>Rechnet neu, falls nötig.</summary>
        public void Refresh(FloorState floor)
        {
            if (floor == _floor && floor.Map.Version == _mapVersion)
            {
                return;
            }

            _floor = floor;
            _mapVersion = floor.Map.Version;
            Version++;
            _floors.Paint(floor, _ground, _edges, _shades);
            _streets.Paint(floor, _street);
            _walls.Paint(floor, _standing);
        }

        public void CopyTo(PaintScene scene)
        {
            TileMap map = scene.Floor.Map;
            RectF seen = scene.Seen;
            int top = map.ToTile(seen.Top);
            int bottom = map.ToTile(seen.Bottom);
            _ground.CopyTo(scene.Canvas, top, bottom, seen);
            _street.CopyTo(scene.Canvas, top, bottom, seen);
            _edges.CopyTo(scene.Canvas, top, bottom, seen);
            _shades.CopyTo(scene.Canvas, top, bottom, seen);

            // Wände ragen nach oben: Die Zeile unter dem Bildrand kann noch hineinschauen.
            _standing.CopyTo(scene.Canvas, top, bottom + 1, seen);
        }
    }
}
