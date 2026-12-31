using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Abilities
{
    /// <summary>Tarnfeld: Gegner verlieren den Bruder; der erste Schuss oder Schlag trifft hart und beendet es.</summary>
    internal sealed class Cloak : Ability
    {
        private readonly float seconds;
        private readonly float minGainSeconds;
        private readonly float speedFactor;
        private readonly float ambushDamageFactor;
        private readonly float enemySearchSeconds;

        public Cloak(FieldReader r)
        {
            seconds = r.Float("seconds", 0.5f, 30f, "Dauer");
            minGainSeconds = r.Float("minGainSeconds", 0f, 30f, "so viel muss ein zweiter Einsatz die Wirkung wenigstens verlängern");
            speedFactor = r.Float("speedFactor", 0.5f, 2f, "Tempofaktor während der Tarnung");
            ambushDamageFactor = r.Float("ambushDamageFactor", 1f, 5f, "Überraschungsfaktor des ersten Angriffs");
            enemySearchSeconds = r.Float("enemySearchSeconds", 0f, 20f, "so lange suchen Gegner, die ihr Ziel verloren haben");
        }

        public override string Refusal(FloorState floor, Player player)
        {
            return player.Ability.IsCloaked && seconds - player.Ability.CloakLeft < minGainSeconds ? RefusalKeys.AlreadyActive : null;
        }

        public override void Execute(FloorContext c, Player player)
        {
            AbilityState state = player.Ability;
            state.CloakLeft = seconds;
            state.AmbushFactor = ambushDamageFactor;
            state.CloakSpeedFactor = speedFactor;
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (!npc.IsBoss && npc.IsStanding && npc.Brain.TargetId == player.Id)
                {
                    LoseTarget(c, npc, player);
                }
            }

            foreach (Prop prop in c.Floor.PropList)
            {
                if (prop.State.TargetId == player.Id)
                {
                    AttackDirector.CancelAll(c, prop.Id);
                    prop.State.TargetId = 0;
                }
            }

            c.Emit(new SimEvent(SimEventKind.AbilityUsed, player.Id, pos: player.Pos, key: player.Class.Id));
            c.Emit(new SimEvent(SimEventKind.CloakChanged, player.Id, pos: player.Pos, amount: seconds));
        }

        private void LoseTarget(FloorContext c, Npc npc, Player player)
        {
            AttackDirector.CancelAll(c, npc.Id);
            npc.Brain.TargetId = 0;
            npc.Brain.LastKnownPos = player.Pos;
            if (npc.Brain.Mood == NpcMood.Combat)
            {
                npc.Brain.Mood = NpcMood.Search;
                npc.Brain.MoodLeft = enemySearchSeconds;
            }
        }
    }

    /// <summary>Beendet die Tarnung. Jeder eigene Angriff ruft Break; das Ende der Zeit ruft es ebenso.</summary>
    internal static class Cloaking
    {
        public static void Break(FloorContext c, Player player)
        {
            AbilityState state = player.Ability;
            if (!state.IsCloaked && state.AmbushFactor == 1f && state.CloakSpeedFactor == 1f)
            {
                return;
            }

            state.CloakLeft = 0f;
            state.AmbushFactor = 1f;
            state.CloakSpeedFactor = 1f;
            c.Emit(new SimEvent(SimEventKind.CloakChanged, player.Id, pos: player.Pos));
        }
    }
}
