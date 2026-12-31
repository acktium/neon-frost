using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Sammelt den Lärm der Brüder im Sperrbereich und ruft einmal je Ebene eine kleine, angekündigte Verstärkung. Sie sucht
    /// am gemeldeten Ort, nicht dort, wo die Brüder gerade sind.
    /// </summary>
    internal static class AlarmReinforcement
    {
        private const string BlockedNotice = "notices.reinforcement_blocked";
        private const string Guard = "guard";
        private const string Heavy = "heavy";

        /// <summary>Zählt die Geräusche dieses Schritts, bevor PerceptionSystem die Liste leert.</summary>
        public static void CollectNoise(FloorContext c)
        {
            AlarmState alarm = c.Floor.Alarm;
            AlarmTuning tuning = c.Tuning.Alarm;
            alarm.Noise = MathF.Max(0f, alarm.Noise - tuning.ReinforcementNoiseDecayPerSecond * c.Dt);
            foreach (Noise noise in c.Floor.NoiseList)
            {
                float weight = WeightOf(c, noise);
                if (weight <= 0f || c.Floor.RoomAt(noise.Pos)?.IsRestricted != true)
                {
                    continue;
                }

                alarm.Noise += weight;
                if (alarm.Noise >= tuning.ReinforcementNoise && alarm.Reinforcements == 0 && !HasBoss(c))
                {
                    Call(c, alarm, noise.Pos);
                    return;
                }
            }
        }

        public static void Step(FloorContext c)
        {
            AlarmState alarm = c.Floor.Alarm;
            if (alarm.ReinforcementLeft <= 0f)
            {
                return;
            }

            if (!alarm.IsActive && c.Run.Wanted.Stars == 0)
            {
                // Vor der Ankunft wurde es wieder ruhig: Niemand kommt, der Lärm zählt neu.
                ReportStage(c, "cancelled", alarm.ReinforcementPos, 0f);
                Forget(alarm);
                return;
            }

            float before = alarm.ReinforcementLeft;
            alarm.ReinforcementLeft -= c.Dt;
            float reminder = c.Tuning.Alarm.ReinforcementReminderSeconds;
            if (before > reminder && alarm.ReinforcementLeft <= reminder)
            {
                ReportStage(c, "soon", alarm.ReinforcementPos, reminder);
            }

            if (alarm.ReinforcementLeft > 0f)
            {
                return;
            }

            alarm.ReinforcementLeft = 0f;
            if (TryArrive(c, alarm))
            {
                return;
            }

            // Kein Eingang außer Sicht: Sie sucht noch ein paarmal, statt vor den Augen der Brüder zu erscheinen.
            alarm.ReinforcementTries++;
            if (alarm.ReinforcementTries <= c.Tuning.Alarm.ReinforcementRetryMax)
            {
                if (alarm.ReinforcementTries == 1)
                {
                    // Einmal sagen genügt; sonst stünde die Uhr auf 0 und nichts geschähe.
                    ReportStage(c, "searching", alarm.ReinforcementPos, 0f);
                }

                alarm.ReinforcementLeft = c.Tuning.Alarm.ReinforcementRetrySeconds;
                return;
            }

            Forget(alarm);
            c.Notice(BlockedNotice);
        }

        private static void Forget(AlarmState alarm)
        {
            alarm.ReinforcementLeft = 0f;
            alarm.ReinforcementTries = 0;
            alarm.Reinforcements = 0;
            alarm.Noise = 0f;
        }

        private static int CountOf(FloorContext c)
        {
            AlarmTuning tuning = c.Tuning.Alarm;
            return tuning.ReinforcementCount + (c.Floor.Number >= tuning.ReinforcementLateFloor ? 1 : 0);
        }

        /// <summary>Was ein Geräusch zählt: jede Explosion viel, laute Schüsse der Brüder wenig, alles andere nichts.</summary>
        private static float WeightOf(FloorContext c, Noise noise)
        {
            AlarmTuning tuning = c.Tuning.Alarm;
            if (noise.Cause == NoiseCause.Explosion)
            {
                return tuning.ReinforcementExplosionNoise;
            }

            if (noise.Cause != NoiseCause.Shot || noise.RadiusPx < tuning.ReinforcementMinNoiseRadiusPx
                || !(c.Floor.FindActor(noise.SourceId) is Player player) || player.Weapons.Active == null)
            {
                return 0f;
            }

            float rate = MathF.Max(c.Tuning.Alarm.LoudShotMinPerSecond, player.Weapons.Active.Def.AttacksPerSecond);
            return MathF.Min(1f, tuning.ReinforcementNoisePerShot / rate);
        }

        private static bool HasBoss(FloorContext c)
        {
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.IsBoss)
                {
                    return true;
                }
            }

            return false;
        }

        private static void Call(FloorContext c, AlarmState alarm, Vec2 pos)
        {
            AlarmService.Raise(c, pos, 0, AlarmReasons.Noise);
            alarm.Reinforcements = 1;
            alarm.ReinforcementTries = 0;
            alarm.ReinforcementPos = pos;
            alarm.ReinforcementLeft = c.Tuning.Alarm.ReinforcementEtaSeconds;
            c.Emit(new SimEvent(SimEventKind.Reinforcement, pos: pos, amount: CountOf(c), amount2: alarm.ReinforcementLeft));
        }

        private static void ReportStage(FloorContext c, string stage, Vec2 pos, float seconds)
        {
            c.Emit(new SimEvent(SimEventKind.ReinforcementStage, pos: pos, amount: CountOf(c), amount2: seconds, key: stage));
        }

        private static bool TryArrive(FloorContext c, AlarmState alarm)
        {
            AlarmTuning tuning = c.Tuning.Alarm;
            Vec2 goal = alarm.ReinforcementPos;
            float clear = tuning.ReinforcementMinDistancePx;
            bool hasKeys = DoorRights.CanUnlock(c.Tuning.Doors, c.Content.Enemies[Guard].Faction);
            if (!SpawnSpots.TryFindDoor(c, goal, tuning.ReinforcementEntryMinPx, tuning.ReinforcementEntryMaxPx, clear, hasKeys,
                    out Vec2 spot)
                && !SpawnSpots.TryFind(c, goal, tuning.ReinforcementOpenMinPx, tuning.ReinforcementOpenMaxPx, clear, out spot,
                    canOpenLocked: hasKeys))
            {
                return false;
            }

            for (int i = 0; i < CountOf(c); i++)
            {
                bool isHeavy = i % tuning.ReinforcementHeavyEvery == tuning.ReinforcementHeavyEvery - 1
                    && c.Floor.Number >= tuning.ReinforcementHeavyFloor;
                string kind = isHeavy ? Heavy : Guard;
                Npc npc = Spawner.Spawn(c, kind, new NpcOrigin(SpawnSpots.Beside(c, spot, i)));
                npc.Brain.IsAlerted = true;
                npc.Brain.IsProvoked = true;
                SearchMoves.Begin(c, npc, goal, tuning.ReinforcementSearchSeconds);
            }

            ReportStage(c, "arrived", spot, 0f);
            return true;
        }
    }
}
