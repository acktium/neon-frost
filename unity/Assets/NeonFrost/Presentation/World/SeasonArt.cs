using NeonFrost.Core.Defs;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Sucht zu einem Bild seine Fassung für die Jahreszeit. Reihenfolge: season/spring (summer, autumn), dann season/mild
    /// (dasselbe Bild ohne Schnee), dann das Bild selbst. Im Winter gilt immer das Bild selbst.
    /// </summary>
    internal static class SeasonArt
    {
        private const string Folder = "season/";

        public static bool TryFind(SpriteCatalog sprites, Season season, string key, out SpriteRef sprite)
        {
            return season != Season.Winter
                && (sprites.TryFind(Folder + season.ToString().ToLowerInvariant() + "/" + key, out sprite)
                    || sprites.TryFind(Folder + "mild/" + key, out sprite))
                || sprites.TryFind(key, out sprite);
        }

        public static SpriteRef Find(SpriteCatalog sprites, Season season, string key)
        {
            return TryFind(sprites, season, key, out SpriteRef sprite) ? sprite : sprites.Find(key);
        }
    }
}
