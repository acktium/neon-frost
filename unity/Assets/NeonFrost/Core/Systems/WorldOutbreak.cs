using System;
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
    /// Regeln des Klon-Ausbruchs. Ein Tank bricht nur, wenn ihn jemand zerstört; dann steigt nach einer Ansage ein Klon aus und
    /// geht auf jeden los. Der erste Bruch reißt einen Nachbartank mit, und wer neben einem Klon stirbt, steht als Klon auf.
    /// </summary>
    internal static class WorldOutbreak
    {
        private const string BrokenNotice = "outbreak.tank_broken";
        private const string InfectedLine = "outbreak.infected";
        private const string Siren = "alarm";

        public static void Step(FloorContext c)
        {
            OutbreakState outbreak = c.Floor.Outbreak;
            if (!outbreak.IsStarted)
            {
                CollectTanks(c, outbreak);
            }

            for (int i = outbreak.TankList.Count - 1; i >= 0; i--)
            {
                Prop tank = c.Floor.FindProp(outbreak.TankList[i]);
                if (tank.IsDestroyed)
                {
                    outbreak.TankList.RemoveAt(i);
                    Release(c, outbreak, tank);
                }
            }

            if (!outbreak.IsActive)
            {
                return;
            }

            StepCracking(c, outbreak);
            StepHatching(c, outbreak);
            Infect(c, outbreak);
            Moan(c, outbreak);
            outbreak.WarningLeft = MathF.Max(0f, outbreak.WarningLeft - c.Dt);
            outbreak.IsActive = outbreak.WarningLeft > 0f || outbreak.CrackingId != 0 || CountClones(c, outbreak) > 0;
        }

        private static void CollectTanks(FloorContext c, OutbreakState outbreak)
        {
            outbreak.IsStarted = true;
            foreach (Prop prop in c.Floor.PropList)
            {
                if (prop.Def.Id == c.Tuning.Outbreak.Tank)
                {
                    outbreak.TankList.Add(prop.Id);
                }
            }
        }

        private static void Release(FloorContext c, OutbreakState outbreak, Prop tank)
        {
            OutbreakTuning tuning = c.Tuning.Outbreak;
            if (CountClones(c, outbreak) < tuning.MaxClones)
            {
                Vec2 wish = tank.Pos + new Vec2(0f, tuning.HatchBelowPx);
                Vec2 spot = FreeSpot.Near(c.Floor, wish, c.Content.Enemies[tuning.Clone].RadiusPx);
                outbreak.HatchingList.Add(new HatchingClone(spot, tuning.HatchSeconds));
            }

            if (outbreak.IsActive)
            {
                return;
            }

            outbreak.IsActive = true;
            outbreak.Center = tank.Pos;
            outbreak.WarningLeft = tuning.WarningSeconds;
            outbreak.MoanLeft = tuning.MoanSeconds;
            c.Notice(BrokenNotice, importance: 2);
            c.Emit(new SimEvent(SimEventKind.Sound, tank.Id, pos: tank.Pos, amount: tuning.CrackLoudness, key: Siren));
            c.Emit(new SimEvent(SimEventKind.Shake, tank.Id, pos: tank.Pos, amount: tuning.CrackShake));
            CrackNeighbour(c, outbreak, tank.Pos);
        }

        // Die Druckwelle reißt nur den nächsten Tank an, und der bricht erst später.
        private static void CrackNeighbour(FloorContext c, OutbreakState outbreak, Vec2 pos)
        {
            float nearest = c.Tuning.Outbreak.ChainRadiusPx;
            foreach (int id in outbreak.TankList)
            {
                Prop tank = c.Floor.FindProp(id);
                float distance = Vec2.Distance(tank.Pos, pos);
                if (!tank.IsDestroyed && distance < nearest)
                {
                    nearest = distance;
                    outbreak.CrackingId = id;
                    outbreak.CrackingLeft = c.Tuning.Outbreak.ChainSeconds;
                }
            }
        }

        private static void StepCracking(FloorContext c, OutbreakState outbreak)
        {
            if (outbreak.CrackingId == 0)
            {
                return;
            }

            outbreak.CrackingLeft -= c.Dt;
            if (outbreak.CrackingLeft <= 0f)
            {
                PropDamageService.Break(c, c.Floor.FindProp(outbreak.CrackingId), 0, SourceSide.World);
                outbreak.CrackingId = 0;
                outbreak.CrackingLeft = 0f;
            }
        }

        private static void StepHatching(FloorContext c, OutbreakState outbreak)
        {
            for (int i = outbreak.HatchingList.Count - 1; i >= 0; i--)
            {
                HatchingClone clone = outbreak.HatchingList[i];
                clone.Left -= c.Dt;
                if (clone.Left <= 0f)
                {
                    outbreak.HatchingList.RemoveAt(i);
                    Barks.TrySay(c, Rise(c, clone.Pos, c.Tuning.Outbreak.HatchStunSeconds));
                }
            }
        }

        private static Npc Rise(FloorContext c, Vec2 pos, float stunSeconds)
        {
            Npc clone = Spawner.Spawn(c, c.Tuning.Outbreak.Clone, new NpcOrigin(pos, behavior: SpawnBehavior.Wander));
            StatusService.Start(c, clone, StatusKind.Stunned, stunSeconds, 0, SourceSide.World);
            return clone;
        }

        // Die Toten dieses Schritts stehen bis zum Aufräumen noch in der Liste, jeder genau einmal.
        private static void Infect(FloorContext c, OutbreakState outbreak)
        {
            OutbreakTuning tuning = c.Tuning.Outbreak;
            foreach (Npc dead in c.Floor.NpcList)
            {
                if (dead.IsStanding || dead.Health > 0f || dead.IsBoss || dead.Body != BodyKind.Flesh || dead.Kind == tuning.Clone
                    || outbreak.Infections >= tuning.MaxInfections || CountClones(c, outbreak) >= tuning.MaxClones
                    || !IsCloneNear(c, dead.Pos))
                {
                    continue;
                }

                outbreak.Infections++;
                Barks.TrySay(c, Rise(c, dead.Pos, tuning.InfectionStunSeconds), InfectedLine);
            }
        }

        private static bool IsCloneNear(FloorContext c, Vec2 pos)
        {
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.IsStanding && npc.Kind == c.Tuning.Outbreak.Clone
                    && Vec2.Distance(npc.Pos, pos) < c.Tuning.Outbreak.InfectionRadiusPx)
                {
                    return true;
                }
            }

            return false;
        }

        private static void Moan(FloorContext c, OutbreakState outbreak)
        {
            outbreak.MoanLeft -= c.Dt;
            if (outbreak.MoanLeft > 0f)
            {
                return;
            }

            outbreak.MoanLeft = c.Tuning.Outbreak.MoanSeconds;
            Npc speaker = null;
            int found = 0;
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.IsStanding && npc.Kind == c.Tuning.Outbreak.Clone && Activity.IsNearBrothers(c, npc.Pos))
                {
                    found++;
                    speaker = c.World.RangeInt(0, found) == 0 ? npc : speaker;
                }
            }

            if (speaker != null)
            {
                Barks.TrySay(c, speaker);
            }
        }

        private static int CountClones(FloorContext c, OutbreakState outbreak)
        {
            int count = outbreak.HatchingList.Count;
            foreach (Npc npc in c.Floor.NpcList)
            {
                count += npc.IsStanding && npc.Kind == c.Tuning.Outbreak.Clone ? 1 : 0;
            }

            foreach (Npc npc in c.Floor.NewNpcs)
            {
                count += npc.Kind == c.Tuning.Outbreak.Clone ? 1 : 0;
            }

            return count;
        }
    }
}
