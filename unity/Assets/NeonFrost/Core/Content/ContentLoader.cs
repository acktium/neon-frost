using System;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Registry;

namespace NeonFrost.Core.Content
{
    /// <summary>Hält das Ergebnis eines Ladevorgangs: entweder alle Inhalte oder alle Fehler.</summary>
    public sealed class ContentLoadResult
    {
        internal ContentLoadResult(ContentDb db, ProblemList problems)
        {
            Db = db;
            Problems = problems;
        }

        /// <summary>null, wenn es auch nur einen Fehler gibt.</summary>
        public ContentDb Db { get; }

        public ProblemList Problems { get; }
        public bool IsLoaded => Db != null;
    }

    /// <summary>
    /// Lädt alle Inhalte, prüft Felder, Grenzen, Verweise und Fachregeln und liefert eine ContentDb oder die ganze Fehlerliste.
    /// Zum Laden gibt es genau diesen Weg, im Spiel wie im Werkzeug und im Test.
    /// </summary>
    public static class ContentLoader
    {
        /// <summary>Lädt mit den programmierten und den geplanten Bausteinen und trägt jedes gelesene Feld in catalog ein.</summary>
        public static ContentLoadResult Load(IContentSource source, FieldCatalog catalog = null)
        {
            var context = new ContentReadContext(catalog);
            return new ContentLoadResult(Load(source, context), context.Problems);
        }

        public static ContentDb Load(IContentSource source, ContentReadContext context)
        {
            return Load(source, new GameBlocks(), context);
        }

        /// <summary>Lädt gegen einen anderen Bausteinkatalog; null, wenn context.Problems danach Fehler enthält.</summary>
        public static ContentDb Load(IContentSource source, IBlockCatalog blocks, ContentReadContext context)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            LoadedContent content = new ContentFiles(source, blocks, context).ReadAll();
            return context.Problems.Count == 0 ? new ContentDb(content) : null;
        }
    }
}
