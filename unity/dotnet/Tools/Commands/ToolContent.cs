using NeonFrost.Core.Content;

namespace NeonFrost.Tools.Commands
{
    /// <summary>Lädt die Inhalte für einen Befehl; bei Fehlern druckt er sie, und das Ergebnis ist null.</summary>
    internal static class ToolContent
    {
        public static ContentDb Load(ToolContext context)
        {
            ContentLoadResult loaded = ContentLoader.Load(new DirectoryContentSource(context.ContentFolder));
            if (loaded.Problems.Count > 0)
            {
                context.Out.WriteLine(loaded.Problems.Format());
                return null;
            }

            return loaded.Db;
        }
    }
}
