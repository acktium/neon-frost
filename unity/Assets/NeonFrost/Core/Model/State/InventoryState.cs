using System.Collections.Generic;

namespace NeonFrost.Core.Model
{
    /// <summary>Hält einen Stapel gleicher Items.</summary>
    public sealed class ItemStack
    {
        internal ItemStack(string item, int count)
        {
            Item = item;
            Count = count;
        }

        /// <summary>Kennung aus items.</summary>
        public string Item { get; }

        public int Count { get; internal set; }
    }

    /// <summary>
    /// Hält Items und die Wirkung getrunkener oder gespritzter Mittel. Der Geldbeutel ist gemeinsam: RunState.Credits.
    /// Verbrauchte Stapel verschwinden sofort; Count ist immer mindestens 1.
    /// </summary>
    public sealed class InventoryState
    {
        internal readonly List<ItemStack> ItemList = new List<ItemStack>();

        /// <summary>Stapel in der Reihenfolge, in der die Auswahl weiterschaltet.</summary>
        public IReadOnlyList<ItemStack> Items => ItemList;

        /// <summary>Platz des gewählten Stapels; 0, wenn nichts da ist.</summary>
        public int Selected { get; internal set; }

        public ItemStack Current => ItemList.Count > 0 ? ItemList[Selected] : null;

        /// <summary>Credits, die dieser Bruder im ganzen Lauf aufgehoben hat; nur Statistik.</summary>
        public int CollectedCredits { get; internal set; }

        /// <summary>Bruchteil eines Credits, den Aufschläge übrig ließen; zählt beim nächsten Fund mit.</summary>
        public float CreditRemainder { get; internal set; }

        /// <summary>Restzeit des Glühweins in Sekunden.</summary>
        public float WineLeft { get; internal set; }

        /// <summary>Schadensfaktor des Glühweins; 1 ohne.</summary>
        public float WineDamageFactor { get; internal set; } = 1f;

        /// <summary>Größtes Schwanken beim Zielen durch Glühwein im Bogenmaß; 0 ohne.</summary>
        public float WineSwayRadians { get; internal set; }

        /// <summary>Restzeit des Stims in Sekunden.</summary>
        public float StimLeft { get; internal set; }

        /// <summary>Tempofaktor des Stims; 1 ohne.</summary>
        public float StimSpeedFactor { get; internal set; } = 1f;

        /// <summary>Faktor des Stims auf das Laden der Fähigkeit; 1 ohne.</summary>
        public float StimAbilityFactor { get; internal set; } = 1f;

        /// <summary>Zahl der Items dieser Art.</summary>
        public int CountOf(string item)
        {
            foreach (ItemStack stack in ItemList)
            {
                if (stack.Item == item)
                {
                    return stack.Count;
                }
            }

            return 0;
        }
    }
}
