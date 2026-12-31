using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Brains.BossAttacks
{
    /// <summary>
    /// Ansturm: Die Linie rastet in der Ansage ein, dann rennt der Boss sie entlang; gegen eine Wand ist er lange
    /// benommen.
    /// </summary>
    internal sealed class ChargeAttack : BossAttack
    {
        // Merker in AttackCounter: je Bruder "schon getroffen", dazu "gegen die Wand gelaufen".
        private const int WallBit = 4;

        private readonly float lockSeconds;
        private readonly float runSeconds;
        private readonly float speedPxPerSecond;
        private readonly float damage;
        private readonly float hitMarginPx;
        private readonly float knockbackPxPerSecond;
        private readonly float wallRecoverySeconds;

        public ChargeAttack(FieldReader r) : base(r)
        {
            lockSeconds = r.Float("lockSeconds", 0f, 5f, "Zeitpunkt in der Ansage, ab dem die Richtung feststeht");
            runSeconds = r.Float("runSeconds", 0.1f, 3f, "Dauer des Laufs");
            speedPxPerSecond = r.Float("speedPxPerSecond", 100f, 900f, "Lauftempo");
            damage = r.Float("damage", 1f, 200f, "Schaden");
            hitMarginPx = r.Float("hitMarginPx", 0f, 100f, "Trefferabstand über den Bossradius hinaus");
            knockbackPxPerSecond = r.Float("knockbackPxPerSecond", 0f, 2000f, "Rückstoß");
            wallRecoverySeconds = r.Float("wallRecoverySeconds", 0f, 10f, "Erholung nach einem Lauf gegen die Wand");
        }

        public override float RecoverySeconds(Npc boss)
        {
            return (boss.BossFight.AttackCounter & WallBit) != 0 ? wallRecoverySeconds : base.RecoverySeconds(boss);
        }

        public override void Announce(FloorContext c, Npc boss, Player target)
        {
            AnnounceShape(c, boss, target, AttackShape.Line, lockSeconds, speedPxPerSecond * runSeconds, boss.Radius + hitMarginPx);
        }

        public override bool Step(FloorContext c, Npc boss)
        {
            BossState fight = boss.BossFight;
            fight.AttackTimer += c.Dt;
            Vec2 wanted = fight.AttackDirection * (speedPxPerSecond * c.Dt);
            bool hasBroken = BossBreaker.Break(c, boss, fight.AttackDirection);
            Vec2 moved = MotionService.Move(c, boss, wanted);
            foreach (Player player in c.Floor.PlayerList)
            {
                int bit = 1 << (int)player.Brother;
                if ((fight.AttackCounter & bit) == 0 && player.IsStanding
                    && Vec2.Distance(player.Pos, boss.Pos) <= boss.Radius + hitMarginPx + player.Radius)
                {
                    fight.AttackCounter |= bit;
                    BossHits.Strike(c, boss, player, damage, DamageType.Blunt, knockbackPxPerSecond);
                }
            }

            if (!hasBroken && moved.Length < wanted.Length * 0.5f)
            {
                fight.AttackCounter |= WallBit;
                c.Emit(new SimEvent(SimEventKind.Shake, boss.Id, pos: boss.Pos, dir: fight.AttackDirection, amount: 1f));
                return true;
            }

            return fight.AttackTimer >= runSeconds;
        }
    }
}
