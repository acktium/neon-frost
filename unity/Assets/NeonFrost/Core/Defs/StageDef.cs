using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs
{
    /// <summary>
    /// Beschreibt eine Etage einer Ebene, die aus mehreren Karten übereinander besteht (End Tower). Aufgestiegen wird in der
    /// Reihenfolge der Liste; der Boss der Ebene wartet nur auf der obersten Etage.
    /// </summary>
    public sealed class StageDef
    {
        internal StageDef(FieldReader r)
        {
            Id = r.Text("id", "Kennung der Etage, zum Beispiel lobby");
            Name = r.Text("name", "Name der Etage im Spiel");
            Levels = r.KeyList("levels", ContentKinds.Levels, 1, 20, "Karten dieser Etage; je Lauf wird eine gewählt");
        }

        public string Id { get; }
        public string Name { get; }
        public IReadOnlyList<string> Levels { get; }
    }
}
