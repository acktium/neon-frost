using System.Collections.Generic;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>Sammelt fehlende oder überzählige Inhalte einer Karte in einheitlichem Wortlaut.</summary>
    internal readonly struct LevelReporter
    {
        private readonly LevelDef level;
        private readonly TileMap map;
        private readonly List<LevelProblem> problems;

        public LevelReporter(LevelDef level, TileMap map, List<LevelProblem> problems)
        {
            this.level = level;
            this.map = map;
            this.problems = problems;
        }

        public void Exactly(int count, int wanted, string name, string remedy)
        {
            if (count != wanted)
            {
                Add("Pflichtinhalt stimmt nicht", name + ": " + count + ", nötig genau " + wanted, remedy);
            }
        }

        public void AtLeast(int count, int wanted, string name, string remedy)
        {
            if (count < wanted)
            {
                Add("Pflichtinhalt fehlt", name + ": " + count + ", nötig mindestens " + wanted, remedy);
            }
        }

        public void Add(string title, string thing, string remedy)
        {
            Report(title, thing, remedy, isWarning: false);
        }

        /// <summary>Spielbar, aber wahrscheinlich vergessen.</summary>
        public void Warn(string title, string thing, string remedy)
        {
            Report(title, thing, remedy, isWarning: true);
        }

        // Was fehlt, hat keinen Ort; genannt wird der Start, damit jeder Fund gleich aussieht.
        private void Report(string title, string thing, string remedy, bool isWarning)
        {
            Vec2 pos = level.BigStart;
            problems.Add(new LevelProblem(level.Id, title, thing, map.ToTile(pos.X), map.ToTile(pos.Y), remedy,
                isWarning));
        }
    }
}
