using NeonFrost.Core.Defs;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Hält die Wahl für einen Bruder: Klasse, bereit oder nicht.</summary>
    internal sealed class HeroCard
    {
        public int Brother { get; set; }
        public int ClassIndex { get; set; }
        public ClassDef Class { get; set; }
        public bool IsReady { get; set; }

        /// <summary>Wahr beim Fortsetzen: Die Klasse steht im Spielstand.</summary>
        public bool IsFixed { get; set; }

        /// <summary>Falsch, wenn dieser Bruder im fortgesetzten Lauf nicht mitspielt.</summary>
        public bool IsNeeded { get; set; }

        /// <summary>Wie es diesem Bruder im Spielstand geht; null bei einem neuen Lauf.</summary>
        public string SavedText { get; set; }
    }
}
