using System;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Heilt langsam, wenn eine Weile kein Treffer kam, bis zu einem Anteil des höchsten Lebens.</summary>
    internal sealed class Regenerate : Passive
    {
        private readonly float delaySeconds;
        private readonly float healthPerSecond;
        private readonly float maxHealthFraction;

        public Regenerate(FieldReader r)
        {
            delaySeconds = r.Float("delaySeconds", 0f, 60f, "Zeit ohne Treffer");
            healthPerSecond = r.Float("healthPerSecond", 0.1f, 20f, "Lebenspunkte je Sekunde");
            maxHealthFraction = r.Float("maxHealthFraction", 0.05f, 1f, "heilt höchstens bis zu diesem Lebensanteil");
        }

        public override void Step(FloorContext c, Actor owner, PassiveSlot slot)
        {
            float missing = owner.MaxHealth * maxHealthFraction - owner.Health;
            if (!owner.IsStanding || owner.SecondsSinceHurt < delaySeconds || missing <= 0f)
            {
                slot.Timer = 0f;
                return;
            }

            float due = Trickle.Due(c, slot, healthPerSecond);
            if (due > 0f)
            {
                HealService.Heal(c, owner, MathF.Min(due, missing), owner.Id);
            }
        }
    }
}
