using System;
using NeonFrost.Core.Abilities;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Schaltet Laternen und Neonreklamen aus und wieder ein und rechnet aus, wie dunkel es um jeden Bruder ist. Dunkelheit
    /// hilft nur, wo wirklich eine Lampe fehlt: So bleibt die Sicht auf unberührten Karten, wie sie abgestimmt ist.
    /// </summary>
    internal static class LampService
    {
        private const string SwitchSound = "door_open";
        // Pegel des leisen Schalterklicks. Reiner Klang ohne Wirkung auf das Gehör der Gegner.
        private const float SwitchVolume = 0.2f;

        // Auch dicht an der Lampe bleibt ein Rest Schatten; ohne das zählte keine zweite mehr.
        private const float BrightestLamp = 0.95f;

        /// <summary>Leuchtet sie gerade? Durch EMP oder Hack ist sie nur eine Weile aus.</summary>
        public static bool IsShining(Prop lamp)
        {
            return !lamp.IsDestroyed && lamp.State.IsLit && lamp.State.OffLeft <= 0f;
        }

        public static void Toggle(FloorContext c, Player player, Prop lamp)
        {
            WeaponUse.BreakCloak(c, player);
            lamp.State.IsLit = !lamp.State.IsLit;
            LampTraces.Begin(c, lamp, isDark: !lamp.State.IsLit);
            NoiseService.Make(c, lamp.Pos, c.Tuning.Lamps.SwitchNoiseRadiusPx, player.Id, isLoud: false);
            Click(c, lamp, player.Id);
        }

        /// <summary>Eine Lampe zerspringt: Das hört man, und die dunkle Stelle fällt auf. Vor dem Löschen aufrufen.</summary>
        public static void OnBroken(FloorContext c, Prop lamp, int sourceId)
        {
            if (Devices.IsLamp(lamp))
            {
                NoiseService.Make(c, lamp.Pos, c.Tuning.Lamps.BreakNoiseRadiusPx, sourceId);
                LampTraces.Begin(c, lamp, isDark: IsShining(lamp));
            }
        }

        public static void Click(FloorContext c, Prop lamp, int sourceId)
        {
            c.Emit(new SimEvent(SimEventKind.Sound, sourceId, pos: lamp.Pos, amount: SwitchVolume, key: SwitchSound));
        }

        /// <summary>Ordnet jedem Licht der Karte sein Ding zu; einmal beim Bau der Ebene.</summary>
        public static void FindOwners(FloorState floor)
        {
            foreach (LevelLight light in floor.Level.Lights)
            {
                floor.LightOwners.Add(floor.FindProp(light.Prop));
            }
        }

        public static void Step(FloorContext c)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                player.Motion.Darkness = DarknessAt(c, player.Pos);
            }
        }

        /// <summary>Faktor auf die Sichtweite gegen diesen Bruder.</summary>
        public static float SightFactor(FloorContext c, Player player)
        {
            return MathUtil.Lerp(1f, c.Tuning.Lamps.DarkSightFactor, player.Motion.Darkness);
        }

        /// <summary>Faktor auf die Zeit, bis dieser Bruder erkannt ist.</summary>
        public static float DetectFactor(FloorContext c, Player player)
        {
            return MathUtil.Lerp(1f, c.Tuning.Lamps.DarkDetectFactor, player.Motion.Darkness);
        }

        /// <summary>0: hell genug oder nie eine Lampe gelöscht; 1: ganz dunkel.</summary>
        private static float DarknessAt(FloorContext c, Vec2 pos)
        {
            LampTuning tuning = c.Tuning.Lamps;
            bool isLampMissing = false;
            float shadow = 1f - tuning.AmbientLight;
            for (int i = 0; i < c.Floor.LightOwners.Count; i++)
            {
                LevelLight light = c.Floor.Level.Lights[i];
                float distance = Vec2.Distance(light.Position, pos);
                if (distance >= light.RadiusPx)
                {
                    continue;
                }

                Prop owner = c.Floor.LightOwners[i];
                if (owner != null && !IsShining(owner))
                {
                    isLampMissing |= Devices.IsLamp(owner);
                    continue;
                }

                shadow *= 1f - ShareOf(light.Intensity, distance, light.RadiusPx);
            }

            if (!isLampMissing)
            {
                return 0f;
            }

            foreach (Zone zone in c.Floor.ZoneList)
            {
                if (zone.Effect == ZoneEffect.Fire && !zone.Removed)
                {
                    shadow *= 1f - ShareOf(tuning.FireLight, Vec2.Distance(zone.Pos, pos), zone.Radius + tuning.FireLightPx);
                }
            }

            float light01 = 1f - shadow;
            return MathUtil.Clamp01((tuning.NeutralLight - light01) / (tuning.NeutralLight - tuning.DarkLight));
        }

        private static float ShareOf(float intensity, float distance, float radius)
        {
            return MathUtil.Clamp(intensity * (1f - distance / radius), 0f, BrightestLamp);
        }
    }
}
