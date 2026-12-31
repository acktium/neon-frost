using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Systems
{
    /// <summary>Beschreibt, was eine Figur diesem Bruder gerade anbietet.</summary>
    internal readonly struct ServiceOffer
    {
        /// <summary>Textschlüssel der Beschriftung.</summary>
        public readonly string TextKey;

        public readonly int PriceCredits;

        /// <summary>Haltezeit; 0 heißt: ein Druck genügt.</summary>
        public readonly float Seconds;

        /// <summary>Textschlüssel des Grundes, warum es gerade nicht geht; leer, wenn es geht.</summary>
        public readonly string Refusal;

        /// <summary>Zahlen für die Erklärzeile, {n} und {m}: zum Beispiel wie viele Türen aufgehen, oder Ziele und Lohn.</summary>
        public readonly int Count;

        public readonly int Reward;

        public ServiceOffer(string textKey, int priceCredits = 0, float seconds = 0f, string refusal = "", int count = 0, int reward = 0)
        {
            TextKey = textKey;
            PriceCredits = priceCredits;
            Seconds = seconds;
            Refusal = refusal;
            Count = count;
            Reward = reward;
        }
    }

    /// <summary>
    /// Basis aller Dienste und Gespräche. TryOffer liest nur; den Preis zieht PersonInteraction ein, erst danach kommt Perform.
    /// Ein Dienst, der nichts bringt, wird nie verkauft: Dann steht im Angebot der Grund.
    /// </summary>
    internal abstract class StationService
    {
        public abstract bool TryOffer(FloorContext c, Player player, Npc npc, Station station, out ServiceOffer offer);

        /// <summary>Bezahlt ist schon.</summary>
        public abstract void Perform(FloorContext c, Player player, Npc npc, Station station);

        protected static bool IsKind(Station station, StationKind kind)
        {
            return station != null && station.Level.Kind == kind;
        }

        /// <summary>Figur sagt eine Zeile aus ihren Sprüchen oder einem anderen Eintrag.</summary>
        protected static void Say(FloorContext c, Npc npc, string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            c.Emit(new SimEvent(SimEventKind.Bark, npc.Id, pos: npc.Pos, amount: c.World.RangeInt(0, c.Content.Texts.All(key).Count),
                amount2: c.Tuning.Behavior.SpeechSeconds, key: key));
        }

        /// <summary>So lange steht eine Zeile in der Sprechblase.</summary>

        protected static bool Reject(out ServiceOffer offer)
        {
            offer = default;
            return false;
        }
    }

    /// <summary>Nennt alle Dienste; der erste, der etwas anbietet, gilt.</summary>
    internal static class StationServiceList
    {
        public static readonly IReadOnlyList<StationService> All = new StationService[]
        {
            new StationCaptive(),
            new StationShop(),
            new StationBar(),
            new StationDoc(),
            new StationArmorer(),
            new StationAmmo(),
            new StationJobs(),
            new StationMercenary(),
            new StationInformant(),
            new StationBribe(),
            new StationHobo(),
            new StationReindeer(),
            new StationSanta(),
            new StationSinger(),
            new StationSmallTalk(),
            new StationGang()
        };
    }
}
