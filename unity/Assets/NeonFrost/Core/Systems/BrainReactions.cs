using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Lässt Figuren auf die Treffer, Tode und Explosionen dieses Schritts reagieren: zurückschlagen, Kameraden
    /// rufen, fliehen. DeathSystem ruft es nach allen Schadensquellen und bevor Tote verschwinden. Das Zucken setzt HitReaction.
    /// </summary>
    internal static class BrainReactions
    {
        public static void Step(FloorContext c)
        {
            // Reaktionen melden selbst Ereignisse; die zählen hier nicht mit.
            int count = c.Events.Count;
            for (int i = 0; i < count; i++)
            {
                SimEvent happened = c.Events[i];
                switch (happened.Kind)
                {
                    case SimEventKind.Hit:
                        ReactToHit(c, happened);
                        break;
                    case SimEventKind.Death:
                        ReactToDeath(c, happened);
                        break;
                    case SimEventKind.Explosion:
                        ScareNear(c, happened.Pos);
                        break;
                }
            }
        }

        private static void ReactToHit(FloorContext c, in SimEvent hit)
        {
            Npc victim = c.Floor.FindNpc(hit.TargetId);
            float lost = hit.Amount + hit.Amount2;
            if (victim == null || lost <= 0f && !TranqHits.IsResisted(hit) || !victim.IsStanding)
            {
                return;
            }

            Actor source = c.Floor.FindActor(hit.SourceId);
            if (source == null || victim.IsBoss)
            {
                return;
            }

            if (source is Player player)
            {
                Provoke(c, victim, player);
            }
            else if (source is Npc attacker)
            {
                AnswerNpc(c, victim, attacker);
            }

            if (victim.Brain.Mood != NpcMood.Combat)
            {
                ScareNear(c, hit.Pos);
            }
        }

        /// <summary>Ein Bruder hat ihn angegriffen: Er wehrt sich und ruft seine Leute, oder er läuft weg.</summary>
        public static void Provoke(FloorContext c, Npc victim, Player player)
        {
            Brain brain = c.Blocks.Brain(victim.Kind);
            if (brain == null || victim.IsAlly)
            {
                return;
            }

            AlarmCrimes.NoteHit(c, player, victim);
            if (!brain.FightsBack)
            {
                FleeMoves.Begin(c, victim, player.Pos, c.Tuning.Behavior.HurtFleeSeconds);
                return;
            }

            ProvokeWithGang(c, victim);
            if (victim.Brain.Mood == NpcMood.Combat)
            {
                FrontLine.StepForward(c, victim);
                return;
            }

            CombatMoves.EnterCombat(c, victim, player);
            FrontLine.StepForward(c, victim);
            victim.Brain.ReactionLeft = MathF.Max(victim.Brain.ReactionLeft, c.Tuning.Behavior.SurpriseReactionSeconds);
            victim.Brain.AttackPauseLeft = MathF.Max(victim.Brain.AttackPauseLeft, c.Tuning.Behavior.SurprisePauseSeconds);
            AlarmCalls.Begin(c, victim, player.Pos);
        }

        /// <summary>Wer einen aus einer Gang mit eigenem Viertel angreift, hat die ganze Gang gegen sich.</summary>
        private static void ProvokeWithGang(FloorContext c, Npc victim)
        {
            victim.Brain.IsProvoked = true;
            if (victim.Faction != Faction.Gang || victim.Origin.Group.Length == 0)
            {
                return;
            }

            foreach (Npc npc in c.Floor.NpcList)
            {
                npc.Brain.IsProvoked |= npc.Faction == Faction.Gang && !npc.IsAlly && npc.Origin.Group == victim.Origin.Group;
            }
        }

        private static void AnswerNpc(FloorContext c, Npc victim, Npc attacker)
        {
            Brain brain = c.Blocks.Brain(victim.Kind);
            // Ein Tier, das ausruht, lässt sich auch durch Treffer nicht wieder in den Kampf ziehen.
            if (brain == null || victim.Brain.Mood == NpcMood.Combat || victim.Brain.RestLeft > 0f)
            {
                return;
            }

            if (brain.IsFighter && FactionRules.IsHostileTo(c, victim, attacker))
            {
                CombatMoves.EnterCombat(c, victim, attacker);
            }
            else if (!brain.FightsBack)
            {
                FleeMoves.Begin(c, victim, attacker.Pos, c.Tuning.Behavior.HurtFleeSeconds);
            }
        }

        /// <summary>Wer einen Kameraden sterben sieht, sucht dort; Unbeteiligte laufen weg.</summary>
        private static void ReactToDeath(FloorContext c, in SimEvent death)
        {
            Npc victim = c.Floor.FindNpc(death.TargetId);
            if (victim == null || AllyMoves.IsBurntOut(victim))
            {
                return;
            }

            ScareNear(c, victim.Pos);
            Actor killer = c.Floor.FindActor(death.SourceId);
            if (killer is Player player)
            {
                AlarmCrimes.NoteKill(c, player, victim);
                ProvokeWithGang(c, victim);
            }

            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.Id != victim.Id && npc.Faction == victim.Faction && npc.Faction != Faction.Civil && !npc.IsBoss
                    && npc.IsStanding && !npc.Status.IsDisabled && Activity.IsNearBrothers(c, npc.Pos)
                    && PerceptionSight.CanSee(c, npc, victim) && c.Blocks.Brain(npc.Kind) is Brain brain && brain.IsFighter)
                {
                    // Nur wer die Brüder dahinter weiß, wird wachsam; sonst sähe er in ihnen ohne Anlass Feinde.
                    if (killer is Player || killer is Npc helper && helper.IsAlly)
                    {
                        AlarmCalls.Alert(c, npc, victim.Pos);
                    }
                    else
                    {
                        SearchMoves.Begin(c, npc, victim.Pos, c.Tuning.Stealth.NoiseSearchSeconds);
                    }
                }
            }
        }

        private static void ScareNear(FloorContext c, Vec2 pos)
        {
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.IsStanding && !npc.IsBoss && npc.Brain.Mood != NpcMood.Flee && !npc.Status.IsDisabled
                    && Vec2.Distance(npc.Pos, pos) <= c.Tuning.Behavior.ViolenceRangePx
                    && c.Blocks.Brain(npc.Kind) is Brain brain && !brain.IsFighter
                    && LineOfSight.IsClear(c.Floor, pos, npc.Pos))
                {
                    FleeMoves.Begin(c, npc, pos, c.Tuning.Behavior.ViolenceFleeSeconds);
                }
            }
        }
    }
}
