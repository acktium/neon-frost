using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Der einzige Weg, ein Geräusch zu machen, das Figuren hören. PerceptionSystem verteilt es und leert die Liste;
    /// was danach im selben Schritt laut wird, hört man im nächsten.
    /// </summary>
    internal static class NoiseService
    {
        /// <param name="radiusPx">Hörweite ohne Wetter und Wände.</param>
        /// <param name="isLoud">Falsch bei Schritten und Türen: Gegner drehen nur den Kopf.</param>
        /// <param name="cause">Herkunft; nur Schuss und Explosion rufen Verstärkung.</param>
        public static void Make(FloorContext c, Vec2 pos, float radiusPx, int sourceId, bool isLoud = true,
            NoiseCause cause = NoiseCause.Other)
        {
            if (radiusPx > 0f)
            {
                c.Floor.NoiseList.Add(new Noise(pos, radiusPx, sourceId, isLoud, cause));
            }
        }
    }
}
