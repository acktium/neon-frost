using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>Hält die einzelnen Rechenregeln, die DamageService in fester Reihenfolge anwendet. Nur Lesefunktionen.</summary>
    internal static class HitRules
    {
        /// <summary>Stufe 1: Darf diese Seite dieses Ziel überhaupt treffen?</summary>
        public static bool IsAllowed(FloorContext c, Actor target, in HitRequest request)
        {
            if (!target.IsStanding || request.Damage <= 0f && request.Type != DamageType.Tranq)
            {
                return false;
            }

            if (target is Player player)
            {
                return IsAllowedOnBrother(player, request) && (!player.IsHidden || ReachesHideout(c, request));
            }

            var npc = (Npc)target;
            switch (request.Side)
            {
                case SourceSide.Brother:
                    return !npc.IsAlly;
                case SourceSide.Ally:
                    return !npc.IsAlly && FactionRules.IsHostileToBrothers(c, npc);
                case SourceSide.Npc:
                    return request.SourceId != npc.Id && FactionRules.MayHurt(c, c.Floor.FindNpc(request.SourceId), npc);
                default:
                    return true;
            }
        }

        /// <summary>Stufe 3: der höchste aller Überraschungsfaktoren, nie ihr Produkt.</summary>
        public static float SurpriseFactor(FloorContext c, Actor target, in HitRequest request)
        {
            if ((request.Flags & HitFlags.OverTime) != 0 || !(target is Npc npc))
            {
                return 1f;
            }

            CombatTuning combat = c.Tuning.Combat;
            float factor = MathF.Max(1f, request.AmbushFactor);
            if (npc.Status.Has(StatusKind.Asleep))
            {
                factor = MathF.Max(factor, combat.SleepingDamageFactor);
            }

            if (npc.Status.Has(StatusKind.Frozen) && ShattersIce(request))
            {
                factor = MathF.Max(factor, combat.FrozenMeleeDamageFactor);
            }

            if (request.Side == SourceSide.Brother && IsUnaware(npc))
            {
                factor = MathF.Max(factor, UnawareFactor(c, request.SourceId));
                factor = request.Weapon == null ? factor : MathF.Max(factor, request.Weapon.UnawareDamageFactor);
                // Eine zurückgeworfene Kugel überrascht Ahnungslose stärker als ein Schuss.
                factor = MathF.Max(factor, (request.Flags & HitFlags.Deflected) != 0 ? combat.DeflectedUnawareDamageFactor : 1f);
            }

            return factor;
        }

        /// <summary>
        /// Stufe 4 bei Brüdern: alle Panzerungen zusammen, höchstens maxDamageReduction. Der Explosionsschutz steht außerhalb des
        /// Deckels: 50 % im Text sind auch 50 % im Kampf.
        /// </summary>
        public static float ArmorFactor(FloorContext c, Player player, in HitRequest request)
        {
            float factor = MathF.Max(PlayerStats.Of(c, player, Stat.DamageTaken, 1f), 1f - c.Tuning.Combat.MaxDamageReduction);
            if ((request.Flags & HitFlags.Explosion) != 0)
            {
                factor *= PlayerStats.Of(c, player, Stat.ExplosionDamageTaken, 1f);
            }

            return factor;
        }

        /// <summary>Stufe 5 bei Brüdern: genau ein Herkunftsfaktor, dazu die Unterstützungsstufe gegen fremden Schaden.</summary>
        public static float OriginFactor(FloorContext c, Player player, in HitRequest request)
        {
            CombatTuning combat = c.Tuning.Combat;
            bool isExplosion = (request.Flags & HitFlags.Explosion) != 0;
            if (request.Side == SourceSide.Brother && request.SourceId != player.Id)
            {
                return combat.BrotherDamageFactor;
            }

            float origin = isExplosion ? combat.PlayerExplosionDamageFactor : 1f;
            return request.Side == SourceSide.Brother ? origin : origin * c.Run.Options.DamageTakenFactor;
        }

        /// <summary>Rückstoß vor dem Körperfaktor: Ein schwacher Treffer schiebt weniger als ein starker.</summary>
        public static float KnockbackOf(FloorContext c, Actor target, in HitRequest request, in HitResult result)
        {
            if (target is Player)
            {
                return request.Knockback;
            }

            CombatTuning combat = c.Tuning.Combat;
            float dealt = result.HealthLost + result.ShieldLost;
            float factor = MathUtil.Clamp(dealt / combat.KnockbackReferenceDamage, combat.KnockbackMinFactor, combat.KnockbackMaxFactor);
            return request.Knockback * factor * ((request.Flags & HitFlags.Melee) != 0 ? combat.KnockbackMeleeFactor : 1f);
        }

        /// <summary>Ahnungslos ist, wer weder kämpft noch flieht; Bosse nie.</summary>
        public static bool IsUnaware(Npc npc)
        {
            return !npc.IsBoss && npc.Brain.Mood != NpcMood.Combat && npc.Brain.Mood != NpcMood.Flee;
        }

        // Dauerwirkungen können Treffer ganz abhalten (eigenes Feuer beim Feuerwerker).
        private static bool IsAllowedOnBrother(Player player, in HitRequest request)
        {
            if (request.Side == SourceSide.Ally || PassiveService.Blocks(player, request))
            {
                return false;
            }

            if (request.Side != SourceSide.Brother || request.SourceId == player.Id)
            {
                return true;
            }

            // Brudertreffer gibt es nur durch Kugeln und Explosionen, nie durch Nahkampf, Feuer, Kälte oder Schlaf.
            // Ohne die Schadensarten schliefe ein Bruder durch die Betäubungspistole des anderen ein.
            return (request.Flags & (HitFlags.Melee | HitFlags.OverTime)) == 0
                && request.Type != DamageType.Fire && request.Type != DamageType.Cryo && request.Type != DamageType.Tranq;
        }

        // Kugeln und Schläge fängt das Versteck ab. Explosion, Feuer und Umwelt reichen hinein, und ein Boss schlägt hindurch.
        private static bool ReachesHideout(FloorContext c, in HitRequest request)
        {
            Npc source = request.Side == SourceSide.Npc ? c.Floor.FindNpc(request.SourceId) : null;
            return (request.Flags & (HitFlags.Explosion | HitFlags.OverTime)) != 0 || request.Side == SourceSide.World
                || source != null && source.IsBoss;
        }

        private static bool ShattersIce(in HitRequest request)
        {
            return (request.Flags & (HitFlags.Melee | HitFlags.Explosion)) != 0
                || request.Type == DamageType.Blunt || request.Type == DamageType.Blade || request.Type == DamageType.Explosive;
        }

        private static float UnawareFactor(FloorContext c, int sourceId)
        {
            float factor = c.Tuning.Combat.UnawareDamageFactor;
            return c.Floor.FindActor(sourceId) is Player player ? PlayerStats.Of(c, player, Stat.UnawareDamage, factor) : factor;
        }
    }
}
