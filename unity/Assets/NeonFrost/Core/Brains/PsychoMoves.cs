using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Brains
{
    /// <summary>
    /// Führt die Spezialangriffe der Cyberpsychos: Sprung zum Ziel, Ausweichsprint, Druckwelle, Störsignal. Welche Wirkung
    /// einer hat, folgt aus den Feldern in tuning/psycho. Jeder wird angesagt, braucht ein Angriffsrecht und lässt sich
    /// durch einen Treffer oder Betäuben unterbrechen.
    /// </summary>
    internal static class PsychoMoves
    {
        private const string BrokenNotice = "notices.psycho_broken";
        private const string NearNotice = "notices.psycho_near";
        private const string NearSound = "alarm";

        // Pegel des Warnklangs, etwas leiser als ein echter Alarm; Technik wie bei allen Klängen aus dem Kern.
        private const float NearLevel = 0.9f;

        // Dringlichste Stufe der Meldungen: Sie verdrängt, was gerade dasteht.
        private const int NearImportance = 3;

        /// <summary>Sieht der erste Cyberpsycho der Ebene einen Bruder, ehe er aufgetreten ist, warnen Klang und Meldung beide.</summary>
        public static void Warn(FloorContext c, Npc npc)
        {
            if (npc.Origin.Role != SpawnRole.Psycho || npc.IsAlly || c.Floor.IsPsychoAnnounced)
            {
                return;
            }

            c.Floor.IsPsychoAnnounced = true;
            c.Notice(NearNotice, importance: NearImportance);
            Sound(c, npc);
        }

        /// <summary>Der Warnklang vor einem gefährlichen Gegner.</summary>
        public static void Sound(FloorContext c, Npc npc)
        {
            c.Emit(new SimEvent(SimEventKind.Sound, npc.Id, pos: npc.Pos, amount: NearLevel, key: NearSound));
        }

        /// <summary>Wahr, wenn er in diesem Schritt mit seinem Spezialangriff beschäftigt ist.</summary>
        public static bool TryAct(FloorContext c, Npc npc, Actor target)
        {
            if (npc.Origin.Role != SpawnRole.Psycho)
            {
                return false;
            }

            ShowRage(c, npc);
            if (npc.Origin.PsychoAbility.Length == 0)
            {
                return false;
            }

            NpcBrainState brain = npc.Brain;
            PsychoAbilityDef ability = c.Tuning.Psycho.Abilities[npc.Origin.PsychoAbility];
            if (brain.SpecialLeft > 0f)
            {
                brain.SpecialLeft -= c.Dt;
                float slowDown = ability.SprintSeconds > 0f ? MathUtil.Clamp01(brain.SpecialLeft / ability.SprintSeconds) : 1f;
                brain.DashVelocity = brain.SpecialDirection * (ability.SpeedPxPerSecond * slowDown);
                return true;
            }

            if (brain.IsSpecialAttack)
            {
                Continue(c, npc, target, ability);
                return true;
            }

            brain.SpecialCooldown = MathF.Max(0f, brain.SpecialCooldown - c.Dt);
            return brain.SpecialCooldown <= 0f && brain.Plan == null && brain.ReactionLeft <= 0f && TryBegin(c, npc, target, ability);
        }

        /// <summary>Ein Treffer eines Bruders bricht den angesagten Spezialangriff ab; danach hat er eine Weile Pause.</summary>
        public static void Break(FloorContext c, Npc npc)
        {
            if (!npc.Brain.IsSpecialAttack)
            {
                return;
            }

            AttackDirector.CancelAll(c, npc.Id);
            npc.Brain.IsSpecialAttack = false;
            npc.Brain.SpecialCooldown = MathF.Max(npc.Brain.SpecialCooldown, c.Tuning.Psycho.InterruptPauseSeconds);
            c.Notice(BrokenNotice);
        }

        /// <summary>Unter einem Teil des Lebens dreht er einmal auf: ein kleiner Schild und etwas mehr Schaden.</summary>
        private static void ShowRage(FloorContext c, Npc npc)
        {
            PsychoTuning tuning = c.Tuning.Psycho;
            if (npc.Brain.IsEnraged || npc.HealthFraction > tuning.RageBelowHealthFraction)
            {
                return;
            }

            npc.Brain.IsEnraged = true;
            npc.DamageFactor *= tuning.RageDamageFactor;
            npc.MaxShield = MathF.Max(npc.MaxShield, tuning.RageShield);
            HealService.AddShield(c, npc, tuning.RageShield, tuning.RageShield);
            Barks.TrySay(c, npc, "barks.psycho");
        }

        private static bool TryBegin(FloorContext c, Npc npc, Actor target, PsychoAbilityDef ability)
        {
            Vec2 offset = target.Pos - npc.Pos;
            float distance = offset.Length;
            if (distance < ability.MinDistancePx || distance > ability.MaxDistancePx || ability.AbilityJamSeconds > 0f && target is Npc
                || !LineOfSight.IsClear(c.Floor, npc.Pos, target.Pos))
            {
                return false;
            }

            AttackDirector.Release(c, npc.Id);
            AttackPlan plan = CreatePlan(c, npc, target, ability, distance);
            npc.Brain.IsSpecialAttack = true;
            Vec2 direction = CombatMoves.Face(npc, target.Pos);
            if (ability.SprintSeconds > 0f)
            {
                direction = direction.Perpendicular * npc.Brain.StrafeSign;
                npc.Brain.StrafeSign = -npc.Brain.StrafeSign;
            }

            if (AttackDirector.TryRequest(c, npc.Id, target.Id, plan.Kind, ability.WindupSeconds)
                && AttackDirector.Announce(c, plan, npc.Pos, direction))
            {
                return true;
            }

            npc.Brain.IsSpecialAttack = false;
            npc.Brain.SpecialCooldown = c.Tuning.Behavior.PsychoRetrySeconds;
            AttackDirector.Release(c, npc.Id);
            return false;
        }

        private static AttackPlan CreatePlan(FloorContext c, Npc npc, Actor target, PsychoAbilityDef ability, float distance)
        {
            if (ability.RadiusPx > 0f)
            {
                return new AttackPlan(npc.Id, target.Id, AttackRightKind.Melee, AttackShape.Circle, ability.WindupSeconds,
                    ability.WindupSeconds) { LengthPx = ability.RadiusPx };
            }

            if (ability.AbilityJamSeconds > 0f)
            {
                // Das Störsignal folgt dem Ziel bis zuletzt: Ihm entkommt man hinter einer Wand, nicht durch Laufen.
                return new AttackPlan(npc.Id, target.Id, AttackRightKind.Ranged, AttackShape.Line, ability.WindupSeconds, 0f)
                {
                    LengthPx = ability.MaxDistancePx,
                    HalfWidthPx = target.Radius
                };
            }

            // Ein Sprint wird gleichmäßig langsamer; darum ist sein Weg halb so lang wie Tempo mal Dauer.
            float length = ability.SprintSeconds > 0f ? ability.SpeedPxPerSecond * ability.SprintSeconds * 0.5f
                : MathF.Max(0f, distance - c.Tuning.Behavior.PsychoLeapStopPx);
            return new AttackPlan(npc.Id, target.Id, AttackRightKind.Melee, AttackShape.Line, ability.WindupSeconds,
                ability.WindupSeconds) { LengthPx = length, HalfWidthPx = npc.Radius };
        }

        private static void Continue(FloorContext c, Npc npc, Actor target, PsychoAbilityDef ability)
        {
            AttackPlan plan = npc.Brain.Plan;
            if (plan == null)
            {
                // Betäubt oder abgebrochen: Unterbrechen lohnt sich.
                Break(c, npc);
                return;
            }

            if (ability.AbilityJamSeconds > 0f)
            {
                AttackDirector.Aim(plan, npc.Pos, CombatMoves.Face(npc, target.Pos));
            }

            if (!plan.IsDue)
            {
                return;
            }

            Release(c, npc, target, ability, plan);
            AttackDirector.Finish(c, npc.Id);
            AttackDirector.Release(c, npc.Id);
            npc.Brain.IsSpecialAttack = false;
            npc.Brain.SpecialCooldown = ability.CooldownSeconds;
            npc.Brain.AttackPauseLeft = MathF.Max(npc.Brain.AttackPauseLeft, c.Tuning.Calm.MinAttackPauseSeconds);
        }

        private static void Release(FloorContext c, Npc npc, Actor target, PsychoAbilityDef ability, AttackPlan plan)
        {
            if (ability.RadiusPx > 0f)
            {
                Wave(c, npc, ability, plan);
            }
            else if (ability.AbilityJamSeconds > 0f)
            {
                Jam(c, npc, target, ability);
            }
            else
            {
                npc.Brain.SpecialDirection = plan.Direction;
                npc.Brain.SpecialLeft = ability.SprintSeconds > 0f ? ability.SprintSeconds : plan.LengthPx / ability.SpeedPxPerSecond;
            }
        }

        private static void Wave(FloorContext c, Npc npc, PsychoAbilityDef ability, AttackPlan plan)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                HitWithWave(c, npc, player, ability, plan);
            }

            foreach (Npc other in c.Floor.NpcList)
            {
                HitWithWave(c, npc, other, ability, plan);
            }

            c.Emit(new SimEvent(SimEventKind.Shake, npc.Id, pos: npc.Pos, amount: 1f));
        }

        private static void HitWithWave(FloorContext c, Npc npc, Actor target, PsychoAbilityDef ability, AttackPlan plan)
        {
            if (target.Id == npc.Id || !target.IsStanding || !plan.Covers(target.Pos, target.Radius)
                || !LineOfSight.IsClear(c.Floor, npc.Pos, target.Pos))
            {
                return;
            }

            Vec2 away = target.Pos - npc.Pos;
            DamageService.Apply(c, target, new HitRequest
            {
                SourceId = npc.Id,
                Side = SourceSide.Npc,
                Damage = ability.Damage * npc.DamageFactor,
                Type = DamageType.Shock,
                Pos = target.Pos,
                Direction = away.LengthSquared > 0f ? away.Normalized : Vec2.Zero,
                Knockback = ability.KnockbackPxPerSecond
            });
        }

        private static void Jam(FloorContext c, Npc npc, Actor target, PsychoAbilityDef ability)
        {
            if (!(target is Player player) || Vec2.Distance(npc.Pos, player.Pos) > ability.MaxDistancePx
                || !LineOfSight.IsClear(c.Floor, npc.Pos, player.Pos))
            {
                return;
            }

            player.Ability.JamLeft = MathF.Max(player.Ability.JamLeft, ability.AbilityJamSeconds);
            player.Weapons.JamLeft = MathF.Max(player.Weapons.JamLeft, ability.FireJamSeconds);
        }
    }
}
