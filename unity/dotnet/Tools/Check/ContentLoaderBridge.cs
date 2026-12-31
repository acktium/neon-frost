using System;
using System.IO;
using System.Reflection;
using NeonFrost.Core.Content;

namespace NeonFrost.Tools.Check
{
    /// <summary>Nennt, wie weit das Laden der Inhalte gekommen ist.</summary>
    internal enum LoadState
    {
        NoLoader,
        Failed,
        Loaded
    }

    /// <summary>Hält das Ergebnis eines Ladeversuchs.</summary>
    internal sealed class LoadOutcome
    {
        public LoadOutcome(LoadState state, string message, ProblemList problems = null, FieldCatalog catalog = null)
        {
            State = state;
            Message = message;
            Problems = problems ?? new ProblemList();
            Catalog = catalog;
        }

        public LoadState State { get; }
        public string Message { get; }
        public ProblemList Problems { get; }
        public FieldCatalog Catalog { get; }
    }

    /// <summary>
    /// Ruft den ContentLoader des Kerns per Reflection auf, solange es ihn noch nicht gibt. Erwartet wird
    /// "public static ... Load(IContentSource source, ContentReadContext context)"; Fehler und Feldliste stehen danach im context.
    /// Sobald der Lader steht, darf diese Klasse durch einen gewöhnlichen Aufruf ersetzt werden.
    /// </summary>
    internal static class ContentLoaderBridge
    {
        private const string LoaderName = "NeonFrost.Core.Content.ContentLoader";

        public static LoadOutcome Load(string contentFolder)
        {
            return Load(typeof(ContentReadContext).Assembly.GetType(LoaderName), contentFolder);
        }

        public static LoadOutcome Load(Type loader, string contentFolder)
        {
            if (loader == null)
            {
                return new LoadOutcome(LoadState.NoLoader, "Inhalte: noch kein Lader");
            }

            MethodInfo load = loader.GetMethod("Load", BindingFlags.Public | BindingFlags.Static, null,
                new[] { typeof(IContentSource), typeof(ContentReadContext) }, null);
            if (load == null)
            {
                return new LoadOutcome(LoadState.Failed,
                    "ContentLoader hat keine Methode \"public static Load(IContentSource, ContentReadContext)\".");
            }

            if (!Directory.Exists(contentFolder))
            {
                return new LoadOutcome(LoadState.Failed, "Der Ordner Content fehlt.");
            }

            var source = new DirectoryContentSource(contentFolder);
            var context = new ContentReadContext();
            load.Invoke(null, BindingFlags.DoNotWrapExceptions, null, new object[] { source, context }, null);
            string message = source.ListFiles("", ".json").Count + " JSON-Dateien im Ordner, " + context.Problems.Count + " Fehler.";
            return new LoadOutcome(LoadState.Loaded, message, context.Problems, context.Catalog);
        }
    }
}
