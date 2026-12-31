using System;
using System.Collections.Generic;
using NeonFrost.Core.Abilities;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Führt alles, was an der Welt eine Uhr hat: Türen, Geschütze, Kameras und Kettenzünder. Türen gehen vor stehenden
    /// Brüdern und gehenden Figuren von selbst auf; wer schleicht, öffnet sie mit der Aktionstaste und leise.
    /// </summary>
    internal static class DoorSystem
    {
        internal static void Step(FloorContext c)
        {
            List<Door> doors = c.Floor.DoorList;
            for (int i = 0; i < doors.Count; i++)
            {
                StepDoor(c, doors[i]);
            }

            List<Prop> props = c.Floor.PropList;
            for (int i = 0; i < props.Count; i++)
            {
                if (!props[i].IsDestroyed)
                {
                    StepProp(c, props[i]);
                }
            }
        }

        private static void StepDoor(FloorContext c, Door door)
        {
            DoorState state = door.State;
            if (state.IsDestroyed)
            {
                return;
            }

            if (!IsDoorTile(c.Map.At(door.TileX, door.TileY).Id))
            {
                DoorActions.NoteDestroyed(c, door);
                return;
            }

            ForgetReleasedKey(c, state);
            if (!state.IsOpen)
            {
                OpenForVisitors(c, door);
                return;
            }

            state.CloseLeft -= c.Dt;
            if (IsAnyoneNear(c, door))
            {
                state.CloseLeft = MathF.Max(state.CloseLeft, c.Tuning.Doors.MinOpenSeconds);
            }
            else if (state.CloseLeft <= 0f)
            {
                DoorActions.TryClose(c, door, 0, c.Tuning.Doors.CloseNoiseRadiusPx);
            }
        }

        private static bool IsDoorTile(string kind)
        {
            return kind == TileKeys.Door || kind == TileKeys.LockedDoor || kind == TileKeys.OpenDoor;
        }

        private static void ForgetReleasedKey(FloorContext c, DoorState state)
        {
            if (state.HeldBy != 0 && !(c.Floor.FindActor(state.HeldBy) is Player player && player.Input.IsHeld(Buttons.Interact)))
            {
                state.HeldBy = 0;
            }
        }

        private static void OpenForVisitors(FloorContext c, Door door)
        {
            DoorTuning tuning = c.Tuning.Doors;
            Vec2 center = DoorActions.CenterOf(c, door);
            foreach (Player player in c.Floor.PlayerList)
            {
                bool isInMotion = player.Mode == PlayerMode.Rolling || player.Mode == PlayerMode.Dashing
                    || player.Mode == PlayerMode.Ramming;
                if (door.State.IsLocked || !player.IsStanding || DoorActions.IsQuiet(player) && !isInMotion
                    || Vec2.Distance(player.Pos, center) > tuning.AutoOpenDistancePx)
                {
                    continue;
                }

                float noise = isInMotion ? tuning.SlamNoiseRadiusPx : tuning.OpenNoiseRadiusPx;
                DoorActions.Open(c, door, player.Id, tuning.OpenSeconds, noise, isInMotion);
                return;
            }

            foreach (Npc npc in c.Floor.NpcList)
            {
                // Wer nur danebensteht, will nicht hindurch; sonst klappte die Tür neben jedem Posten auf und zu.
                if (npc.IsStanding && npc.Pos != npc.PrevPos && (!door.State.IsLocked || HasKey(tuning, npc))
                    && Vec2.Distance(npc.Pos, center) <= tuning.AutoOpenDistancePx)
                {
                    DoorActions.Open(c, door, npc.Id, tuning.NpcOpenSeconds, 0f, isLoud: false);
                    return;
                }
            }
        }

        private static bool HasKey(DoorTuning tuning, Npc npc)
        {
            return DoorRights.CanUnlock(tuning, npc.Faction);
        }

        private static bool IsAnyoneNear(FloorContext c, Door door)
        {
            Vec2 center = DoorActions.CenterOf(c, door);
            float near = c.Tuning.Doors.KeepOpenDistancePx;
            foreach (Player player in c.Floor.PlayerList)
            {
                if (Vec2.Distance(player.Pos, center) <= near)
                {
                    return true;
                }
            }

            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.IsStanding && npc.Pos != npc.PrevPos && Vec2.Distance(npc.Pos, center) <= near)
                {
                    return true;
                }
            }

            return false;
        }

        private static void StepProp(FloorContext c, Prop prop)
        {
            PropState state = prop.State;
            if (state.FuseLeft > 0f)
            {
                state.FuseLeft -= c.Dt;
                if (state.FuseLeft <= 0f)
                {
                    state.FuseLeft = 0f;
                    PropDamageService.Break(c, prop, state.FuseSourceId, state.FuseSide);
                }

                return;
            }

            if (prop.Def.Turret == null && prop.Def.Camera == null)
            {
                CountDownOff(c, prop);
                return;
            }

            CountDown(c, prop);
            if (prop.Def.Turret != null)
            {
                TurretControl.Step(c, prop);
            }
            else
            {
                CameraControl.Step(c, prop);
            }
        }

        private static void CountDown(FloorContext c, Prop prop)
        {
            PropState state = prop.State;
            state.CooldownLeft = MathF.Max(0f, state.CooldownLeft - c.Dt);
            if (state.AllyLeft > 0f)
            {
                state.AllyLeft = MathF.Max(0f, state.AllyLeft - c.Dt);
                if (state.AllyLeft <= 0f && state.RestSeconds > 0f)
                {
                    Devices.SwitchOff(c, prop, state.RestSeconds, 0);
                    state.RestSeconds = 0f;
                }
            }

            CountDownOff(c, prop);
        }

        /// <summary>Was EMP oder Terminal abgeschaltet haben, geht von selbst wieder an, auch Lampen und Generatoren.</summary>
        private static void CountDownOff(FloorContext c, Prop prop)
        {
            PropState state = prop.State;
            if (state.OffLeft > 0f)
            {
                state.OffLeft = MathF.Max(0f, state.OffLeft - c.Dt);
                if (state.OffLeft <= 0f)
                {
                    c.Emit(new SimEvent(SimEventKind.DeviceChanged, 0, prop.Id, prop.Pos, amount: 0f));
                }
            }
        }
    }
}
