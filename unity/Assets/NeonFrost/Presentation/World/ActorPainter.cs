using System;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Malt alle Figuren: Schatten, Erkennungsring, Körper in Blickrichtung mit Laufbild, Waffe in der Hand, Zustände und
    /// Zeichen über dem Kopf. Er liest nur; Laufphase und Rückschlag stehen in ActorLooks.
    /// </summary>
    internal sealed class ActorPainter
    {
        // Schatten und Körper, nach dem Körperradius (Maße der Vorlage).
        private const float ShadowWidthPerRadius = 3.1f;
        private const float ShadowHeightPerRadius = 1.05f;
        private const float FlyingShadowFactor = 0.7f;

        internal const float HoverPx = 14f;
        private const float HoverSwayPx = 3f;
        private const float BobPx = 2f;
        private const float BreathPx = 0.7f;
        private const float LeanPerSpeed = 0.00022f;
        private const float MaxLeanRadians = 0.06f;

        // Körper federn beim Gehen und atmen im Stand; wer schleicht oder rollt, macht sich klein.
        private const float WalkSquash = 0.045f;
        private const float IdleSquash = 0.012f;
        private const float SneakSquash = 0.22f;
        private const float RollSquash = 0.16f;

        private const float CloakAlpha = 0.27f;
        private const float RollFramesPerSecond = 20f;
        private const int RollGhosts = 2;
        private const float RollGhostSeconds = 0.03f;
        private const float RollGhostAlpha = 0.16f;

        // Ein Bruder liegt bei gleichem Fußpunkt vor einem Gegner.
        private const float PlayerSortBonus = 0.1f;

        private static readonly Rgba DownedTint = new Rgba(255, 190, 190);

        private readonly HitLookTuning _hit;
        private readonly CharacterArt _art;
        private readonly ActorLooks _looks;
        private readonly ActorMarks _marks;
        private readonly HeadSigns _signs;
        private readonly WeaponInHand _hands;
        private readonly HideoutPainter _hideouts;
        private readonly SpriteRef _shadow;

        public ActorPainter(HitLookTuning hit, SpriteCatalog sprites, CharacterArt art, ActorLooks looks, ActorMarks marks,
            HideoutPainter hideouts)
        {
            _hit = hit;
            _art = art;
            _looks = looks;
            _marks = marks;
            _hideouts = hideouts;
            _signs = new HeadSigns(sprites);
            _hands = new WeaponInHand(art);
            _shadow = sprites.Find("fx/shadow");
        }

        public void Paint(PaintScene scene)
        {
            FloorState floor = scene.Floor;
            for (int i = 0; i < floor.Npcs.Count; i++)
            {
                Npc npc = floor.Npcs[i];
                ActorLook look = _looks.Find(npc.Id);
                if (look != null && scene.Reach.Contains(look.Pos) && !scene.Roofs.Hides(look.Pos))
                {
                    PaintNpc(scene, npc, look);
                }
            }

            for (int i = 0; i < floor.Players.Count; i++)
            {
                Player player = floor.Players[i];
                ActorLook look = _looks.Find(player.Id);
                if (look != null && scene.Reach.Contains(look.Pos))
                {
                    PaintPlayer(scene, player, look);
                }
            }
        }

        // Kurz und nie ganz weiß. Feuer und andere Dauerwirkungen zählen nicht, sonst zuckte die Figur in jedem Takt (W-10).
        private float FlashOf(Actor actor)
        {
            return _hit.FlashMax * MathUtil.Clamp01(1f - actor.SecondsSinceStruck / FlashSecondsOf(actor));
        }

        private float FlashSecondsOf(Actor actor)
        {
            return actor is Player ? _hit.PlayerFlashSeconds
                : actor.LastStrikeDamage >= _hit.BigHitDamage ? _hit.BigFlashSeconds : _hit.SmallFlashSeconds;
        }

        // Streckung (positiv) und Stauchung (negativ) aus Gang, Atem und dem letzten Treffer.
        private float SquashOf(Actor actor, ActorLook look, float time)
        {
            float calm = actor.IsFlying || actor.Status.IsDisabled ? 0f
                : look.IsMoving ? MathF.Sin(look.Phase * MathUtil.Pi) * WalkSquash
                : MathF.Sin(time * 2.2f + look.Id) * IdleSquash;
            float hitLeft = MathF.Max(0f, FlashSecondsOf(actor) - actor.SecondsSinceStruck);
            return calm - MathF.Min(_hit.SquashMax, hitLeft * _hit.SquashPerSecond);
        }

        // Hebt die Figur über den Boden: Schweben, Schrittwippen oder ruhiger Atem.
        private static float LiftOf(Actor actor, ActorLook look, float time)
        {
            if (actor.IsFlying)
            {
                return HoverPx + MathF.Sin(time * 4f + look.Id) * HoverSwayPx;
            }

            if (actor.Status.IsDisabled)
            {
                return 0f;
            }

            return look.IsMoving
                ? MathF.Abs(MathF.Sin(look.Phase * MathUtil.Pi * 0.5f)) * BobPx
                : MathF.Sin(time * 2.2f + look.Id) * BreathPx;
        }

        private void PaintNpc(PaintScene scene, Npc npc, ActorLook look)
        {
            CharacterPictures pictures = _art.Of(look.Character);
            Shadow(scene, npc, look.Pos);
            _marks.PaintNpcRing(scene, npc, look.Pos);
            var body = new BodyDraw
            {
                Pos = look.Pos, Facing = npc.Facing, Frame = look.IsMoving ? (int)look.Phase : 0,
                Lift = LiftOf(npc, look, scene.Time), Tint = StatusTint.Of(npc), Flash = FlashOf(npc), SortY = look.Pos.Y,
                Scale = look.Scale, Lean = Lean(npc), Squash = SquashOf(npc, look, scene.Time)
            };
            Body(scene, pictures, body);
            string weapon = npc.Enemy?.Attack?.Weapon;
            if (weapon != null && (npc.Brain.Mood == NpcMood.Combat || npc.Brain.Plan != null) && !npc.Status.IsDisabled)
            {
                _hands.Paint(scene, weapon, look, body, npc.Brain.Plan?.Direction ?? npc.Facing);
            }

            _marks.PaintStatus(scene, npc, look, body);
            _signs.Paint(scene, npc, look, pictures);
        }

        private void PaintPlayer(PaintScene scene, Player player, ActorLook look)
        {
            if (player.IsHidden)
            {
                _hideouts.Paint(scene, player);
                return;
            }

            CharacterPictures pictures = _art.Of(look.Character);
            _marks.PaintPlayerRing(scene, player, look.Pos);
            float sortY = look.Pos.Y + PlayerSortBonus;
            if (player.IsDowned)
            {
                scene.Canvas.Add(new SpriteDraw(pictures.Corpse, look.Pos + new Vec2(0f, -4f), pictures.CorpseSize,
                    SpriteLayer.Standing) { SortY = sortY, Color = DownedTint, Flip = Mirror(player.Facing) });
                return;
            }

            Shadow(scene, player, look.Pos);
            bool isRolling = player.Mode == PlayerMode.Rolling;
            Vec2 facing = isRolling ? player.Motion.RollDirection : player.Facing;
            var body = new BodyDraw
            {
                Pos = look.Pos, Facing = facing, SortY = sortY, Scale = 1f, Lean = Lean(player), Flash = FlashOf(player),
                Frame = isRolling ? (int)(player.ModeSeconds * RollFramesPerSecond) : look.IsMoving ? (int)look.Phase : 0,
                Lift = LiftOf(player, look, scene.Time), Tint = PlayerTint(player, scene.Time),
                Squash = SquashOf(player, look, scene.Time) - (isRolling ? RollSquash : player.Motion.IsSneaking ? SneakSquash : 0f)
            };
            if (isRolling)
            {
                Ghosts(scene, pictures, body, player.Velocity);
            }

            Body(scene, pictures, body);
            if (!isRolling && !player.Status.IsDisabled)
            {
                bool isSwinging = look.SwingLeft > 0f;
                string weapon = isSwinging ? look.SwingWeapon : player.Weapons.Active?.Def.Id ?? player.Weapons.Melee?.Id;
                _hands.Paint(scene, weapon, look, body, player.Facing);
            }

            _marks.PaintStatus(scene, player, look, body);
        }

        private static float Lean(Actor actor)
        {
            return MathUtil.Clamp((actor.Velocity.X + actor.Knockback.X) * LeanPerSpeed, -MaxLeanRadians, MaxLeanRadians);
        }

        private static SpriteFlip Mirror(Vec2 facing)
        {
            return facing.X < 0f ? SpriteFlip.Horizontal : SpriteFlip.None;
        }

        private static Rgba PlayerTint(Player player, float time)
        {
            Rgba tint = StatusTint.Of(player);
            if (player.Ability.IsCloaked)
            {
                return tint.Faded(CloakAlpha);
            }

            // Unverwundbar: ruhiges Atmen der Deckkraft statt Flackern.
            return player.InvulnerableLeft > 0f && player.Mode == PlayerMode.Free
                ? tint.Faded(0.78f + 0.22f * MathF.Sin(time * 14f))
                : tint;
        }

        private static void Body(PaintScene scene, CharacterPictures pictures, in BodyDraw body)
        {
            var size = new Vec2(pictures.Size.X * (1f - body.Squash * 0.7f), pictures.Size.Y * (1f + body.Squash)) * body.Scale;
            scene.Canvas.Add(new SpriteDraw(pictures.Frame(body.Facing, body.Frame), body.Pos + new Vec2(0f, -body.Lift), size,
                SpriteLayer.Standing)
            {
                SortY = body.SortY, Color = body.Tint, HitFlash = body.Flash, Rotation = body.Lean,
                Glow = body.Tint.A / 255f
            });
        }

        private static void Ghosts(PaintScene scene, CharacterPictures pictures, BodyDraw body, Vec2 velocity)
        {
            Vec2 pos = body.Pos;
            Rgba tint = body.Tint;
            for (int i = 1; i <= RollGhosts; i++)
            {
                body.Pos = pos - velocity * (RollGhostSeconds * i);
                body.Tint = tint.Faded(RollGhostAlpha / i);
                body.SortY -= 0.001f;
                Body(scene, pictures, body);
            }
        }

        private void Shadow(PaintScene scene, Actor actor, Vec2 pos)
        {
            float factor = actor.IsFlying ? FlyingShadowFactor : 1f;
            var size = new Vec2(actor.Radius * ShadowWidthPerRadius, actor.Radius * ShadowHeightPerRadius + 2f) * factor;
            Rgba tint = actor is Player player && player.Ability.IsCloaked ? Rgba.White.Faded(CloakAlpha) : Rgba.White;
            scene.Canvas.Add(new SpriteDraw(_shadow, pos + new Vec2(3f, 0f), size, SpriteLayer.Shadow) { Color = tint });
        }
    }

    /// <summary>Trägt, wie ein Körper in diesem Bild steht; Waffe und Zustände richten sich danach.</summary>
    internal struct BodyDraw
    {
        public Vec2 Pos;
        public Vec2 Facing;
        public int Frame;
        public float Lift;
        public Rgba Tint;
        public float Flash;
        public float SortY;
        public float Scale;
        public float Lean;

        /// <summary>Negativ: gestaucht (Rolle, Schleichen).</summary>
        public float Squash;
    }

    /// <summary>Wählt die Tönung einer Figur nach ihrem stärksten Zustand.</summary>
    internal static class StatusTint
    {
        private static readonly Rgba Frozen = new Rgba(130, 190, 255);
        private static readonly Rgba Chilled = new Rgba(180, 215, 255);
        private static readonly Rgba Burning = new Rgba(255, 205, 170);
        private static readonly Rgba Stunned = new Rgba(255, 245, 190);
        private static readonly Rgba Asleep = new Rgba(170, 170, 210);

        public static Rgba Of(Actor actor)
        {
            StatusState status = actor.Status;
            return status.Has(StatusKind.Frozen) ? Frozen : status.Has(StatusKind.Asleep) ? Asleep
                : status.Has(StatusKind.Stunned) ? Stunned : status.Has(StatusKind.Burning) ? Burning
                : status.Has(StatusKind.Chilled) || status.Has(StatusKind.Slowed) ? Chilled : Rgba.White;
        }
    }
}
