using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Stellt fest, wer einen Bruder beim Einsteigen gesehen hat. Gegner holen ihn selbst heraus; Kameras, Geschütze und, bei
    /// Fahndung oder Alarm, auch Bewohner melden das Versteck allen Gegnern in der Nähe.
    /// </summary>
    internal static class HideoutWitnesses
    {
        /// <summary>Der Bruder steht noch vor dem Versteck.</summary>
        public static void Note(FloorContext c, Player player, Prop prop)
        {
            HideoutState hideout = player.Hideout;
            bool isWanted = c.Run.Wanted.Stars > 0;
            bool isSeenByPolice = false;
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (!npc.IsStanding || npc.IsAlly || npc.IsBoss || npc.Status.IsDisabled
                    || Vec2.Distance(npc.Pos, player.Pos) > c.Tuning.Hideout.SeenRangePx || !PerceptionSight.CanSee(c, npc, player))
                {
                    continue;
                }

                if (HideoutHunt.IsEnemy(c, npc, player))
                {
                    hideout.WitnessList.Add(npc.Id);
                    isSeenByPolice |= npc.Faction == Faction.Law;
                    SendThere(c, npc, player);
                }
                else if ((isWanted || c.Floor.Alarm.IsActive) && c.Blocks.Brain(npc.Kind) is Brain brain && brain.ReportsCrimes)
                {
                    hideout.IsReported = true;
                }
            }

            hideout.IsReported |= IsSeenByDevice(c, player);
            if (hideout.WitnessList.Count == 0 && !hideout.IsReported)
            {
                return;
            }

            hideout.KnownLeft = c.Tuning.Hideout.KnownSeconds;
            if (isWanted && (isSeenByPolice || hideout.IsReported))
            {
                PoliceKnowledge.Remember(c, prop.Pos, c.Tuning.Wanted.CrimeSceneSeconds);
            }
        }

        // Wer gegen ihn kämpft, bricht ab und geht zum Versteck; wer den Bruder angreift, kämpft weiter.
        private static void SendThere(FloorContext c, Npc npc, Player player)
        {
            if (npc.Brain.Mood == NpcMood.Combat && npc.Brain.TargetId == player.Id)
            {
                npc.Brain.LastKnownPos = player.Hideout.AccessPos;
                CombatMoves.LeaveCombat(c, npc);
            }

            SearchMoves.Begin(c, npc, player.Hideout.AccessPos, c.Tuning.Hideout.KnownSeconds);
        }

        private static bool IsSeenByDevice(FloorContext c, Player player)
        {
            bool isSuspect = c.Run.Wanted.Stars > 0 || c.Floor.Alarm.IsActive || DeviceSight.IsTrespassing(c.Floor, player);
            bool isSeen = false;
            foreach (Prop device in c.Floor.PropList)
            {
                float range = device.Def.Camera != null ? device.Def.Camera.RangePx
                    : device.Def.Turret != null ? device.Def.Turret.RangePx : 0f;
                if (!isSuspect || range <= 0f || device.IsDestroyed || device.State.OffLeft > 0f || device.State.AllyLeft > 0f
                    || !DeviceSight.Sees(c, device, player, System.MathF.Min(range, c.Tuning.Hideout.SeenRangePx)))
                {
                    continue;
                }

                isSeen = true;
                if (device.Def.Camera != null)
                {
                    AlarmService.Raise(c, player.Hideout.AccessPos, device.Id, CameraControl.ReasonFor(c, player));
                }
            }

            return isSeen;
        }
    }
}
