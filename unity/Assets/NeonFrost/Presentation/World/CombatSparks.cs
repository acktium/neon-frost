using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>Macht aus Schüssen, Schlägen und Treffern Mündungsfeuer, Funken, Tropfen und Strahlen, je nach Körperart.</summary>
    internal sealed class CombatSparks
    {
        // Ab diesem Schaden sprüht ein Treffer kräftiger.
        private const float BigHitFrom = 24f;
        private const float ChestPx = 18f;
        private const float RecoilBasePx = 2f;
        private const float MuzzleSeconds = 0.055f;
        private const float MuzzleLightPx = 95f;
        private const float BeamSeconds = 0.13f;

        private static readonly Rgba MuzzleColor = new Rgba(255, 225, 150);
        private static readonly Rgba Blood = new Rgba(205, 25, 38);
        private static readonly Rgba Plate = new Rgba(255, 225, 150);
        private static readonly Rgba Circuit = new Rgba(150, 235, 255);
        private static readonly Rgba Oil = new Rgba(26, 24, 32);
        private static readonly Rgba ShieldColor = new Rgba(120, 190, 255);
        private static readonly Rgba Dust = new Rgba(190, 185, 180);
        private static readonly Rgba CasingBrass = new Rgba(215, 175, 80);
        private static readonly Rgba SmokeColor = new Rgba(150, 155, 170, 90);

        private readonly ContentDb _content;
        private readonly ActorLooks _looks;
        private readonly WorldEffects _effects;
        private readonly SpriteRef _flame;
        private readonly SpriteRef _steam;
        private readonly SpriteRef _shell;
        private readonly Vec2 _shellSize;

        public CombatSparks(ContentDb content, SpriteCatalog sprites, ActorLooks looks, WorldEffects effects)
        {
            _content = content;
            _looks = looks;
            _effects = effects;
            _flame = sprites.Find("fx/light_radial");
            _steam = sprites.Find("fx/steam_0");
            _shell = sprites.Find("fx/decal_shell_0");
            _shellSize = sprites.SizeOf(_shell);
        }

        public void Hit(in SimEvent e)
        {
            // Dauerschaden zeigt sich an der Figur selbst, nicht mit jedem Takt neu.
            if ((e.Flags & (HitFlags.OverTime | HitFlags.Invulnerable | HitFlags.Immune)) != 0)
            {
                return;
            }

            Vec2 pos = e.Pos - new Vec2(0f, ChestPx);
            float angle = e.Dir.Angle;
            if (e.Amount <= 0f && e.Amount2 > 0f)
            {
                _effects.Particles.Spray(pos, angle + MathUtil.Pi, 0.9f, 3, 220f, 0.25f, 2.5f, ShieldColor, true);
                return;
            }

            bool isBig = e.Amount >= BigHitFrom;
            int count = isBig ? 5 : e.Amount < 6f ? 1 : 3;
            ActorLook look = _looks.Find(e.TargetId);
            switch (look == null ? BodyKind.Flesh : look.Body)
            {
                case BodyKind.Armor:
                    _effects.Particles.Spray(pos, angle + MathUtil.Pi, 0.9f, count, 300f, 0.22f, 2f, Plate, true);
                    break;
                case BodyKind.Robot:
                    _effects.Particles.Spray(pos, angle + MathUtil.Pi, 1.1f, count, 320f, 0.25f, 2f, Circuit, true);
                    _effects.Particles.Spray(pos, angle, 0.8f, isBig ? 3 : 1, 130f, 0.6f, 3f, Oil);
                    break;
                default:
                    _effects.Particles.Spray(pos, angle, 0.55f, count, isBig ? 260f : 180f, 0.45f, 3f, Blood);
                    break;
            }
        }

        public void Shot(in SimEvent e, FloorState floor)
        {
            ActorLook look = _looks.Find(e.SourceId);
            if (look != null)
            {
                Recoil(e, floor, look);
            }

            if (!_content.Weapons.Contains(e.Key))
            {
                return;
            }

            WeaponDef weapon = _content.Weapons[e.Key];
            if (weapon.Behavior.TypeName == "cone")
            {
                Cone(e, weapon);
                return;
            }

            bool isQuiet = weapon.DamageType == DamageType.Tranq || weapon.DamageType == DamageType.Cryo
                || weapon.DamageType == DamageType.Shock;
            if (isQuiet)
            {
                return;
            }

            // Gegnerwaffen glimmen nur kurz auf; der Schein gehört den Brüdern (W-10).
            bool isBrother = IsBrother(floor, e.SourceId);
            _effects.Particles.Spray(e.Pos, e.Dir.Angle, 0.32f, isBrother ? weapon.FeelsHeavy ? 6 : 2 : 1, 320f, 0.11f, 2.5f,
                MuzzleColor, true);
            if (!isBrother)
            {
                return;
            }

            Star(e, 0f, 26f);
            Star(e, -0.45f, 15f);
            Star(e, 0.45f, 15f);
            var color = new Rgba(weapon.Color.R, weapon.Color.G, weapon.Color.B);
            _effects.Lights.Add(new Flash { From = e.Pos, Size = MuzzleLightPx, Intensity = 0.9f, Color = color, Life = 0.06f });
            if (weapon.FeelsHeavy)
            {
                _effects.Particles.Puff(_steam, e.Pos + e.Dir * 14f, e.Dir * 36f + new Vec2(0f, -26f), 14f, 0.8f, SmokeColor);
            }

            if (weapon.EjectsCasings)
            {
                Casing(e, look);
            }
        }

        public void Swing(in SimEvent e)
        {
            ActorLook look = _looks.Find(e.SourceId);
            if (look != null)
            {
                look.SwingLeft = ActorLooks.SwingSeconds;
                look.SwingDirection = e.Dir;
                look.SwingReach = e.Amount;
                look.SwingHalfAngle = e.Amount2;
                look.SwingWeapon = e.Key;
            }
        }

        public void Impact(in SimEvent e)
        {
            _effects.Particles.Spray(e.Pos, e.Dir.Angle + MathUtil.Pi, 0.8f, 3, 170f, 0.25f, 2f, Dust, true);
        }

        public void Beam(in SimEvent e, FloorState floor)
        {
            ActorLook look = _looks.Find(e.SourceId);
            if (look != null)
            {
                Recoil(e, floor, look);
            }

            Rgba color = Circuit;
            float width = 4f;
            bool isLightning = false;
            if (_content.Weapons.Contains(e.Key))
            {
                WeaponDef weapon = _content.Weapons[e.Key];
                color = new Rgba(weapon.Color.R, weapon.Color.G, weapon.Color.B);
                isLightning = weapon.DamageType == DamageType.Shock;
                width = weapon.FeelsHeavy ? 6f : 3f;
            }

            Vec2 end = e.Pos + e.Dir;
            _effects.Lights.Add(new Flash { From = end, Size = 110f, Intensity = 0.8f, Color = color, Life = BeamSeconds });
            if (!isLightning)
            {
                _effects.Beams.Add(new Flash { From = e.Pos, To = end, Size = width, Color = color, Life = BeamSeconds });
                return;
            }

            const int Bends = 4;
            Vec2 side = e.Dir.Normalized.Perpendicular;
            Vec2 last = e.Pos;
            for (int i = 1; i <= Bends; i++)
            {
                float jag = i == Bends ? 0f : _effects.Particles.Random.Range(-11f, 11f);
                Vec2 next = e.Pos + e.Dir * ((float)i / Bends) + side * jag;
                _effects.Beams.Add(new Flash { From = last, To = next, Size = width, Color = color, Life = BeamSeconds });
                last = next;
            }
        }

        internal static bool IsBrother(FloorState floor, int id)
        {
            for (int i = 0; i < floor.Players.Count; i++)
            {
                if (floor.Players[i].Id == id)
                {
                    return true;
                }
            }

            return false;
        }

        private void Recoil(in SimEvent e, FloorState floor, ActorLook look)
        {
            look.RecoilTotal = ActorLooks.RecoilSeconds;
            look.RecoilPx = ActorLooks.RecoilPx;
            if (_content.Weapons.Contains(e.Key) && IsBrother(floor, e.SourceId))
            {
                WeaponDef weapon = _content.Weapons[e.Key];
                FeedbackTuning tuning = _content.Tuning.Feedback;
                look.RecoilTotal = weapon.FeelsHeavy ? tuning.RecoilHeavySeconds
                    : weapon.AttacksPerSecond >= _content.Tuning.Combat.RapidAttacksPerSecond ? tuning.RecoilRapidSeconds
                    : tuning.RecoilSeconds;
                look.RecoilPx = MathUtil.Clamp(RecoilBasePx + weapon.KnockbackPxPerSecond * tuning.RecoilPerKnockback
                    + weapon.Damage * tuning.RecoilPerDamage, tuning.RecoilMinPx, tuning.RecoilMaxPx);
            }

            look.RecoilLeft = look.RecoilTotal;
        }

        private void Star(in SimEvent e, float turn, float length)
        {
            Vec2 direction = e.Dir.Rotate(turn);
            _effects.Beams.Add(new Flash
            {
                From = e.Pos, To = e.Pos + direction * length, Size = 3f, Color = MuzzleColor, Life = MuzzleSeconds
            });
        }

        private void Cone(in SimEvent e, WeaponDef weapon)
        {
            Rng random = _effects.Particles.Random;
            float range = weapon.Behavior.NumberOr("rangePx", 200f);
            var color = new Rgba(weapon.Color.R, weapon.Color.G, weapon.Color.B, 200);
            const float Seconds = 0.32f;
            for (int i = 0; i < 2; i++)
            {
                Vec2 direction = e.Dir.Rotate(random.Range(-0.18f, 0.18f));
                _effects.Particles.Add(new Particle
                {
                    Pos = e.Pos, Velocity = direction * (range / Seconds * random.Range(0.7f, 1f)), Life = Seconds, Size = 22f,
                    EndScale = 3f, Drag = 0.4f, Color = color, Sprite = _flame
                });
            }

            _effects.Lights.Add(new Flash { From = e.Pos + e.Dir * 60f, Size = 170f, Intensity = 0.7f, Color = color, Life = 0.1f });
        }

        private void Casing(in SimEvent e, ActorLook look)
        {
            if (look == null)
            {
                return;
            }

            Rng random = _effects.Particles.Random;
            Vec2 side = e.Dir.Perpendicular * (random.Chance(0.5f) ? 1f : -1f);
            Vec2 rest = look.Pos + side * random.Range(12f, 28f) + new Vec2(0f, random.Range(-3f, 6f));
            _effects.Litter.Add(_shell, look.Pos - new Vec2(0f, 12f), rest, _shellSize, random.Range(0f, MathUtil.Pi),
                CasingBrass, 20f);
        }
    }
}
