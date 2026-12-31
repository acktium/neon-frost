using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Abilities
{
    /// <summary>
    /// Rammbock: läuft eine feste Zeit geradeaus und bricht, was im Weg steht. Jeden Gegner trifft er höchstens einmal.
    /// </summary>
    internal sealed class Charge : Ability
    {
        // So weit vor dem Körper bricht er durch, damit er nie an der Wand hängen bleibt.
        private const float ReachPx = 30f;

        // Schulterpunkte neben der Mitte; sonst bliebe er an der Ecke der Nachbarkachel hängen.
        private const float ShoulderShare = 0.8f;

        private readonly float seconds;
        private readonly float speedPxPerSecond;
        private readonly float damage;
        private readonly float hitMarginPx;
        private readonly float knockbackPxPerSecond;
        private readonly float propDamage;
        private readonly float invulnerableSeconds;
        private readonly float noiseRadiusPx;
        private readonly float exitPxPerSecond;

        public Charge(FieldReader r)
        {
            seconds = r.Float("seconds", 0.1f, 2f, "Dauer");
            speedPxPerSecond = r.Float("speedPxPerSecond", 200f, 1200f, "Tempo");
            damage = r.Float("damage", 0f, 300f, "Wucht je Gegner");
            hitMarginPx = r.Float("hitMarginPx", 0f, 100f, "Trefferabstand über den Gegnerradius hinaus");
            knockbackPxPerSecond = r.Float("knockbackPxPerSecond", 0f, 2000f, "Rückstoß");
            propDamage = r.Float("propDamage", 0f, 1000f, "Schaden an Props");
            invulnerableSeconds = r.Float("invulnerableSeconds", 0f, 3f, "Unverwundbarkeit");
            noiseRadiusPx = r.Float("noiseRadiusPx", 0f, 2000f, "Hörweite");
            exitPxPerSecond = r.Float("exitPxPerSecond", 0f, 1200f, "Tempo, mit dem er danach ausläuft");
        }

        public override string Refusal(FloorState floor, Player player)
        {
            return null;
        }

        public override void Execute(FloorContext c, Player player)
        {
            AbilityState state = player.Ability;
            state.ActiveLeft = seconds;
            state.Direction = player.Facing;
            state.HitList.Clear();
            player.InvulnerableLeft = MathF.Max(player.InvulnerableLeft, invulnerableSeconds);
            PlayerModes.Enter(player, PlayerMode.Ramming, seconds);
            NoiseService.Make(c, player.Pos, noiseRadiusPx, player.Id);
            c.Emit(new SimEvent(SimEventKind.AbilityUsed, player.Id, pos: player.Pos, dir: state.Direction,
                amount: speedPxPerSecond * seconds, key: player.Class.Id));
        }

        public override void Step(FloorContext c, Player player)
        {
            AbilityState state = player.Ability;
            if (state.ActiveLeft <= 0f)
            {
                return;
            }

            if (player.Mode != PlayerMode.Ramming)
            {
                state.ActiveLeft = 0f;
                return;
            }

            float time = MathF.Min(c.Dt, state.ActiveLeft);
            player.Facing = state.Direction;
            player.Velocity = state.Direction * speedPxPerSecond;
            BreakTiles(c, player);
            BreakProps(c, player);
            MotionService.Move(c, player, player.Velocity * time);
            HitActors(c, player);
            state.ActiveLeft -= time;
            player.ModeLeft = state.ActiveLeft;
            if (state.ActiveLeft <= 0f)
            {
                player.Velocity = state.Direction * exitPxPerSecond;
                PlayerModes.Leave(player);
            }
        }

        private static void BreakTiles(FloorContext c, Player player)
        {
            Vec2 ahead = player.Pos + player.Ability.Direction * ReachPx;
            Vec2 shoulder = player.Ability.Direction.Perpendicular * (player.Radius * ShoulderShare);
            for (int side = -1; side <= 1; side++)
            {
                Vec2 point = ahead + shoulder * side;
                int x = c.Map.ToTile(point.X);
                int y = c.Map.ToTile(point.Y);
                if (c.Map.IsSolid(x, y))
                {
                    TileService.Damage(c, x, y, HitRequest.Overkill, player.Id);
                }
            }
        }

        private void BreakProps(FloorContext c, Player player)
        {
            Vec2 ahead = player.Pos + player.Ability.Direction * ReachPx;
            foreach (Prop prop in c.Floor.PropList)
            {
                if (prop.HasBody && Vec2.Distance(prop.Body.ClosestPoint(ahead), ahead) <= player.Radius)
                {
                    PropDamageService.Damage(c, prop, propDamage, player.Id, SourceSide.Brother);
                }
            }
        }

        private void HitActors(FloorContext c, Player player)
        {
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.IsAlly || !npc.IsStanding || Vec2.Distance(npc.Pos, player.Pos) >= hitMarginPx + npc.Radius
                    || player.Ability.HitList.Contains(npc.Id))
                {
                    continue;
                }

                player.Ability.HitList.Add(npc.Id);
                Vec2 offset = npc.Pos - player.Pos;
                AbilityHit.Apply(c, npc, new HitRequest
                {
                    SourceId = player.Id,
                    Side = SourceSide.Brother,
                    Damage = damage,
                    Type = DamageType.Blunt,
                    Pos = npc.Pos,
                    Direction = offset.LengthSquared > 0f ? offset.Normalized : player.Ability.Direction,
                    Knockback = knockbackPxPerSecond
                });
            }
        }
    }
}
