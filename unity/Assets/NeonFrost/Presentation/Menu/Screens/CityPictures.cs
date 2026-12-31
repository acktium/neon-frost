using System.Collections.Generic;
using System.Globalization;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Hält die Bilder der Stadt hinter den Menüs; gesucht wird einmal beim Start, damit ein fehlendes sofort auffällt.</summary>
    public sealed class CityPictures
    {
        public CityPictures(SpriteCatalog sprites)
        {
            NightSky = sprites.Find("ui/skyline_sky");
            Dawn = sprites.Find("ui/skyline_dawn");
            Light = sprites.Find("fx/light_radial");
            TowerTop = new CityPiece(sprites, sprites.Find("ui/skyline_tower_top"));
            Tower = new CityPiece(sprites, sprites.Find("ui/skyline_tower"));
            Dark = new[] { Row(sprites, "far"), Row(sprites, "middle"), Row(sprites, "near") };
            Lit = new[] { Row(sprites, "far_lit"), Row(sprites, "middle_lit"), Row(sprites, "near_lit") };
            Front = Row(sprites, "front");
        }

        public SpriteRef NightSky { get; }
        public SpriteRef Dawn { get; }

        /// <summary>Weißer, weich auslaufender Lichtfleck zum Einfärben.</summary>
        public SpriteRef Light { get; }

        /// <summary>Turmspitze; am Lagerfeuer liegt sie über dem Bildrand und fehlt.</summary>
        public CityPiece TowerTop { get; }
        public CityPiece Tower { get; }

        /// <summary>Häuserreihen von hinten nach vorn, mit wenigen hellen Fenstern; je Reihe ihre Stücke von links.</summary>
        public IReadOnlyList<IReadOnlyList<CityPiece>> Dark { get; }

        /// <summary>Dieselben Reihen mit allen Fenstern hell.</summary>
        public IReadOnlyList<IReadOnlyList<CityPiece>> Lit { get; }

        /// <summary>Verschneite Dächer ganz vorn.</summary>
        public IReadOnlyList<CityPiece> Front { get; }

        private static IReadOnlyList<CityPiece> Row(SpriteCatalog sprites, string name)
        {
            var pieces = new List<CityPiece> { new CityPiece(sprites, sprites.Find(Key(name, 0))) };
            while (sprites.TryFind(Key(name, pieces.Count), out SpriteRef next))
            {
                pieces.Add(new CityPiece(sprites, next));
            }

            return pieces;
        }

        private static string Key(string name, int number)
        {
            return "ui/skyline_" + name + "_" + number.ToString("00", CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Hält ein Stück der Stadt und seinen Platz im Bild, solange nichts verschoben ist.</summary>
    public readonly struct CityPiece
    {
        public readonly SpriteRef Image;
        public readonly RectF Place;

        public CityPiece(SpriteCatalog sprites, SpriteRef image)
        {
            // Der Export legt den Anker so, dass er auf der linken oberen Bildecke liegt.
            Vec2 anchor = sprites.AnchorOf(image);
            Vec2 size = sprites.SizeOf(image);
            Image = image;
            Place = new RectF(-anchor.X, -anchor.Y, size.X, size.Y);
        }
    }
}
