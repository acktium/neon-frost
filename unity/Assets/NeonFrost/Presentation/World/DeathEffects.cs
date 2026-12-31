using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Zeigt einen Tod: Der Körper fliegt um so weiter, je stärker der letzte Treffer schob, aber nie in eine Wand und nie bei
    /// Bossen. Roboter zerplatzen; hat ein Bruder den Gegner besiegt, bestätigt es ein heller Ring.
    /// </summary>
    internal sealed class DeathEffects
    {
        private const float ChestPx = 14f;
        private const float RobotFlashRadiusPx = 180f;
        private const int BloodPictures = 3;
        private const int TrailSprays = 3;
        private const float ConfirmRingPx = 30f;
        private const float ConfirmAboveFootPx = 12f;
        private const float ConfirmLightPx = 120f;

        private static readonly Rgba RobotLight = new Rgba(255, 190, 100);
        private static readonly Rgba RobotRing = new Rgba(255, 200, 120);
        private static readonly Rgba Blood = new Rgba(190, 22, 34);
        private static readonly Rgba Spark = new Rgba(255, 225, 150);
        private static readonly Rgba ConfirmRing = new Rgba(255, 235, 170);
        private static readonly Rgba ConfirmLight = new Rgba(255, 220, 150);

        private readonly ContentDb _content;
        private readonly SpriteCatalog _sprites;
        private readonly CharacterArt _art;
        private readonly ActorLooks _looks;
        private readonly WorldEffects _effects;
        private readonly SpriteRef[] _blood = new SpriteRef[BloodPictures];
        private readonly SpriteRef _oil;
        private readonly SpriteRef _parts;

        public DeathEffects(ContentDb content, SpriteCatalog sprites, CharacterArt art, ActorLooks looks, WorldEffects effects)
        {
            _content = content;
            _sprites = sprites;
            _art = art;
            _looks = looks;
            _effects = effects;
            _oil = sprites.Find("fx/decal_oil_0");
            _parts = sprites.Find("fx/decal_robot_parts_0");
            for (int i = 0; i < BloodPictures; i++)
            {
                _blood[i] = sprites.Find("fx/decal_blood_" + i);
            }
        }

        /// <summary>So weit fliegt ein Körper bei diesem Rückstoß, wenn nichts im Weg steht.</summary>
        public static float ThrowPxOf(FeedbackTuning tuning, float knockbackPxPerSecond)
        {
            return knockbackPxPerSecond <= tuning.CorpseThrowFromPxPerSecond
                ? 0f
                : MathF.Min(tuning.CorpseThrowMaxPx, knockbackPxPerSecond * tuning.CorpseThrowPerKnockback);
        }

        public void Die(in SimEvent e, FloorState floor)
        {
            ActorLook look = _looks.Find(e.TargetId);
            Vec2 pos = look == null ? e.Pos : look.Pos;
            bool isBoss = _content.Bosses.Contains(e.Key);
            Vec2 rest = isBoss ? pos : Landing(floor, pos, e.Dir, ThrowPxOf(_content.Tuning.Feedback, e.Amount));
            CharacterPictures pictures = _art.Of(look == null ? CharacterOf(e.Key) : look.Character);
            Vec2 size = pictures.CorpseSize * (look == null ? 1f : look.Scale);
            _effects.Corpses.Add(pictures.Corpse, pos, rest, size, 0f, Rgba.White, 0f,
                e.Dir.X < 0f ? SpriteFlip.Horizontal : SpriteFlip.None);
            if (CombatSparks.IsBrother(floor, e.SourceId))
            {
                Vec2 middle = pos - new Vec2(0f, ConfirmAboveFootPx);
                _effects.Rings.Add(new Flash { From = middle, Size = ConfirmRingPx, Color = ConfirmRing, Life = 0.3f });
                Light(middle, ConfirmLightPx, 0.1f, 0.8f, ConfirmLight);
            }

            Rng random = _effects.Particles.Random;
            float turn = random.Range(0f, MathUtil.TwoPi);
            Vec2 chest = pos - new Vec2(0f, ChestPx);
            if (BodyOf(e.Key, look) == BodyKind.Robot)
            {
                Mark(_oil, rest, 0f);
                Mark(_parts, rest + new Vec2(random.Range(-14f, 14f), random.Range(-8f, 8f)), turn);
                Light(chest, RobotFlashRadiusPx, 0.2f, 1.3f, RobotLight);
                _effects.Rings.Add(new Flash { From = pos, Size = 44f, Color = RobotRing, Life = 0.3f });
                _effects.Particles.Spray(chest, 0f, MathUtil.Pi, 9, 340f, 0.4f, 2f, Spark, true);
                return;
            }

            // Ein Fleck und wenige Tropfen, bei einem Wurf entlang des Wegs: deutlich, nicht blutrünstig.
            Mark(_blood[random.RangeInt(0, _blood.Length)], (pos + rest) * 0.5f + new Vec2(0f, 4f), turn);
            _effects.Particles.Spray(chest, e.Dir.Angle, 0.9f, 5, 200f, 0.5f, 3f, Blood);
            for (int i = 1; i <= TrailSprays && rest != pos; i++)
            {
                Vec2 at = Vec2.Lerp(pos, rest, (float)i / TrailSprays);
                _effects.Particles.Spray(at - new Vec2(0f, 6f), e.Dir.Angle, 0.6f, 1, 90f, 0.4f, 2.5f, Blood);
            }
        }

        private static Vec2 Landing(FloorState floor, Vec2 pos, Vec2 direction, float throwPx)
        {
            const float StepPx = 9f;
            Vec2 unit = direction.Normalized;
            Vec2 rest = pos;
            int steps = (int)MathF.Ceiling(throwPx / StepPx);
            for (int i = 1; i <= steps; i++)
            {
                Vec2 next = pos + unit * MathF.Min(throwPx, i * StepPx);
                if (floor.Map.At(next).IsSolid)
                {
                    break;
                }

                rest = next;
            }

            return rest;
        }

        private BodyKind BodyOf(string kind, ActorLook look)
        {
            return look != null ? look.Body : _content.Bosses.Contains(kind) ? _content.Bosses[kind].Body
                : _content.Enemies.Contains(kind) ? _content.Enemies[kind].Body : BodyKind.Flesh;
        }

        private string CharacterOf(string kind)
        {
            return _content.Bosses.Contains(kind) ? _content.Bosses[kind].Character : _content.Enemies[kind].Characters[0];
        }

        private void Mark(SpriteRef sprite, Vec2 pos, float rotation)
        {
            _effects.Marks.Add(sprite, pos, pos, _sprites.SizeOf(sprite), rotation, Rgba.White.Faded(0.85f));
        }

        private void Light(Vec2 pos, float radius, float seconds, float intensity, Rgba color)
        {
            _effects.Lights.Add(new Flash { From = pos, Size = radius, Intensity = intensity, Color = color, Life = seconds });
        }
    }
}
