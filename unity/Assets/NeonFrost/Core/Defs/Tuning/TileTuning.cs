using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Beschreibt eine Kachelart: begehbar, durchsichtig, zerstörbar.</summary>
    public sealed class TileDef : Def
    {
        internal TileDef(string id, FieldReader r) : base(id)
        {
            IsSolid = r.Bool("solid", "hält Figuren und Kugeln auf");
            BlocksSight = r.Bool("blocksSight", "versperrt die Sicht");
            IsOutdoor = r.Bool("outdoor", "liegt im Freien; hier wirkt Wetter");
            IsTall = r.Bool("tall", "ragt als Wand auf");
            IsSlippery = r.Bool("slippery", "rutschig");
            Health = r.FloatOr("health", 1f, 5000f, 0f, "Haltbarkeit; fehlt, wenn die Kachel unzerstörbar ist");
            Becomes = r.KeyOr("becomes", ContentKinds.Tiles, "", "Kachelart nach der Zerstörung");
            MinimapColor = r.Color("minimapColor", "Farbe auf der Karte");
            MinimapColorMild = r.ColorOr("minimapColorMild", MinimapColor, "dieselbe Farbe außerhalb des Winters");
            BreakSound = r.KeyOr("breakSound", ContentKinds.Sounds, "", "Klang beim Zerbrechen; fehlt er, bleibt es still");
        }

        public bool IsSolid { get; }
        public bool BlocksSight { get; }
        public bool IsOutdoor { get; }
        public bool IsTall { get; }
        public bool IsSlippery { get; }
        public float Health { get; }
        public bool IsDestructible => Health > 0f;
        public string Becomes { get; }
        public ColorRgb MinimapColor { get; }
        public ColorRgb MinimapColorMild { get; }

        /// <summary>Leer: zerbricht still.</summary>
        public string BreakSound { get; }
    }

    /// <summary>Hält alle Kachelarten. Datei: tuning/tiles.json.</summary>
    public sealed class TileTuning
    {
        internal TileTuning(FieldReader r)
        {
            var kinds = new List<TileDef>();
            foreach (KeyValuePair<string, FieldReader> entry in r.ObjectMap("kinds", 1, 200, "Kachelarten"))
            {
                kinds.Add(new TileDef(entry.Key, entry.Value));
            }

            Kinds = new DefTable<TileDef>(ContentKinds.Tiles, kinds);
        }

        public DefTable<TileDef> Kinds { get; }
    }
}
