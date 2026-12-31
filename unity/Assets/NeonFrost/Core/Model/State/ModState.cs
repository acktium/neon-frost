using System.Collections.Generic;

namespace NeonFrost.Core.Model
{
    /// <summary>Hält die Implantate eines Bruders. Ihre Wirkung steht in Actor.Passives; beides ändert nur PassiveService.</summary>
    public sealed class ModState
    {
        internal readonly List<string> ModList = new List<string>();

        /// <summary>Kennungen aus mods in der Reihenfolge, in der sie dazukamen; jede höchstens einmal.</summary>
        public IReadOnlyList<string> Mods => ModList;

        public bool Has(string mod)
        {
            return ModList.Contains(mod);
        }
    }
}
