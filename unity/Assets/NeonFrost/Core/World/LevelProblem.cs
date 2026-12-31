namespace NeonFrost.Core.World
{
    /// <summary>Beschreibt einen Mangel einer Karte so, dass man ihn ohne Suchen findet und beheben kann.</summary>
    public sealed class LevelProblem
    {
        internal LevelProblem(string level, string title, string thing, int tileX, int tileY, string remedy, bool isWarning = false)
        {
            Level = level;
            Title = title;
            Thing = thing;
            TileX = tileX;
            TileY = tileY;
            Remedy = remedy;
            IsWarning = isWarning;
        }

        /// <summary>Kennung der Karte, zugleich der Dateiname ohne Endung.</summary>
        public string Level { get; }

        /// <summary>Was nicht stimmt, in wenigen Worten.</summary>
        public string Title { get; }

        /// <summary>Was betroffen ist, mit seiner Kennung in der Datei.</summary>
        public string Thing { get; }

        public int TileX { get; }
        public int TileY { get; }

        /// <summary>Was zu tun ist.</summary>
        public string Remedy { get; }

        /// <summary>Wahr: Die Karte ist spielbar, aber wahrscheinlich nicht so gemeint.</summary>
        public bool IsWarning { get; }

        public string Place => "Kachel " + TileX + ", " + TileY;

        public override string ToString()
        {
            return Level + ": " + Title + " - " + Thing + " bei " + Place + ". " + Remedy;
        }
    }
}
