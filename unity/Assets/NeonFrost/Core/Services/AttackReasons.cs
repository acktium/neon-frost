namespace NeonFrost.Core.Services
{
    /// <summary>Nennt die Anlässe, aus denen Gangs und Konzern angreifen; so stehen sie im Ereignis Spotted.</summary>
    public static class AttackReasons
    {
        public const string None = "";

        /// <summary>Ein Bruder hat ihn oder seine Leute angegriffen.</summary>
        public const string Provoked = "provoked";

        /// <summary>Auf der Ebene läuft ein Alarm.</summary>
        public const string Alarm = "alarm";

        /// <summary>Nach den Brüdern wird gefahndet.</summary>
        public const string Wanted = "wanted";

        /// <summary>Kameraden haben ihn gerufen, oder er sah einen sterben.</summary>
        public const string Called = "called";

        /// <summary>Ein Bruder steht im Sperrbereich.</summary>
        public const string Trespassing = "trespassing";
    }

    /// <summary>Nennt, was einen Alarm auslöst; so steht es im Ereignis AlarmChanged.</summary>
    public static class AlarmReasons
    {
        /// <summary>Jemand steht im Sperrbereich.</summary>
        public const string Trespassing = "trespassing";

        /// <summary>Eine Kamera erkennt Gesuchte.</summary>
        public const string Wanted = "wanted";

        /// <summary>Ein Safe wurde geknackt.</summary>
        public const string Theft = "theft";

        /// <summary>Ein Gerät wurde gehackt oder angezapft.</summary>
        public const string Hack = "hack";

        /// <summary>Zu viel Lärm im Sperrbereich.</summary>
        public const string Noise = "noise";
    }
}
