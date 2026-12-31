namespace NeonFrost.Core.Content
{
    /// <summary>Bündelt, was ein Ladevorgang sammelt: Fehler, Feldliste und offene Verweise.</summary>
    public sealed class ContentReadContext
    {
        public ContentReadContext(FieldCatalog catalog = null)
        {
            Catalog = catalog ?? new FieldCatalog();
        }

        public ProblemList Problems { get; } = new ProblemList();
        public FieldCatalog Catalog { get; }
        public KeyReferences References { get; } = new KeyReferences();
    }
}
