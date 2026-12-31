using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>
    /// Tarnhaut: fast unsichtbar, bis der Träger nah ist, angreift oder getroffen wird. Ändert nur PassiveSet.Opacity; die
    /// Ansage seines Angriffs bleibt immer voll sichtbar.
    /// </summary>
    internal sealed class NearInvisible : Passive
    {
        private readonly float nearPx;
        private readonly float farOpacity;
        private readonly float nearOpacity;
        private readonly float hurtVisibleSeconds;

        public NearInvisible(FieldReader r)
        {
            nearPx = r.Float("nearPx", 20f, 600f, "Abstand, ab dem er sichtbar wird");
            farOpacity = r.Float("farOpacity", 0.02f, 1f, "Deckkraft in der Ferne");
            nearOpacity = r.Float("nearOpacity", 0.02f, 1f, "Deckkraft in der Nähe");
            hurtVisibleSeconds = r.Float("hurtVisibleSeconds", 0f, 5f, "so lange ist er nach einem Treffer ganz zu sehen");
        }

        public override void Install(FloorContext c, Actor owner, PassiveSlot slot, bool isNew)
        {
            owner.Passives.Opacity = farOpacity;
        }

        public override void Step(FloorContext c, Actor owner, PassiveSlot slot)
        {
            bool isExposed = owner.SecondsSinceHurt < hurtVisibleSeconds || AttackDirector.PlanOf(c.Floor, owner.Id) != null;
            owner.Passives.Opacity = isExposed ? 1f : IsBrotherNear(c.Floor, owner) ? nearOpacity : farOpacity;
        }

        private bool IsBrotherNear(FloorState floor, Actor owner)
        {
            foreach (Player player in floor.PlayerList)
            {
                if (Vec2.Distance(player.Pos, owner.Pos) <= nearPx)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
