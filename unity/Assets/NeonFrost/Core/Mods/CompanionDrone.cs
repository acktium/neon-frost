using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Weapons;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Mods
{
    /// <summary>
    /// Begleitdrohne: schießt von selbst auf den nächsten feindlichen Gegner in Sicht. Ihre Schüsse zählen als Verbündete,
    /// treffen also nie den Bruder und nie Unbeteiligte.
    /// </summary>
    internal sealed class CompanionDrone : Passive
    {
        // Größe und Lautstärke der kleinen Kugel; die Weite bekommt Vorrat, damit sie auch weichende Ziele erreicht.
        private const float BulletRadiusPx = 4f;
        private const float RangeReserveFactor = 1.3f;
        private const float SoundLevel = 0.625f;

        private readonly float damage;
        private readonly float intervalSeconds;
        private readonly float retrySeconds;
        private readonly float rangePx;
        private readonly float speedPxPerSecond;

        public CompanionDrone(FieldReader r)
        {
            damage = r.Float("damage", 1f, 50f, "Schaden je Schuss");
            intervalSeconds = r.Float("intervalSeconds", 0.1f, 5f, "Abstand der Schüsse");
            retrySeconds = r.Float("retrySeconds", 0.05f, 5f, "neue Zielsuche, wenn keines da ist");
            rangePx = r.Float("rangePx", 50f, 1000f, "Reichweite mit Sichtlinie");
            speedPxPerSecond = r.Float("speedPxPerSecond", 50f, 2000f, "Geschosstempo");
        }

        public override void Install(FloorContext c, Actor owner, PassiveSlot slot, bool isNew)
        {
            slot.Timer = intervalSeconds;
        }

        public override void Step(FloorContext c, Actor owner, PassiveSlot slot)
        {
            slot.Timer -= c.Dt;
            if (slot.Timer > 0f || !owner.IsStanding)
            {
                return;
            }

            Npc target = FindTarget(c, owner);
            slot.Timer += target == null ? retrySeconds : intervalSeconds;
            if (target != null)
            {
                Shoot(c, owner, (target.Pos - owner.Pos).Normalized);
            }
        }

        private Npc FindTarget(FloorContext c, Actor owner)
        {
            Npc best = null;
            float bestDistance = rangePx;
            foreach (Npc npc in c.Floor.NpcList)
            {
                float distance = Vec2.Distance(npc.Pos, owner.Pos);
                if (npc.IsStanding && distance <= bestDistance && FactionRules.IsHostileToBrothers(c, npc)
                    && LineOfSight.IsClear(c.Floor, owner.Pos, npc.Pos))
                {
                    best = npc;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private void Shoot(FloorContext c, Actor owner, Vec2 direction)
        {
            Vec2 start = Muzzle.Find(c, owner.Pos, direction);
            var projectile = new Projectile(c.Floor.NextId())
            {
                Pos = start,
                PrevPos = start,
                Velocity = direction * speedPxPerSecond,
                Radius = BulletRadiusPx,
                Sprite = "fx/bullet_small",
                Color = c.Tuning.Feedback.DroneBulletColor
            };
            projectile.State.SourceId = owner.Id;
            projectile.State.Side = SourceSide.Ally;
            projectile.State.Damage = damage;
            projectile.State.DamageType = DamageType.Energy;
            projectile.State.RangeLeft = rangePx * RangeReserveFactor;
            c.Floor.NewProjectiles.Add(projectile);
            c.Emit(new SimEvent(SimEventKind.Sound, owner.Id, pos: owner.Pos, amount: SoundLevel, key: "turret_shot"));
        }
    }
}
