using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Zeigt Gegner durch Wände. Der Kern hinterlegt nur die Größe des Rechtecks; gezeichnet wird im Bild.</summary>
    internal sealed class EnemySense : Passive
    {
        private readonly float halfWidthPx;
        private readonly float halfHeightPx;

        public EnemySense(FieldReader r)
        {
            halfWidthPx = r.Float("halfWidthPx", 50f, 2000f, "Sichtweite nach links und rechts");
            halfHeightPx = r.Float("halfHeightPx", 50f, 2000f, "Sichtweite nach oben und unten");
        }

        public override void Install(FloorContext c, Actor owner, PassiveSlot slot, bool isNew)
        {
            owner.Passives.SenseHalfSizePx = new Vec2(halfWidthPx, halfHeightPx);
        }
    }
}
