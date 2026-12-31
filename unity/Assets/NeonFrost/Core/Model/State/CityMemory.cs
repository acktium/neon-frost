using System.Collections.Generic;

namespace NeonFrost.Core.Model
{
    /// <summary>
    /// Hält, was sich die Stadt in diesem Lauf über die Brüder merkt. Jede Antwort am Lagerfeuer verschiebt diese Werte; sie
    /// gehören zum Spielstand und beginnen mit jedem Lauf neu. Was daraus folgt, sagt CampfireService, wohin es führt, CityFate.
    /// </summary>
    public sealed class CityMemory
    {
        internal readonly List<CityDecision> DecisionList = new List<CityDecision>();

        public int Trust { get; internal set; }
        public int Resistance { get; internal set; }
        public int Festival { get; internal set; }
        public int Fear { get; internal set; }
        public int Ruin { get; internal set; }

        /// <summary>Macht der Gangs.</summary>
        public int Gang { get; internal set; }

        /// <summary>Wie genau die Polizei die Brüder kennt.</summary>
        public int Police { get; internal set; }

        /// <summary>Vertrauen der Brüder zueinander, 0 bis 100; einig steigt es, im Streit fällt es.</summary>
        public int BrotherTrust { get; internal set; }

        /// <summary>Wie oft sie sich am Feuer nicht einig wurden.</summary>
        public int Quarrels { get; internal set; }

        /// <summary>Alle Antworten dieses Laufs, die älteste zuerst.</summary>
        public IReadOnlyList<CityDecision> Decisions => DecisionList;

        /// <summary>Antwort, die unmittelbar vor dieser Ebene fiel; null ohne.</summary>
        public CityDecision DecisionFor(int floor)
        {
            for (int i = DecisionList.Count - 1; i >= 0; i--)
            {
                if (DecisionList[i].Floor == floor)
                {
                    return DecisionList[i];
                }
            }

            return null;
        }

        /// <summary>Abschrift, um eine Antwort in Gedanken durchzuspielen.</summary>
        internal CityMemory Copy()
        {
            var copy = new CityMemory
            {
                Trust = Trust, Resistance = Resistance, Festival = Festival, Fear = Fear, Ruin = Ruin, Gang = Gang, Police = Police,
                BrotherTrust = BrotherTrust, Quarrels = Quarrels
            };
            copy.DecisionList.AddRange(DecisionList);
            return copy;
        }
    }

    /// <summary>Hält eine Antwort am Lagerfeuer.</summary>
    public sealed class CityDecision
    {
        internal CityDecision(string question, int answer, int floor, bool isAgreed)
        {
            Question = question;
            Answer = answer;
            Floor = floor;
            IsAgreed = isAgreed;
        }

        /// <summary>Kennung der Frage.</summary>
        public string Question { get; }

        /// <summary>0 für die erste, 1 für die zweite Antwort.</summary>
        public int Answer { get; }

        /// <summary>Ebene, die danach kam.</summary>
        public int Floor { get; }

        /// <summary>Falsch, wenn die Brüder stritten und darum die erste Antwort galt.</summary>
        public bool IsAgreed { get; }
    }
}
