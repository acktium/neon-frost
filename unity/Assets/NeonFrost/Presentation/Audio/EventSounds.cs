using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.Audio
{
    /// <summary>Weiß zu jeder Ereignisart, welcher Klang dazu gehört. Pegel und Ort rechnet danach der AudioDirector.</summary>
    public sealed class EventSounds
    {
        private readonly ContentDb _content;
        private readonly AudioTuning _tuning;
        private readonly HashSet<string> _metal;
        private readonly Dictionary<string, StepGroundDef> _grounds = new Dictionary<string, StepGroundDef>(StringComparer.Ordinal);
        private readonly HitSounds _hits;
        private List<SoundRequest> _target;
        private FloorState _floor;

        public EventSounds(ContentDb content)
        {
            _content = content;
            _tuning = content.Tuning.Audio;
            _metal = new HashSet<string>(_tuning.MetalKinds, StringComparer.Ordinal);
            _hits = new HitSounds(content);
            foreach (StepGroundDef ground in _tuning.Steps.Grounds)
            {
                foreach (string tile in ground.Tiles)
                {
                    _grounds.Add(tile, ground);
                }
            }
        }

        /// <summary>Beginnt ein neues Bild; danach folgt Collect je Ereignis.</summary>
        public void Advance(float deltaSeconds)
        {
            _hits.Advance(deltaSeconds);
        }

        /// <summary>Hängt die Klänge eines Ereignisses an.</summary>
        public void Collect(in SimEvent simEvent, FloorState floor, List<SoundRequest> target)
        {
            _target = target;
            _floor = floor;
            if (!Combat(simEvent) && !Brothers(simEvent) && !Characters(simEvent))
            {
                World(simEvent);
            }
        }

        private bool Combat(in SimEvent simEvent)
        {
            switch (simEvent.Kind)
            {
                case SimEventKind.Shot:
                    Placed(ShotSound(simEvent), simEvent.Pos);
                    return true;
                case SimEventKind.Swing:
                case SimEventKind.Beam:
                    Placed(_content.Weapons[simEvent.Key].Sound, simEvent.Pos);
                    return true;
                case SimEventKind.Impact:
                    bool isMetal = _metal.Contains(simEvent.Key);
                    Placed(isMetal ? "metal_clank" : "hit_armor", simEvent.Pos, isMetal ? 1f : _tuning.ImpactFactor);
                    return true;
                case SimEventKind.Deflected:
                    Placed("metal_clank", simEvent.Pos);
                    return true;
                case SimEventKind.Hit:
                    _hits.Collect(simEvent, _floor, _target);
                    return true;
                case SimEventKind.Explosion:
                    Placed(simEvent.Amount >= _tuning.BigExplosionPx ? "explosion_big" : "explosion", simEvent.Pos);
                    return true;
                case SimEventKind.FireStarted:
                    Placed("flame", simEvent.Pos);
                    return true;
                case SimEventKind.Death:
                    DeathSound(simEvent);
                    return true;
                default:
                    return false;
            }
        }

        private bool Brothers(in SimEvent simEvent)
        {
            switch (simEvent.Kind)
            {
                case SimEventKind.Downed:
                    Placed("downed", simEvent.Pos);
                    return true;
                case SimEventKind.Revived:
                    Placed("revive", simEvent.Pos);
                    return true;
                case SimEventKind.Healed when simEvent.Amount + simEvent.Amount2 >= 1f:
                    Placed("heal", simEvent.Pos);
                    return true;
                case SimEventKind.Roll:
                    Placed("ability_dash", simEvent.Pos, _tuning.Events.RollFactor);
                    return true;
                case SimEventKind.Footstep:
                    Footstep(simEvent);
                    return true;
                case SimEventKind.ReloadStarted:
                    AtSource("reload", simEvent);
                    return true;
                case SimEventKind.ReloadFinished:
                    AtSource("reload_done", simEvent);
                    return true;
                case SimEventKind.EmptyClick:
                    AtSource("empty_click", simEvent);
                    return true;
                case SimEventKind.AbilityUsed:
                    Placed(_content.Classes[simEvent.Key].AbilitySound, simEvent.Pos);
                    return true;
                case SimEventKind.ItemUsed:
                    Placed(_content.Items[simEvent.Key].Sound, simEvent.Pos);
                    return true;
                case SimEventKind.Refused:
                    AtSource("deny", simEvent);
                    return true;
                case SimEventKind.HackChanged:
                    AtSource("ui_move", simEvent);
                    return true;
                case SimEventKind.ModInstalled:
                    AtSource("powerup", simEvent);
                    return true;
                case SimEventKind.PickedUp:
                    Placed(simEvent.Amount2 > 0f ? "buy" : simEvent.Key == PickupKeys.Credits ? "credits" : "pickup", simEvent.Pos);
                    return true;
                default:
                    return false;
            }
        }

        private bool Characters(in SimEvent simEvent)
        {
            switch (simEvent.Kind)
            {
                case SimEventKind.StatusStarted when simEvent.Key == "frozen":
                    AtTarget("freeze", simEvent);
                    return true;
                case SimEventKind.StatusStarted when simEvent.Key == "chilled" && simEvent.Amount2 > 0f:
                    AtTarget("freeze", simEvent, _tuning.Events.ChillFactor);
                    return true;
                case SimEventKind.Spotted:
                    Placed("alert", simEvent.Pos);
                    return true;
                case SimEventKind.AlarmChanged when simEvent.Amount > 0f:
                    Placed("alarm", simEvent.Pos);
                    return true;
                case SimEventKind.WantedChanged when simEvent.Amount > simEvent.Amount2:
                    Everywhere("siren_far", _tuning.Events.WantedSirenFactor);
                    return true;
                case SimEventKind.Reinforcement:
                    // Die Sirene gehört der Polizei; der Konzern ruft über Funk.
                    Placed("alert", simEvent.Pos);
                    return true;
                case SimEventKind.ReinforcementStage when simEvent.Key == "arrived":
                    Placed("door_open", simEvent.Pos);
                    Placed("alert", simEvent.Pos);
                    return true;
                case SimEventKind.Bark:
                    AtSource("speech_blip", simEvent);
                    return true;
                case SimEventKind.BossAwake:
                case SimEventKind.BossPhase:
                    if (_floor.FindActor(simEvent.SourceId) is Npc npc && npc.IsBoss)
                    {
                        Placed(npc.Boss.RoarSound, simEvent.Pos);
                    }

                    return true;
                default:
                    return false;
            }
        }

        private void World(in SimEvent simEvent)
        {
            switch (simEvent.Kind)
            {
                case SimEventKind.DoorChanged:
                    Placed("door_open", simEvent.Pos);
                    break;
                case SimEventKind.Unlocked:
                case SimEventKind.DeviceChanged when simEvent.Amount > 0f:
                    Placed("hack_done", simEvent.Pos);
                    break;
                case SimEventKind.PropDestroyed:
                    BreakSound(simEvent);
                    break;
                case SimEventKind.PropUsed when simEvent.Key == "xmas_tree":
                    Placed("jingle", simEvent.Pos);
                    break;
                case SimEventKind.PropUsed when simEvent.Key == "gift":
                    Placed("pickup", simEvent.Pos);
                    break;
                case SimEventKind.Lightning when simEvent.Amount <= 0f:
                    Placed("thunder", simEvent.Pos);
                    break;
                case SimEventKind.ObjectiveChanged when simEvent.Key == "done":
                    Everywhere("mission_done");
                    break;
                case SimEventKind.ElevatorOpened:
                    Everywhere("hope");
                    break;
                case SimEventKind.ElevatorLeft:
                    Everywhere("level_done");
                    break;
                case SimEventKind.Sound:
                    Placed(simEvent.Key, simEvent.Pos, simEvent.Amount);
                    break;
            }
        }

        // Pistolen und MPs der Gegner klingen anders als die der Brüder, damit man hört, wer schießt.
        private string ShotSound(in SimEvent simEvent)
        {
            string sound = _content.Weapons[simEvent.Key].Sound;
            bool isBrother = _floor.FindActor(simEvent.SourceId) is Player;
            return !isBrother && (sound == "shoot_pistol" || sound == "shoot_smg") ? "enemy_shot" : sound;
        }

        // Glas klirrt, Geräte zischen, Holz bricht; was explodiert, klingt nur nach seiner Explosion.
        private void BreakSound(in SimEvent simEvent)
        {
            PropDef prop = _content.Props[simEvent.Key];
            if (prop.BreakSound.Length > 0)
            {
                Placed(prop.BreakSound, simEvent.Pos, prop.BreakSoundFactor);
            }
            else if (prop.Explosion == null)
            {
                Placed(_tuning.Events.PropBreakSound, simEvent.Pos, _tuning.Events.PropBreakFactor);
            }
        }

        private void DeathSound(in SimEvent simEvent)
        {
            if (_content.Bosses.Contains(simEvent.Key))
            {
                Placed(_content.Bosses[simEvent.Key].DeathSound, simEvent.Pos);
            }
            else if (_content.Enemies.Contains(simEvent.Key))
            {
                Placed(_content.Enemies[simEvent.Key].DeathSound, simEvent.Pos);
            }

            if (_floor.FindActor(simEvent.SourceId) is Player)
            {
                Everywhere("kill_confirm");
            }
        }

        private void Footstep(in SimEvent simEvent)
        {
            var brother = _floor.FindActor(simEvent.SourceId) as Player;
            bool isInside = _floor.IsInside(simEvent.Pos) || !_floor.Map.At(simEvent.Pos).IsOutdoor;
            float factor = (brother != null ? 1f : _tuning.NpcStepFactor) * (isInside ? _tuning.IndoorStepFactor : 1f)
                * (brother != null && brother.Motion.IsSneaking ? _tuning.Steps.SneakFactor : 1f);
            Placed(StepSound(simEvent.Pos, isInside), simEvent.Pos, factor);
        }

        // Schnee, Eis und Straße unter einem Dach klingen wie drinnen: Dort liegt weder Schnee, noch regnet es hinein.
        private string StepSound(Vec2 pos, bool isInside)
        {
            AudioStepTuning steps = _tuning.Steps;
            TileDef tile = _floor.Map.At(pos);
            if (tile.IsOutdoor && isInside)
            {
                return steps.IndoorSound;
            }

            if (_grounds.TryGetValue(tile.Id, out StepGroundDef ground))
            {
                string sound = _floor.Season == Season.Winter && ground.WinterSound.Length > 0 ? ground.WinterSound : ground.Sound;
                if (sound.Length > 0)
                {
                    return sound;
                }
            }

            return isInside ? steps.IndoorSound : _floor.Weather.Rain >= steps.WetFromRain ? steps.WetSound : steps.OutdoorSound;
        }

        // Manche Ereignisse tragen keinen Ort; dann gilt der ihrer Figur.
        private void AtSource(string sound, in SimEvent simEvent)
        {
            Actor source = _floor.FindActor(simEvent.SourceId);
            Placed(sound, source != null ? source.Pos : simEvent.Pos);
        }

        private void AtTarget(string sound, in SimEvent simEvent, float factor = 1f)
        {
            Actor target = _floor.FindActor(simEvent.TargetId);
            Placed(sound, target != null ? target.Pos : simEvent.Pos, factor);
        }

        private void Placed(string sound, Vec2 pos, float factor = 1f)
        {
            SoundDef def = _content.Sounds[sound];
            Add(def, pos, isPlaced: true, def.Volume * factor);
        }

        private void Everywhere(string sound, float factor = 1f)
        {
            SoundDef def = _content.Sounds[sound];
            Add(def, Vec2.Zero, isPlaced: false, def.Volume * factor);
        }

        private void Add(SoundDef def, Vec2 pos, bool isPlaced, float level)
        {
            if (!def.IsLoop)
            {
                _target.Add(new SoundRequest
                {
                    Sound = def, Pos = pos, IsPlaced = isPlaced, Level = level, IsMandatory = def.IsMandatory
                });
            }
        }
    }
}
