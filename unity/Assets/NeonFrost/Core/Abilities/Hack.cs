using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Abilities
{
    /// <summary>
    /// Fernhack: genau das eine markierte Ziel in Blickrichtung, bezahlt mit Speicher. Ohne Ziel oder ohne genug Speicher
    /// geschieht nichts und es läuft keine Abklingzeit.
    /// </summary>
    internal sealed class Hack : Ability
    {
        private readonly HackReach reach;
        private readonly float memoryMax;
        private readonly float memoryPerSecond;
        private readonly float costPerson;
        private readonly float costRobot;
        private readonly float costTurret;
        private readonly float costDoor;
        private readonly float costSafe;
        private readonly float costMainframe;
        private readonly float takeoverSeconds;
        private readonly float takeoverStunSeconds;
        private readonly float personStunSeconds;
        private readonly float personDamage;
        private readonly float cameraOffSeconds;

        public Hack(FieldReader r)
        {
            reach = new HackReach(r.Float("rangePx", 50f, 1000f, "Reichweite mit Sichtlinie"),
                r.Float("coneRadians", 0.05f, 3.14f, "halber Öffnungswinkel, in dem ein Ziel zählt"),
                r.Float("closeRangePx", 0f, 500f, "näher muss man nicht genau hinsehen"));
            memoryMax = r.Float("memoryMax", 1f, 50f, "Speicher für Hacks (RAM)");
            memoryPerSecond = r.Float("memoryPerSecond", 0f, 10f, "Speicher, der je Sekunde nachlädt");
            costPerson = r.Float("memoryCostPerson", 0f, 50f, "Speicherkosten für Menschen");
            costRobot = r.Float("memoryCostRobot", 0f, 50f, "Speicherkosten für Roboter");
            costTurret = r.Float("memoryCostTurret", 0f, 50f, "Speicherkosten für Geschütze");
            costDoor = r.Float("memoryCostDoor", 0f, 50f, "Speicherkosten für Türen und Kameras");
            costSafe = r.Float("memoryCostSafe", 0f, 50f, "Speicherkosten für Safe und Terminal");
            costMainframe = r.Float("memoryCostMainframe", 0f, 50f, "Speicherkosten für den Mainframe");
            takeoverSeconds = r.Float("takeoverSeconds", 1f, 120f,
                "so lange kämpfen übernommene Roboter und Geschütze für die Brüder");
            takeoverStunSeconds = r.Float("takeoverStunSeconds", 0f, 5f, "so lange steht ein übernommener Roboter erst still");
            personStunSeconds = r.Float("personStunSeconds", 0f, 10f, "Betäubung von Menschen");
            personDamage = r.Float("personDamage", 0f, 200f, "Schockschaden an Menschen");
            cameraOffSeconds = r.Float("cameraOffSeconds", 0f, 120f, "so lange bleibt eine Kamera aus");
        }

        public override string Refusal(FloorState floor, Player player)
        {
            if (!HackTargeting.TryFind(floor, player, reach, out HackTarget target))
            {
                return RefusalKeys.NoHackTarget;
            }

            // Vor dem ersten Schritt der Ebene ist der Speicher noch nicht angelegt; er beginnt voll.
            float memory = player.Ability.MemoryMax > 0f ? player.Ability.Memory : memoryMax;
            return CostOf(target.Kind) > memory ? RefusalKeys.NotEnoughMemory : null;
        }

        public override void Execute(FloorContext c, Player player)
        {
            if (!HackTargeting.TryFind(c.Floor, player, reach, out HackTarget target))
            {
                return;
            }

            player.Ability.Memory = MathF.Max(0f, player.Ability.Memory - CostOf(target.Kind));
            Vec2 way = target.Pos - player.Pos;
            c.Emit(new SimEvent(SimEventKind.AbilityUsed, player.Id, target.Id, player.Pos, way.Normalized, way.Length,
                key: player.Class.Id));
            switch (target.Kind)
            {
                case HackTargetKind.Person:
                    ShockPerson(c, player, c.Floor.FindNpc(target.Id));
                    break;
                case HackTargetKind.Robot:
                    TakeOver(c, player, c.Floor.FindNpc(target.Id));
                    break;
                case HackTargetKind.Door:
                    Devices.Unlock(c, FindDoor(c.Floor, target.Id), player.Id);
                    break;
                case HackTargetKind.Turret:
                    Devices.TakeOver(c, c.Floor.FindProp(target.Id), takeoverSeconds, player.Id);
                    break;
                case HackTargetKind.Camera:
                    Devices.SwitchOff(c, c.Floor.FindProp(target.Id), cameraOffSeconds, player.Id);
                    break;
                default:
                    Devices.Empty(c, c.Floor.FindProp(target.Id), player);
                    break;
            }
        }

        public override void Step(FloorContext c, Player player)
        {
            AbilityState state = player.Ability;
            if (state.MemoryMax != memoryMax)
            {
                state.MemoryMax = memoryMax;
                state.Memory = memoryMax;
            }

            state.Memory = MathF.Min(memoryMax, state.Memory + memoryPerSecond * c.Dt);
            bool isFound = HackTargeting.TryFind(c.Floor, player, reach, out HackTarget target);
            state.HackKind = target.Kind;
            state.HackTargetId = target.Id;
            state.HackPos = target.Pos;
            state.HackCost = isFound ? CostOf(target.Kind) : 0f;
        }

        private float CostOf(HackTargetKind kind)
        {
            switch (kind)
            {
                case HackTargetKind.Person:
                    return costPerson;
                case HackTargetKind.Robot:
                    return costRobot;
                case HackTargetKind.Turret:
                    return costTurret;
                case HackTargetKind.Door:
                case HackTargetKind.Camera:
                    return costDoor;
                case HackTargetKind.Mainframe:
                    return costMainframe;
                default:
                    return costSafe;
            }
        }

        private void ShockPerson(FloorContext c, Player player, Npc npc)
        {
            StatusService.Start(c, npc, StatusKind.Stunned, personStunSeconds, player.Id, SourceSide.Brother);
            AbilityHit.Apply(c, npc, new HitRequest
            {
                SourceId = player.Id,
                Side = SourceSide.Brother,
                Damage = personDamage,
                Type = DamageType.Shock,
                Pos = npc.Pos,
                Direction = (npc.Pos - player.Pos).Normalized
            });
        }

        private void TakeOver(FloorContext c, Player player, Npc npc)
        {
            AttackDirector.CancelAll(c, npc.Id);
            npc.AllyLeft = takeoverSeconds;
            npc.AllyOf = player.Brother;
            NpcBrainState brain = npc.Brain;
            brain.Mood = NpcMood.Calm;
            brain.TargetId = 0;
            brain.Suspicion = 0f;
            brain.SuspectId = 0;
            brain.CallLeft = 0f;
            brain.IsProvoked = false;
            brain.IsAlerted = false;
            brain.BurnsOut = true;
            StatusService.Start(c, npc, StatusKind.Stunned, takeoverStunSeconds, player.Id, SourceSide.Brother);
            c.Emit(new SimEvent(SimEventKind.AllyChanged, player.Id, npc.Id, npc.Pos, amount: takeoverSeconds));
        }

        private static Door FindDoor(FloorState floor, int id)
        {
            foreach (Door door in floor.DoorList)
            {
                if (door.Id == id)
                {
                    return door;
                }
            }

            throw new InvalidOperationException("Tür " + id + " gibt es nicht.");
        }
    }
}
