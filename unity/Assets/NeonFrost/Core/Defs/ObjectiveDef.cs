using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Blocks;

namespace NeonFrost.Core.Defs
{
    /// <summary>Beschreibt eine Auftragsart: Texte, Lösungswege, Lohn und die Bedingung als Baustein.</summary>
    public sealed class ObjectiveDef : Def
    {
        private const string TargetPlaceholder = "target";

        public ObjectiveDef(DefReader reader) : base(reader.Id)
        {
            FieldReader r = reader.Fields;
            Name = r.Text("name", "Kurzname der Auftragsart");
            Titles = reader.DescribeList("titles", 1, 6, TargetPlaceholder, "Titel; {target} ist der Name des Ziels");
            Descriptions = reader.DescribeList("descriptions", 1, 6, TargetPlaceholder, "Beschreibungen");
            Ways = reader.DescribeList("ways", 1, 5, TargetPlaceholder, "Hinweise auf Lösungswege");
            RewardCredits = r.Int("rewardCredits", 0, 1000, "Lohn in Credits");
            RewardCreditsPerFloor = r.IntOr("rewardCreditsPerFloor", 0, 500, 0, "Lohn je Ebene zusätzlich");
            IsSide = r.BoolOr("side", false, "Nebenauftrag: der Aufzug wartet nicht auf ihn");
            Goal = reader.Block("goal", BlockFamily.Objective, "wann der Auftrag erledigt ist");
        }

        public string Name { get; }
        public IReadOnlyList<string> Titles { get; }
        public IReadOnlyList<string> Descriptions { get; }
        public IReadOnlyList<string> Ways { get; }
        public int RewardCredits { get; }
        public int RewardCreditsPerFloor { get; }

        /// <summary>Nebenauftrag: bringt Lohn, hält aber den Aufzug nicht auf.</summary>
        public bool IsSide { get; }

        public BlockSpec Goal { get; }
    }
}
