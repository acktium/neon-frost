using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.Audio
{
    /// <summary>
    /// Vertont, was der Kern als Zustand führt und nicht als Ereignis meldet: Böe, anrückende Streife, Arbeit an einem Ding,
    /// Fund des Geheimraums. Jeder Klang kommt genau an der Kante.
    /// </summary>
    public sealed class StateSounds
    {
        private readonly ContentDb _content;
        private readonly AudioEventTuning _tuning;
        private readonly Rng _rng;
        private readonly int[] _ticks = new int[2];
        private FloorState _floor;
        private bool _isGusting;
        private bool _isPatrolComing;
        private bool _isSecretFound;

        public StateSounds(ContentDb content, Rng rng)
        {
            _content = content;
            _tuning = content.Tuning.Audio.Events;
            _rng = rng;
        }

        public void Collect(FloorState floor, List<SoundRequest> target)
        {
            if (_floor != floor)
            {
                // Was beim Betreten schon läuft, ist keine Neuigkeit.
                _floor = floor;
                _isGusting = floor.Weather.IsGusting;
                _isPatrolComing = floor.Police.IsPatrolComing;
                _isSecretFound = false;
                Array.Clear(_ticks, 0, _ticks.Length);
            }

            if (floor.Weather.IsGusting && !_isGusting)
            {
                Gust(floor, target);
            }

            _isGusting = floor.Weather.IsGusting;
            if (floor.Police.IsPatrolComing && !_isPatrolComing)
            {
                Add("siren_far", floor.Police.PatrolPos, 1f, target);
            }

            _isPatrolComing = floor.Police.IsPatrolComing;
            for (int i = 0; i < floor.Players.Count && i < _ticks.Length; i++)
            {
                Work(floor, floor.Players[i], ref _ticks[i], target);
                FindSecret(floor, floor.Players[i], target);
            }
        }

        // Die Böe kommt aus einer zufälligen Richtung, einmal je Böe.
        private void Gust(FloorState floor, List<SoundRequest> target)
        {
            foreach (Player player in floor.Players)
            {
                if (!player.IsDowned)
                {
                    float angle = _rng.Range(0f, 2f * MathF.PI);
                    Add("wind_gust", player.Pos + Vec2.FromAngle(angle) * _tuning.GustDistancePx, 1f, target);
                    return;
                }
            }
        }

        private void Work(FloorState floor, Player player, ref int ticks, List<SoundRequest> target)
        {
            InteractionState work = player.Interaction;
            int now = work.HeldSeconds > 0f ? (int)(work.HeldSeconds / _tuning.HoldTickSeconds) : 0;
            if (now > ticks && floor.FindProp(work.TargetId) != null)
            {
                Add("hack_tick", player.Pos, 1f, target);
            }

            ticks = now;
        }

        private void FindSecret(FloorState floor, Player player, List<SoundRequest> target)
        {
            if (!_isSecretFound && floor.RoomAt(player.Pos)?.Kind == RoomKind.Secret)
            {
                _isSecretFound = true;
                Add("jingle", player.Pos, _tuning.SecretRoomFactor, target);
            }
        }

        private void Add(string sound, Vec2 pos, float factor, List<SoundRequest> target)
        {
            SoundDef def = _content.Sounds[sound];
            target.Add(new SoundRequest
            {
                Sound = def, Pos = pos, IsPlaced = true, Level = def.Volume * factor, IsMandatory = def.IsMandatory
            });
        }
    }
}
