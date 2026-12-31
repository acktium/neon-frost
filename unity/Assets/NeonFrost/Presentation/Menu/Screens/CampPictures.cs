using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.World;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Hält die Bilder der Lagerfeuerszene samt den Brüdern in jeder Klasse; gesucht wird einmal beim Start.</summary>
    public sealed class CampPictures
    {
        private static readonly IReadOnlyList<string> FlameColors = new[] { "red", "orange", "yellow" };
        private static readonly IReadOnlyList<string> FlameSides = new[] { "left", "up", "right" };

        private readonly Dictionary<string, SpriteRef> _figures = new Dictionary<string, SpriteRef>(StringComparer.Ordinal);
        private readonly SpriteRef[] _trees = new SpriteRef[Enum.GetValues(typeof(Season)).Length];
        private readonly SpriteRef[] _flames = new SpriteRef[FlameColors.Count * FlameSides.Count];

        public CampPictures(ContentDb content, SpriteCatalog sprites)
        {
            Ground = sprites.Find("ui/campfire_ground");
            BubbleTail = sprites.Find("ui/bubble_tail");
            Barrel = sprites.Find("props/fire_barrel_0");
            for (int i = 0; i < _trees.Length; i++)
            {
                _trees[i] = SeasonArt.Find(sprites, (Season)i, "props/xmas_tree_0");
            }

            Light = sprites.Find("fx/light_radial");
            Shadow = sprites.Find("fx/shadow");
            for (int i = 0; i < _flames.Length; i++)
            {
                _flames[i] = sprites.Find("ui/flame_" + FlameColors[i / FlameSides.Count] + "_" + FlameSides[i % FlameSides.Count]);
            }

            foreach (ClassDef playable in content.Classes.All)
            {
                Add(sprites, 0, playable.Id, playable.Characters.Big);
                Add(sprites, 1, playable.Id, playable.Characters.Small);
            }

            BarrelSize = sprites.SizeOf(Barrel);
            TreeSize = sprites.SizeOf(_trees[0]);
        }

        public SpriteRef Ground { get; }

        /// <summary>Zipfel der Sprechblase: dunkel gefüllt, der Rand weiß zum Einfärben.</summary>
        public SpriteRef BubbleTail { get; }
        public SpriteRef Barrel { get; }
        public SpriteRef Light { get; }
        public SpriteRef Shadow { get; }
        public Vec2 BarrelSize { get; }
        public Vec2 TreeSize { get; }

        /// <summary>Alle Heldenbilder sind gleich groß.</summary>
        public Vec2 FigureSize { get; private set; }

        /// <summary>Der geschmückte Baum in dieser Jahreszeit; alle sind gleich groß.</summary>
        public SpriteRef Tree(Season season)
        {
            return _trees[(int)season];
        }

        /// <summary>Der stehende Bruder in dieser Klasse, von der Seite.</summary>
        public SpriteRef Figure(int brother, string playableClass, bool looksRight)
        {
            return _figures[Name(brother, playableClass, looksRight)];
        }

        /// <param name="number">Fortlaufend; die Farben wechseln sich ab.</param>
        /// <param name="side">0 neigt sich nach links, 1 steht, 2 neigt sich nach rechts.</param>
        public SpriteRef Flame(int number, int side)
        {
            return _flames[number % FlameColors.Count * FlameSides.Count + side];
        }

        private static string Name(int brother, string playableClass, bool looksRight)
        {
            return brother + (looksRight ? ">" : "<") + playableClass;
        }

        private void Add(SpriteCatalog sprites, int brother, string playableClass, string character)
        {
            SpriteRef right = sprites.Find("chars/" + character + "/right_0");
            _figures[Name(brother, playableClass, true)] = right;
            _figures[Name(brother, playableClass, false)] = sprites.Find("chars/" + character + "/left_0");
            FigureSize = sprites.SizeOf(right);
        }
    }
}
