using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>Hält die Bilder eines aufgestellten Dings: heil, zerstört und ob es flach liegt.</summary>
    internal sealed class PropLook
    {
        public SpriteRef Whole;

        /// <summary>Kein Bild heißt: Das Ding verschwindet, wenn es kaputtgeht.</summary>
        public SpriteRef Broken;

        public bool IsFlat;

        /// <summary>Stärke der Leuchtebene dieses Bilds.</summary>
        public float GlowStrength;
    }

    /// <summary>Sucht zu jedem Ding einer Karte einmal das Bild; Viertel mit eigener Fassung gehen vor.</summary>
    internal sealed class PropArt
    {
        private readonly SpriteCatalogDef _def;
        private readonly SpriteCatalog _sprites;
        private readonly Dictionary<string, PropSpriteDef> _defs = new Dictionary<string, PropSpriteDef>(StringComparer.Ordinal);
        private readonly List<PropLook> _looks = new List<PropLook>();
        private FloorState _floor;

        public PropArt(SpriteCatalogDef def, SpriteCatalog sprites)
        {
            _def = def;
            _sprites = sprites;
            foreach (PropSpriteDef prop in def.Props)
            {
                _defs.Add(prop.Id, prop);
            }
        }

        /// <summary>Sucht alles neu, wenn die Ebene wechselt.</summary>
        public void Refresh(FloorState floor)
        {
            if (floor == _floor && _looks.Count == floor.Props.Count)
            {
                return;
            }

            _floor = floor;
            _looks.Clear();
            string district = _def.Tiles.Districts[floor.Level.DistrictNumber - 1];
            foreach (Prop prop in floor.Props)
            {
                _looks.Add(Find(prop, district, floor.Season));
            }
        }

        /// <summary>Bilder des Dings an diesem Platz in FloorState.Props.</summary>
        public PropLook Of(int index)
        {
            return _looks[index];
        }

        private PropLook Find(Prop prop, string district, Season season)
        {
            // Nicht jede Bildvariante gibt es in jedem Viertel; Variante 0 gibt es immer.
            string kind = "props/" + prop.Def.Id + "_";
            if (!_defs.TryGetValue(kind + district + "_" + prop.Variant, out PropSpriteDef def)
                && !_defs.TryGetValue(kind + district + "_0", out def)
                && !_defs.TryGetValue(kind + prop.Variant, out def)
                && !_defs.TryGetValue(kind + "0", out def))
            {
                return new PropLook { Whole = _sprites.FindOrMissing(kind + "0"), GlowStrength = 1f };
            }

            return new PropLook
            {
                Whole = Dressed(def.Id, season), IsFlat = def.IsFlat, GlowStrength = def.GlowStrength,
                Broken = def.Destroyed == null ? default : Dressed(def.Destroyed, season)
            };
        }

        private SpriteRef Dressed(string key, Season season)
        {
            return SeasonArt.TryFind(_sprites, season, key, out SpriteRef sprite) ? sprite : _sprites.FindOrMissing(key);
        }
    }
}
