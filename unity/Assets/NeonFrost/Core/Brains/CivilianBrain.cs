using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Brains
{
    /// <summary>Passant: schlendert, flieht vor Gefahr und wird zum Zeugen, wenn die Brüder etwas verbrechen.</summary>
    internal sealed class CivilianBrain : Brain
    {
        private readonly bool reportsCrimes;

        public CivilianBrain(FieldReader r)
        {
            reportsCrimes = r.Bool("reportsCrimes", "meldet beobachtete Verbrechen");
        }

        public override bool ReportsCrimes => reportsCrimes;

        public override void Prepare(FloorContext c, Npc npc)
        {
            Chatter.Prepare(c, npc);
        }

        public override void Think(FloorContext c, Npc npc)
        {
            DangerSense.Look(c, npc);
            Chatter.Step(c, npc);
            CalmMoves.Step(c, npc);
        }
    }
}
