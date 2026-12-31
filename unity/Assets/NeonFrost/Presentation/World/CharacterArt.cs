using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>Hält die Bilder eines Figurensatzes, nach Richtung und Laufbild abrufbar.</summary>
    internal sealed class CharacterPictures
    {
        private readonly SpriteRef[] _frames;
        private readonly int _down;
        private readonly int _up;
        private readonly int _left;
        private readonly int _right;

        public CharacterPictures(CharacterSpriteDef def, SpriteCatalog sprites)
        {
            Def = def;
            _frames = new SpriteRef[def.Directions.Count * def.WalkFrames];
            for (int i = 0; i < _frames.Length; i++)
            {
                _frames[i] = sprites.FindOrMissing(
                    "chars/" + def.Id + "/" + def.Directions[i / def.WalkFrames] + "_" + i % def.WalkFrames);
            }

            _down = Row(def, "down");
            _up = Row(def, "up");
            _left = Row(def, "left");
            _right = Row(def, "right");
            Corpse = sprites.FindOrMissing(def.Corpse);
            Size = sprites.SizeOf(_frames[0]);
            Anchor = sprites.AnchorOf(_frames[0]);
            CorpseSize = sprites.SizeOf(Corpse);
        }

        public CharacterSpriteDef Def { get; }
        public SpriteRef Corpse { get; }
        public Vec2 Size { get; }
        public Vec2 Anchor { get; }
        public Vec2 CorpseSize { get; }

        /// <param name="frame">Laufbild; wird auf die vorhandenen Bilder umgebrochen.</param>
        public SpriteRef Frame(Vec2 facing, int frame)
        {
            bool isSideways = MathF.Abs(facing.X) > MathF.Abs(facing.Y);
            int row = isSideways ? (facing.X < 0f ? _left : _right) : facing.Y < 0f ? _up : _down;
            return _frames[row * Def.WalkFrames + frame % Def.WalkFrames];
        }

        private static int Row(CharacterSpriteDef def, string direction)
        {
            for (int i = 0; i < def.Directions.Count; i++)
            {
                if (def.Directions[i] == direction)
                {
                    return i;
                }
            }

            return 0;
        }
    }

    /// <summary>Hält das Bild einer Waffe in der Hand und ihren Schwung; beide dürfen fehlen.</summary>
    internal sealed class WeaponPictures
    {
        public SpriteRef Hand;
        public Vec2 HandSize;
        public SpriteRef Swing;
        public Vec2 SwingSize;
    }

    /// <summary>Findet Figuren- und Waffenbilder; jede Kennung wird nur einmal zusammengesetzt.</summary>
    internal sealed class CharacterArt
    {
        private const string SwingField = "sprite";
        private const string SwingBlock = "melee_";

        private readonly ContentDb _content;
        private readonly SpriteCatalog _sprites;
        private readonly Dictionary<string, CharacterPictures> _characters =
            new Dictionary<string, CharacterPictures>(StringComparer.Ordinal);
        private readonly Dictionary<string, WeaponPictures> _weapons =
            new Dictionary<string, WeaponPictures>(StringComparer.Ordinal);

        public CharacterArt(ContentDb content, SpriteCatalog sprites)
        {
            _content = content;
            _sprites = sprites;
        }

        public CharacterPictures Of(string character)
        {
            if (!_characters.TryGetValue(character, out CharacterPictures pictures))
            {
                pictures = new CharacterPictures(DefOf(character), _sprites);
                _characters.Add(character, pictures);
            }

            return pictures;
        }

        /// <summary>Bilder einer Waffe; null ohne Kennung.</summary>
        public WeaponPictures OfWeapon(string weapon)
        {
            if (string.IsNullOrEmpty(weapon) || !_content.Weapons.Contains(weapon))
            {
                return null;
            }

            if (!_weapons.TryGetValue(weapon, out WeaponPictures pictures))
            {
                pictures = Load(_content.Weapons[weapon]);
                _weapons.Add(weapon, pictures);
            }

            return pictures;
        }

        private CharacterSpriteDef DefOf(string character)
        {
            foreach (CharacterSpriteDef def in _content.Sprites.Characters)
            {
                if (def.Id == character)
                {
                    return def;
                }
            }

            throw new KeyNotFoundException("Den Figurensatz \"" + character + "\" gibt es in sprites.json nicht.");
        }

        private WeaponPictures Load(WeaponDef weapon)
        {
            var pictures = new WeaponPictures();
            if (weapon.HandSprite.Length > 0)
            {
                pictures.Hand = _sprites.FindOrMissing(weapon.HandSprite);
                pictures.HandSize = _sprites.SizeOf(pictures.Hand);
            }

            if (weapon.Behavior.TypeName.StartsWith(SwingBlock, StringComparison.Ordinal) && weapon.Behavior.Has(SwingField))
            {
                pictures.Swing = _sprites.FindOrMissing(weapon.Behavior.OpenReader().Text(SwingField, "Bild des Schwungs"));
                pictures.SwingSize = _sprites.SizeOf(pictures.Swing);
            }

            return pictures;
        }
    }
}
