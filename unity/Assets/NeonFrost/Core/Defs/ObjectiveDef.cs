using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Blocks;

namespace NeonFrost.Core.Defs
{
    /// <summary>Beschreibt eine Auftragsart: Texte, Lösungswege, Lohn und die Bedingung als Baustein.</summary>
    public sealed class ObjectiveDef : Def
    {
        private const string TargetPlaceholder = "target";

        private readonly IReadOnlyList<string> titlesMild;
        private readonly IReadOnlyList<string> descriptionsMild;

        public ObjectiveDef(DefReader reader) : base(reader.Id)
        {
            FieldReader r = reader.Fields;
            Name = r.Text("name", "Kurzname der Auftragsart");
            Titles = reader.DescribeList("titles", 1, 6, TargetPlaceholder, "Titel; {target} ist der Name des Ziels");
            Descriptions = reader.DescribeList("descriptions", 1, 6, TargetPlaceholder, "Beschreibungen");
            titlesMild = Mild(reader, "titlesMild", Titles, "Titel außerhalb des Winters, gleich viele wie titles; fehlt: dieselben");
            descriptionsMild = Mild(reader, "descriptionsMild", Descriptions,
                "Beschreibungen außerhalb des Winters, gleich viele wie descriptions; fehlt: dieselben");
            Ways = reader.DescribeList("ways", 1, 5, TargetPlaceholder, "Hinweise auf Lösungswege");
            RewardCredits = r.Int("rewardCredits", 0, 1000, "Lohn in Credits");
            RewardCreditsPerFloor = r.IntOr("rewardCreditsPerFloor", 0, 500, 0, "Lohn je Ebene zusätzlich");
            IsSide = r.BoolOr("side", false, "Nebenauftrag: der Aufzug wartet nicht auf ihn");
            Goal = reader.Block("goal", BlockFamily.Objective, "wann der Auftrag erledigt ist");
        }

        public string Name { get; }
        public IReadOnlyList<string> Titles { get; }
        public IReadOnlyList<string> Descriptions { get; }

        /// <summary>Titel zur Jahreszeit der Ebene.</summary>
        public IReadOnlyList<string> TitlesOf(Season season)
        {
            return season == Season.Winter ? Titles : titlesMild;
        }

        /// <summary>Beschreibungen zur Jahreszeit der Ebene.</summary>
        public IReadOnlyList<string> DescriptionsOf(Season season)
        {
            return season == Season.Winter ? Descriptions : descriptionsMild;
        }

        public IReadOnlyList<string> Ways { get; }
        public int RewardCredits { get; }
        public int RewardCreditsPerFloor { get; }

        /// <summary>Nebenauftrag: bringt Lohn, hält aber den Aufzug nicht auf.</summary>
        public bool IsSide { get; }

        public BlockSpec Goal { get; }

        private static IReadOnlyList<string> Mild(DefReader reader, string name, IReadOnlyList<string> winter, string description)
        {
            return reader.Fields.Has(name)
                ? reader.DescribeList(name, winter.Count, winter.Count, TargetPlaceholder, description) : winter;
        }
    }
}
