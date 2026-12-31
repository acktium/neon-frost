using NeonFrost.Core.Abilities;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Manche Tötung löst am Ort des Toten eine Explosion aus.</summary>
    internal sealed class KillExplosion : Passive
    {
        private readonly float chance;
        private readonly float radiusPx;
        private readonly float damage;

        public KillExplosion(FieldReader r)
        {
            chance = r.Float("chance", 0f, 1f, "Anteil der Tötungen");
            radiusPx = r.Float("radiusPx", 10f, 300f, "Radius");
            damage = r.Float("damage", 1f, 200f, "Explosivschaden");
        }

        public override void AfterKill(FloorContext c, Actor owner, PassiveSlot slot, Npc victim)
        {
            if (owner is Player player && c.Combat.Chance(chance))
            {
                Throwing.Explode(c, player, victim.Pos, radiusPx, damage);
            }
        }
    }
}
