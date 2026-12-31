using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>
    /// Hält Takt und Grenzen eines Klon-Ausbruchs: Ein zerbrochener Tank lässt nach einer Ansage einen Klon frei, höchstens
    /// einige zugleich (W-10). Datei: tuning/outbreak.json.
    /// </summary>
    public sealed class OutbreakTuning
    {
        internal OutbreakTuning(FieldReader r)
        {
            Tank = r.Key("tank", ContentKinds.Props, "Ding, in dem ein Klon schwimmt");
            Clone = r.Key("clone", ContentKinds.Enemies, "Figur, die aus einem Tank steigt und Gefallene ansteckt");
            MaxClones = r.Int("maxClones", 1, 20, "höchstens so viele Klone leben oder steigen zugleich aus");
            HatchSeconds = r.Float("hatchSeconds", 1f, 30f, "Ansage vom Bruch bis zum Aussteigen");
            HatchBelowPx = r.Float("hatchBelowPx", 0f, 100f, "so weit vor dem Tank steigt der Klon aus");
            HatchStunSeconds = r.Float("hatchStunSeconds", 0f, 10f, "so lange ist ein ausgestiegener Klon benommen");
            ChainRadiusPx = r.Float("chainRadiusPx", 0f, 2000f, "nur so nah reißt der erste Bruch den nächsten Tank mit");
            ChainSeconds = r.Float("chainSeconds", 0.5f, 60f, "nach dieser Zeit bricht der Nachbartank");
            InfectionRadiusPx = r.Float("infectionRadiusPx", 0f, 500f, "wer so nah an einem Klon stirbt, steht als Klon wieder auf");
            InfectionStunSeconds = r.Float("infectionStunSeconds", 0f, 10f, "so lange ist ein Angesteckter benommen");
            MaxInfections = r.Int("maxInfections", 0, 50, "höchstens so viele Ansteckungen je Ebene");
            WarningSeconds = r.Float("warningSeconds", 0f, 30f, "so lange pulst das rote Warnlicht am ersten Tank");
            CrackLoudness = r.Float("crackLoudness", 0f, 2f, "Faktor auf die Lautstärke der Sirene beim ersten Bruch");
            CrackShake = r.Float("crackShake", 0f, 1f, "Stärke des Bildwackelns beim ersten Bruch");
            MoanSeconds = r.Float("moanSeconds", 0.5f, 60f, "alle so viele Sekunden stöhnt ein Klon in der Nähe");
        }

        public string Tank { get; }
        public string Clone { get; }
        public int MaxClones { get; }
        public float HatchSeconds { get; }
        public float HatchBelowPx { get; }
        public float HatchStunSeconds { get; }
        public float ChainRadiusPx { get; }
        public float ChainSeconds { get; }
        public float InfectionRadiusPx { get; }
        public float InfectionStunSeconds { get; }
        public int MaxInfections { get; }
        public float WarningSeconds { get; }
        public float CrackLoudness { get; }
        public float CrackShake { get; }
        public float MoanSeconds { get; }
    }
}
