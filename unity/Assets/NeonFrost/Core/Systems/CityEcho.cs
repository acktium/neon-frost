using System;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Lässt die Stadt auf die letzte Antwort am Lagerfeuer reagieren: zu Beginn der Ebene eine Nachricht und, nur wenn ein Preis
    /// sich wirklich ändert, sein Grund; später spricht ein Bewohner die Brüder einmal darauf an. Höhere Etagen wiederholen nichts.
    /// </summary>
    internal static class CityEcho
    {
        // Umrechnung eines Anteils in Prozent für den Text.
        private const float Percent = 100f;
        private const string Prefix = "campfire.";

        public static void Step(FloorContext c)
        {
            CityState state = c.Floor.City;
            bool isTold = c.Floor.Stage > 1 || state.IsNewsShown && state.IsFaceShown;
            if (isTold || c.Floor.Time < c.Tuning.Campfire.Effects.NewsSeconds)
            {
                return;
            }

            CityDecision decision = c.Run.City.DecisionFor(c.Floor.Number);
            if (!state.IsNewsShown)
            {
                state.IsNewsShown = true;
                state.IsFaceShown = decision == null;
                Announce(c, decision);
            }
            else if (WorldEventSystem.IsCalm(c) && FindSpeaker(c) is Npc speaker)
            {
                state.IsFaceShown = Barks.TrySay(c, speaker, KeyOf(decision, "_face"));
            }
        }

        private static void Announce(FloorContext c, CityDecision decision)
        {
            if (decision != null)
            {
                c.Notice(KeyOf(decision, "_news"));
            }

            float factor = CampfireService.PriceFactor(c);
            CityDecision reason = factor == 1f ? null : ReasonOf(c, isDear: factor > 1f);
            if (reason != null)
            {
                int percent = (int)MathF.Round(MathF.Abs(factor - 1f) * Percent);
                c.Emit(new Api.SimEvent(Api.SimEventKind.Notice, amount: 1f, amount2: percent,
                    key: c.TextOfSeason(KeyOf(reason, "_price"))));
            }
        }

        // Jüngste Antwort, die in diese Richtung zieht: Nur sie erklärt den Preis ehrlich.
        private static CityDecision ReasonOf(FloorContext c, bool isDear)
        {
            for (int i = c.Run.City.Decisions.Count - 1; i >= 0; i--)
            {
                CityDecision decision = c.Run.City.Decisions[i];
                CampfireAnswerDef answer = CampfireService.AnswerOf(c.Tuning.Campfire, decision);
                bool isPulling = answer != null && (isDear ? answer.ClosesShops && decision.Floor == c.Floor.Number || answer.Fear > 0
                    || answer.Gang > 0 : answer.Trust > 0 || answer.Festival > 0);
                if (isPulling)
                {
                    return decision;
                }
            }

            return null;
        }

        private static string KeyOf(CityDecision decision, string ending)
        {
            return Prefix + decision.Question + (decision.Answer == 0 ? "_first" : "_second") + ending;
        }

        private static Npc FindSpeaker(FloorContext c)
        {
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (!Chatter.IsResident(npc) || !npc.IsStanding || npc.Status.IsDisabled || npc.Brain.Mood != NpcMood.Calm)
                {
                    continue;
                }

                foreach (Player player in c.Floor.PlayerList)
                {
                    if (Vec2.Distance(npc.Pos, player.Pos) < c.Tuning.Campfire.Effects.FacePx && !player.IsHidden
                        && LineOfSight.IsClear(c.Floor, npc.Pos, player.Pos))
                    {
                        return npc;
                    }
                }
            }

            return null;
        }
    }
}
