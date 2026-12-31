using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Direkte Treffer bremsen und frieren manchmal ein; Bosse und Cyberpsychos werden dann nur länger gebremst.</summary>
    internal sealed class FrostHits : Passive
    {
        private readonly float slowSeconds;
        private readonly float bossSlowSeconds;
        private readonly float speedFactor;
        private readonly float freezeChance;
        private readonly float freezeSeconds;

        public FrostHits(FieldReader r)
        {
            slowSeconds = r.Float("slowSeconds", 0.1f, 10f, "Dauer der Bremse");
            bossSlowSeconds = r.Float("bossSlowSeconds", 0f, 10f, "Dauer der Bremse bei Bossen und Cyberpsychos");
            speedFactor = r.Float("speedFactor", 0.1f, 1f, "Tempofaktor des Ziels");
            freezeChance = r.Float("freezeChance", 0f, 1f, "Anteil der Treffer, die einfrieren");
            freezeSeconds = r.Float("freezeSeconds", 0f, 10f, "Dauer des Einfrierens");
        }

        public override void AfterHitDealt(FloorContext c, Actor owner, PassiveSlot slot, Actor target, in HitRequest request,
            in HitResult result)
        {
            bool isDirect = (request.Flags & (HitFlags.OverTime | HitFlags.Explosion)) == 0;
            if (!isDirect || !result.IsApplied || !(target is Npc npc) || !npc.IsStanding)
            {
                return;
            }

            // Kältewaffen frieren schon selbst ein; hier käme sonst ein zweiter Wurf dazu.
            bool isProc = request.Type != DamageType.Cryo && c.Combat.Chance(freezeChance);
            bool isTough = npc.IsBoss || npc.Faction == Faction.Psycho;
            if (isProc && !isTough)
            {
                StatusService.Start(c, npc, StatusKind.Frozen, freezeSeconds, owner.Id, request.Side);
            }

            float seconds = isProc && isTough ? bossSlowSeconds : slowSeconds;
            StatusService.StartWithStrength(c, npc, StatusKind.Slowed, seconds, speedFactor, owner.Id, request.Side);
        }
    }
}
