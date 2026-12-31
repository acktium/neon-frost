using NeonFrost.Core.Abilities;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Items
{
    /// <summary>Molotow: zerplatzt am Ende des Flugs zu einem Feuerteppich.</summary>
    internal sealed class ThrowFire : ItemUse, IThrownEffect
    {
        private const string BottleSound = "glass";

        private readonly float radiusPx;
        private readonly float seconds;
        private readonly float throwSpeedPxPerSecond;
        private readonly float flightSeconds;
        private readonly int bounces;

        public ThrowFire(FieldReader r)
        {
            radiusPx = r.Float("radiusPx", 10f, 300f, "Radius des Feuers");
            seconds = r.Float("seconds", 0.5f, 30f, "Brenndauer des Teppichs");
            throwSpeedPxPerSecond = r.Float("throwSpeedPxPerSecond", 50f, 1000f, "Wurftempo");
            flightSeconds = r.Float("flightSeconds", 0.1f, 5f, "Flugzeit bis zur Zündung");
            bounces = r.Int("bounces", 0, 10, "Abpraller");
        }

        public override string Refusal(FloorState floor, Player player)
        {
            return null;
        }

        public override void Execute(FloorContext c, Player player)
        {
            ItemThrow.Execute(c, player, this, throwSpeedPxPerSecond, flightSeconds, bounces, c.Tuning.Feedback.ThrowFireColor);
        }

        public void Land(FloorContext c, Player thrower, Vec2 pos)
        {
            // Erst zerspringt die Flasche, dann brennt es.
            c.Emit(new SimEvent(SimEventKind.Sound, thrower.Id, pos: pos, amount: 1f, key: BottleSound));
            ZoneService.StartFire(c, pos, radiusPx, seconds, thrower.Id, SourceSide.Brother);
        }
    }
}
