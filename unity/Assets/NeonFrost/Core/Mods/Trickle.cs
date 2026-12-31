using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>
    /// Sammelt langsames Nachladen in PassiveSlot.Timer und gibt es in Portionen frei, damit nicht jeder Schritt eine
    /// eigene Heilung meldet.
    /// </summary>
    internal static class Trickle
    {
        private const float MinPortion = 1f;

        /// <summary>Fällige Punkte dieses Schritts; meist 0.</summary>
        public static float Due(FloorContext c, PassiveSlot slot, float perSecond)
        {
            slot.Timer += perSecond * c.Dt;
            // Schnelles Nachladen kommt in zwei Portionen je Sekunde.
            float portion = System.MathF.Max(MinPortion, perSecond * 0.5f);
            if (slot.Timer < portion)
            {
                return 0f;
            }

            slot.Timer -= portion;
            return portion;
        }
    }
}
