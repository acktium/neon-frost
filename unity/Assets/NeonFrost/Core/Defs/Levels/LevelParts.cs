using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;

namespace NeonFrost.Core.Defs.Levels
{
    /// <summary>Hält ein Rechteck aus ganzen Kacheln.</summary>
    public readonly struct TileRect
    {
        public readonly int X;
        public readonly int Y;
        public readonly int Width;
        public readonly int Height;

        internal TileRect(IReadOnlyList<float> numbers)
        {
            bool isComplete = numbers.Count == LevelFields.RectParts;
            X = isComplete ? (int)numbers[0] : 0;
            Y = isComplete ? (int)numbers[1] : 0;
            Width = isComplete ? (int)numbers[2] : 0;
            Height = isComplete ? (int)numbers[3] : 0;
        }
    }

    /// <summary>Liest die Formen, die in Leveldateien immer wiederkehren: Orte, Rechtecke, Wege.</summary>
    internal static class LevelFields
    {
        public const int RectParts = 4;
        public const float MaxPx = 20000f;
        public const int MaxTile = 400;
        private const int PointParts = 2;
        private const float FullCircle = 360f;

        // Anfangsblick nach unten, wenn die Datei nichts sagt.
        private const float FacingDown = 90f;

        public static Vec2 Position(FieldReader r)
        {
            return new Vec2(r.Float("xPx", 0f, MaxPx, "Ort von links"), r.Float("yPx", 0f, MaxPx, "Ort von oben"));
        }

        public static float FacingOr90(FieldReader r)
        {
            return r.FloatOr("facingDeg", 0f, FullCircle, FacingDown, "Anfangsblick in Grad; 90 ist unten");
        }

        public static TileRect Rect(FieldReader r, string name, string description)
        {
            return new TileRect(r.IntList(name, 0, MaxTile, RectParts, RectParts, description + " [x, y, Breite, Höhe] in Kacheln")
                .ToFloats());
        }

        public static IReadOnlyList<TileRect> Rects(FieldReader r, string name, int minCount, string description)
        {
            var result = new List<TileRect>();
            foreach (IReadOnlyList<float> row in r.FloatRows(name, RectParts, 0f, MaxTile, minCount, MaxTile,
                description + " [x, y, Breite, Höhe] in Kacheln"))
            {
                result.Add(new TileRect(row));
            }

            return result;
        }

        public static IReadOnlyList<Vec2> PointsOrEmpty(FieldReader r, string name, string description)
        {
            var result = new List<Vec2>();
            foreach (IReadOnlyList<float> row in r.FloatRowsOrEmpty(name, PointParts, 0f, MaxPx, MaxTile, description))
            {
                result.Add(new Vec2(row[0], row[1]));
            }

            return result;
        }

        public static Vec2 Point(FieldReader r, string name, string description)
        {
            IReadOnlyList<float> numbers = r.FloatList(name, 0f, MaxPx, PointParts, PointParts, description);
            return numbers.Count == PointParts ? new Vec2(numbers[0], numbers[1]) : Vec2.Zero;
        }

        /// <summary>Raumnummer oder -1, wenn das Ding im Freien liegt.</summary>
        public static int RoomOrOutside(FieldReader r)
        {
            return r.IntOr("room", 0, MaxTile, -1, "Nummer des Raums; fehlt im Freien");
        }

        private static IReadOnlyList<float> ToFloats(this IReadOnlyList<int> numbers)
        {
            var result = new float[numbers.Count];
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = numbers[i];
            }

            return result;
        }
    }

    /// <summary>Beschreibt einen Raum: Art, Innenmaß, Besitzer und ob Fremde hinein dürfen.</summary>
    public sealed class LevelRoom
    {
        internal LevelRoom(FieldReader r)
        {
            Id = r.Int("id", 0, LevelFields.MaxTile, "Nummer des Raums");
            Kind = r.Enum<RoomKind>("kind", "Art des Raums");
            Tiles = LevelFields.Rect(r, "tileRect", "Innenraum ohne Wände");
            Owner = r.Enum<Faction>("owner", "Besitzer");
            IsRestricted = r.Bool("restricted", "Betreten macht verdächtig");
            Use = r.EnumOr("use", RoomUse.None, "besondere Nutzung");
        }

        public int Id { get; }
        public RoomKind Kind { get; }
        public TileRect Tiles { get; }
        public Faction Owner { get; }
        public bool IsRestricted { get; }
        public RoomUse Use { get; }
    }

    /// <summary>Beschreibt ein Haus als Gruppe von Räumen.</summary>
    public sealed class LevelBuilding
    {
        internal LevelBuilding(FieldReader r)
        {
            Kind = r.Enum<RoomKind>("kind", "Art des Hauses");
            Owner = r.Enum<Faction>("owner", "Besitzer");
            IsRestricted = r.Bool("restricted", "Betreten macht verdächtig");
            Rooms = r.IntList("rooms", 0, LevelFields.MaxTile, 1, LevelFields.MaxTile, "Nummern der Räume");
            OuterTiles = LevelFields.Rects(r, "outerTileRects", 1, "Außenmaße mit Wänden");
        }

        public RoomKind Kind { get; }
        public Faction Owner { get; }
        public bool IsRestricted { get; }
        public IReadOnlyList<int> Rooms { get; }
        public IReadOnlyList<TileRect> OuterTiles { get; }
    }

    /// <summary>Beschreibt eine abgeschrägte Hausecke; reine Optik.</summary>
    public sealed class LevelCutCorner
    {
        internal LevelCutCorner(FieldReader r)
        {
            TileX = r.Int("tileX", 0, LevelFields.MaxTile, "Kachel von links");
            TileY = r.Int("tileY", 0, LevelFields.MaxTile, "Kachel von oben");
            IReadOnlyList<int> towards = r.IntList("towards", -1, 1, 2, 2, "Richtung ins Haus [dx, dy]");
            TowardsX = towards.Count == 2 ? towards[0] : 0;
            TowardsY = towards.Count == 2 ? towards[1] : 0;
        }

        public int TileX { get; }
        public int TileY { get; }
        public int TowardsX { get; }
        public int TowardsY { get; }
    }

    /// <summary>Beschreibt ein Gebiet: Kreis (RadiusPx größer 0, Position ist die Mitte) oder Rechteck (Position ist die Ecke).</summary>
    public sealed class LevelZone
    {
        internal LevelZone(FieldReader r)
        {
            Kind = r.Enum<ZoneKind>("kind", "Art des Gebiets");
            Position = LevelFields.Position(r);
            bool isCircle = r.Has("radiusPx");
            RadiusPx = r.FloatOr("radiusPx", 1f, LevelFields.MaxPx, 0f, "Radius eines Kreises");
            WidthPx = isCircle ? 0f : r.Float("widthPx", 1f, LevelFields.MaxPx, "Breite eines Rechtecks");
            HeightPx = isCircle ? 0f : r.Float("heightPx", 1f, LevelFields.MaxPx, "Höhe eines Rechtecks");
            Room = LevelFields.RoomOrOutside(r);
            if (Kind == ZoneKind.GangTerritory)
            {
                Group = r.Text("group", "Kennung der Gang-Gruppe in dieser Datei");
                Name = r.Text("name", "Name der Gang");
                Color = r.Color("color", "Farbe der Gang");
            }
        }

        public ZoneKind Kind { get; }
        public Vec2 Position { get; }
        public float RadiusPx { get; }
        public float WidthPx { get; }
        public float HeightPx { get; }
        public int Room { get; }
        public string Group { get; } = "";
        public string Name { get; } = "";
        public ColorRgb Color { get; }
    }

    /// <summary>Beschreibt eine Tür.</summary>
    public sealed class LevelDoor
    {
        internal LevelDoor(FieldReader r)
        {
            Id = r.Text("id", "Kennung in dieser Datei");
            TileX = r.Int("tileX", 0, LevelFields.MaxTile, "Kachel von links");
            TileY = r.Int("tileY", 0, LevelFields.MaxTile, "Kachel von oben");
            Wall = r.Enum<WallDirection>("wall", "Richtung der Wand");
            IsLocked = r.Bool("locked", "verriegelt");
            Rooms = r.IntList("rooms", 0, LevelFields.MaxTile, 0, 2, "angrenzende Räume");
            IsOuterDoor = r.Has("outsideTile");
            if (IsOuterDoor)
            {
                IReadOnlyList<int> tile = r.IntList("outsideTile", 0, LevelFields.MaxTile, 2, 2, "Kachel vor der Außentür");
                OutsideTileX = tile.Count == 2 ? tile[0] : 0;
                OutsideTileY = tile.Count == 2 ? tile[1] : 0;
                IsFrontDoor = r.Bool("front", "Vordereingang");
            }

            LeadsTo = r.EnumOr("leadsTo", LockedArea.None, "was die verriegelte Tür schützt");
            BarrierProp = r.TextOr("barrierProp", "", "Energiebarriere, die mit dieser Tür aufgeht");
        }

        public string Id { get; }
        public int TileX { get; }
        public int TileY { get; }
        public WallDirection Wall { get; }
        public bool IsLocked { get; }
        public IReadOnlyList<int> Rooms { get; }
        public bool IsOuterDoor { get; }
        public int OutsideTileX { get; }
        public int OutsideTileY { get; }
        public bool IsFrontDoor { get; }
        public LockedArea LeadsTo { get; }
        public string BarrierProp { get; }
    }

    /// <summary>Beschreibt einen Auftrag dieser Karte mit seinen Zielen. Titel und Beschreibung stehen in Content/objectives.</summary>
    public sealed class LevelObjective
    {
        internal LevelObjective(FieldReader r)
        {
            Type = r.Key("type", ContentKinds.Objectives, "Auftragsart");
            Tag = r.Text("tag", "Marke, die Ziele und Kartenträger tragen");
            Room = r.Int("room", 0, LevelFields.MaxTile, "Raum des Auftrags");
            TargetName = r.TextOr("target", "", "Name der Zielperson, für {target} in den Texten der Auftragsart");
            Props = r.TextList("props", 0, 20, "Props, die Ziel sind");
            Spawns = r.TextList("spawns", 0, 20, "Figuren, die Ziel sind");
        }

        public string Type { get; }
        public string Tag { get; }
        public int Room { get; }

        /// <summary>Name der Zielperson; leer, wenn die Auftragsart keinen braucht oder das Ziel selbst einen trägt (Boss).</summary>
        public string TargetName { get; }

        public IReadOnlyList<string> Props { get; }
        public IReadOnlyList<string> Spawns { get; }
    }
}
