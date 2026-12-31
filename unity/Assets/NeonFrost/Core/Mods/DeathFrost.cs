using NeonFrost.Core.Abilities;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Kältewelle beim Tod: Wer nah steht, wird langsamer.</summary>
    internal sealed class DeathFrost : Passive
    {
        private readonly float radiusPx;
        private readonly float chillSeconds;

        public DeathFrost(FieldReader r)
        {
            radiusPx = r.Float("radiusPx", 10f, 300f, "Radius");
            chillSeconds = r.Float("chillSeconds", 0.1f, 10f, "Kälte in der Nähe");
        }

        public override void AfterDeath(FloorContext c, Npc owner, PassiveSlot slot)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                if (Vec2.Distance(player.Pos, owner.Pos) <= radiusPx)
                {
                    StatusService.Start(c, player, StatusKind.Chilled, chillSeconds, owner.Id, AbilityHit.SideOf(owner));
                }
            }
        }
    }
}
