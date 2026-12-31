using NeonFrost.Core.Content;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.HitEffects
{
    /// <summary>
    /// Macht die Waffe zum Werkzeug gegen Wände und Türen, auch verriegelte. An Figuren tut die Wirkung nichts; den Schaden an
    /// der Kachel richtet WeaponTiles an.
    /// </summary>
    internal sealed class Breach : HitEffect
    {
        private readonly float tileDamage;

        public Breach(FieldReader r)
        {
            tileDamage = r.Float("tileDamage", 1f, 500f, "Schaden an einer Kachel je Treffer");
        }

        public override float TileDamage => tileDamage;

        public override void Apply(FloorContext c, in HitEffectInput input)
        {
        }
    }
}
