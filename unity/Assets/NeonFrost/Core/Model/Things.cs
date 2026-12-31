using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>Beschreibt ein aufgestelltes Ding: Möbel, Automat, Fass, Geschütz, Aufzug.</summary>
    public sealed class Prop
    {
        internal Prop(int id, LevelProp level, PropDef def)
        {
            Id = id;
            Key = level.Id;
            Def = def;
            Pos = level.Position;
            RotationRadians = level.RotationDegrees * MathUtil.DegreesToRadians;
            Variant = level.Variant;
            Room = level.Room;
            Tag = level.Tag;
        }

        public int Id { get; }

        /// <summary>Kennung in der Leveldatei ("p12").</summary>
        public string Key { get; }

        public PropDef Def { get; }
        public Vec2 Pos { get; }
        public float RotationRadians { get; }

        /// <summary>Bildvariante ab 0.</summary>
        public int Variant { get; }

        /// <summary>Nummer des Raums oder -1 im Freien.</summary>
        public int Room { get; }

        /// <summary>Marke des Auftrags oder leer.</summary>
        public string Tag { get; }

        public float Health { get; internal set; }

        /// <summary>Wahr: kaputt; blockiert nichts mehr, bleibt aber als Trümmerbild in der Liste.</summary>
        public bool IsDestroyed { get; internal set; }

        /// <summary>Wahr, wenn das Ding einen Körper hat und noch steht.</summary>
        public bool HasBody => Def.Body != null && !IsDestroyed && !State.IsBodyOpen;

        /// <summary>Kollisionsrechteck in Weltpixeln; ohne Körper hat es keine Fläche.</summary>
        public RectF Body => Def.Body == null
            ? new RectF(Pos.X, Pos.Y, 0f, 0f)
            : new RectF(Pos.X + Def.Body.XPx, Pos.Y + Def.Body.YPx, Def.Body.WidthPx, Def.Body.HeightPx);

        public PropState State { get; } = new PropState();
    }

    /// <summary>Beschreibt eine Tür. Ob sie blockiert, sagt allein ihre Kachel; der Zustand hält nur Uhr und Schloss.</summary>
    public sealed class Door
    {
        internal Door(int id, LevelDoor level)
        {
            Id = id;
            Level = level;
        }

        public int Id { get; }

        /// <summary>Feste Angaben aus der Leveldatei: Wand, Räume, was sie schützt, Energiebarriere.</summary>
        public LevelDoor Level { get; }

        public int TileX => Level.TileX;
        public int TileY => Level.TileY;
        public DoorState State { get; } = new DoorState();
    }

    /// <summary>Beschreibt etwas, das am Boden oder auf einem Sockel liegt.</summary>
    public sealed class Pickup
    {
        internal Pickup(int id, string item)
        {
            Id = id;
            Item = item;
        }

        public int Id { get; }

        /// <summary>Kennung aus items oder weapons oder eine der losen Arten in PickupKeys.</summary>
        public string Item { get; }

        public Vec2 Pos { get; internal set; }
        public Vec2 PrevPos { get; internal set; }

        /// <summary>Menge bei Credits, sonst 1.</summary>
        public int Amount { get; internal set; } = 1;

        /// <summary>Preis in Credits; 0 heißt frei.</summary>
        public int PriceCredits { get; internal set; }

        /// <summary>Bei Item "mod": welches Implantat; sonst leer.</summary>
        public string Mod { get; internal set; } = "";

        /// <summary>Restliche Munition einer fallengelassenen Schusswaffe; -1 heißt: voll wie neu.</summary>
        public int Ammo { get; internal set; } = -1;

        /// <summary>Schuss im Magazin einer fallengelassenen Schusswaffe; -1 heißt: voll.</summary>
        public int Magazine { get; internal set; } = -1;

        /// <summary>Ein Bruder hat diese Waffe hier gegen eine andere eingetauscht.</summary>
        public bool IsLaidDown { get; internal set; }

        /// <summary>Alter in Sekunden; erst nach magnetDelaySeconds fliegt etwas heran.</summary>
        public float AgeSeconds { get; internal set; }

        public bool Removed { get; internal set; }
    }

    /// <summary>Nennt die losen Funde, die weder Item noch Waffe sind.</summary>
    public static class PickupKeys
    {
        public const string Ammo = "ammo";
        public const string Credits = "credits";
        public const string DataChip = "datachip";
        public const string Mod = "mod";

        /// <summary>Ein Item, das der Kern beim Namen kennen muss: Es öffnet Türen und Tresore.</summary>
        public const string Keycard = "keycard";
    }

    /// <summary>Nennt, was eine Wirkfläche tut.</summary>
    public enum ZoneEffect
    {
        /// <summary>Feuerteppich: brennt Seconds lang, Schaden je Takt.</summary>
        Fire,

        /// <summary>Angekündigter oder sofortiger Einschlag: explodiert, wenn FuseLeft abgelaufen ist.</summary>
        Blast
    }

    /// <summary>
    /// Beschreibt eine Wirkfläche: Feuer oder angekündigter Einschlag. Jede Explosion des Spiels ist eine solche Fläche,
    /// auch die sofortige (Zünder 0); so läuft eine Kettenreaktion Schritt für Schritt und nie rekursiv.
    /// </summary>
    public sealed class Zone
    {
        internal Zone(int id, ZoneEffect effect)
        {
            Id = id;
            Effect = effect;
        }

        public int Id { get; }
        public ZoneEffect Effect { get; }
        public Vec2 Pos { get; internal set; }

        /// <summary>Radius in Pixeln; gezeichnete und wirkende Fläche sind dieselbe.</summary>
        public float Radius { get; internal set; }

        public ZoneState State { get; } = new ZoneState();
        public bool Removed { get; internal set; }
    }

    /// <summary>Beschreibt einen Auftrag dieser Ebene mit seinen Zielen.</summary>
    public sealed class Objective
    {
        internal readonly List<int> TargetList = new List<int>();

        internal Objective(int id, LevelObjective level, ObjectiveDef def)
        {
            Id = id;
            Tag = level.Tag;
            Room = level.Room;
            Def = def;
        }

        // Nebenaufträge entstehen mitten im Spiel und stehen in keiner Karte.
        internal Objective(int id, ObjectiveDef def)
        {
            Id = id;
            Tag = "";
            Room = -1;
            Def = def;
        }

        public int Id { get; }

        /// <summary>Marke, die Ziele und Kartenträger tragen ("m0").</summary>
        public string Tag { get; }

        public int Room { get; }
        public ObjectiveDef Def { get; }

        /// <summary>Kennungen der Ziele: Figuren oder Props, nie gemischt.</summary>
        public IReadOnlyList<int> Targets => TargetList;

        /// <summary>Titel mit eingesetztem Zielnamen.</summary>
        public string Title { get; internal set; } = "";

        public string Description { get; internal set; } = "";
        public ObjectiveState State { get; } = new ObjectiveState();
        public bool IsResolved => State.Status != ObjectiveStatus.Open;
    }
}
