using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Bewertet Verbrechen: Jede Tat an Unschuldigen gibt Hitze, je nach Zeugen mehr oder weniger, und Hitze gibt Sterne.
    /// Notwehr gegen eine Polizei, die schon fahndet, ist keins.
    /// </summary>
    internal static class AlarmCrimes
    {
        public const string Hit = "hit";
        public const string Kill = "kill";
        public const string Theft = "theft";

        public static void NoteHit(FloorContext c, Player player, Npc victim)
        {
            if (FactionRules.IsInnocent(c, victim))
            {
                Report(c, Hit, player.Id, victim.Id, victim.Pos);
            }
        }

        public static void NoteKill(FloorContext c, Player player, Npc victim)
        {
            if (FactionRules.IsInnocent(c, victim))
            {
                Report(c, Kill, player.Id, victim.Id, victim.Pos);
            }
        }

        /// <summary>Verbucht eine Tat. Dieselbe Tat am selben Opfer zählt einmal; stirbt es kurz darauf, zählt nur der Tod.</summary>
        public static void Report(FloorContext c, string kind, int offenderId, int victimId, Vec2 pos)
        {
            WantedTuning tuning = c.Tuning.Wanted;
            PoliceState police = c.Floor.Police;
            WantedState wanted = c.Run.Wanted;
            Npc victim = c.Floor.FindNpc(victimId);
            bool isCounted = victim != null && c.Floor.Time < victim.Brain.CrimeUntil;
            if (isCounted && kind != Kill)
            {
                return;
            }

            // Der Treffer davor ist schon verbucht; der Tod zählt nur noch den Rest.
            float points = HeatOf(tuning, kind, victim) - (isCounted ? HeatOf(tuning, Hit, victim) : 0f);
            int witnesses = CountWitnesses(c, pos, out Npc witness);
            wanted.Heat += MathF.Max(0f, points) * WitnessFactor(tuning, witnesses, victim)
                * CampfireService.CrimeHeatFactor(c);
            wanted.Heat = MathF.Min(wanted.Heat, tuning.StarHeat[tuning.StarHeat.Count - 1] + tuning.HeatAboveTop);
            police.SecondsSinceCrime = 0f;
            if (victim != null)
            {
                victim.Brain.CrimeUntil = c.Floor.Time + tuning.SameVictimSeconds;
            }

            if (witnesses > 0)
            {
                // Zeugen verraten den Tatort, nicht, wo die Brüder inzwischen sind.
                PoliceKnowledge.Remember(c, pos, tuning.CrimeSceneSeconds);
            }

            c.Emit(new SimEvent(SimEventKind.Crime, offenderId, victimId, pos, amount: witnesses,
                amount2: victim != null && victim.Faction == Faction.Law ? 1f : 0f, key: kind));
            if (witness != null)
            {
                c.Emit(new SimEvent(SimEventKind.WitnessReported, witness.Id, offenderId, witness.Pos));
            }

            RaiseStars(c, wanted, tuning);
            if (wanted.Stars > 0)
            {
                wanted.ChaseLeft = MathF.Max(wanted.ChaseLeft, tuning.ChaseSeconds + tuning.ChaseSecondsPerStar * wanted.Stars);
            }
        }

        private static float HeatOf(WantedTuning tuning, string kind, Npc victim)
        {
            bool isPolice = victim != null && victim.Faction == Faction.Law;
            switch (kind)
            {
                case Kill:
                    return tuning.KillHeat + (isPolice ? tuning.PoliceKillExtraHeat : 0f);
                case Theft:
                    return tuning.TheftHeat;
                case Hit:
                    return tuning.HitHeat + (isPolice ? tuning.PoliceHitExtraHeat : 0f);
                default:
                    throw new ArgumentException("Unbekannte Tat: " + kind);
            }
        }

        private static int CountWitnesses(FloorContext c, Vec2 pos, out Npc nearest)
        {
            int count = 0;
            nearest = null;
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (IsWitness(c, npc, pos, c.Tuning.Wanted.WitnessRangePx))
                {
                    count++;
                    bool isNearer = nearest == null || Vec2.DistanceSquared(npc.Pos, pos) < Vec2.DistanceSquared(nearest.Pos, pos);
                    nearest = isNearer ? npc : nearest;
                }
            }

            return count;
        }

        /// <summary>Ohne Zeugen bleibt es ein Gerücht; einen Angriff auf einen Polizisten meldet aber sein Funk.</summary>
        private static float WitnessFactor(WantedTuning tuning, int witnesses, Npc victim)
        {
            if (witnesses == 0 && (victim == null || victim.Faction != Faction.Law))
            {
                return tuning.UnseenFactor;
            }

            return witnesses >= tuning.ManyWitnesses ? tuning.ManyWitnessesFactor : 1f;
        }

        private static bool IsWitness(FloorContext c, Npc npc, Vec2 pos, float range)
        {
            return npc.IsStanding && !npc.IsAlly && !npc.Status.IsDisabled && Vec2.Distance(npc.Pos, pos) <= range
                && (npc.Faction == Faction.Law || c.Blocks.Brain(npc.Kind) is Brain brain && brain.ReportsCrimes)
                && npc.Origin.Role != SpawnRole.Hostage && LineOfSight.IsClear(c.Floor, npc.Pos, pos);
        }

        private static void RaiseStars(FloorContext c, WantedState wanted, WantedTuning tuning)
        {
            int stars = StarsAt(tuning.StarHeat, wanted.Heat);
            if (stars <= wanted.Stars)
            {
                return;
            }

            int before = wanted.Stars;
            wanted.Stars = stars;
            c.Floor.Police.WasWanted = true;
            c.Emit(new SimEvent(SimEventKind.WantedChanged, amount: stars, amount2: before));
            if (before == 0)
            {
                c.Floor.Police.PatrolLeft = c.World.Range(tuning.FirstPatrolMinSeconds, tuning.FirstPatrolMaxSeconds);
                c.Floor.Police.IsPatrolComing = false;
            }
        }

        private static int StarsAt(IReadOnlyList<float> thresholds, float heat)
        {
            int stars = 0;
            while (stars < thresholds.Count && heat >= thresholds[stars])
            {
                stars++;
            }

            return stars;
        }
    }
}
