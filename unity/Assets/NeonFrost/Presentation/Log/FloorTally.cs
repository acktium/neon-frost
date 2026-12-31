using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.Log
{
    /// <summary>Summiert eine Ebene: Schaden je Bruder und je Quelle, Niedergänge, Siege. Kennt Quellen auch noch nach ihrem Tod.</summary>
    internal sealed class FloorTally
    {
        private const string Environment = "umwelt";

        private readonly Dictionary<int, string> _names = new Dictionary<int, string>();
        private readonly List<KeyValuePair<string, float>> _bySource = new List<KeyValuePair<string, float>>();
        private readonly float[] _taken = new float[RunState.BrotherCount];
        private readonly string[] _lastSource = { "", "" };

        public int Downs { get; private set; }
        public int Kills { get; private set; }
        public int Abilities { get; private set; }

        /// <summary>Erlittener Schaden samt Schild je "Quelle/Schadensart".</summary>
        public IReadOnlyList<KeyValuePair<string, float>> BySource => _bySource;

        public float TakenBy(BrotherId brother) => _taken[(int)brother];

        /// <summary>Was diesen Bruder zuletzt traf.</summary>
        public string LastSourceOf(BrotherId brother) => _lastSource[(int)brother];

        /// <summary>Beginnt eine Ebene neu und merkt sich, wer auf ihr steht.</summary>
        public void Begin(FloorState floor)
        {
            _names.Clear();
            _bySource.Clear();
            Array.Clear(_taken, 0, _taken.Length);
            _lastSource[0] = "";
            _lastSource[1] = "";
            Downs = 0;
            Kills = 0;
            Abilities = 0;
            foreach (Player player in floor.Players)
            {
                _names[player.Id] = NameOf(player.Brother);
            }

            foreach (Npc npc in floor.Npcs)
            {
                _names[npc.Id] = npc.Kind;
            }

            foreach (Prop prop in floor.Props)
            {
                _names[prop.Id] = prop.Def.Id;
            }
        }

        public void Note(FloorState floor, in SimEvent happened)
        {
            switch (happened.Kind)
            {
                case SimEventKind.Spawned:
                    _names[happened.SourceId] = happened.Key;
                    break;
                case SimEventKind.Hit:
                    NoteHit(floor, happened);
                    break;
                case SimEventKind.Death:
                    Kills += IsBrother(floor, happened.SourceId) ? 1 : 0;
                    break;
                case SimEventKind.Downed:
                    Downs++;
                    break;
                case SimEventKind.AbilityUsed:
                    Abilities++;
                    break;
            }
        }

        public string NameOf(int id)
        {
            return _names.TryGetValue(id, out string name) ? name : Environment;
        }

        public static string NameOf(BrotherId brother)
        {
            return brother == BrotherId.Big ? "big" : "small";
        }

        private void NoteHit(FloorState floor, in SimEvent hit)
        {
            float lost = hit.Amount + hit.Amount2;
            if (lost <= 0f || !(floor.FindActor(hit.TargetId) is Player player))
            {
                return;
            }

            string source = NameOf(hit.SourceId) + "/" + hit.Key;
            _taken[(int)player.Brother] += lost;
            _lastSource[(int)player.Brother] = source;
            for (int i = 0; i < _bySource.Count; i++)
            {
                if (_bySource[i].Key == source)
                {
                    _bySource[i] = new KeyValuePair<string, float>(source, _bySource[i].Value + lost);
                    return;
                }
            }

            _bySource.Add(new KeyValuePair<string, float>(source, lost));
        }

        private static bool IsBrother(FloorState floor, int id)
        {
            foreach (Player player in floor.Players)
            {
                if (player.Id == id)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
