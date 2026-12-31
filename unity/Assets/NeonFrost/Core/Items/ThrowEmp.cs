using System;
using NeonFrost.Core.Abilities;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Items
{
    /// <summary>EMP-Granate: betäubt Roboter, legt Geräte und Lampen lahm und öffnet verriegelte Türen. Menschen spüren nichts.</summary>
    internal sealed class ThrowEmp : ItemUse, IThrownEffect
    {
        private readonly float robotRadiusPx;
        private readonly float deviceRadiusPx;
        private readonly float doorRadiusPx;
        private readonly float robotStunSeconds;
        private readonly float bossStunSeconds;
        private readonly float robotDamage;
        private readonly float deviceOffSeconds;
        private readonly float generatorDamage;
        private readonly float throwSpeedPxPerSecond;
        private readonly float flightSeconds;
        private readonly int bounces;

        public ThrowEmp(FieldReader r)
        {
            robotRadiusPx = r.Float("robotRadiusPx", 10f, 500f, "Radius gegen Roboter");
            deviceRadiusPx = r.Float("deviceRadiusPx", 10f, 500f,
                "Radius gegen Geschütze, Kameras, Generatoren, Laternen und Neonschilder");
            doorRadiusPx = r.Float("doorRadiusPx", 0f, 500f, "Radius, in dem verriegelte Türen aufgehen");
            robotStunSeconds = r.Float("robotStunSeconds", 0f, 60f, "Betäubung von Robotern");
            bossStunSeconds = r.Float("bossStunSeconds", 0f, 5f, "Betäubung von Roboter-Bossen");
            robotDamage = r.Float("robotDamage", 0f, 300f, "Schockschaden an Robotern");
            deviceOffSeconds = r.Float("deviceOffSeconds", 0f, 120f, "so lange bleiben Geräte aus");
            generatorDamage = r.Float("generatorDamage", 0f, 500f, "Schaden an Generatoren");
            throwSpeedPxPerSecond = r.Float("throwSpeedPxPerSecond", 50f, 1000f, "Wurftempo");
            flightSeconds = r.Float("flightSeconds", 0.1f, 5f, "Flugzeit bis zur Zündung");
            bounces = r.Int("bounces", 0, 10, "Abpraller");
        }

        public override string Refusal(FloorState floor, Player player)
        {
            return null;
        }

        public override void Execute(FloorContext c, Player player)
        {
            ItemThrow.Execute(c, player, this, throwSpeedPxPerSecond, flightSeconds, bounces, c.Tuning.Feedback.ThrowElectricColor);
        }

        public void Land(FloorContext c, Player thrower, Vec2 pos)
        {
            c.Emit(new SimEvent(SimEventKind.Sound, thrower.Id, pos: pos, amount: 1f, key: "emp"));
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.Body == BodyKind.Robot && npc.IsStanding && !npc.IsAlly
                    && Vec2.Distance(npc.Pos, pos) - npc.Radius <= robotRadiusPx)
                {
                    ShockRobot(c, thrower, npc, pos);
                }
            }

            foreach (Prop prop in c.Floor.PropList)
            {
                if (!prop.IsDestroyed && Vec2.Distance(prop.Body.ClosestPoint(pos), pos) <= deviceRadiusPx)
                {
                    HitDevice(c, thrower, prop);
                }
            }

            foreach (Door door in c.Floor.DoorList)
            {
                if (door.State.IsLocked && !door.State.IsDestroyed
                    && Vec2.Distance(c.Map.CenterOf(door.TileX, door.TileY), pos) <= doorRadiusPx)
                {
                    Devices.Unlock(c, door, thrower.Id);
                }
            }
        }

        private void ShockRobot(FloorContext c, Player thrower, Npc npc, Vec2 pos)
        {
            StatusService.Start(c, npc, StatusKind.Stunned, npc.IsBoss ? bossStunSeconds : robotStunSeconds, thrower.Id,
                SourceSide.Brother);
            Vec2 offset = npc.Pos - pos;
            AbilityHit.Apply(c, npc, new HitRequest
            {
                SourceId = thrower.Id,
                Side = SourceSide.Brother,
                Damage = robotDamage,
                Type = DamageType.Shock,
                Pos = npc.Pos,
                Direction = offset.LengthSquared > 0f ? offset.Normalized : Vec2.Zero
            });
        }

        private void HitDevice(FloorContext c, Player thrower, Prop prop)
        {
            bool isHostileTurret = prop.Def.Turret != null && prop.State.AllyLeft <= 0f;
            if (isHostileTurret || prop.Def.Camera != null || Devices.IsGenerator(prop))
            {
                Devices.SwitchOff(c, prop, deviceOffSeconds, thrower.Id);
            }

            if (Devices.IsLamp(prop))
            {
                Devices.Darken(prop, deviceOffSeconds);
            }

            if (Devices.IsGenerator(prop))
            {
                PropDamageService.Damage(c, prop, generatorDamage, thrower.Id, SourceSide.Brother);
            }
        }
    }
}
