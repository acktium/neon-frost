using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Abilities
{
    /// <summary>
    /// Wirkt die vier Hacks an Figuren. Bosse betäubt StatusService nur kurz und selten; sie vergessen auch niemanden.
    /// </summary>
    internal sealed class HackFigures
    {
        private readonly float allySeconds;
        private readonly float allyStunSeconds;
        private readonly float jamStunSeconds;
        private readonly float jamPauseSeconds;
        private readonly float jamSearchSeconds;
        private readonly float shortStunSeconds;
        private readonly float shortDamage;
        private readonly float burnSeconds;
        private readonly float heatDamage;
        private readonly float heatStunSeconds;
        private readonly float resetStunSeconds;
        private readonly float resetSearchSeconds;

        public HackFigures(FieldReader r)
        {
            allySeconds = r.Float("allySeconds", 1f, 120f, "Übernahme: so lange kämpft ein Roboter für die Brüder, dann brennt er durch");
            allyStunSeconds = r.Float("allyStunSeconds", 0f, 5f, "Übernahme: so lange steht ein Roboter erst still");
            jamStunSeconds = r.Float("jamStunSeconds", 0f, 10f, "Übernahme an allen anderen: Betäubung");
            jamPauseSeconds = r.Float("jamPauseSeconds", 0f, 30f, "Übernahme an allen anderen: so lange greifen sie im Kampf nicht an");
            jamSearchSeconds = r.Float("jamSearchSeconds", 0f, 60f, "Übernahme an allen anderen: so lange suchen sie danach");
            shortStunSeconds = r.Float("shortStunSeconds", 0f, 10f, "Kurzschluss: Betäubung");
            shortDamage = r.Float("shortDamage", 0f, 200f, "Kurzschluss: Schockschaden");
            burnSeconds = r.Float("burnSeconds", 0f, 20f, "Überhitzung: Brand");
            heatDamage = r.Float("heatDamage", 0f, 200f, "Überhitzung: Feuerschaden sofort");
            heatStunSeconds = r.Float("heatStunSeconds", 0f, 10f, "Überhitzung: Betäubung");
            resetStunSeconds = r.Float("resetStunSeconds", 0f, 20f, "Systemreset: Betäubung");
            resetSearchSeconds = r.Float("resetSearchSeconds", 0f, 60f, "Systemreset: so lange suchen sie danach");
        }

        /// <summary>Nur betäuben und vergessen lassen: An einem Boss, der gerade gegen Betäubung gefeit ist, geschähe nichts.</summary>
        public static bool IsFutile(Npc npc, HackProgram program)
        {
            return npc.IsBoss && npc.Status.StunImmunityLeft > 0f
                && (program == HackProgram.Takeover || program == HackProgram.Reset);
        }

        public void Apply(FloorContext c, Player player, Npc npc, HackTargetKind kind, HackProgram program)
        {
            bool isHarmless = program == HackProgram.Reset || program == HackProgram.Takeover && kind != HackTargetKind.Robot;
            if (isHarmless && !FactionRules.IsHostileToBrothers(c, npc))
            {
                // Die Hacks mit Schaden reizen über den Treffer; diese blieben bei friedlichen Leuten sonst folgenlos.
                BrainReactions.Provoke(c, npc, player);
            }

            switch (program)
            {
                case HackProgram.Takeover when kind == HackTargetKind.Robot:
                    TakeOver(c, player, npc);
                    break;
                case HackProgram.Takeover:
                    Stun(c, player, npc, jamStunSeconds);
                    npc.Brain.AttackPauseLeft = MathF.Max(npc.Brain.AttackPauseLeft, npc.IsBoss ? 0f : jamPauseSeconds);
                    Forget(c, npc, jamSearchSeconds);
                    break;
                case HackProgram.Short:
                    Stun(c, player, npc, shortStunSeconds);
                    Hurt(c, player, npc, shortDamage, DamageType.Shock);
                    break;
                case HackProgram.Overheat:
                    StatusService.Start(c, npc, StatusKind.Burning, burnSeconds, player.Id, SourceSide.Brother);
                    Stun(c, player, npc, heatStunSeconds);
                    Hurt(c, player, npc, heatDamage, DamageType.Fire);
                    break;
                default:
                    Stun(c, player, npc, resetStunSeconds);
                    Forget(c, npc, resetSearchSeconds);
                    break;
            }
        }

        private static void Stun(FloorContext c, Player player, Npc npc, float seconds)
        {
            StatusService.Start(c, npc, StatusKind.Stunned, seconds, player.Id, SourceSide.Brother);
        }

        private static void Hurt(FloorContext c, Player player, Npc npc, float damage, DamageType type)
        {
            AbilityHit.Apply(c, npc, new HitRequest
            {
                SourceId = player.Id,
                Side = SourceSide.Brother,
                Damage = damage,
                Type = type,
                Pos = npc.Pos,
                Direction = (npc.Pos - player.Pos).Normalized
            });
        }

        /// <summary>Vergisst sein Ziel und den Hilferuf und sieht nach, wo es zuletzt jemanden sah.</summary>
        private static void Forget(FloorContext c, Npc npc, float searchSeconds)
        {
            if (npc.IsBoss)
            {
                return;
            }

            NpcBrainState brain = npc.Brain;
            bool wasFighting = brain.Mood == NpcMood.Combat;
            AttackDirector.CancelAll(c, npc.Id);
            brain.TargetId = 0;
            brain.Suspicion = 0f;
            brain.CallLeft = 0f;
            brain.IsSpecialAttack = false;
            if (wasFighting)
            {
                brain.Mood = NpcMood.Calm;
            }

            SearchMoves.Begin(c, npc, wasFighting ? brain.LastKnownPos : npc.Pos, searchSeconds);
        }

        private void TakeOver(FloorContext c, Player player, Npc npc)
        {
            AttackDirector.CancelAll(c, npc.Id);
            npc.AllyLeft = allySeconds;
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
            Stun(c, player, npc, allyStunSeconds);
            c.Emit(new SimEvent(SimEventKind.AllyChanged, player.Id, npc.Id, npc.Pos, amount: allySeconds));
        }
    }
}
