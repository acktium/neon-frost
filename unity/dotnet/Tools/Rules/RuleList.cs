using System.Collections.Generic;

namespace NeonFrost.Tools.Rules
{
    /// <summary>Kennt alle Regeln in der Reihenfolge, in der ihre Funde gemeldet werden.</summary>
    internal static class RuleList
    {
        public static IReadOnlyList<IRule> All(IReadOnlyList<string> privateNames)
        {
            return new IRule[]
            {
                new LanguageRule(),
                new FileSizeRule(),
                new ModelAccessRule(),
                new StaticStateRule(),
                new StateWriterRule(),
                new CorePurityRule(),
                new CatchRule(),
                new UnorderedLoopRule(),
                new MagicNumberRule(),
                new BehaviorConstantRule(),
                new BlockRule(),
                new BlockNeighborRule(),
                new HostRule(),
                new SystemCountRule(),
                new SystemListRule(),
                new GameTextRule(),
                new PrivacyRule(privateNames),
                new RoundNameRule()
            };
        }
    }
}
