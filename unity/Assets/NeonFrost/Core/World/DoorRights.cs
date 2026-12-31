using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;

namespace NeonFrost.Core.World
{
    /// <summary>Beantwortet, wer durch verriegelte Türen darf (doors.json, unlockedForFactions).</summary>
    internal static class DoorRights
    {
        public static bool CanUnlock(DoorTuning tuning, Faction faction)
        {
            for (int i = 0; i < tuning.UnlockedForFactions.Count; i++)
            {
                if (tuning.UnlockedForFactions[i] == faction)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
