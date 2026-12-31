using System;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Eigener Schild, der ohne Treffer nachlädt. Für Brüder und Elitegegner derselbe Baustein.</summary>
    internal sealed class ShieldEmitter : Passive
    {
        private readonly float shield;
        private readonly float delaySeconds;
        private readonly float shieldPerSecond;

        public ShieldEmitter(FieldReader r)
        {
            shield = r.Float("shield", 1f, 200f, "Schildpunkte");
            delaySeconds = r.Float("delaySeconds", 0f, 60f, "Zeit ohne Treffer bis zum Nachladen");
            shieldPerSecond = r.Float("shieldPerSecond", 0.1f, 100f, "Schildpunkte je Sekunde");
        }

        public override void Install(FloorContext c, Actor owner, PassiveSlot slot, bool isNew)
        {
            // Frisch eingebaut ist er voll; beim Wiederaufbau setzt LoadoutService den mitgebrachten Schild.
            float now = isNew ? MathF.Max(owner.Shield, shield) : owner.Shield;
            HealService.Initialize(owner, owner.Health, owner.MaxHealth, now, MathF.Max(owner.MaxShield, shield));
        }

        public override void Step(FloorContext c, Actor owner, PassiveSlot slot)
        {
            if (!owner.IsStanding || owner.SecondsSinceHurt < delaySeconds || owner.Shield >= shield)
            {
                slot.Timer = 0f;
                return;
            }

            float due = Trickle.Due(c, slot, shieldPerSecond);
            if (due > 0f)
            {
                HealService.AddShield(c, owner, due, shield, owner.Id);
            }
        }
    }
}
