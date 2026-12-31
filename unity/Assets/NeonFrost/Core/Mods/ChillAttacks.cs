using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Treffer kühlen das Opfer: Es läuft eine Weile langsamer.</summary>
    internal sealed class ChillAttacks : Passive
    {
        private readonly float chillSeconds;

        public ChillAttacks(FieldReader r)
        {
            chillSeconds = r.Float("chillSeconds", 0.1f, 10f, "Kälte je Treffer");
        }

        public override void AfterHitDealt(FloorContext c, Actor owner, PassiveSlot slot, Actor target, in HitRequest request,
            in HitResult result)
        {
            if (result.IsApplied && (request.Flags & HitFlags.OverTime) == 0)
            {
                StatusService.Start(c, target, StatusKind.Chilled, chillSeconds, owner.Id, request.Side);
            }
        }
    }
}
