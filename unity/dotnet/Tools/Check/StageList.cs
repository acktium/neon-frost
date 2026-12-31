using System.Collections.Generic;
using NeonFrost.Tools.Commands;

namespace NeonFrost.Tools.Check
{
    /// <summary>Kennt die Stufen des Prüfbefehls in ihrer Reihenfolge. Eine neue Stufe bekommt eine Datei und hier eine Zeile.</summary>
    internal static class StageList
    {
        /// <param name="full">Zusatz "voll": auch, was lange dauert.</param>
        /// <param name="isPrepared">Wahr, wenn das Startprogramm Regeln und Bau schon erledigt hat.</param>
        public static IReadOnlyList<IStage> Create(bool full, bool isPrepared)
        {
            var build = new BuildStage(isPrepared);
            var content = new ContentStage();
            var stages = new List<IStage>();
            if (!isPrepared)
            {
                stages.Add(new RuleStage());
                stages.Add(build);
            }

            stages.AddRange(new IStage[]
            {
                content,
                new LevelsStage(),
                new SoundsStage(),
                new TestStage(build, content),
                new BotStage(build, content, full),
                new UnityStage(full)
            });
            if (full)
            {
                stages.Insert(stages.Count - 1, new CalmStage(build, content));
            }

            return stages;
        }
    }
}
