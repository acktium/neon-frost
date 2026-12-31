using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Abilities
{
    /// <summary>Bescherung: ein Fächer Sprenggeschenke nach vorn, Päckchen für die Brüder nach hinten.</summary>
    internal sealed class Gifts : Ability, IThrownEffect
    {
        private const int GiftBounces = 1;
        // Flugkörper und Lage der Päckchen hinter dem Werfer: nur Aussehen und Platz, keine Wirkung.
        private const float GiftRadiusPx = 6f;
        private const float PackDistancePx = 50f;
        private const float PackStepRadians = 1.2f;
        private const float PackRoomPx = 8f;

        private readonly int giftCount;
        private readonly float damage;
        private readonly float radiusPx;
        private readonly float stepDegrees;
        private readonly float speedPxPerSecond;
        private readonly float flightSeconds;
        private readonly int packCount;
        private readonly IReadOnlyList<string> packItems;

        public Gifts(FieldReader r)
        {
            giftCount = r.Int("giftCount", 1, 12, "Sprenggeschenke");
            damage = r.Float("damage", 1f, 300f, "Explosivschaden je Geschenk");
            radiusPx = r.Float("radiusPx", 10f, 300f, "Radius jeder Explosion");
            stepDegrees = r.Float("stepDegrees", 1f, 60f, "Winkel zwischen zwei Geschenken");
            speedPxPerSecond = r.Float("speedPxPerSecond", 50f, 1000f, "Wurftempo");
            flightSeconds = r.Float("flightSeconds", 0.1f, 5f, "Zeit bis zur Zündung");
            packCount = r.Int("packCount", 0, 10, "Päckchen hinter dem Bruder");
            packItems = r.KeyList("packItems", "pickups", 1, 20, "möglicher Inhalt der Päckchen, gleich wahrscheinlich");
        }

        public override string Refusal(FloorState floor, Player player)
        {
            return null;
        }

        public override void Execute(FloorContext c, Player player)
        {
            float step = stepDegrees * MathUtil.DegreesToRadians;
            for (int i = 0; i < giftCount; i++)
            {
                Throwing.Throw(c, player, this, new ThrowSpec
                {
                    Direction = player.Facing.Rotate((i - (giftCount - 1) * 0.5f) * step),
                    SpeedPxPerSecond = speedPxPerSecond,
                    FlightSeconds = flightSeconds,
                    Bounces = GiftBounces,
                    RadiusPx = GiftRadiusPx,
                    Color = c.Tuning.Feedback.ThrowExplosiveColor
                });
            }

            for (int i = 0; i < packCount; i++)
            {
                DropPack(c, player, (-player.Facing).Rotate((i - (packCount - 1) * 0.5f) * PackStepRadians));
            }

            c.Emit(new SimEvent(SimEventKind.AbilityUsed, player.Id, pos: player.Pos, dir: player.Facing, amount: radiusPx,
                key: player.Class.Id));
        }

        public void Land(FloorContext c, Player thrower, Vec2 pos)
        {
            Throwing.Explode(c, thrower, pos, radiusPx, damage);
        }

        private void DropPack(FloorContext c, Player player, Vec2 direction)
        {
            Vec2 pos = player.Pos + direction * PackDistancePx;
            bool isReachable = Collision.IsFree(c.Floor, pos, PackRoomPx) && LineOfSight.IsClear(c.Floor, player.Pos, pos);
            LootService.Drop(c, c.Loot.Pick(packItems), isReachable ? pos : player.Pos);
        }
    }
}
