namespace NeonFrost.Core.Content
{
    /// <summary>Nennt die Arten von Inhalten: Ordnernamen unter Content und Zielarten von Verweisen.</summary>
    public static class ContentKinds
    {
        public const string Weapons = "weapons";
        public const string Enemies = "enemies";
        public const string Bosses = "bosses";
        public const string Classes = "classes";
        public const string Mods = "mods";
        public const string Items = "items";
        public const string Props = "props";
        public const string Affixes = "affixes";
        public const string Objectives = "objectives";
        public const string Options = "options";
        public const string Floors = "floors";
        public const string Levels = "levels";
        public const string Tuning = "tuning";
        public const string Texts = "texts";
        public const string Sprites = "sprites";
        public const string Sounds = "sounds";
        public const string Music = "music";

        // Zielarten ohne eigenen Ordner
        /// <summary>Figurensätze aus sprites.json (thug, hero_big_runner ...).</summary>
        public const string Characters = "characters";

        /// <summary>Alles, was auf dem Boden liegen kann: Items, Waffen, Credits, Munition, Datenchip, Implantat.</summary>
        public const string Pickups = "pickups";

        /// <summary>Alles, was im Level steht und denkt: Gegner und Bosse.</summary>
        public const string Actors = "actors";

        /// <summary>Kachelarten aus tuning/tiles.</summary>
        public const string Tiles = "tiles";

        /// <summary>Spezialangriffe der Cyberpsychos aus tuning/psycho.</summary>
        public const string PsychoAbilities = "psychoAbilities";
    }
}
