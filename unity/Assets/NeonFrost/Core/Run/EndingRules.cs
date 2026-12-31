using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Run
{
    /// <summary>Bestimmt im Moment des Sieges aus Stadtgedächtnis und Funden, wie der Lauf ausgeht.</summary>
    internal static class EndingRules
    {
        /// <summary>Das erste Ende der Liste, dessen Bedingungen alle stimmen.</summary>
        public static EndingDef Of(EndingTuning tuning, RunState run)
        {
            CityFate fate = CityFate.Of(run);
            CityPath path = fate.PathFrom(tuning.PathFrom);
            foreach (EndingDef ending in tuning.All)
            {
                if ((ending.IsForAnyPath || ending.Path == path) && fate.BrotherTrust >= ending.MinBrotherTrust
                    && fate.Quarrels >= ending.MinQuarrels && fate.Quarrels <= ending.MaxQuarrels
                    && run.Statistics.SecretRooms >= ending.MinSecretRooms)
                {
                    return ending;
                }
            }

            throw new System.InvalidOperationException("Kein Ende passt; das letzte in tuning/endings.json muss immer passen.");
        }
    }
}
