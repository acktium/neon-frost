using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Blocks
{
    /// <summary>
    /// Liest alle Felder eines Bausteins einmal zur Prüfung; das Feld "type" ist schon gelesen.
    /// Bei fertigen Bausteinen ist das ihr Konstruktor: r => new Stun(r).
    /// </summary>
    public delegate void BlockCheck(FieldReader reader);

    /// <summary>
    /// Kennt je Familie die erlaubten Bausteine. GameBlocks antwortet: zuerst mit den Registries,
    /// für noch nicht Programmiertes mit der Arbeitsliste PlannedBlocks.
    /// </summary>
    public interface IBlockCatalog
    {
        /// <summary>Alle Typnamen der Familie in fester Reihenfolge.</summary>
        IReadOnlyList<string> TypeNames(BlockFamily family);

        /// <summary>Prüffunktion für die Felder dieses Typs; null, wenn die Familie den Typ nicht kennt.</summary>
        BlockCheck FindCheck(BlockFamily family, string typeName);
    }
}
