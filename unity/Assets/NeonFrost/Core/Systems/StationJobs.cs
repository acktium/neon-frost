using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Run;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>Fixerin: vergibt einmal je Ebene einen Nebenauftrag; danach plaudert sie nur noch.</summary>
    internal sealed class StationJobs : StationService
    {
        private const string Job = "gang_hunt";

        public override bool TryOffer(FloorContext c, Player player, Npc npc, Station station, out ServiceOffer offer)
        {
            if (!IsKind(station, StationKind.Fixer) || station.UseCount > 0 || !IsJobUseful(c))
            {
                return Reject(out offer);
            }

            ObjectiveDef job = c.Content.Objectives[Job];
            offer = new ServiceOffer("stations.take_job", count: c.Blocks.Goal(Job).CountOn(c),
                reward: ObjectiveSystem.RewardOf(job, c.Floor.Number));
            return true;
        }

        public override void Perform(FloorContext c, Player player, Npc npc, Station station)
        {
            Say(c, npc, npc.Enemy.Barks);
            station.UseCount++;
            ObjectiveSystem.AddSide(c, c.Content.Objectives[Job]);
        }

        private static bool IsJobUseful(FloorContext c)
        {
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.Faction == Faction.Gang && npc.IsStanding && !npc.IsAlly)
                {
                    return c.Content.Objectives.Contains(Job);
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Bestechung: Eine Konzernwache schließt die Türen in ihrer Nähe auf und sieht weg; ein Polizist beendet eine Fahndung mit
    /// höchstens zwei Sternen, auch mitten im Kampf. Die Wache nimmt nur Geld, solange sie niemand gereizt hat.
    /// </summary>
    internal sealed class StationBribe : StationService
    {
        public override bool TryOffer(FloorContext c, Player player, Npc npc, Station station, out ServiceOffer offer)
        {
            EconomyTuning economy = c.Tuning.Economy;
            if (npc.IsAlly || npc.Brain.IsServed || npc.Enemy == null || npc.Enemy.Body == BodyKind.Robot)
            {
                return Reject(out offer);
            }

            int stars = c.Run.Wanted.Stars;
            if (npc.Faction == Faction.Law && stars > 0 && stars <= economy.BribeMaxStars)
            {
                int price = Prices.OfService(c, economy.BribePrice * stars, economy.BribePricePerFloor);
                offer = new ServiceOffer("stations.bribe_police", price);
                return true;
            }

            if (npc.Faction == Faction.Corp && !npc.Brain.IsProvoked && npc.Brain.Mood != NpcMood.Combat
                && CountLockedDoors(c, npc.Pos) > 0)
            {
                offer = new ServiceOffer("stations.bribe_guard",
                    Prices.OfService(c, economy.GuardBribePrice, economy.GuardBribePricePerFloor),
                    count: CountLockedDoors(c, npc.Pos));
                return true;
            }

            return Reject(out offer);
        }

        public override void Perform(FloorContext c, Player player, Npc npc, Station station)
        {
            npc.Brain.IsServed = true;
            if (npc.Faction == Faction.Law)
            {
                AlarmPolice.EndHunt(c, player.Id, npc.Id);
                return;
            }

            c.Emit(new Api.SimEvent(Api.SimEventKind.Notice, npc.Id, amount: 1f, amount2: CountLockedDoors(c, npc.Pos),
                key: "notices.guard_bribed"));
            foreach (Door door in c.Floor.DoorList)
            {
                if (IsLockedNear(c, door, npc.Pos))
                {
                    door.State.IsLocked = false;
                    c.Emit(new Api.SimEvent(Api.SimEventKind.Unlocked, player.Id, door.Id, CenterOf(c, door), key: "bribe"));
                }
            }
        }

        private static int CountLockedDoors(FloorContext c, Vec2 pos)
        {
            int count = 0;
            foreach (Door door in c.Floor.DoorList)
            {
                count += IsLockedNear(c, door, pos) ? 1 : 0;
            }

            return count;
        }

        private static bool IsLockedNear(FloorContext c, Door door, Vec2 pos)
        {
            return door.State.IsLocked && !door.State.IsDestroyed
                && Vec2.Distance(CenterOf(c, door), pos) <= c.Tuning.Economy.GuardBribeRadiusPx;
        }

        private static Vec2 CenterOf(FloorContext c, Door door)
        {
            return c.Floor.Map.CenterOf(door.TileX, door.TileY);
        }
    }
}
