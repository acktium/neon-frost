using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Registry;

namespace NeonFrost.Core.Objectives
{
    /// <summary>Nennt alle programmierten Auftragsarten, je Baustein eine Zeile.</summary>
    internal static class ObjectiveRegistry
    {
        public static BlockRegistry<ObjectiveGoal> Create()
        {
            return new BlockRegistry<ObjectiveGoal>(BlockFamily.Objective)
                .Register("kill", r => new KillTargets(r))
                .Register("destroy", r => new DestroyProps(r))
                .Register("interact", r => new UseProps(r))
                .Register("free", r => new FreeCaptives(r))
                .Register("defeat_boss", r => new DefeatBoss(r))
                .Register("hunt", r => new HuntFaction(r));
        }
    }
}
