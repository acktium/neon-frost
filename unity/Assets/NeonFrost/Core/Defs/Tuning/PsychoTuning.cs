using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält die Cyberpsychos: Leben, Raserei und Spezialangriffe. Datei: tuning/psycho.json.</summary>
    public sealed class PsychoTuning
    {
        internal PsychoTuning(FieldReader r)
        {
            Health = r.Float("health", 1f, 5000f, "Leben, fester Teil");
            HealthPerFloor = r.Float("healthPerFloor", 0f, 1000f, "Leben je Ebene");
            SoloHealthFactor = r.Float("soloHealthFactor", 0.1f, 2f, "Lebensfaktor, wenn nur ein Bruder spielt");
            SpeedFactor = r.Float("speedFactor", 0.1f, 3f, "Tempofaktor auf die Figur, aus der er wurde");
            DamageFactor = r.Float("damageFactor", 0.1f, 5f, "Schadensfaktor");
            CivilianDamageFactor = r.Float("civilianDamageFactor", 0.1f, 5f, "Schadensfaktor gegen Bewohner");
            SightPx = r.Float("sightPx", 50f, 2000f, "Sichtweite");
            RageBelowHealthFraction = r.Float("rageBelowHealthFraction", 0f, 1f, "unter diesem Lebensanteil rast er");
            RageShield = r.Float("rageShield", 0f, 500f, "Schild beim Beginn der Raserei");
            RageDamageFactor = r.Float("rageDamageFactor", 1f, 3f, "Schadensfaktor in der Raserei");
            InterruptPauseSeconds = r.Float("interruptPauseSeconds", 0f, 30f, "Pause, wenn ein Treffer die Ansage bricht");
            CivilianFleeRangePx = r.Float("civilianFleeRangePx", 0f, 2000f, "so weit fliehen Bewohner vor ihm");
            CivilianFleeSeconds = r.Float("civilianFleeSeconds", 0f, 60f, "so lange fliehen sie");
            FirstAbilityMinSeconds = r.Float("firstAbilityMinSeconds", 0f, 30f, "frühester erster Spezialangriff");
            FirstAbilityMaxSeconds = r.Float("firstAbilityMaxSeconds", 0f, 30f, "spätester erster Spezialangriff");
            DetectFactor = r.Float("detectFactor", 0.1f, 2f, "Zeitfaktor, bis er einen Bruder erkennt");
            var abilities = new List<PsychoAbilityDef>();
            foreach (KeyValuePair<string, FieldReader> entry in r.ObjectMap("abilities", 1, 20, "Spezialangriffe"))
            {
                abilities.Add(new PsychoAbilityDef(entry.Key, entry.Value));
            }

            Abilities = new DefTable<PsychoAbilityDef>(ContentKinds.PsychoAbilities, abilities);
        }

        public float Health { get; }
        public float HealthPerFloor { get; }
        public float SoloHealthFactor { get; }
        public float SpeedFactor { get; }
        public float DamageFactor { get; }
        public float CivilianDamageFactor { get; }
        public float SightPx { get; }
        public float RageBelowHealthFraction { get; }
        public float RageShield { get; }
        public float RageDamageFactor { get; }
        public float InterruptPauseSeconds { get; }
        public float CivilianFleeRangePx { get; }
        public float CivilianFleeSeconds { get; }
        public float FirstAbilityMinSeconds { get; }
        public float FirstAbilityMaxSeconds { get; }
        public float DetectFactor { get; }
        public DefTable<PsychoAbilityDef> Abilities { get; }
    }
}
