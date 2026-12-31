using System.Collections.Generic;

namespace NeonFrost.Core.Model
{
    /// <summary>Hält das Lagerfeuer zwischen zwei Ebenen: welche Implantate jedem Bruder angeboten werden und was er nahm.</summary>
    public sealed class RestState
    {
        internal readonly List<string>[] OfferLists = { new List<string>(), new List<string>() };
        internal readonly string[] ChosenMods = { "", "" };

        /// <summary>Angebotene Implantate eines Bruders; leer, wenn es diesmal keine gibt.</summary>
        public IReadOnlyList<string> OffersOf(BrotherId brother)
        {
            return OfferLists[(int)brother];
        }

        /// <summary>Gewähltes Implantat; leer, solange er noch nicht gewählt hat.</summary>
        public string ChosenOf(BrotherId brother)
        {
            return ChosenMods[(int)brother];
        }

        internal void Clear()
        {
            for (int i = 0; i < OfferLists.Length; i++)
            {
                OfferLists[i].Clear();
                ChosenMods[i] = "";
            }
        }
    }
}
