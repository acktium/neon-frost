using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Der einzige Weg, einen Zustand zu beginnen oder zu beenden. Neue Dauer ersetzt die alte nur, wenn sie länger ist.
    /// Betäubung, Eis und Schlaf brechen jede Ansage ab und geben die Angriffsrechte frei.
    /// </summary>
    internal static class StatusService
    {
        /// <summary>Beginnt oder verlängert einen Zustand; falsch, wenn das Ziel dagegen gefeit ist.</summary>
        public static bool Start(FloorContext c, Actor target, StatusKind kind, float seconds, int sourceId, SourceSide side)
        {
            if (!target.IsStanding || seconds <= 0f || IsBlocked(target, kind))
            {
                return false;
            }

            if (target is Npc npc && npc.IsBoss && Disables(kind))
            {
                seconds = ShortenForBoss(c, target, seconds);
                if (seconds <= 0f)
                {
                    return false;
                }
            }

            float left = MathF.Max(target.Status.Left(kind), seconds);
            bool isNew = target.Status.Left(kind) <= 0f;
            target.Status.Set(kind, left);
            if (kind == StatusKind.Burning)
            {
                target.Status.BurnSourceId = sourceId;
                target.Status.BurnSourceSide = side;
            }

            if (Disables(kind))
            {
                Disable(c, target, kind, left);
            }

            string key = StatusTable.Of(kind).Key;
            c.Emit(new SimEvent(SimEventKind.StatusStarted, sourceId, target.Id, target.Pos, amount: left, amount2: isNew ? 1f : 0f,
                key: key));
            return true;
        }

        /// <summary>
        /// Beginnt einen Zustand mit Stärke, zum Beispiel einem Tempofaktor. Bei zwei Quellen gilt die stärkere, nie beide: die
        /// weiter vom Ruhewert entfernte.
        /// </summary>
        public static bool StartWithStrength(FloorContext c, Actor target, StatusKind kind, float seconds, float strength, int sourceId,
            SourceSide side)
        {
            if (!Start(c, target, kind, seconds, sourceId, side))
            {
                return false;
            }

            float rest = StatusTable.Of(kind).RestStrength;
            if (MathF.Abs(strength - rest) > MathF.Abs(target.Status.Strength(kind) - rest))
            {
                target.Status.SetStrength(kind, strength);
            }

            return true;
        }

        /// <summary>Beendet einen Zustand vorzeitig oder nach Ablauf.</summary>
        public static void End(FloorContext c, Actor target, StatusKind kind)
        {
            if (!target.Status.Has(kind))
            {
                return;
            }

            StatusEntry entry = StatusTable.Of(kind);
            target.Status.Set(kind, 0f);
            target.Status.SetStrength(kind, entry.RestStrength);
            if (target is Player player && Disables(kind) && !target.Status.IsDisabled)
            {
                PlayerModes.Leave(player);
            }

            c.Emit(new SimEvent(SimEventKind.StatusEnded, 0, target.Id, target.Pos, key: entry.Key));
        }

        /// <summary>Schlafende wachen durch Schaden auf; ein Schlag bricht das Eis.</summary>
        public static void AfterDamage(FloorContext c, Actor target, in HitRequest request, in HitResult result)
        {
            if (!result.IsApplied)
            {
                return;
            }

            End(c, target, StatusKind.Asleep);
            if ((result.Flags & HitFlags.Surprise) != 0 && target.Status.Has(StatusKind.Frozen))
            {
                End(c, target, StatusKind.Frozen);
            }
        }

        /// <summary>Zählt alle Restzeiten einen Schritt herunter und beendet, was abgelaufen ist.</summary>
        public static void Step(FloorContext c, Actor actor)
        {
            StatusState status = actor.Status;
            status.StunImmunityLeft = MathF.Max(0f, status.StunImmunityLeft - c.Dt);
            status.FlinchLeft = MathF.Max(0f, status.FlinchLeft - c.Dt);
            status.FlinchGapLeft = MathF.Max(0f, status.FlinchGapLeft - c.Dt);
            for (int i = 0; i < StatusTable.All.Count; i++)
            {
                StatusKind kind = StatusTable.All[i].Kind;
                float left = status.Left(kind);
                if (left <= 0f)
                {
                    continue;
                }

                if (left - c.Dt > 0f)
                {
                    status.Set(kind, left - c.Dt);
                }
                else
                {
                    End(c, actor, kind);
                }
            }
        }

        public static bool Disables(StatusKind kind)
        {
            return StatusTable.Of(kind).HoldMode.HasValue;
        }

        /// <summary>Während Rolle, Ansturm oder Schutzzeit greift an den Brüdern nichts, was sie festhält.</summary>
        private static bool IsBlocked(Actor target, StatusKind kind)
        {
            return target is Player player && Disables(kind)
                && (player.InvulnerableLeft > 0f || player.IsDowned);
        }

        private static float ShortenForBoss(FloorContext c, Actor boss, float seconds)
        {
            CombatTuning combat = c.Tuning.Combat;
            if (boss.Status.StunImmunityLeft > 0f)
            {
                return 0f;
            }

            boss.Status.StunImmunityLeft = combat.BossStunCooldownSeconds;
            return MathF.Min(seconds * combat.BossStunFactor, combat.BossStunMaxSeconds);
        }

        private static void Disable(FloorContext c, Actor target, StatusKind kind, float seconds)
        {
            target.Velocity = Math.Vec2.Zero;
            if (target is Player player)
            {
                PlayerModes.Enter(player, StatusTable.Of(kind).HoldMode.Value, seconds);
                return;
            }

            AttackDirector.CancelAll(c, target.Id);
        }
    }
}
