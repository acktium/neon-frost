using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Camera;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.World;

namespace NeonFrost.Presentation.Feedback
{
    /// <summary>
    /// Macht aus Ereignissen spürbare Rückmeldung: Wackeln, Blitz, Randfärbung, Schadenszahlen, Vibration und die Effekte
    /// der Welt. Alle Stärken stehen in tuning/feedback.json; die Optionen shake, flash und rumble schwächen sie ab.
    /// </summary>
    public sealed class FeedbackDirector
    {
        private const string ShakeOption = "shake";
        private const string FlashOption = "flash";
        private const string RumbleOption = "rumble";
        private const string TrailOption = "gold_trail";
        private const float BeamStartPx = 60f;

        private readonly ContentDb _content;
        private readonly FeedbackTuning _tuning;
        private readonly PlanBuilder _plan;
        private readonly HitWords _words;
        private readonly float[] _rumbleLeft = new float[DeviceSeats.BrotherCount];
        private readonly float[] _rumbleStrength = new float[DeviceSeats.BrotherCount];
        private FloorState _floor;
        private AppSettings _settings;
        private int _settingsVersion;
        private float _rumbleComfort;

        public FeedbackDirector(ContentDb content, PlanBuilder plan)
        {
            _content = content;
            _tuning = content.Tuning.Feedback;
            _plan = plan;
            _words = new HitWords(content, plan.Words);
        }

        /// <param name="events">Ereignisse der Schritte dieses Bildes.</param>
        /// <param name="realDeltaSeconds">Echte Dauer des Bildes: Vibration und Blitz enden auch in der Pause.</param>
        public void Apply(IReadOnlyList<SimEvent> events, FloorState floor, AppSettings settings, DeviceSeats seats,
            CameraShake shake, RumblePlan rumble, float realDeltaSeconds)
        {
            ApplyOptions(settings, shake);
            for (int i = 0; i < _rumbleLeft.Length; i++)
            {
                _rumbleLeft[i] = MathF.Max(0f, _rumbleLeft[i] - realDeltaSeconds);
            }

            _plan.Mood.Update(realDeltaSeconds);
            if (floor != _floor)
            {
                // Die Ereignisse dieses Bildes stammen noch von der alten Ebene; ihre Orte gelten hier nicht.
                _floor = floor;
                shake.Clear();
                Array.Clear(_rumbleLeft, 0, _rumbleLeft.Length);
                _plan.EnterFloor(floor);
            }
            else
            {
                for (int i = 0; i < events.Count; i++)
                {
                    Feel(events[i], floor, shake);
                }

                _plan.Effects.Apply(events, floor);
            }

            FillRumble(_rumbleComfort, seats, rumble);
        }

        // Liest die Optionen nur, wenn der Spieler etwas umgestellt hat.
        private void ApplyOptions(AppSettings settings, CameraShake shake)
        {
            if (settings == _settings && settings.Version == _settingsVersion)
            {
                return;
            }

            _settings = settings;
            _settingsVersion = settings.Version;
            _rumbleComfort = settings.Value(RumbleOption);
            _plan.Trail.IsOn = settings.Wins > 0 && settings.Value(TrailOption) > 0f;
            shake.Comfort = settings.Value(ShakeOption);
            if (shake.Comfort <= 0f)
            {
                // Aus gilt sofort, auch für ein Wackeln, das gerade ausklingt.
                shake.Clear();
            }

            IReadOnlyList<OptionChoiceDef> choices = _content.Options[FlashOption].Choices;
            string chosen = settings.Choice(FlashOption);
            for (int i = 0; i < choices.Count; i++)
            {
                if (choices[i].Id == chosen)
                {
                    _plan.Mood.FlashFactor = choices[i].Value;
                    _plan.Mood.HurtFactor = choices[i].HurtFactor;
                    _plan.FlashLightFactor = choices[i].LightFactor;
                }
            }
        }

        private void Feel(in SimEvent e, FloorState floor, CameraShake shake)
        {
            switch (e.Kind)
            {
                case SimEventKind.Hit:
                    FeelHit(e, floor, shake);
                    break;
                case SimEventKind.Shot:
                    FeelShot(e, floor, shake);
                    break;
                case SimEventKind.Death:
                    FeelDeath(e, floor, shake);
                    break;
                case SimEventKind.Explosion:
                    FeelExplosion(e, floor, shake);
                    break;
                case SimEventKind.Shake:
                    shake.Shake(e.Amount * _tuning.ShakeEventMax, e.Dir);
                    break;
                case SimEventKind.Beam:
                    FeelBeam(e, floor, shake);
                    break;
                case SimEventKind.Healed when Brother(floor, e.TargetId) is Player healed:
                    _plan.Gains.Add(healed.Brother, GainKind.Health, e.Amount);
                    _plan.Gains.Add(healed.Brother, GainKind.Shield, e.Amount2);
                    break;
                case SimEventKind.CreditsChanged when Brother(floor, e.SourceId) is Player finder:
                    _plan.Gains.Add(finder.Brother, GainKind.Credits, e.Amount);
                    break;
                case SimEventKind.DoorHeld:
                    _words.DoorHeld(e.Pos);
                    break;
                case SimEventKind.ElevatorOpened:
                    _plan.Mood.Flash(_tuning.PowerFlash, ToRgba(_tuning.PowerFlashColor));
                    break;
                case SimEventKind.SkyFlash when !AreAllUnderRoof(floor):
                    _plan.Mood.Flash(_tuning.SkyFlash, ToRgba(_tuning.SkyFlashColor));
                    break;
            }
        }

        private void FeelHit(in SimEvent e, FloorState floor, CameraShake shake)
        {
            Player hurt = Brother(floor, e.TargetId);
            if (hurt == null)
            {
                _plan.Numbers.Add(e);
                _words.Comment(e, floor);
                bool isStrongShot = e.Amount >= _tuning.StrongHitDamage && (e.Flags & HitFlags.OverTime) == 0;
                if (isStrongShot && Brother(floor, e.SourceId) != null)
                {
                    shake.Shake(_tuning.ShakeStrongHit, e.Dir);
                }

                return;
            }

            // Dauerschaden wackelt und vibriert nicht: Er käme mit jedem Takt wieder.
            float lost = e.Amount + e.Amount2;
            if (lost <= 0f || (e.Flags & HitFlags.OverTime) != 0)
            {
                return;
            }

            _plan.Mood.Hurt(hurt.Brother);
            _plan.HurtDirections.Add(hurt, DirectionTo(e, floor, hurt), lost);
            float strength = _tuning.ShakeOwnHitMin + _tuning.ShakeOwnHitPerDamage * lost;
            shake.Shake(MathF.Min(_tuning.ShakeOwnHitMax, strength), e.Dir);
            Rumble(hurt, _tuning.RumbleOwnHit, _tuning.RumbleOwnHitSeconds);
        }

        private void FeelShot(in SimEvent e, FloorState floor, CameraShake shake)
        {
            Player shooter = Brother(floor, e.SourceId);
            if (shooter == null || !_content.Weapons.Contains(e.Key))
            {
                return;
            }

            // Der Stoß drückt die Kamera vom Schuss weg; schnelle Waffen stoßen wenig, schwere spürbar.
            WeaponDef weapon = _content.Weapons[e.Key];
            float strength = weapon.ShotShake > 0f ? weapon.ShotShake : weapon.FeelsHeavy ? _tuning.ShakeHeavyShot
                : IsRapid(weapon) ? _tuning.ShakeRapidShot : _tuning.ShakeShot;
            shake.Shake(strength, -e.Dir);
            if (weapon.FeelsHeavy)
            {
                Rumble(shooter, _tuning.RumbleHeavyShot, _tuning.RumbleHeavyShotSeconds);
            }
        }

        // Ein Strahl springt manchmal weiter; nur das Stück, das am Bruder beginnt, ist sein Schuss.
        private void FeelBeam(in SimEvent e, FloorState floor, CameraShake shake)
        {
            Player shooter = Brother(floor, e.SourceId);
            if (shooter != null && Vec2.Distance(shooter.Pos, e.Pos) < BeamStartPx)
            {
                FeelShot(e, floor, shake);
            }
        }

        private bool IsRapid(WeaponDef weapon)
        {
            return weapon.AttacksPerSecond >= _content.Tuning.Combat.RapidAttacksPerSecond;
        }

        private void FeelDeath(in SimEvent e, FloorState floor, CameraShake shake)
        {
            Player killer = Brother(floor, e.SourceId);
            if (killer == null)
            {
                return;
            }

            // Ein Roboter zerplatzt nach allen Seiten, darum ohne Richtung.
            if (_content.Enemies.Contains(e.Key) && _content.Enemies[e.Key].Body == BodyKind.Robot)
            {
                shake.Shake(_tuning.ShakeRobotKill);
                return;
            }

            // Wer mit Dauerfeuer Reihen umlegt, soll kein Dauerbeben bekommen: Dann zählen nur besondere Gegner.
            bool isMelee = (e.Flags & HitFlags.Melee) != 0;
            WeaponDef weapon = isMelee ? killer.Weapons.Melee : killer.Weapons.Active?.Def;
            if (weapon == null || !IsRapid(weapon) || (e.Flags & HitFlags.Explosion) != 0)
            {
                shake.Shake(_tuning.ShakeKill, e.Dir);
            }
            else if (IsSpecial(e, floor))
            {
                shake.Shake(_tuning.ShakeRapidKill, e.Dir);
            }
        }

        private static bool IsSpecial(in SimEvent e, FloorState floor)
        {
            return (e.Flags & (HitFlags.Elite | HitFlags.Boss)) != 0
                || floor.FindActor(e.TargetId) is Npc npc && npc.Faction == Faction.Psycho;
        }

        // Vom Bruder zur Quelle: gegen die Flugrichtung, sonst dorthin, wo der Angreifer steht.
        private static Vec2 DirectionTo(in SimEvent e, FloorState floor, Player hurt)
        {
            if (e.Dir.LengthSquared > 0.0001f)
            {
                return -e.Dir;
            }

            Actor source = floor.FindActor(e.SourceId);
            return source == null ? e.Pos - hurt.Pos : source.Pos - hurt.Pos;
        }

        private static bool AreAllUnderRoof(FloorState floor)
        {
            for (int i = 0; i < floor.Players.Count; i++)
            {
                if (!floor.IsRoofed(floor.Players[i].Pos))
                {
                    return false;
                }
            }

            return true;
        }

        private static Rgba ToRgba(ColorRgb color)
        {
            return new Rgba(color.R, color.G, color.B);
        }

        private void FeelExplosion(in SimEvent e, FloorState floor, CameraShake shake)
        {
            float nearest = float.MaxValue;
            for (int i = 0; i < floor.Players.Count; i++)
            {
                nearest = MathF.Min(nearest, Vec2.Distance(floor.Players[i].Pos, e.Pos));
            }

            bool isNear = nearest <= _tuning.ShakeNearPx + e.Amount;
            float strength = MathF.Min(_tuning.ShakeExplosionMax, e.Amount * _tuning.ShakeExplosionPerRadius);
            shake.Shake(isNear ? strength : strength * _tuning.ShakeFarFactor);
            if (isNear && e.Amount > _tuning.ExplosionFlashFromPx)
            {
                _plan.Mood.Flash(_tuning.ExplosionFlash);
            }
        }

        private void Rumble(Player player, float strength, float seconds)
        {
            int slot = (int)player.Brother;
            if (_rumbleLeft[slot] <= 0f || strength >= _rumbleStrength[slot])
            {
                _rumbleStrength[slot] = strength;
                _rumbleLeft[slot] = MathF.Max(_rumbleLeft[slot], seconds);
            }
        }

        private void FillRumble(float comfort, DeviceSeats seats, RumblePlan rumble)
        {
            for (int brother = 0; brother < DeviceSeats.BrotherCount; brother++)
            {
                bool hasPad = seats.Device(brother) == SeatDevice.Gamepad && seats.IsConnected(brother);
                float strength = hasPad && _rumbleLeft[brother] > 0f ? MathUtil.Clamp01(_rumbleStrength[brother] * comfort) : 0f;
                rumble.Set(brother, new RumbleTarget
                {
                    HasPad = hasPad, PadId = hasPad ? seats.PadId(brother) : 0, Low = strength * _tuning.RumbleLowShare,
                    High = strength
                });
            }
        }

        private static Player Brother(FloorState floor, int id)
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
    }
}
