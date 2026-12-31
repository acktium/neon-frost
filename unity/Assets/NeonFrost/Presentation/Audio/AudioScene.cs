namespace NeonFrost.Presentation.Audio
{
    /// <summary>Nennt, wozu gerade Ton gebraucht wird; AppFlow bestimmt es, der MusicDirector wählt danach das Stück.</summary>
    public enum AudioScene
    {
        /// <summary>Titel, Heldenwahl und ihre Untermenüs.</summary>
        Menu,

        /// <summary>Eine Ebene läuft oder steht in der Pause.</summary>
        Floor,

        /// <summary>Lagerfeuer zwischen zwei Ebenen.</summary>
        Campfire,

        /// <summary>Fahrt zwischen zwei Etagen: Das Stück der Ebene läuft weiter.</summary>
        Elevator,

        /// <summary>Abstimmung auf der Spitze des Turms.</summary>
        Summit,
        GameOver,
        Victory
    }
}
