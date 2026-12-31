using System;
using System.Collections.Generic;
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
    /// Übersetzt Ereignisse des Kerns in kurzlebige Erscheinungen. Mengen sind die der Vorlage nach dem Ruhe-Durchgang:
    /// wenige, deutliche Teilchen statt Feuerwerk (W-10). Treffer und Schüsse stehen in CombatSparks, Tode in DeathEffects.
    /// </summary>
    internal sealed class EffectSpawner
    {
        // Zwei Füße: Abstand zur Mitte der Spur.
        private const float WetTracksFrom = 0.2f;
        private const float FootSidePx = 5f;

        private static readonly Rgba ExplosionLight = new Rgba(255, 190, 100);
        private static readonly Rgba ExplosionRing = new Rgba(255, 200, 120);
        private static readonly Rgba ExplosionInner = new Rgba(255, 240, 200);
        private static readonly Rgba Ember = new Rgba(255, 150, 50);
        private static readonly Rgba Soot = new Rgba(60, 56, 60);
        private static readonly Rgba Smoke = new Rgba(120, 118, 126, 120);
        private static readonly Rgba Healing = new Rgba(110, 240, 150);
        private static readonly Rgba ReviveLight = new Rgba(150, 255, 200);
        private static readonly Rgba Wood = new Rgba(150, 128, 108);
        private static readonly Rgba Spark = new Rgba(255, 225, 150);
        private static readonly Rgba DoorSpark = new Rgba(255, 220, 150);

        // Papierschnipsel eines Geschenks: alle vier Neonfarben des Spiels.
        private static readonly IReadOnlyList<Rgba> Wrapping = new[]
        {
            new Rgba(255, 70, 180), new Rgba(80, 220, 255), new Rgba(255, 200, 80), new Rgba(140, 255, 150)
        };

        private readonly ContentDb _content;
        private readonly SpriteCatalog _sprites;
        private readonly ActorLooks _looks;
        private readonly WorldEffects _effects;
        private readonly CombatSparks _sparks;
        private readonly DeathEffects _deaths;
        private readonly SpriteRef[] _steam;
        private readonly SpriteRef _scorch;
        private readonly SpriteRef _glass;
        private readonly SpriteRef _footprint;

        public EffectSpawner(ContentDb content, SpriteCatalog sprites, CharacterArt art, ActorLooks looks, WorldEffects effects)
        {
            _content = content;
            _sprites = sprites;
            _looks = looks;
            _effects = effects;
            _sparks = new CombatSparks(content, sprites, looks, effects);
            _deaths = new DeathEffects(content, sprites, art, looks, effects);
            _steam = Row("fx/steam_", 3);
            _scorch = sprites.Find("fx/decal_scorch_0");
            _glass = sprites.Find("fx/decal_glass_shards_0");
            _footprint = sprites.Find("fx/decal_snow_footprint_0");
        }

        public void Spawn(in SimEvent e, FloorState floor)
        {
            switch (e.Kind)
            {
                case SimEventKind.Hit:
                    _sparks.Hit(e);
                    break;
                case SimEventKind.Shot:
                    _sparks.Shot(e, floor);
                    break;
                case SimEventKind.Swing:
                    _sparks.Swing(e);
                    break;
                case SimEventKind.Impact:
                    _sparks.Impact(e);
                    break;
                case SimEventKind.Deflected:
                    _effects.Particles.Spray(e.Pos, e.Dir.Angle, 0.5f, 4, 260f, 0.2f, 2f, Spark, true);
                    break;
                case SimEventKind.Beam:
                    _sparks.Beam(e, floor);
                    break;
                case SimEventKind.Explosion:
                    Explode(e);
                    break;
                case SimEventKind.Death:
                    _deaths.Die(e, floor);
                    break;
                case SimEventKind.DoorHeld:
                    _effects.Particles.Spray(e.Pos - new Vec2(0f, 10f), 0f, MathUtil.Pi, 3, 160f, 0.2f, 2f, DoorSpark, true);
                    break;
                case SimEventKind.PropDestroyed:
                    BreakProp(e);
                    break;
                case SimEventKind.TileChanged:
                    BreakTile(e);
                    break;
                default:
                    SpawnQuiet(e, floor);
                    break;
            }
        }

        // Ereignisse, die nicht zum Kampf gehören.
        private void SpawnQuiet(in SimEvent e, FloorState floor)
        {
            switch (e.Kind)
            {
                case SimEventKind.Footstep:
                    Footprints(e, floor);
                    break;
                case SimEventKind.Healed:
                    _effects.Particles.Spray(e.Pos - new Vec2(0f, 20f), -MathUtil.Pi / 2f, 0.9f, 5, 70f, 0.7f, 3f, Healing);
                    break;
                case SimEventKind.PropUsed when e.Key == "gift":
                    for (int i = 0; i < Wrapping.Count; i++)
                    {
                        _effects.Particles.Spray(e.Pos - new Vec2(0f, 8f), 0f, MathUtil.Pi, 3, 130f, 0.6f, 3f, Wrapping[i], true);
                    }

                    break;
                case SimEventKind.Revived:
                    Ring(e.Pos, 60f, 0.45f, ReviveLight);
                    Light(e.Pos, 200f, 0.4f, 1.1f, ReviveLight);
                    break;
                case SimEventKind.Spotted:
                    ActorLook look = _looks.Find(e.SourceId);
                    if (look != null)
                    {
                        look.AlertLeft = ActorLooks.AlertSeconds;
                    }

                    break;
                case SimEventKind.Roll:
                    _effects.Particles.Puff(_steam[0], e.Pos, e.Dir * -20f, 16f, 0.35f, new Rgba(220, 230, 245, 60));
                    break;
                case SimEventKind.Spawned when e.Key == _content.Tuning.Outbreak.Clone:
                    Splash(e.Pos, 12);
                    break;
                case SimEventKind.Lightning:
                    if (e.Amount <= 0f)
                    {
                        Strike(e);
                    }

                    break;
            }
        }

        private void Explode(in SimEvent e)
        {
            Rng random = _effects.Particles.Random;
            float radius = e.Amount;
            Light(e.Pos, radius * 3f, 0.35f, 2.2f, ExplosionLight);
            Ring(e.Pos, radius, 0.35f, ExplosionRing);
            Ring(e.Pos, radius * 0.55f, 0.25f, ExplosionInner);
            _effects.Particles.Spray(e.Pos, 0f, MathUtil.Pi, 9, radius * 3f, 0.55f, 3.5f, Ember, true);
            _effects.Particles.Spray(e.Pos, 0f, MathUtil.Pi, 6, radius * 3.2f, 0.7f, 4f, Soot);
            for (int i = 0; i < 5; i++)
            {
                Vec2 offset = Vec2.FromAngle(random.Range(0f, MathUtil.TwoPi), random.Range(0f, radius * 0.4f));
                _effects.Particles.Puff(_steam[2], e.Pos + offset, offset * 0.6f + new Vec2(0f, -22f), radius * 0.45f,
                    random.Range(0.7f, 1.2f), Smoke);
            }

            float size = MathF.Min(220f, radius * 1.4f);
            _effects.Marks.Add(_scorch, e.Pos, e.Pos, new Vec2(size, size), random.Range(0f, MathUtil.TwoPi),
                Rgba.White.Faded(0.75f));
        }

        // Was liegen bleibt, malt PropPainter aus dem Bild "destroyed" des Dings; Geschenke verschwinden ganz.
        private void BreakProp(in SimEvent e)
        {
            _effects.Particles.Spray(e.Pos - new Vec2(0f, 8f), 0f, MathUtil.Pi, 7, 170f, 0.5f, 4f, Wood);
            _effects.Particles.Puff(_steam[1], e.Pos, new Vec2(0f, -14f), 34f, 0.7f, Smoke);
            if (e.Key == _content.Tuning.Outbreak.Tank)
            {
                Splash(e.Pos, 10);
            }
        }

        // Die Nährlösung der Klon-Tanks: aus dem Glas und am Klon.
        private void Splash(Vec2 pos, int drops)
        {
            _effects.Particles.Spray(pos - new Vec2(0f, 10f), 0f, MathUtil.Pi, drops, 110f, 0.6f, 4f, new Rgba(120, 255, 170));
        }

        private void BreakTile(in SimEvent e)
        {
            // Türen, die auf- und zugehen, sind auch Kacheländerungen; Trümmer gibt es nur bei Schutt.
            if (e.Key != "rubble")
            {
                return;
            }

            _effects.Particles.Spray(e.Pos, 0f, MathUtil.Pi, 8, 190f, 0.6f, 4f, Wood);
            _effects.Particles.Puff(_steam[2], e.Pos, new Vec2(0f, -12f), 50f, 0.9f, Smoke);

            // Scherben nur, wo ein Fenster war; eine Wand hinterlässt Staub.
            if (e.TargetId == 1)
            {
                Mark(_glass, e.Pos, 0f);
            }
        }

        // Das Ereignis kommt je Doppelschritt: ein Fuß hier, der andere einen halben Doppelschritt dahinter. Ohne Schnee und
        // Matsch hinterlassen nur nasse Schuhe eine Spur.
        private void Footprints(in SimEvent e, FloorState floor)
        {
            SceneGround tuning = _content.Tuning.Scene.Ground;
            float alpha = e.Key == "snow" && floor.Season == Season.Winter ? tuning.TrackAlpha : tuning.TrackAlphaStreet;
            Player player = PlayerOf(floor, e.SourceId);
            if (player == null || player.Velocity.LengthSquared <= 0f || floor.IsInside(e.Pos)
                || floor.Season != Season.Winter && floor.Weather.Rain < WetTracksFrom)
            {
                return;
            }

            float angle = player.Velocity.Angle;
            Vec2 ahead = Vec2.FromAngle(angle);
            Vec2 side = new Vec2(-ahead.Y, ahead.X) * FootSidePx;
            Footprint(e.Pos + side, angle, alpha);
            Footprint(e.Pos - side - ahead * (_content.Tuning.Player.StepDistancePx * 0.5f), angle, alpha);
        }

        private void Footprint(Vec2 at, float angle, float alpha)
        {
            _effects.Tracks.Add(_footprint, at, at, _sprites.SizeOf(_footprint) * 0.8f, angle + MathUtil.Pi / 2f,
                Rgba.White.Faded(alpha), _content.Tuning.Scene.Ground.TrackSeconds);
        }

        private static Player PlayerOf(FloorState floor, int id)
        {
            for (int i = 0; i < floor.Players.Count; i++)
            {
                if (floor.Players[i].Id == id)
                {
                    return floor.Players[i];
                }
            }

            return null;
        }

        private void Strike(in SimEvent e)
        {
            var white = new Rgba(200, 225, 255);
            _effects.Beams.Add(new Flash { From = e.Pos - new Vec2(40f, 420f), To = e.Pos, Size = 6f, Color = white, Life = 0.16f });
            Light(e.Pos, e.Amount2 * 4f, 0.3f, 2f, white);
            Ring(e.Pos, e.Amount2, 0.3f, white);
        }

        private void Mark(SpriteRef sprite, Vec2 pos, float rotation)
        {
            _effects.Marks.Add(sprite, pos, pos, _sprites.SizeOf(sprite), rotation, Rgba.White.Faded(0.85f));
        }

        private void Ring(Vec2 pos, float radius, float seconds, Rgba color)
        {
            _effects.Rings.Add(new Flash { From = pos, Size = radius, Color = color, Life = seconds });
        }

        private void Light(Vec2 pos, float radius, float seconds, float intensity, Rgba color)
        {
            _effects.Lights.Add(new Flash { From = pos, Size = radius, Intensity = intensity, Color = color, Life = seconds });
        }

        private SpriteRef[] Row(string start, int count)
        {
            var row = new SpriteRef[count];
            for (int i = 0; i < count; i++)
            {
                row[i] = _sprites.Find(start + i);
            }

            return row;
        }
    }
}
