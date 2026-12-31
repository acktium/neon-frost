using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Assets;

namespace NeonFrost.Core.Content.Rules
{
    /// <summary>
    /// Prüft, dass zu jeder eingetragenen Bild- und Klangkennung die Datei wirklich da ist. Die Musik liegt außerhalb von
    /// Content im Projektordner music/; dafür gibt es einen eigenen Test.
    /// </summary>
    internal static class AssetRules
    {
        public static void Check(LoadedContent content, IContentSource source, ProblemList problems)
        {
            if (content.Sprites != null)
            {
                foreach (SpriteDef sprite in content.Sprites.Sprites)
                {
                    Need(source, problems, "sprites/sprites.json", "sprites/" + sprite.Id + ".png", sprite.Id);
                    if (sprite.HasGlow)
                    {
                        Need(source, problems, "sprites/sprites.json", "sprites/" + sprite.Id + "_glow.png", sprite.Id);
                    }
                }
            }

            if (content.Sounds != null)
            {
                foreach (SoundDef sound in content.Sounds.All)
                {
                    foreach (string file in sound.Files)
                    {
                        Need(source, problems, "sounds/sounds.json", "sounds/" + file, sound.Id);
                    }
                }
            }
        }

        private static void Need(IContentSource source, ProblemList problems, string listFile, string assetPath, string id)
        {
            if (!source.Exists(assetPath))
            {
                problems.Add(ProblemFactory.BrokenRule(listFile, 1, id, "Datei fehlt", assetPath, "eine vorhandene Datei",
                    "Das Bild oder der Klang fehlte im Spiel ohne Hinweis.", "Lege die Datei ab oder streiche den Eintrag."));
            }
        }
    }
}
