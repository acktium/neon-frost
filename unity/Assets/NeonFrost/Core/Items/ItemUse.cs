using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Items
{
    /// <summary>
    /// Basis aller Item-Wirkungen. AbilitySystem fragt Refusal und ruft Execute; nur dann wird ein Stück verbraucht.
    /// Laufende Wirkung steht in Player.Inventory. Unveränderlich.
    /// </summary>
    internal abstract class ItemUse
    {
        /// <summary>Textschlüssel des Grundes, warum es jetzt nichts bewirken würde; null heißt: es wirkt. Reine Lesefunktion.</summary>
        public abstract string Refusal(FloorState floor, Player player);

        public abstract void Execute(FloorContext c, Player player);
    }
}
