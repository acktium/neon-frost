using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>
    /// Hält die Fragen am Lagerfeuer und das Stadtgedächtnis: was jede Antwort hinterlässt und ab wann es wirkt. Datei:
    /// tuning/campfire.json. Die Anzeige rechnet mit denselben Zahlen; darum verspricht keine Antwort zu viel (W-19).
    /// </summary>
    public sealed class CampfireTuning
    {
        internal CampfireTuning(FieldReader r)
        {
            QuarrelSeconds = r.Float("quarrelSeconds", 1f, 60f, "so lange dürfen sich uneinige Brüder noch umentscheiden");
            BrotherTrustStart = r.Int("brotherTrustStart", 0, 100, "Vertrauen der Brüder zu Beginn eines Laufs");
            AgreeTrust = r.Int("agreeTrust", 0, 100, "so viel Vertrauen bringt eine einige Antwort");
            QuarrelTrust = r.Int("quarrelTrust", 0, 100, "so viel Vertrauen kostet ein Streit");
            Effects = new CityEffectTuning(r.Object("effects", "ab wann die Werte der Stadt auf einer Ebene wirken"));
            var questions = new List<CampfireQuestionDef>();
            foreach (FieldReader question in r.ObjectList("questions", 1, 20, "Fragen der Reihe nach, eine je Rast"))
            {
                questions.Add(new CampfireQuestionDef(question));
            }

            Questions = questions;
        }

        public float QuarrelSeconds { get; }
        public int BrotherTrustStart { get; }
        public int AgreeTrust { get; }
        public int QuarrelTrust { get; }
        public CityEffectTuning Effects { get; }
        public IReadOnlyList<CampfireQuestionDef> Questions { get; }
    }

    /// <summary>Hält Grenzen und Schwellen des Stadtgedächtnisses und die Stärke seiner Folgen.</summary>
    public sealed class CityEffectTuning
    {
        internal CityEffectTuning(FieldReader r)
        {
            LowestValue = r.Int("lowestValue", -100, 0, "tiefster Stand eines Wertes");
            HighestValue = r.Int("highestValue", 1, 100, "höchster Stand eines Wertes");
            DearFromFear = r.Int("dearFromFear", 1, 100, "ab so viel Angst wird alles teurer");
            DearFromGang = r.Int("dearFromGang", 1, 100, "ab so viel Macht der Gangs wird alles teurer");
            DearFactor = r.Float("dearFactor", 1f, 3f, "Faktor auf die Preise bei Angst, mächtigen Gangs oder dunklen Läden");
            CheapFromTrust = r.Int("cheapFromTrust", 1, 100, "ab so viel Vertrauen wird alles billiger");
            CheapFromFestival = r.Int("cheapFromFestival", 1, 100, "ab so viel Fest wird alles billiger");
            CheapFactor = r.Float("cheapFactor", 0.2f, 1f, "Faktor auf die Preise bei Vertrauen oder Fest");
            HealFromResistance = r.Int("healFromResistance", 1, 100, "ab so viel Widerstand versorgen Bewohner die Brüder");
            HealFraction = r.Float("healFraction", 0f, 1f, "Lebensanteil dafür zu Beginn jeder Ebene");
            StrongFromGang = r.Int("strongFromGang", 1, 100, "ab so viel Macht haben die Gangs mehr Leben");
            GangHealthFactor = r.Float("gangHealthFactor", 1f, 3f, "Faktor auf ihr Leben");
            WatchedFromPolice = r.Int("watchedFromPolice", 1, 100, "ab so viel Wissen der Polizei zählen Taten mehr");
            WatchedHeatFactor = r.Float("watchedHeatFactor", 1f, 3f, "Faktor auf die Hitze jeder Tat dann");
            UnknownToPolice = r.Int("unknownToPolice", -100, 0, "bis zu diesem Stand hat sie die Spur verloren");
            UnknownHeatFactor = r.Float("unknownHeatFactor", 0f, 1f, "Faktor auf die Hitze jeder Tat dann");
            NewsSeconds = r.Float("newsSeconds", 0f, 60f, "so lange nach der Ankunft kommt die Nachricht zur letzten Antwort");
            FacePx = r.Float("facePx", 50f, 2000f, "so nah spricht ein Bewohner die Brüder auf ihre letzte Antwort an");
        }

        public int LowestValue { get; }
        public int HighestValue { get; }
        public int DearFromFear { get; }
        public int DearFromGang { get; }
        public float DearFactor { get; }
        public int CheapFromTrust { get; }
        public int CheapFromFestival { get; }
        public float CheapFactor { get; }
        public int HealFromResistance { get; }
        public float HealFraction { get; }
        public int StrongFromGang { get; }
        public float GangHealthFactor { get; }
        public int WatchedFromPolice { get; }
        public float WatchedHeatFactor { get; }
        public int UnknownToPolice { get; }
        public float UnknownHeatFactor { get; }
        public float NewsSeconds { get; }
        public float FacePx { get; }
    }

    /// <summary>Beschreibt eine Frage mit zwei Antworten; die Texte dazu stehen in texts/campfire.json unter ihrer Kennung.</summary>
    public sealed class CampfireQuestionDef
    {
        internal CampfireQuestionDef(FieldReader r)
        {
            Id = r.Text("id", "Kennung; danach heißen auch ihre Texte in texts/campfire.json");
            Answers = new[]
            {
                new CampfireAnswerDef(r.Object("first", "erste Antwort; sie gilt auch, wenn sich die Brüder nicht einigen")),
                new CampfireAnswerDef(r.Object("second", "zweite Antwort"))
            };
        }

        public string Id { get; }

        /// <summary>Immer genau zwei.</summary>
        public IReadOnlyList<CampfireAnswerDef> Answers { get; }
    }

    /// <summary>Hält die Wirkung einer Antwort: Credits sofort, Leben und Ausnahmen auf der nächsten Ebene, Spuren für den Lauf.</summary>
    public sealed class CampfireAnswerDef
    {
        internal CampfireAnswerDef(FieldReader r)
        {
            Credits = r.IntOr("credits", -1000, 1000, 0, "Credits sofort; negativ kostet, aber nie mehr, als da ist");
            HealthFraction = r.FloatOr("healthFraction", 0f, 1f, 0f, "Lebensanteil, den jeder zu Beginn der nächsten Ebene dazubekommt");
            HasGangTruce = r.BoolOr("gangTruce", false, "Gangs mit Revier geben auf der nächsten Ebene freies Geleit");
            ClosesShops = r.BoolOr("closesShops", false, "Läden sind auf der nächsten Ebene dunkel und darum teurer");
            Trust = Trace(r, "trust", "Vertrauen der Bewohner");
            Resistance = Trace(r, "resistance", "Widerstand gegen den Tower");
            Festival = Trace(r, "festival", "Fest auf den Straßen");
            Fear = Trace(r, "fear", "Angst");
            Ruin = Trace(r, "ruin", "Zerstörung");
            Gang = Trace(r, "gang", "Macht der Gangs");
            Police = Trace(r, "police", "Wissen der Polizei");
        }

        public int Credits { get; }
        public float HealthFraction { get; }
        public bool HasGangTruce { get; }
        public bool ClosesShops { get; }
        public int Trust { get; }
        public int Resistance { get; }
        public int Festival { get; }
        public int Fear { get; }
        public int Ruin { get; }
        public int Gang { get; }
        public int Police { get; }

        private static int Trace(FieldReader r, string name, string what)
        {
            return r.IntOr(name, -10, 10, 0, "Spur: " + what);
        }
    }
}
