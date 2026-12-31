using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Brains
{
    /// <summary>Personal: steht an seiner Station, flieht bei Gefahr und kommt danach zurück. Den Handel führt Interactions.</summary>
    internal sealed class ServiceBrain : Brain
    {
        private readonly ServiceKind service;

        public ServiceBrain(FieldReader r)
        {
            service = r.Enum<ServiceKind>("service", "Angebot");
        }

        /// <summary>Was diese Person anbietet; auf der Flucht bietet sie nichts an.</summary>
        public ServiceKind Service => service;

        public override bool ReportsCrimes => true;

        public override void Prepare(FloorContext c, Npc npc)
        {
            Chatter.Prepare(c, npc);
        }

        public override void Think(FloorContext c, Npc npc)
        {
            DangerSense.Look(c, npc);
            Chatter.Step(c, npc);
            if (npc.Brain.Mood == NpcMood.Calm && CalmMoves.GoHome(c, npc))
            {
                npc.Facing = Math.Vec2.FromAngle(npc.Origin.FacingRadians);
                return;
            }

            if (npc.Brain.Mood != NpcMood.Calm)
            {
                CalmMoves.Step(c, npc);
            }
        }
    }
}
