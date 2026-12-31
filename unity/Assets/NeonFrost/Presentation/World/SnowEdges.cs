using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Hält die Bilder, mit denen Schnee über den Rand seiner Kachel in den Nachbarn weht; so endet ein Schneefeld in einer
    /// unregelmäßigen, weichen Kante statt in einem Rechteck. Außerhalb des Winters wächst dort Wiese oder liegt Laub.
    /// </summary>
    internal sealed class SnowEdges
    {
        private const int Variants = 3;
        private const string Letters = "nesw";
        private static readonly IReadOnlyList<string> CornerNames = new[] { "ne", "se", "sw", "nw" };

        private readonly SpriteRef[] _sides = new SpriteRef[EdgeSet.Sides * Variants];
        private readonly SpriteRef[] _corners = new SpriteRef[EdgeSet.Sides];

        private SnowEdges(SpriteCatalog sprites, Season season, string start)
        {
            for (int i = 0; i < _sides.Length; i++)
            {
                _sides[i] = SeasonArt.Find(sprites, season, start + Letters[i / Variants] + i % Variants);
            }

            for (int i = 0; i < _corners.Length; i++)
            {
                _corners[i] = SeasonArt.Find(sprites, season, start + CornerNames[i]);
            }
        }

        /// <summary>Bilder aus diesem Ordner; null, wenn sein Schnee keiner ist (Pflanzbeete im Turm).</summary>
        public static SnowEdges FindOrNull(SpriteCatalog sprites, Season season, string folder)
        {
            string start = folder + "snow_spill_";
            return sprites.TryFind(start + "n0", out _) ? new SnowEdges(sprites, season, start) : null;
        }

        /// <summary>Schnee, der von dieser Seite hereinweht.</summary>
        public SpriteRef Side(int side, int x, int y)
        {
            return _sides[side * Variants + (int)(TileSet.Mix(x + side, y) % Variants)];
        }

        /// <summary>Rundung im Uhrzeigersinn hinter dieser Seite: 0 Nordosten, 1 Südosten, 2 Südwesten, 3 Nordwesten.</summary>
        public SpriteRef Corner(int side)
        {
            return _corners[side];
        }
    }
}
