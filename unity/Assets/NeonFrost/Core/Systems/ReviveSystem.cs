using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Run;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Entscheidet, was geschieht, wenn Brüder am Boden liegen. Es gibt kein Verbluten: Solange einer steht, wartet der andere.
    /// Liegen alle, rettet sie ein Klon-Chip; ohne Chip fallen sie eine Ebene zurück, danach ist der Lauf zu Ende.
    /// </summary>
    internal static class ReviveSystem
    {
        internal static void Step(FloorContext c)
        {
            StationBlessing.Step(c);
            bool isAnyStanding = false;
            foreach (Player player in c.Floor.PlayerList)
            {
                if (player.IsDowned)
                {
                    player.Revive.DownSeconds += c.Dt;
                    ForgetHelper(c, player);
                }

                isAnyStanding |= !player.IsDowned;
            }

            DefeatState defeat = c.Floor.Defeat;
            if (isAnyStanding)
            {
                defeat.AllDownSeconds = 0f;
                return;
            }

            defeat.AllDownSeconds += c.Dt;
            if (defeat.AllDownSeconds > c.Tuning.Revive.ChipDelaySeconds)
            {
                Resolve(c);
            }
        }

        /// <summary>Gibt nach einem besiegten Boss einen verbrauchten Chip zurück, nie über das Maximum.</summary>
        public static void RestoreChip(FloorContext c)
        {
            if (c.Run.Chips < c.Run.MaxChips)
            {
                ChangeChips(c, 1, "boss");
            }
        }

        /// <summary>Ändert den Vorrat und meldet es.</summary>
        /// <param name="reason">used, bought oder boss; danach richtet sich die Meldung.</param>
        public static void ChangeChips(FloorContext c, int change, string reason)
        {
            c.Run.Chips += change;
            c.Emit(new SimEvent(SimEventKind.ChipsChanged, amount: change, amount2: c.Run.Chips, key: reason));
        }

        // Wer losgelassen hat oder weggegangen ist, hilft nicht mehr; InteractionSystem trägt den Helfer jeden Schritt neu ein.
        private static void ForgetHelper(FloorContext c, Player player)
        {
            var helper = c.Floor.FindActor(player.Revive.HelperId) as Player;
            if (helper == null || helper.Interaction.TargetId != player.Id)
            {
                player.Revive.HelperId = 0;
            }
        }

        private static void Resolve(FloorContext c)
        {
            if (c.Run.Chips > 0)
            {
                UseChip(c);
            }
            else if (Setback.IsAllowed(c.Tuning, c.Run))
            {
                FallBack(c);
            }
            else
            {
                c.Floor.Outcome = FloorOutcome.Defeat;
            }
        }

        private static void UseChip(FloorContext c)
        {
            ReviveTuning tuning = c.Tuning.Revive;
            c.Floor.Defeat.AllDownSeconds = 0f;
            c.Floor.Defeat.ChipsUsed++;
            c.Run.Statistics.ChipsUsed++;
            ChangeChips(c, -1, "used");
            foreach (Player player in c.Floor.PlayerList)
            {
                HealService.Revive(c, player, tuning.ChipHealthFraction, tuning.ChipInvulnerableSeconds, 0, "chip");
            }

            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.IsStanding && !npc.IsBoss && !npc.IsAlly && TryFindPushDirection(c, npc, out Vec2 direction))
                {
                    AttackDirector.CancelAll(c, npc.Id);
                    StatusService.Start(c, npc, StatusKind.Stunned, tuning.ChipStunSeconds, 0, SourceSide.World);
                    MotionService.Push(c, npc, direction, tuning.ChipPushPxPerSecond);
                }
            }

            foreach (Projectile projectile in c.Floor.ProjectileList)
            {
                projectile.Removed |= projectile.State.Side == SourceSide.Npc;
            }
        }

        private static bool TryFindPushDirection(FloorContext c, Npc npc, out Vec2 direction)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                Vec2 away = npc.Pos - player.Pos;
                if (away.Length < c.Tuning.Revive.ChipPushRadiusPx)
                {
                    direction = away.LengthSquared > 0f ? away.Normalized : Vec2.Right;
                    return true;
                }
            }

            direction = default;
            return false;
        }

        private static void FallBack(FloorContext c)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                // Ohne Ereignis: Aufgestanden wird erst auf der neuen Ebene.
                float health = MathF.Max(1f, player.MaxHealth * c.Tuning.Revive.SetbackHealthFraction);
                HealService.Initialize(player, health, player.MaxHealth, 0f, player.MaxShield);
            }

            int before = c.Run.Credits;
            c.Run.Credits = Setback.CreditsAfter(c.Tuning, c.Run.Credits);
            c.Emit(new SimEvent(SimEventKind.FellBack, amount: Setback.FloorAfter(c.Run), amount2: before - c.Run.Credits));
            c.Floor.Outcome = FloorOutcome.Setback;
        }
    }
}
