namespace NeonFrost.Core.Model
{
    /// <summary>Nennt, woher ein Geräusch kommt. Verstärkung rufen nur Schüsse und Explosionen.</summary>
    public enum NoiseCause
    {
        /// <summary>Schritte, Türen, Schläge, Sägen, Glas, Ablenkung.</summary>
        Other,
        Shot,
        Explosion
    }
}
