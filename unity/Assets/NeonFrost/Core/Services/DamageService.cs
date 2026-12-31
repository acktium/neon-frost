using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.HitEffects;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Registry;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Der einzige Weg, einer Figur Leben oder Schild zu nehmen. Die Reihenfolge ist fest und steht in ARCHITEKTUR.md 4.5:
    /// Ausschlüsse, Angriffsboni mit Deckel, höchste Überraschung, Körper oder Panzerung, ein Herkunftsfaktor, Schild und Leben.
    /// Props nimmt PropDamageService, Kacheln TileService.
    /// </summary>
    internal static class DamageService
    {
        public static HitResult Apply(FloorContext c, Actor target, in HitRequest request)
        {
            HitFlags flags = request.Flags | DescribeTarget(request, target);
            if (!HitRules.IsAllowed(c, target, request))
            {
                return HitResult.Nothing(flags);
            }

            if (target.InvulnerableLeft > 0f)
            {
                return Report(c, target, request, HitResult.Nothing(flags | HitFlags.Invulnerable));
            }

            if (request.Type == DamageType.Tranq && request.Damage <= 0f)
            {
                RunOnHitEffects(c, target, request, HitResult.Nothing(flags));
                HitReaction.BreakAnnouncement(c, target, request);
                return Report(c, target, request, TranqHits.Outcome(target, flags));
            }

            float amount = Compute(c, target, request, ref flags);
            if (amount <= 0f)
            {
                return Report(c, target, request, HitResult.Nothing(flags | HitFlags.Immune));
            }

            HitResult result = Subtract(target, amount, flags);
            if (target.Health <= 0f && PassiveService.TrySave(c, target))
            {
                result = new HitResult(result.HealthLost, result.ShieldLost, result.Flags & ~HitFlags.Lethal);
            }

            Report(c, target, request, result);
            RunCounters.AfterHit(c, target, request, result);
            AfterHit(c, target, request, result);
            return result;
        }

        private static HitFlags DescribeTarget(in HitRequest request, Actor target)
        {
            if (target is Npc npc)
            {
                return (npc.IsBoss ? HitFlags.Boss : HitFlags.None) | (npc.IsElite ? HitFlags.Elite : HitFlags.None);
            }

            return request.Side == SourceSide.Brother && request.SourceId != target.Id ? HitFlags.Friendly : HitFlags.None;
        }

        private static float Compute(FloorContext c, Actor target, in HitRequest request, ref HitFlags flags)
        {
            float bonus = MathUtil.Clamp(OneIfUnset(request.BonusFactor), 0f, c.Tuning.Combat.MaxDamageFactor);
            float surprise = HitRules.SurpriseFactor(c, target, request);
            if (surprise > 1f)
            {
                flags |= HitFlags.Surprise;
            }

            float amount = request.Damage * bonus * surprise;
            if (target is Player player)
            {
                return amount * HitRules.ArmorFactor(c, player, request) * HitRules.OriginFactor(c, player, request);
            }

            float body = c.Tuning.Combat.DamageByBody.Factor(request.Type, target.Body);
            // Schutz eines Bosses durch seine Helfer und Ausweichsprint eines Cyberpsychos.
            float taken = body * Brains.BossGuard.DamageTakenFactor(c, (Npc)target)
                * Brains.PsychoArmor.DamageFactor(c, (Npc)target, request);

            // Als stark oder schwach gilt, was am Ziel wirklich ankommt: Überraschung und Boss-Schutz zählen mit.
            float shown = surprise * taken;
            flags |= shown > c.Tuning.Feedback.NumberStrongFactor ? HitFlags.Strong
                : shown < c.Tuning.Feedback.NumberWeakFactor ? HitFlags.Weak : HitFlags.None;
            return amount * taken;
        }

        private static HitResult Subtract(Actor target, float amount, HitFlags flags)
        {
            float shieldLost = MathF.Min(target.Shield, amount);
            float healthLost = MathF.Min(target.Health, amount - shieldLost);
            target.Shield -= shieldLost;
            target.Health -= healthLost;
            target.SecondsSinceHurt = 0f;
            if ((flags & HitFlags.OverTime) == 0)
            {
                target.SecondsSinceStruck = 0f;
                target.LastStrikeDamage = shieldLost + healthLost;
            }

            if (healthLost <= 0f)
            {
                flags |= HitFlags.Shielded;
            }

            return new HitResult(healthLost, shieldLost, target.Health <= 0f ? flags | HitFlags.Lethal : flags);
        }

        private static HitResult Report(FloorContext c, Actor target, in HitRequest request, HitResult result)
        {
            c.Emit(new SimEvent(SimEventKind.Hit, request.SourceId, target.Id, request.Pos, request.Direction, result.HealthLost,
                result.ShieldLost, DamageKeys.Of(request.Type), result.Flags));
            return result;
        }

        private static void AfterHit(FloorContext c, Actor target, in HitRequest request, in HitResult result)
        {
            if (request.Knockback > 0f)
            {
                MotionService.Push(c, target, request.Direction, HitRules.KnockbackOf(c, target, request, result));
            }

            StatusService.AfterDamage(c, target, request, result);
            // Zucken, Brand durch Feuer, Betäubung durch Strom und der Trefferstopp hängen an jedem Treffer.
            HitReaction.Apply(c, target, request, result);
            HitStopSystem.AfterHit(c, target, request, result);
            RunOnHitEffects(c, target, request, result);
            PassiveService.AfterHit(c, target, request, result);
            KillHealService.Pay(c, request.SourceId);
            if (!result.IsLethal || target.Health > 0f)
            {
                return;
            }

            if (target is Player player)
            {
                PlayerModes.GoDown(c, player, request.SourceId);
                return;
            }

            var npc = (Npc)target;
            npc.KilledBy = request.SourceId;
            AttackDirector.CancelAll(c, npc.Id);
            c.Emit(new SimEvent(SimEventKind.Death, request.SourceId, npc.Id, npc.Pos, request.Direction, npc.Knockback.Length,
                key: npc.Kind, flags: result.Flags));
        }

        private static void RunOnHitEffects(FloorContext c, Actor target, in HitRequest request, in HitResult result)
        {
            if (request.Weapon == null)
            {
                return;
            }

            WeaponBlocks blocks = c.Blocks.Weapon(request.Weapon.Id);
            float bonus = MathUtil.Clamp(OneIfUnset(request.BonusFactor), 0f, c.Tuning.Combat.MaxDamageFactor);
            var input = new HitEffectInput(request.SourceId, request.Side, request.Weapon, target, request.Pos, request.Direction,
                request.Damage * bonus, result.IsLethal);
            for (int i = 0; i < blocks.OnHit.Count; i++)
            {
                blocks.OnHit[i].Apply(c, input);
            }
        }

        private static float OneIfUnset(float factor)
        {
            return factor == 0f ? 1f : factor;
        }
    }

    /// <summary>Hält die Namen der Schadensarten, wie sie in Ereignissen stehen; so entsteht je Treffer kein neuer Text.</summary>
    internal static class DamageKeys
    {
        private static readonly System.Collections.Generic.IReadOnlyList<string> Names = Read();

        public static string Of(DamageType type)
        {
            return Names[(int)type];
        }

        private static string[] Read()
        {
            string[] names = System.Enum.GetNames(typeof(DamageType));
            for (int i = 0; i < names.Length; i++)
            {
                names[i] = names[i].ToLowerInvariant();
            }

            return names;
        }
    }
}
