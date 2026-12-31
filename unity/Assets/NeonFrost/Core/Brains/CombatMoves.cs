using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Weapons;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Brains
{
    /// <summary>Hält die Schritte, die Nah- und Fernkämpfer teilen: Kampf beginnen und verlassen, laufen, Angriff auslösen.</summary>
    internal static class CombatMoves
    {
        // Näher als das gilt ein Wegpunkt als erreicht.
        private const float WaypointPx = 14f;

        /// <summary>Hat jemanden entdeckt: erst ein Schreckmoment, dann Kampf.</summary>
        public static void EnterCombat(FloorContext c, Npc npc, Actor target)
        {
            NpcBrainState brain = npc.Brain;
            brain.Mood = NpcMood.Combat;
            brain.TargetId = target.Id;
            FrontLine.Enter(npc, target);
            brain.LastKnownPos = target.Pos;
            brain.SecondsSinceSeen = 0f;
            brain.ThinkLeft = 0f;
            brain.LookLeft = 0f;
            brain.PatrolIndex = 0;
            brain.ReactionLeft = npc.Origin.Role == SpawnRole.Psycho ? c.Tuning.Behavior.PsychoReactionSeconds
                : c.Ai.Range(c.Tuning.Enemies.ReactionMinSeconds, c.Tuning.Enemies.ReactionMaxSeconds);
            if (target is Player)
            {
                brain.Suspicion = 1f;
                Barks.TrySay(c, npc);
                c.Emit(new SimEvent(SimEventKind.Spotted, npc.Id, target.Id, npc.Pos, key: FactionRules.ReasonOf(c, npc)));
                PsychoMoves.Warn(c, npc);
            }
        }

        /// <summary>
        /// Prüft das Ziel und zählt die Kampfuhren. Falsch, wenn die Figur gerade nicht kämpft; dann hat sie schon gewählt,
        /// was sie stattdessen tut.
        /// </summary>
        public static bool TryKeepFighting(FloorContext c, Npc npc, out Actor target)
        {
            NpcBrainState brain = npc.Brain;
            target = null;
            if (brain.Mood != NpcMood.Combat)
            {
                CalmMoves.Step(c, npc);
                return false;
            }

            target = c.Floor.FindActor(brain.TargetId);
            if (!IsValidTarget(c, npc, target) || brain.SecondsSinceSeen > c.Tuning.Enemies.ChaseWithoutSightSeconds)
            {
                LeaveCombat(c, npc);
                target = null;
                return false;
            }

            brain.AttackPauseLeft = MathF.Max(0f, brain.AttackPauseLeft - c.Dt);
            brain.ReactionLeft = MathF.Max(0f, brain.ReactionLeft - c.Dt);
            brain.ThinkLeft -= c.Dt;
            if (brain.IsHoldingBack)
            {
                FrontLine.Wait(c, npc, target);
                return false;
            }

            return true;
        }

        /// <summary>Gibt das Ziel auf und sieht am letzten bekannten Ort nach.</summary>
        public static void LeaveCombat(FloorContext c, Npc npc)
        {
            AttackDirector.CancelAll(c, npc.Id);
            npc.Brain.Mood = NpcMood.Calm;
            npc.Brain.TargetId = 0;
            npc.Brain.Suspicion = 0f;
            npc.Brain.IsSpecialAttack = false;
            if (!npc.IsAlly)
            {
                SearchMoves.Begin(c, npc, npc.Brain.LastKnownPos, c.Tuning.Stealth.NoiseSearchSeconds);
            }
        }

        /// <summary>Läuft zu einem Ort: gerade, wenn der Weg frei ist, sonst über Wegpunkte.</summary>
        public static void WalkTo(FloorContext c, Npc npc, Vec2 goal, float speedFactor)
        {
            NpcBrainState brain = npc.Brain;
            Vec2 next = goal;
            brain.RepathLeft -= c.Dt;
            float radius = MotionService.CollisionRadius(c.Tuning, npc);
            bool hasKeys = DoorRights.CanUnlock(c.Tuning.Doors, npc.Faction);
            if (!LineOfSight.IsClear(c.Floor, npc.Pos, goal) || !SweepTest.IsClear(c.Floor, npc.Pos, goal, radius, npc.IsFlying, hasKeys))
            {
                if (brain.RepathLeft <= 0f)
                {
                    brain.PathIndex = 0;
                    bool isFound = PathFinder.TryFind(c.Floor, new PathQuery
                    {
                        From = npc.Pos,
                        To = goal,
                        Radius = radius,
                        IsFlying = npc.IsFlying,
                        CanOpenLocked = hasKeys,
                        // Ein Boss bricht lieber durch, als vor einer Wand stehen zu bleiben.
                        AllowPartial = !npc.IsBoss
                    }, brain.PathList);
                    // Ein halber Weg heißt: ganz kommt sie nicht hin; die Suche danach ist teuer.
                    isFound = isFound && Vec2.Distance(brain.PathList[brain.PathList.Count - 1], goal) < Sim.TilePx;
                    BehaviorTuning behavior = c.Tuning.Behavior;
                    brain.RepathLeft = isFound
                        ? c.Ai.Range(behavior.RepathMinSeconds, behavior.RepathMaxSeconds)
                        : behavior.UnreachableSeconds;
                }

                if (!TryNextWaypoint(npc, out next))
                {
                    return;
                }
            }

            Vec2 way = next - npc.Pos;
            if (way.LengthSquared > 1f)
            {
                brain.WantedVelocity = way.Normalized * (npc.SpeedPxPerSecond * speedFactor);
            }
        }

        /// <summary>Waffe der Figur mit ihren eigenen Schusswerten; null, wenn ihr Verhalten nur geplant ist.</summary>
        public static Attack AttackOf(FloorContext c, Npc npc)
        {
            return npc.Enemy.Attack == null ? null : c.Blocks.Weapon(npc.Enemy.Attack.Weapon).Attack;
        }

        /// <summary>Löst den angesagten Angriff aus, genau in der angesagten Fläche.</summary>
        public static void Execute(FloorContext c, Npc npc, Attack attack, AttackPlan plan)
        {
            EnemyAttackDef own = npc.Enemy.Attack;
            WeaponDef weapon = c.Content.Weapons[own.Weapon];
            attack.Execute(c, new AttackUse
            {
                SourceId = npc.Id,
                Side = npc.IsAlly ? SourceSide.Ally : SourceSide.Npc,
                Weapon = weapon,
                Origin = plan.Origin,
                Direction = plan.Direction,
                Damage = weapon.Damage * own.DamageFactor * npc.DamageFactor
                    * (npc.IsAlly ? c.Tuning.Enemies.AllyDamageFactor : 1f),
                BonusFactor = 1f,
                AmbushFactor = 1f,
                ReachFactor = 1f,
                Knockback = weapon.KnockbackPxPerSecond,
                Shot = own.Shot,
                Plan = plan
            });
        }

        /// <summary>Dauer der Ansage: die der Figur, aber nie kürzer als erlaubt (Elite braucht länger).</summary>
        public static float WindupOf(FloorContext c, Npc npc, AttackRightKind kind)
        {
            return MathF.Max(npc.Enemy.Attack.WindupSeconds, AttackDirector.ShortestWindup(c, npc.Id, kind));
        }

        public static float NextPause(FloorContext c, Npc npc)
        {
            return c.Ai.Range(npc.Enemy.Attack.PauseMinSeconds, npc.Enemy.Attack.PauseMaxSeconds);
        }

        /// <summary>Blickt zum Ziel; während einer Ansage nur, solange sie nicht eingerastet ist.</summary>
        public static Vec2 Face(Npc npc, Vec2 pos)
        {
            Vec2 offset = pos - npc.Pos;
            npc.Facing = offset.LengthSquared > 0f ? offset.Normalized : npc.Facing;
            return npc.Facing;
        }

        /// <summary>Blickt in die Richtung, in die sie gerade gehen will.</summary>
        public static void FaceWalk(Npc npc)
        {
            Vec2 way = npc.Brain.WantedVelocity;
            npc.Facing = way.LengthSquared > 0f ? way.Normalized : npc.Facing;
        }

        /// <summary>Wechselt ab und zu die Seite beim Kreisen; selten, damit die Aufstellung lesbar bleibt.</summary>
        public static void KeepSide(FloorContext c, Npc npc, float minSeconds, float maxSeconds)
        {
            if (npc.Brain.ThinkLeft <= 0f || npc.Brain.StuckSeconds > c.Tuning.Behavior.TurnAroundAfterStuckSeconds)
            {
                npc.Brain.ThinkLeft = c.Ai.Range(minSeconds, maxSeconds);
                npc.Brain.StrafeSign = -npc.Brain.StrafeSign;
                npc.Brain.StuckSeconds = 0f;
            }
        }

        private static bool IsValidTarget(FloorContext c, Npc npc, Actor target)
        {
            if (target == null || !target.IsStanding)
            {
                return false;
            }

            return target is Npc other ? FactionRules.IsHostileTo(c, npc, other) : !npc.IsAlly && !((Player)target).IsHidden;
        }

        private static bool TryNextWaypoint(Npc npc, out Vec2 next)
        {
            NpcBrainState brain = npc.Brain;
            while (brain.PathIndex < brain.PathList.Count
                && Vec2.Distance(npc.Pos, brain.PathList[brain.PathIndex]) <= WaypointPx)
            {
                brain.PathIndex++;
            }

            bool hasNext = brain.PathIndex < brain.PathList.Count;
            next = hasNext ? brain.PathList[brain.PathIndex] : npc.Pos;
            return hasNext;
        }
    }
}
