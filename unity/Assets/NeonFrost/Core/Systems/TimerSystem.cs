using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Beginnt den Schritt: merkt sich alle Orte und lässt alle Uhren laufen (Zustände, Schutz, Puffer, Feuerpausen,
    /// Nachladen, Brand, Dauerwirkungen). Uhren von Fähigkeit und Items führt AbilitySystem.
    /// </summary>
    internal static class TimerSystem
    {
        internal static void Step(FloorContext c)
        {
            c.Floor.Time += c.Dt;
            c.Run.Statistics.PlaySeconds += c.Dt;
            foreach (Pickup pickup in c.Floor.PickupList)
            {
                pickup.PrevPos = pickup.Pos;
                pickup.AgeSeconds += c.Dt;
            }

            foreach (Player player in c.Floor.PlayerList)
            {
                StepActor(c, player);
                StepPlayer(c, player);
            }

            foreach (Npc npc in c.Floor.NpcList)
            {
                StepActor(c, npc);
            }
        }

        private static void StepActor(FloorContext c, Actor actor)
        {
            MotionService.RememberPos(actor);
            actor.InvulnerableLeft = Down(c, actor.InvulnerableLeft);
            actor.SecondsSinceHurt += c.Dt;
            actor.SecondsSinceStruck += c.Dt;
            actor.Status.ChillStack = Down(c, actor.Status.ChillStack);
            StepBurn(c, actor);
            StatusService.Step(c, actor);
            PassiveService.Step(c, actor);
        }

        private static void StepBurn(FloorContext c, Actor actor)
        {
            if (!actor.Status.Has(StatusKind.Burning))
            {
                // Weiterzählen statt auf 0 setzen: Sonst brächte jedes neue Anzünden sofort einen Takt Schaden.
                actor.Status.BurnTickLeft = Down(c, actor.Status.BurnTickLeft);
                return;
            }

            CombatTuning combat = c.Tuning.Combat;
            actor.Status.BurnTickLeft -= c.Dt;
            if (actor.Status.BurnTickLeft > 0f)
            {
                return;
            }

            actor.Status.BurnTickLeft += combat.BurnTickSeconds;
            DamageService.Apply(c, actor, new HitRequest
            {
                SourceId = actor.Status.BurnSourceId,
                Side = actor.Status.BurnSourceSide,
                Damage = combat.BurnTickDamage,
                Type = DamageType.Fire,
                Flags = HitFlags.OverTime,
                Pos = actor.Pos
            });
        }

        private static void StepPlayer(FloorContext c, Player player)
        {
            PlayerInputState input = player.Input;
            input.FireBuffer = Down(c, input.FireBuffer);
            input.MeleeBuffer = Down(c, input.MeleeBuffer);
            input.RollBuffer = Down(c, input.RollBuffer);
            input.AbilityBuffer = Down(c, input.AbilityBuffer);
            input.ItemBuffer = Down(c, input.ItemBuffer);
            input.SwitchBuffer = Down(c, input.SwitchBuffer);
            input.InteractBuffer = Down(c, input.InteractBuffer);
            player.Motion.RollCooldown = Down(c, player.Motion.RollCooldown);
            player.Motion.LeapWindow = Down(c, player.Motion.LeapWindow);
            player.Motion.DistractCooldown = Down(c, player.Motion.DistractCooldown);
            player.Motion.CoverRevealLeft = Down(c, player.Motion.CoverRevealLeft);
            player.ModeSeconds += c.Dt;

            // Feuerpausen dürfen unter 0 fallen; WeaponSystem verrechnet oder verwirft den Rest noch im selben Schritt.
            WeaponState weapons = player.Weapons;
            weapons.FireCooldown -= c.Dt;
            weapons.MeleeCooldown -= c.Dt;
            weapons.SecondsSinceShot += c.Dt;
            weapons.SwingLeft = Down(c, weapons.SwingLeft);
            weapons.JamLeft = Down(c, weapons.JamLeft);
            weapons.HeatLock = Down(c, weapons.HeatLock);
            weapons.EmptyClickLeft = Down(c, weapons.EmptyClickLeft);
            weapons.KillHealLeft = Down(c, weapons.KillHealLeft);
            if (weapons.Active != null && weapons.Active.IsReloading)
            {
                weapons.Active.ReloadLeft -= c.Dt;
            }
        }

        private static float Down(FloorContext c, float left)
        {
            return MathF.Max(0f, left - c.Dt);
        }
    }
}
