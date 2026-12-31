using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;

namespace NeonFrost.Core.Defs.Levels
{
    /// <summary>Beschreibt eine Figur, die beim Betreten der Ebene dasteht.</summary>
    public sealed class LevelSpawn
    {
        internal LevelSpawn(FieldReader r)
        {
            Id = r.Text("id", "Kennung in dieser Datei");
            Kind = r.Key("kind", ContentKinds.Actors, "Art der Figur");
            Position = LevelFields.Position(r);
            Faction = r.Enum<Faction>("faction", "Seite");
            Behavior = r.Enum<SpawnBehavior>("behavior", "Verhalten, solange nichts geschieht");
            Room = LevelFields.RoomOrOutside(r);
            Group = r.TextOr("group", "", "Gang-Gruppe");
            FacingDegrees = LevelFields.FacingOr90(r);
            Role = r.EnumOr("role", SpawnRole.None, "besondere Aufgabe");
            Tag = r.TextOr("tag", "", "Marke des Auftrags");
            Affixes = r.Has("affixes")
                ? r.KeyList("affixes", ContentKinds.Affixes, 1, 7, "Elite-Implantate")
                : Array.Empty<string>();
            PatrolPoints = LevelFields.PointsOrEmpty(r, "patrolPx", "Wachroute als Punkte [x, y]");
            Drops = r.KeyOr("drops", ContentKinds.Pickups, "", "fällt beim Tod sicher");
            HasArmorPlates = r.BoolOr("armorPlates", false, "trägt Platten: Körper zählt als Panzerung");
            PsychoAbility = r.KeyOr("psychoAbility", ContentKinds.PsychoAbilities, "", "Spezialangriff eines Cyberpsychos");
        }

        public string Id { get; }
        public string Kind { get; }
        public Vec2 Position { get; }
        public Faction Faction { get; }
        public SpawnBehavior Behavior { get; }
        public int Room { get; }
        public string Group { get; }
        public float FacingDegrees { get; }
        public SpawnRole Role { get; }
        public string Tag { get; }
        public IReadOnlyList<string> Affixes { get; }
        public IReadOnlyList<Vec2> PatrolPoints { get; }
        public string Drops { get; }
        public bool HasArmorPlates { get; }
        public string PsychoAbility { get; }
    }

    /// <summary>Beschreibt ein aufgestelltes Prop.</summary>
    public sealed class LevelProp
    {
        internal LevelProp(FieldReader r)
        {
            Id = r.Text("id", "Kennung in dieser Datei");
            Kind = r.Key("kind", ContentKinds.Props, "Art des Props");
            Position = LevelFields.Position(r);
            RotationDegrees = r.Float("rotationDeg", 0f, 360f, "Drehung in Grad");
            Variant = r.Int("variant", 0, 20, "Bildvariante ab 0");
            Room = LevelFields.RoomOrOutside(r);
            Tag = r.TextOr("tag", "", "Marke des Auftrags");
        }

        /// <summary>Für ein Ding, das erst beim Bau der Ebene dazukommt und in keiner Datei steht.</summary>
        internal LevelProp(string id, string kind, Vec2 position, int room)
        {
            Id = id;
            Kind = kind;
            Position = position;
            Room = room;
            Tag = "";
        }

        public string Id { get; }
        public string Kind { get; }
        public Vec2 Position { get; }
        public float RotationDegrees { get; }
        public int Variant { get; }
        public int Room { get; }
        public string Tag { get; }
    }

    /// <summary>Beschreibt einen Fund oder eine ausliegende Ware.</summary>
    public sealed class LevelPickup
    {
        internal LevelPickup(FieldReader r)
        {
            Item = r.Key("item", ContentKinds.Pickups, "was dort liegt");
            Position = LevelFields.Position(r);
            PriceCredits = r.IntOr("priceCredits", 0, 5000, 0, "Preis im Laden; 0 heißt frei");
            Amount = r.IntOr("amount", 0, 1000, 0, "Menge; 0 heißt eins, bei Credits der Betrag aus tuning/loot");
            IsEarlyGun = r.BoolOr("earlyGun", false,
                "Waffe nahe dem Start: statt item liegt dort eine aus tuning/loot, die noch kein Bruder trägt");
        }

        public string Item { get; }
        public Vec2 Position { get; }
        public int PriceCredits { get; }
        public int Amount { get; }
        public bool IsEarlyGun { get; }
    }

    /// <summary>Beschreibt einen Ort zum Ansprechen (Spawn) oder Benutzen (Prop).</summary>
    public sealed class LevelStation
    {
        internal LevelStation(FieldReader r)
        {
            Kind = r.Enum<StationKind>("kind", "Angebot");
            Position = LevelFields.Position(r);
            Room = LevelFields.RoomOrOutside(r);
            Spawn = r.TextOr("spawn", "", "Figur an der Station");
            Prop = r.TextOr("prop", "", "Gerät an der Station");
            OfferSlots = LevelFields.PointsOrEmpty(r, "offerSlotsPx", "Plätze für ausliegende Ware [x, y]");
        }

        public StationKind Kind { get; }
        public Vec2 Position { get; }
        public int Room { get; }
        public string Spawn { get; }
        public string Prop { get; }
        public IReadOnlyList<Vec2> OfferSlots { get; }
    }

    /// <summary>Beschreibt eine Kamera oder ein Geschütz.</summary>
    public sealed class LevelSecurity
    {
        internal LevelSecurity(FieldReader r)
        {
            Kind = r.Enum<SecurityKind>("kind", "Gerät");
            Prop = r.Text("prop", "Prop des Geräts");
            Position = LevelFields.Position(r);
            FacingDegrees = LevelFields.FacingOr90(r);
        }

        public SecurityKind Kind { get; }
        public string Prop { get; }
        public Vec2 Position { get; }
        public float FacingDegrees { get; }
    }

    /// <summary>Beschreibt ein ruhendes Licht.</summary>
    public sealed class LevelLight
    {
        internal LevelLight(FieldReader r)
        {
            Prop = r.Text("prop", "Quelle; ist sie zerstört, geht das Licht aus");
            Position = LevelFields.Position(r);
            RadiusPx = r.Float("radiusPx", 1f, 2000f, "Radius");
            Color = r.Color("color", "Farbe");
            Intensity = r.Float("intensity", 0f, 5f, "Stärke");
        }

        public string Prop { get; }
        public Vec2 Position { get; }
        public float RadiusPx { get; }
        public ColorRgb Color { get; }
        public float Intensity { get; }
    }

    /// <summary>Beschreibt den Aufzug, mit dem beide Brüder die Ebene verlassen.</summary>
    public sealed class LevelElevator
    {
        internal LevelElevator(FieldReader r)
        {
            Position = LevelFields.Position(r);
            Tiles = LevelFields.Rect(r, "tileRect", "belegte Kacheln");
            Prop = r.Text("prop", "Prop des Aufzugs");
        }

        public Vec2 Position { get; }
        public TileRect Tiles { get; }
        public string Prop { get; }
    }
}
