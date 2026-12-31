using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Sammelt die Lichter einer Ansicht: feste Lampen (die nächsten zuerst, mit Obergrenze), die Brüder, Feuer, leuchtende
    /// Geschosse und Blitze. Dazu das Umgebungslicht aus Viertel und Wetter.
    /// </summary>
    internal sealed class LightPainter
    {
        /// <summary>So viele feste Lampen leuchten höchstens im gemeinsamen Bild und in einer Hälfte.</summary>
        public const int SharedLampBudget = 20;

        public const int HalfLampBudget = 12;

        private const int MaxProjectileLights = 6;
        private const int MaxFireLights = 6;

        // Winterliche Grundstimmung: etwas kühler als die Angabe im Viertel.
        private const float WinterRed = 0.94f;
        private const float WinterGreen = 0.99f;
        private const float WinterBlue = 1.08f;
        private const float SunRed = 0.12f;
        private const float SunGreen = 0.08f;

        // Anteil am Licht eines stehenden Bruders.
        private const float DownedShare = 0.48f;
        private const float HiddenShare = 0.32f;
        private const float ChestPx = 16f;
        private const float FireExtraPx = 150f;
        private const float ProjectileLightPx = 80f;

        // Ohne Strom springt jede fünfte Straßenlampe manchmal kurz an.
        private const int FlickerEvery = 5;
        private const string StreetLamp = "streetlamp";
        private const string Tree = "xmas_tree";

        private static readonly Rgba BrotherLight = new Rgba(190, 210, 255);
        private static readonly Rgba FireLight = new Rgba(255, 140, 50);

        private readonly WorldEffects _effects;
        private readonly SceneTuning _tuning;
        private readonly PowerLight _power;
        private readonly WetFloor _wetFloor;
        private readonly Lamp[] _nearest = new Lamp[SharedLampBudget];
        private readonly List<Prop> _owners = new List<Prop>();
        private FloorState _floor;
        private int _found;

        public LightPainter(SpriteCatalog sprites, WorldEffects effects, SceneTuning tuning, PowerLight power)
        {
            _effects = effects;
            _tuning = tuning;
            _power = power;
            _wetFloor = new WetFloor(tuning.WetFloor, sprites);
        }

        /// <summary>Faktor der Option "Blitze" auf aufblitzende Lichter.</summary>
        public float FlashFactor { get; set; } = 1f;

        /// <summary>Umgebungslicht eines Viertels bei diesem Wetter; Regen und Böen dunkeln ab, Regen nimmt auch Farbe.</summary>
        /// <param name="powerFactor">Faktor aus PowerLight: ohne Strom ist es dunkler.</param>
        /// <param name="openShare">Anteil der Ansicht unter freiem Himmel (WeatherPainter); drinnen dunkelt der Regen nicht.</param>
        public static Rgba AmbientOf(FloorState floor, SceneTuning tuning, float powerFactor, float openShare)
        {
            IReadOnlyList<float> light = floor.Def.AmbientLight;
            WeatherState weather = floor.Weather;
            float rain = weather.Rain * openShare;
            float factor = weather.LightFactor * powerFactor * tuning.Lamps.AmbientFactor
                * (1f - tuning.Sky.GustDarkening * weather.Gust)
                * (1f - tuning.WetFloor.RainDarkening * rain);
            float red = light[0] * factor * WinterRed + weather.Sun * SunRed;
            float green = light[1] * factor * WinterGreen + weather.Sun * SunGreen;
            float blue = light[2] * factor * WinterBlue;
            float gray = red * 0.299f + green * 0.587f + blue * 0.114f;
            float grayness = tuning.WetFloor.RainGrayness * rain;
            return new Rgba(ToByte(MathUtil.Lerp(red, gray, grayness)), ToByte(MathUtil.Lerp(green, gray, grayness)),
                ToByte(MathUtil.Lerp(blue, gray, grayness)));
        }

        /// <summary>Stärke eines kurzen Lichtblitzes; der Deckel hält Mündungsfeuer und Explosionen ruhig.</summary>
        public static float FlashIntensity(SceneFlicker tuning, float intensity, float left)
        {
            return MathF.Min(tuning.FlashLightMax, tuning.FlashLightFactor * intensity) * left;
        }

        /// <summary>Ordnet jeder festen Lampe ihr Ding zu, wenn die Ebene wechselt.</summary>
        public void Refresh(FloorState floor)
        {
            if (floor == _floor)
            {
                return;
            }

            _floor = floor;
            _owners.Clear();
            foreach (LevelLight light in floor.Level.Lights)
            {
                _owners.Add(floor.FindProp(light.Prop));
            }
        }

        public void Paint(PaintScene scene, ViewPlan view, bool isHalf, float openShare)
        {
            view.Ambient = AmbientOf(scene.Floor, _tuning, _power.AmbientFactor, openShare);
            PaintLamps(scene, view, isHalf ? HalfLampBudget : SharedLampBudget);
            PaintBrothers(scene, view);
            PaintFires(scene, view);
            PaintProjectiles(scene, view);
            for (int i = 0; i < _effects.Lights.Count; i++)
            {
                ref Flash flash = ref _effects.Lights[i];
                Add(scene, view, flash.From, flash.Size, flash.Color,
                    FlashIntensity(_tuning.Flicker, flash.Intensity, flash.Left) * FlashFactor);
            }
        }

        private static byte ToByte(float share)
        {
            return (byte)MathF.Round(MathUtil.Clamp01(share) * 255f);
        }

        private float Flicker(Prop owner, Vec2 pos, float time)
        {
            switch (owner.Def.Id)
            {
                case "fire_barrel":
                    return 0.85f + _tuning.Flicker.FireBarrel * MathF.Sin(11f * time + pos.X) * MathF.Sin(7.3f * time);
                case "neon_sign":
                    return MathF.Sin(3f * time + 0.37f * pos.X) > 0.97f ? _tuning.Flicker.NeonSign : 1f;
                case Tree:
                    return (0.9f + 0.1f * MathF.Sin(3f * time)) * (owner.State.IsUsed ? 1f : _power.TreeFactor);
                case StreetLamp:
                    bool springsOn = (int)pos.X % FlickerEvery == 0 && MathF.Sin(17f * time + pos.X) > 0.6f;
                    return _power.LampFactor + (springsOn ? _power.LampFlicker : 0f);
                default:
                    return 1f;
            }
        }

        private static void Add(PaintScene scene, ViewPlan view, Vec2 pos, float radius, Rgba color, float intensity)
        {
            if (intensity > 0.01f && Touches(scene.Seen, pos, radius))
            {
                view.Lights.Add(new LightDraw(pos, radius, color, intensity));
            }
        }

        private static bool Touches(RectF seen, Vec2 pos, float radius)
        {
            return Vec2.DistanceSquared(seen.ClosestPoint(pos), pos) <= radius * radius;
        }

        private void PaintLamps(PaintScene scene, ViewPlan view, int budget)
        {
            _found = 0;
            IReadOnlyList<LevelLight> lights = scene.Floor.Level.Lights;
            for (int i = 0; i < lights.Count; i++)
            {
                LevelLight light = lights[i];
                Prop owner = _owners[i];
                float intensity = light.Intensity;
                if (owner != null)
                {
                    if (!PropPainter.IsLit(scene.Floor, owner))
                    {
                        continue;
                    }

                    intensity = owner.Id == scene.Floor.Elevator.PropId && owner.Def.Light != null
                        ? owner.Def.Light.OpenIntensity
                        : intensity * Flicker(owner, light.Position, scene.Time);
                }

                intensity *= _tuning.Lamps.LampFactor * (1f - scene.Roofs.CoverAt(light.Position));
                float radius = light.RadiusPx * _tuning.Lamps.ReachFactor;
                if (intensity > 0.01f && Touches(scene.Seen, light.Position, radius))
                {
                    Consider(new Lamp
                    {
                        Position = light.Position, Radius = radius,
                        Color = new Rgba(light.Color.R, light.Color.G, light.Color.B),
                        Kind = owner?.Def.Id ?? "", Intensity = intensity,
                        Distance = Vec2.DistanceSquared(light.Position, view.Center)
                    }, budget);
                }
            }

            for (int i = 0; i < _found; i++)
            {
                PaintLamp(scene, view, _nearest[i]);
            }
        }

        // Fügt eine Lampe nach Entfernung ein; die fernste fällt heraus, wenn das Budget voll ist.
        private void Consider(in Lamp lamp, int budget)
        {
            int at = _found < budget ? _found : budget - 1;
            if (_found == budget && _nearest[at].Distance <= lamp.Distance)
            {
                return;
            }

            while (at > 0 && _nearest[at - 1].Distance > lamp.Distance)
            {
                _nearest[at] = _nearest[at - 1];
                at--;
            }

            _nearest[at] = lamp;
            _found = Math.Min(budget, _found + 1);
        }

        private void PaintLamp(PaintScene scene, ViewPlan view, in Lamp lamp)
        {
            view.Lights.Add(new LightDraw(lamp.Position, lamp.Radius, lamp.Color, lamp.Intensity));
            _wetFloor.Paint(scene, lamp.Position, lamp.Radius, lamp.Color, lamp.Intensity, lamp.Kind);
        }

        private void PaintBrothers(PaintScene scene, ViewPlan view)
        {
            for (int i = 0; i < scene.Floor.Players.Count; i++)
            {
                Player player = scene.Floor.Players[i];
                Vec2 pos = scene.Between(player.PrevPos, player.Pos) - new Vec2(0f, ChestPx);
                Add(scene, view, pos, _tuning.Lamps.BrotherLightPx, BrotherLight,
                    _tuning.Lamps.BrotherLight * (player.IsDowned ? DownedShare : player.IsHidden ? HiddenShare : 1f));
            }
        }

        private void PaintFires(PaintScene scene, ViewPlan view)
        {
            int left = MaxFireLights;
            for (int i = 0; i < scene.Floor.Zones.Count && left > 0; i++)
            {
                Zone zone = scene.Floor.Zones[i];
                if (zone.Effect == ZoneEffect.Fire && !zone.Removed)
                {
                    float fading = MathUtil.Clamp01(zone.State.SecondsLeft / 0.5f);
                    float flicker = 0.92f + 0.08f * MathF.Sin(scene.Time * 9f + zone.Id);
                    Add(scene, view, zone.Pos, zone.Radius + FireExtraPx, FireLight, 1.1f * fading * flicker);
                    left--;
                }
            }
        }

        private void PaintProjectiles(PaintScene scene, ViewPlan view)
        {
            int left = MaxProjectileLights;
            for (int i = 0; i < scene.Floor.Projectiles.Count && left > 0; i++)
            {
                Projectile projectile = scene.Floor.Projectiles[i];
                DamageType type = projectile.State.DamageType;
                if (projectile.Removed
                    || (type != DamageType.Energy && type != DamageType.Fire && type != DamageType.Explosive))
                {
                    continue;
                }

                var color = new Rgba(projectile.Color.R, projectile.Color.G, projectile.Color.B);
                Vec2 pos = scene.Between(projectile.PrevPos, projectile.Pos) - new Vec2(0f, ProjectilePainter.HeightPx);
                Add(scene, view, pos, ProjectileLightPx, color, 0.7f);
                left--;
            }
        }

        /// <summary>Merkt sich eine Lampe, die in die engere Wahl kommt.</summary>
        private struct Lamp
        {
            public Vec2 Position;
            public float Radius;
            public Rgba Color;
            public string Kind;
            public float Intensity;
            public float Distance;
        }
    }
}
