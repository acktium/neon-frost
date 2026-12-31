using System.IO;

namespace NeonFrost.Host
{
    /// <summary>Kennt die Orte von Inhalten und Musik: im Editor im Projekt, im fertigen Spiel in StreamingAssets.</summary>
    internal sealed class ContentFolder
    {
        /// <param name="chosen">Ordner aus -content oder null.</param>
        /// <param name="dataPath">Application.dataPath; im Editor der Ordner Assets.</param>
        public ContentFolder(string chosen, bool isEditor, string dataPath, string streamingAssetsPath)
        {
            Root = Path.GetFullPath(chosen ?? (isEditor
                ? Path.Combine(dataPath, "..", "Content")
                : Path.Combine(streamingAssetsPath, "Content")));
        }

        public string Root { get; }

        public string SpriteFile(string id) => Path.Combine(Root, "sprites", id + ".png");

        public string SoundFile(string file) => Path.Combine(Root, "sounds", file);

        /// <summary>
        /// Sucht ein Musikstück neben Content (fertiges Spiel) und neben dem Ordner unity (Projekt). Null, wenn es fehlt.
        /// </summary>
        public string FindMusic(string file)
        {
            string beside = Path.Combine(Root, "..", "music", file);
            string project = Path.Combine(Root, "..", "..", "music", file);
            return File.Exists(beside) ? Path.GetFullPath(beside) : File.Exists(project) ? Path.GetFullPath(project) : null;
        }
    }
}
