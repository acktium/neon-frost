using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Brains
{
    /// <summary>Lässt Figuren sprechen, aber nie alle zugleich: höchstens einige Sätze je Zeitfenster (tuning/enemies).</summary>
    internal static class Barks
    {
        public const string Flee = "barks.civil_flee";
        public const string RestrictedWarning = "barks.restricted_warn";
        public const string PoliceArrives = "barks.cop_arrive";
        public const string PoliceLeaves = "barks.cop_leave";

        /// <summary>Sagt einen Satz aus einer Gruppe; ohne Angabe aus der Gruppe ihrer Art. Falsch, wenn gerade zu viele reden.</summary>
        public static bool TrySay(FloorContext c, Npc npc, string group = "")
        {
            string key = group.Length > 0 ? group : npc.IsBoss ? "" : npc.Enemy.Barks;
            if (key.Length == 0 || npc.Brain.BarkLeft > 0f || CountSpeakers(c) >= c.Tuning.Enemies.BarkMaxCount)
            {
                return false;
            }

            key = c.TextOfSeason(key);
            IReadOnlyList<string> lines = c.Content.Texts.All(key);
            npc.Brain.BarkLeft = c.Tuning.Enemies.BarkWindowSeconds;
            c.Emit(new SimEvent(SimEventKind.Bark, npc.Id, pos: npc.Pos, amount: c.World.RangeInt(0, lines.Count),
                amount2: c.Tuning.Behavior.BarkSeconds, key: key));
            return true;
        }

        private static int CountSpeakers(FloorContext c)
        {
            int count = 0;
            foreach (Npc npc in c.Floor.NpcList)
            {
                count += npc.Brain.BarkLeft > 0f ? 1 : 0;
            }

            return count;
        }
    }
}
