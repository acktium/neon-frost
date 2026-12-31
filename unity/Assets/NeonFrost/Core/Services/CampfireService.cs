using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Stellt am Lagerfeuer die eine Frage der Rast und auf der Spitze die letzte, verbucht die Antwort im Stadtgedächtnis und
    /// lässt es auf der Ebene wirken.
    /// Wer dort einen Preis, eine Tat oder das Leben eines Gegners rechnet, fragt hier nach dem Faktor.
    /// </summary>
    internal static class CampfireService
    {
        /// <summary>Wahr, sobald die oberste Ebene geschafft ist: Dann bleibt nur noch die Abstimmung auf der Spitze.</summary>
        public static bool IsAtSummit(ContentDb content, RunState run)
        {
            return run.HighestFloorDone >= content.Tuning.Run.FloorCount;
        }

        /// <summary>
        /// Frage dieser Rast; null, wenn sie beantwortet ist oder die nächste Ebene schon einmal geschafft war. Sie folgt allein aus
        /// der Ebene, darum fragt auch ein Spielstand von früher richtig.
        /// </summary>
        public static CampfireQuestionDef QuestionOf(ContentDb content, RunState run)
        {
            if (IsAtSummit(content, run))
            {
                return run.Ending.Length == 0 ? content.Tuning.Endings.Summit : null;
            }

            if (run.Floor <= run.HighestFloorDone || run.City.DecisionFor(run.Floor) != null)
            {
                return null;
            }

            // Nach der ersten Ebene steht der Lauf schon auf der zweiten; dort beginnt die Reihe.
            const int FirstAskedFloor = 2;
            IReadOnlyList<CampfireQuestionDef> questions = content.Tuning.Campfire.Questions;
            return questions[System.Math.Max(0, run.Floor - FirstAskedFloor) % questions.Count];
        }

        /// <summary>Verbucht die Stimmen beider Brüder. Sind sie sich nicht einig, gilt die erste Antwort, und ihr
        /// Vertrauen leidet.</summary>
        public static CommandResult Decide(ContentDb content, RunState run, int bigVote, int smallVote)
        {
            CampfireQuestionDef question = QuestionOf(content, run);
            if (question == null || !IsAnswer(question, bigVote) || !IsAnswer(question, smallVote))
            {
                return CommandResult.Refused("stations.no_offer");
            }

            bool isAgreed = bigVote == smallVote;
            CampfireAnswerDef answer = question.Answers[isAgreed ? bigVote : 0];
            int change = CreditsOf(answer, run);
            run.Credits += change;
            run.Statistics.EarnedCredits += System.Math.Max(0, change);
            run.Statistics.SpentCredits += System.Math.Max(0, -change);
            Remember(content.Tuning.Campfire, run.City, question, isAgreed ? bigVote : 0, run.Floor, isAgreed);
            return CommandResult.Done;
        }

        /// <summary>Was die Antwort jetzt wirklich an Credits bringt; bezahlt wird höchstens, was da ist.</summary>
        public static int CreditsOf(CampfireAnswerDef answer, RunState run)
        {
            return System.Math.Max(-run.Credits, answer.Credits);
        }

        /// <summary>Trägt eine Antwort in ein Stadtgedächtnis ein; die Vorschau tut es mit einer Abschrift.</summary>
        public static void Remember(CampfireTuning tuning, CityMemory city, CampfireQuestionDef question, int answer, int floor,
            bool isAgreed)
        {
            // Volles Vertrauen, in Prozent gedacht.
            const int MostTrust = 100;
            CampfireAnswerDef trace = question.Answers[answer];
            city.Trust = Shift(tuning.Effects, city.Trust, trace.Trust);
            city.Resistance = Shift(tuning.Effects, city.Resistance, trace.Resistance);
            city.Festival = Shift(tuning.Effects, city.Festival, trace.Festival);
            city.Fear = Shift(tuning.Effects, city.Fear, trace.Fear);
            city.Ruin = Shift(tuning.Effects, city.Ruin, trace.Ruin);
            city.Gang = Shift(tuning.Effects, city.Gang, trace.Gang);
            city.Police = Shift(tuning.Effects, city.Police, trace.Police);
            city.BrotherTrust = MathUtil.Clamp(city.BrotherTrust + (isAgreed ? tuning.AgreeTrust : -tuning.QuarrelTrust), 0, MostTrust);
            city.Quarrels += isAgreed ? 0 : 1;
            city.DecisionList.Add(new CityDecision(question.Id, answer, floor, isAgreed));
        }

        /// <summary>Wirkung einer verbuchten Antwort; null ohne Antwort oder wenn es die Frage in den Inhalten nicht mehr gibt.</summary>
        public static CampfireAnswerDef AnswerOf(CampfireTuning tuning, CityDecision decision)
        {
            if (decision == null)
            {
                return null;
            }

            foreach (CampfireQuestionDef question in tuning.Questions)
            {
                if (string.Equals(question.Id, decision.Question, StringComparison.Ordinal))
                {
                    return question.Answers[decision.Answer];
                }
            }

            return null;
        }

        /// <summary>Beim Bau der Ebene: Leben für die Brüder, im Turm nur unten, und freies Geleit in den Revieren.</summary>
        public static void EnterFloor(FloorContext c)
        {
            CityEffects effects = EffectsOf(c);
            float gift = c.Floor.Stage == 1 ? effects.StartHealthFraction : 0f;
            foreach (Player player in c.Floor.PlayerList)
            {
                HealService.Initialize(player, player.Health + player.MaxHealth * gift, player.MaxHealth,
                    player.Shield, player.MaxShield);
            }

            foreach (GangCorner corner in c.Floor.Gangs.CornerList)
            {
                corner.Mood = effects.HasGangTruce ? GangMood.Friendly : corner.Mood;
            }
        }

        public static float PriceFactor(FloorContext c)
        {
            return EffectsOf(c).PriceFactor;
        }

        public static float CrimeHeatFactor(FloorContext c)
        {
            return EffectsOf(c).CrimeHeatFactor;
        }

        /// <summary>Faktor auf das Leben eines gewöhnlichen Gegners dieser Seite.</summary>
        public static float HealthFactor(FloorContext c, Faction faction)
        {
            return faction == Faction.Gang ? EffectsOf(c).GangHealthFactor : 1f;
        }

        private static CityEffects EffectsOf(FloorContext c)
        {
            return CityEffects.Of(c.Tuning.Campfire, c.Run.City, c.Floor.Number);
        }

        private static bool IsAnswer(CampfireQuestionDef question, int vote)
        {
            return vote >= 0 && vote < question.Answers.Count;
        }

        // Was schon jenseits der Null liegt, zieht ein Schritt in Gegenrichtung zurück; begrenzt ist es nach beiden Seiten.
        private static int Shift(CityEffectTuning tuning, int value, int change)
        {
            return MathUtil.Clamp(value + change, tuning.LowestValue, tuning.HighestValue);
        }
    }
}
