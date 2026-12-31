using NeonFrost.Core.Abilities;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Items
{
    /// <summary>
    /// Schlüsselkarte: öffnet ein Schloss an Tür oder Safe über die Aktionstaste (Pockets.TryTake), nicht über die Itemtaste.
    /// Dort lehnt sie ab und sagt, wo sie gebraucht wird; verbraucht wird nichts.
    /// </summary>
    internal sealed class UnlockUse : ItemUse
    {
        public override string Refusal(FloorState floor, Player player)
        {
            return RefusalKeys.UseAtLock;
        }

        public override void Execute(FloorContext c, Player player)
        {
        }
    }
}
