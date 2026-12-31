using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Math;

namespace NeonFrost.Presentation.Frame
{
    /// <summary>Benennt ein Bild: schneller Index zum Zeichnen, Kennungstext zum Nachlesen.</summary>
    public readonly struct SpriteRef : IEquatable<SpriteRef>
    {
        // Um eins versetzt gespeichert, damit default(SpriteRef) "kein Bild" bedeutet und nicht das erste Bild.
        private readonly int _indexPlusOne;

        public readonly string Key;

        public SpriteRef(int index, string key)
        {
            _indexPlusOne = index + 1;
            Key = key;
        }

        /// <summary>Platz im SpriteCatalog; -1 heißt: kein Bild.</summary>
        public int Index => _indexPlusOne - 1;

        public bool Exists => _indexPlusOne > 0;

        public bool Equals(SpriteRef other)
        {
            return _indexPlusOne == other._indexPlusOne;
        }

        public override bool Equals(object obj)
        {
            return obj is SpriteRef other && Equals(other);
        }

        public override int GetHashCode()
        {
            return _indexPlusOne;
        }

        public override string ToString()
        {
            return Exists ? Key : "(kein Bild)";
        }
    }

    /// <summary>
    /// Vergibt jeder Bildkennung beim Laden einen festen Index und kennt Größe und Ankerpunkt. Unbekannte Kennungen sind
    /// ein lauter Fehler: Find wirft; FindOrMissing liefert einen Platzhalter mit dem fehlenden Namen und merkt ihn vor.
    /// </summary>
    public sealed class SpriteCatalog
    {
        private readonly List<SpriteRef> _sprites = new List<SpriteRef>();
        private readonly Dictionary<string, int> _indexByKey = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<SpriteDef> _defs = new List<SpriteDef>();
        private readonly List<string> _missing = new List<string>();

        // So groß erscheint ein Platzhalter: eine Kachel, damit er auffällt.
        private const float MissingSizePx = 48f;

        public int Count => _sprites.Count;

        public SpriteRef this[int index] => _sprites[index];

        /// <summary>Kennungen, die gezeichnet werden sollten, aber in keiner Bilderliste stehen. Leer ist richtig.</summary>
        public IReadOnlyList<string> Missing => _missing;

        /// <summary>
        /// Trägt alle Bilder aus sprites.json samt Größe und Ankerpunkt ein. Schon Eingetragenes behält seinen Index;
        /// darum darf der Aufruf auch nach Add kommen und mehrmals geschehen.
        /// </summary>
        public void Describe(SpriteCatalogDef pictures)
        {
            foreach (SpriteDef def in pictures.Sprites)
            {
                _defs[Add(def.Id).Index] = def;
            }
        }

        /// <summary>Größe des Bildes in Weltpixeln.</summary>
        public Vec2 SizeOf(SpriteRef sprite)
        {
            SpriteDef def = _defs[sprite.Index];
            return def == null ? new Vec2(MissingSizePx, MissingSizePx) : new Vec2(def.Width, def.Height);
        }

        /// <summary>Ankerpunkt von der linken oberen Ecke; er liegt beim Zeichnen auf SpriteDraw.Position.</summary>
        public Vec2 AnchorOf(SpriteRef sprite)
        {
            SpriteDef def = _defs[sprite.Index];
            return def == null ? new Vec2(MissingSizePx, MissingSizePx) * 0.5f : new Vec2(def.AnchorX, def.AnchorY);
        }

        /// <summary>Wahr: Das Bild wird als Licht addiert statt darübergelegt.</summary>
        public bool IsAdditive(SpriteRef sprite)
        {
            return _defs[sprite.Index]?.IsAdditive ?? false;
        }

        /// <summary>Wahr: Zu dieser Kennung gibt es kein Bild; gezeichnet wird ein greller Platzhalter.</summary>
        public bool IsMissing(SpriteRef sprite)
        {
            return sprite.Exists && _missing.Contains(sprite.Key);
        }

        /// <summary>Trägt eine Kennung ein. Dieselbe Kennung zweimal ergibt denselben Eintrag.</summary>
        public SpriteRef Add(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentException("Eine Bildkennung darf nicht leer sein.", nameof(key));
            }

            if (_indexByKey.TryGetValue(key, out int known))
            {
                return _sprites[known];
            }

            var sprite = new SpriteRef(_sprites.Count, key);
            _indexByKey.Add(key, sprite.Index);
            _sprites.Add(sprite);
            _defs.Add(null);
            return sprite;
        }

        public bool TryFind(string key, out SpriteRef sprite)
        {
            if (key != null && _indexByKey.TryGetValue(key, out int index))
            {
                sprite = _sprites[index];
                return true;
            }

            sprite = default;
            return false;
        }

        /// <summary>Liefert das Bild oder wirft. Einmal beim Aufbau aufrufen und behalten, nicht je Bild.</summary>
        public SpriteRef Find(string key)
        {
            if (TryFind(key, out SpriteRef sprite))
            {
                return sprite;
            }

            throw new KeyNotFoundException("Das Bild '" + key + "' steht nicht im Katalog (Content/sprites).");
        }

        /// <summary>
        /// Wie Find, aber für Kennungen, die erst im Spiel entstehen: Fehlt das Bild, kommt ein Platzhalter mit genau diesem
        /// Namen zurück, und Missing nennt ihn. So läuft die Partie weiter, und der Fehler steht trotzdem im Bild.
        /// </summary>
        public SpriteRef FindOrMissing(string key)
        {
            if (TryFind(key, out SpriteRef sprite))
            {
                return sprite;
            }

            string name = string.IsNullOrEmpty(key) ? "(leere Kennung)" : key;
            sprite = Add(name);
            if (!_missing.Contains(name))
            {
                _missing.Add(name);
            }

            return sprite;
        }
    }
}
