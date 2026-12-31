using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.Audio
{
    /// <summary>
    /// Wählt den Trefferton nach Körper und Quelle. Dauerfeuer und fremde Kämpfe klingen leiser und seltener, damit kein
    /// Ticken entsteht; der Mindestabstand gilt für alle Orte zusammen.
    /// </summary>
    public sealed class HitSounds
    {
        private readonly ContentDb _content;
        private readonly AudioEventTuning _tuning;
        private float _sinceOwn = float.MaxValue;
        private float _sinceNpc = float.MaxValue;
        private int _meleeSourceId;

        public HitSounds(ContentDb content)
        {
            _content = content;
            _tuning = content.Tuning.Audio.Events;
        }

        /// <summary>Beginnt ein neues Bild.</summary>
        public void Advance(float deltaSeconds)
        {
            _sinceOwn += deltaSeconds;
            _sinceNpc += deltaSeconds;
            _meleeSourceId = 0;
        }

        public void Collect(in SimEvent hit, FloorState floor, List<SoundRequest> target)
        {
            Actor victim = floor.FindActor(hit.TargetId);
            if (victim == null || hit.Amount + hit.Amount2 <= 0f || (hit.Flags & HitFlags.OverTime) != 0)
            {
                return;
            }

            // Ein Schwung klingt einmal nach Schlag, auch wenn er drei trifft.
            if ((hit.Flags & HitFlags.Melee) != 0 && hit.SourceId != _meleeSourceId)
            {
                _meleeSourceId = hit.SourceId;
                Add("melee_hit", 1f, hit, target);
            }

            if (victim is Player)
            {
                Add("hurt", 1f, hit, target);
                return;
            }

            string sound = victim.Body == BodyKind.Robot ? "hit_robot"
                : victim.Body == BodyKind.Armor || hit.Amount <= 0f ? "hit_armor" : "hit_flesh";
            if (!(floor.FindActor(hit.SourceId) is Player brother))
            {
                if (_sinceNpc >= _tuning.HitNpcGapSeconds)
                {
                    _sinceNpc = 0f;
                    Add(sound, _tuning.HitNpcFactor, hit, target);
                }

                return;
            }

            bool isRapid = IsRapid(brother, hit.Flags);
            if (_sinceOwn >= (isRapid ? _tuning.HitRapidGapSeconds : _tuning.HitGapSeconds))
            {
                _sinceOwn = 0f;
                Add(sound, isRapid ? _tuning.HitRapidFactor : 1f, hit, target);
            }
        }

        private bool IsRapid(Player brother, HitFlags flags)
        {
            WeaponDef weapon = (flags & HitFlags.Melee) != 0 ? brother.Weapons.Melee : brother.Weapons.Active?.Def;
            return (flags & HitFlags.Explosion) == 0 && weapon != null
                && weapon.AttacksPerSecond >= _content.Tuning.Combat.RapidAttacksPerSecond;
        }

        private void Add(string sound, float factor, in SimEvent hit, List<SoundRequest> target)
        {
            SoundDef def = _content.Sounds[sound];
            target.Add(new SoundRequest
            {
                Sound = def, Pos = hit.Pos, IsPlaced = true, Level = def.Volume * factor, IsMandatory = def.IsMandatory
            });
        }
    }
}
