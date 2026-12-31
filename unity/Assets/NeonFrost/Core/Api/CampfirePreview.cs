using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Api
{
    /// <summary>Sagt voraus, was eine Antwort am Lagerfeuer bringt und was danach auf der nächsten Ebene gilt.</summary>
    public readonly struct CampfireOutlook
    {
        /// <summary>Credits, die sofort dazukommen oder abgehen; abgehen kann nie mehr, als da ist.</summary>
        public readonly int Credits;

        public readonly float StartHealthFraction;
        public readonly float PriceFactor;
        public readonly float CrimeHeatFactor;

        /// <summary>1, wenn auf der nächsten Ebene gar keine Gang steht.</summary>
        public readonly float GangHealthFactor;

        public readonly bool HasGangTruce;

        internal CampfireOutlook(int credits, in CityEffects effects, bool hasGang)
        {
            Credits = credits;
            StartHealthFraction = effects.StartHealthFraction;
            PriceFactor = effects.PriceFactor;
            CrimeHeatFactor = effects.CrimeHeatFactor;
            GangHealthFactor = hasGang ? effects.GangHealthFactor : 1f;
            HasGangTruce = effects.HasGangTruce;
        }
    }

    /// <summary>Sagt der Rast, welche Frage ansteht und was jede Antwort bewirkt; ändert nichts.</summary>
    public static class CampfirePreview
    {
        /// <summary>Offene Frage dieser Rast oder auf der Spitze; null, wenn es keine gibt oder sie beantwortet ist.</summary>
        public static CampfireQuestionDef QuestionOf(GameSession session)
        {
            return session.Phase == SessionPhase.Rest || session.Phase == SessionPhase.Summit
                ? CampfireService.QuestionOf(session.Content, session.Run) : null;
        }

        /// <summary>Folgen einer Antwort, gerechnet mit denselben Funktionen wie das Spiel.</summary>
        public static CampfireOutlook OutlookOf(GameSession session, CampfireQuestionDef question, int answer)
        {
            RunState run = session.Run;
            CampfireTuning tuning = session.Content.Tuning.Campfire;
            CityMemory city = run.City.Copy();
            CampfireService.Remember(tuning, city, question, answer, run.Floor, isAgreed: true);
            return new CampfireOutlook(CampfireService.CreditsOf(question.Answers[answer], run),
                CityEffects.Of(tuning, city, run.Floor), HasGang(session));
        }

        private static bool HasGang(GameSession session)
        {
            foreach (LevelSpawn spawn in session.Content.Levels[session.Run.Level].Spawns)
            {
                if (session.Content.Enemies.Contains(spawn.Kind) && session.Content.Enemies[spawn.Kind].Faction == Faction.Gang)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
