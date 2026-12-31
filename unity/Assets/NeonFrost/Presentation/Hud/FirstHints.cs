using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Zeigt Hinweise, die man genau einmal je Lauf braucht: was die eigene Fähigkeit tut, beim ersten Einsatz, und was Bar,
    /// Doc und Waffenhändler anbieten, wenn man das erste Mal in die Nähe kommt. Fängt eine Ebene von vorn an oder wird der
    /// Lauf aus dem Menü fortgesetzt, bleibt es derselbe Lauf: Seine Startzahl ist die Kennung.
    /// </summary>
    public sealed class FirstHints
    {
        private readonly ContentDb _content;
        private readonly UiTexts _texts;
        private readonly ToastQueue _toasts;
        private readonly KeyNames _keys;
        private readonly bool[] _hasUsedAbility = new bool[DeviceSeats.BrotherCount];
        private readonly HashSet<StationKind> _seenStations = new HashSet<StationKind>();
        private readonly HashSet<string> _metThings = new HashSet<string>(StringComparer.Ordinal);
        private ulong _seed;
        private bool _hasRun;

        public FirstHints(ContentDb content, UiTexts texts, ToastQueue toasts, KeyNames keys)
        {
            _content = content;
            _texts = texts;
            _toasts = toasts;
            _keys = keys;
        }

        /// <summary>Je Bild einmal: merkt einen neuen Lauf und sieht nach Stationen in der Nähe.</summary>
        public void Look(in HudInput input)
        {
            if (!_hasRun || input.Session.Run.Seed != _seed)
            {
                _hasRun = true;
                _seed = input.Session.Run.Seed;
                _seenStations.Clear();
                _metThings.Clear();
                Array.Clear(_hasUsedAbility, 0, _hasUsedAbility.Length);
            }

            foreach (Station station in input.Floor.Stations.All)
            {
                string key = TipOf(station.Level.Kind);
                if (key.Length > 0 && !_seenStations.Contains(station.Level.Kind)
                    && ServiceSigns.TryLocate(input.Floor, station, out Vec2 pos) && IsNear(input.Floor, pos))
                {
                    _seenStations.Add(station.Level.Kind);
                    _toasts.Show(_texts.Get(_texts.KeyOf(key, input.Floor.Season)), 1);
                }
            }
        }

        /// <summary>Wahr beim ersten Mal je Lauf: Dann verdient eine Waffe oder ein Item seine Erklärung.</summary>
        public bool MeetsFirstTime(string thing)
        {
            return _metThings.Add(thing);
        }

        public void Read(in SimEvent simEvent, in HudInput input)
        {
            if (simEvent.Kind != SimEventKind.AbilityUsed || !(input.Floor.FindActor(simEvent.SourceId) is Player player)
                || _hasUsedAbility[(int)player.Brother])
            {
                return;
            }

            _hasUsedAbility[(int)player.Brother] = true;
            _toasts.Show(_texts.Fill("notices.ability_hint", "name", player.Class.AbilityName, "text", player.Class.AbilityHint), 1);
            if (player.Ability.MemoryMax > 0f)
            {
                _toasts.Show(_keys.Fill(_texts.Get("notices.hack_hint"), input.KindOf((int)player.Brother)), 1);
            }
        }

        private static string TipOf(StationKind kind)
        {
            return kind == StationKind.Bar ? "stations.tip_bar" : kind == StationKind.Doc ? "stations.tip_doc"
                : kind == StationKind.WeaponDealer ? "stations.tip_weapon_dealer" : "";
        }

        private bool IsNear(FloorState floor, Vec2 pos)
        {
            foreach (Player player in floor.Players)
            {
                if (!player.IsDowned && Vec2.Distance(player.Pos, pos) < _content.Tuning.Hud.StationTipRangePx)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
