using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.Audio
{
    /// <summary>
    /// Wählt das Stück zum Augenblick: Boss vor Kampf vor Weihnachtsbaum vor dem Stück des Viertels; Menü, Rast und Ende
    /// haben ihr eigenes. Turm und Enden (moments in music.json) dürfen eigene Stücke haben; fehlt eines, spielt das
    /// übliche. Im Kampf tritt die Musik zurück, je mehr Ansagen laufen, desto weiter.
    /// </summary>
    public sealed class MusicDirector
    {
        private const string TreeKind = "xmas_tree";

        private readonly ContentDb _content;
        private readonly MusicDef _music;

        // Vorbereitet, damit im Spiel nicht je Bild ein Text entsteht.
        private readonly Dictionary<string, string> _towerMoments = new Dictionary<string, string>(StringComparer.Ordinal);
        private FloorState _treeFloor;
        private bool _isAtTree;
        private float _duck = 1f;
        private string _track = "";
        private string _previousTrack = "";
        private float _sinceSwitch = float.MaxValue;
        private float _fadeOutSeconds;
        private bool _isReturning;

        public MusicDirector(ContentDb content)
        {
            _content = content;
            _music = content.Music;
            foreach (MusicStateDef state in _music.States.All)
            {
                _towerMoments[state.Id] = "tower_" + state.Id;
            }
        }

        /// <param name="ending">Kennung des Endes; nur für AudioScene.Victory nötig.</param>
        /// <param name="floor">Laufende Ebene; nur für AudioScene.Floor nötig.</param>
        /// <param name="volume">Regler des Spielers, 0 bis 1.</param>
        public MusicWish Choose(AudioScene scene, string ending, FloorState floor,
            in CombatMood mood, float volume, float deltaSeconds)
        {
            bool isPlaying = scene == AudioScene.Floor && floor != null;
            UpdateDuck(isPlaying ? DuckFor(mood) : 1f, deltaSeconds);
            string name = isPlaying ? FloorState(floor, mood) : SceneState(scene);
            string moment = MomentOf(scene, name, ending, floor);
            bool isKnown = _music.StateByMoment.TryGetValue(moment, out string usual);
            MusicStateDef state = _music.States[isKnown ? usual : name];
            bool hasOwn = isKnown && _music.Tracks.Contains(moment);
            string track = hasOwn ? moment : state.TargetId;
            if (!hasOwn && state.Source == MusicSource.District
                && (floor == null || !_music.TrackByFloor.TryGetValue(floor.Number, out track)))
            {
                track = "";
            }

            float level = string.IsNullOrEmpty(track) ? 0f
                : !hasOwn && state.Source == MusicSource.Sound ? _content.Sounds[track].Volume : _music.Tracks[track].Volume;
            NoteTrack(track, state, deltaSeconds);
            return new MusicWish
            {
                Track = track, Gain = Math.Min(_music.MaxVolume, level * volume * _duck),
                FadeOutSeconds = _isReturning ? _music.CancelFadeSeconds : state.FadeOutSeconds,
                FadeInSeconds = _isReturning ? _music.CancelFadeSeconds : state.FadeInSeconds
            };
        }

        // Kehrt ein Stück zurück, während es noch ausklingt, bricht die Blende kurz ab, statt neu zu beginnen.
        private void NoteTrack(string track, MusicStateDef state, float deltaSeconds)
        {
            _sinceSwitch += deltaSeconds;
            if (track == _track)
            {
                return;
            }

            _isReturning = track.Length > 0 && track == _previousTrack && _sinceSwitch < _fadeOutSeconds;
            _fadeOutSeconds = _isReturning ? _music.CancelFadeSeconds : state.FadeOutSeconds;
            _previousTrack = _track;
            _track = track;
            _sinceSwitch = 0f;
        }

        private string MomentOf(AudioScene scene, string state, string ending, FloorState floor)
        {
            switch (scene)
            {
                case AudioScene.Victory: return "ending_" + ending;
                case AudioScene.Summit: return "tower_summit";
                case AudioScene.Elevator: return "tower_elevator";
                default: return scene == AudioScene.Floor && floor != null && floor.Def.LastStage > 1 ? _towerMoments[state] : "";
            }
        }

        private static string SceneState(AudioScene scene)
        {
            switch (scene)
            {
                case AudioScene.Summit:
                case AudioScene.Campfire: return "campfire";
                case AudioScene.Elevator: return "explore";
                case AudioScene.GameOver: return "gameover";
                case AudioScene.Victory: return "xmas";
                default: return "menu";
            }
        }

        private string FloorState(FloorState floor, in CombatMood mood)
        {
            UpdateTree(floor);
            return mood.IsBossFight ? "boss" : mood.IsCombat ? "combat" : _isAtTree ? "xmas" : "explore";
        }

        // Näher beginnt sie, erst weiter weg endet sie wieder: kein Hin und Her an der Grenze.
        private void UpdateTree(FloorState floor)
        {
            _isAtTree &= _treeFloor == floor;
            _treeFloor = floor;
            float reach = _isAtTree ? _music.TreeReleasePx : _music.TreeRadiusPx;
            bool isNear = false;
            foreach (Prop prop in floor.Props)
            {
                if (prop.Def.Id != TreeKind || prop.IsDestroyed)
                {
                    continue;
                }

                foreach (Player player in floor.Players)
                {
                    isNear |= !player.IsDowned && Vec2.DistanceSquared(player.Pos, prop.Pos) <= reach * reach;
                }
            }

            // Das Weihnachtslied gehört in den Winter; unter dem Stadtbaum läuft die Musik der Ebene weiter.
            _isAtTree = isNear && floor.Season == Season.Winter;
        }

        private float DuckFor(in CombatMood mood)
        {
            MusicDuckDef duck = _music.Duck;
            if (!mood.IsBossFight && !mood.IsCombat)
            {
                return 1f;
            }

            if (mood.IsBossFight)
            {
                return duck.Boss;
            }

            float level = duck.CombatBase - duck.CombatPerAttacker * Math.Min(mood.Attackers, duck.MaxAttackers)
                - duck.CombatPerWindup * Math.Min(mood.Windups, duck.MaxWindups);
            return Math.Max(duck.CombatFloor, level);
        }

        private void UpdateDuck(float target, float deltaSeconds)
        {
            float seconds = target < _duck ? _music.Duck.AttackSeconds : _music.Duck.ReleaseSeconds;
            _duck += (target - _duck) * (seconds > 0f ? 1f - MathF.Exp(-deltaSeconds / seconds) : 1f);
        }
    }
}
