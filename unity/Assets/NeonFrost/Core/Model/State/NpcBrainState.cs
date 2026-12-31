using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>
    /// Hält alles, was eine Figur denkt: Gemüt, Ziel, Verdacht, Ansage, Weg. Der Baustein Brain selbst merkt sich
    /// nichts.
    /// </summary>
    public sealed class NpcBrainState
    {
        internal readonly List<Vec2> PathList = new List<Vec2>();

        public NpcMood Mood { get; internal set; }

        /// <summary>Restliche Sekunden von Suche oder Flucht.</summary>
        public float MoodLeft { get; internal set; }

        /// <summary>Kennung der Figur, gegen die sie kämpft; 0 ohne Ziel.</summary>
        public int TargetId { get; internal set; }

        /// <summary>Kämpft gegen einen Bruder, wartet aber mit Abstand, bis vorn Platz ist (FrontLine).</summary>
        public bool IsHoldingBack { get; internal set; }

        /// <summary>Wo das Ziel zuletzt gesehen oder gehört wurde.</summary>
        public Vec2 LastKnownPos { get; internal set; }

        /// <summary>Sekunden, seit das Ziel zuletzt zu sehen war.</summary>
        public float SecondsSinceSeen { get; internal set; }

        /// <summary>Verdacht 0 bis 1; bei 1 ist der Bruder entdeckt.</summary>
        public float Suspicion { get; internal set; }

        /// <summary>Kennung dessen, dem der Verdacht gilt; 0 ohne Verdacht.</summary>
        public int SuspectId { get; internal set; }

        /// <summary>Angegriffen oder beleidigt: bleibt den Brüdern feindlich.</summary>
        public bool IsProvoked { get; internal set; }

        /// <summary>Durch Alarm oder Ruf wachsam: sieht weiter herum und erkennt schneller.</summary>
        public bool IsAlerted { get; internal set; }

        /// <summary>Restliche Schrecksekunden nach dem Entdecken: steht und greift nicht an.</summary>
        public float ReactionLeft { get; internal set; }

        /// <summary>Restliche Pause bis zum nächsten Angriff in Sekunden.</summary>
        public float AttackPauseLeft { get; internal set; }

        /// <summary>Laufende Ansage; null ohne. Nur AttackDirector setzt und löscht sie.</summary>
        public AttackPlan Plan { get; internal set; }

        /// <summary>Restliche Schüsse der laufenden Salve.</summary>
        public int ShotsLeft { get; internal set; }

        /// <summary>Sekunden bis zum nächsten Schuss der Salve.</summary>
        public float ShotGapLeft { get; internal set; }

        /// <summary>Gewünschte Geschwindigkeit in Pixel je Sekunde; MovementSystem glättet sie und bewegt.</summary>
        public Vec2 WantedVelocity { get; internal set; }

        /// <summary>Stellung im Kampf; Mixed ist beim Erzeugen schon in Flanker oder Anchor aufgelöst.</summary>
        public CombatStance Stance { get; internal set; }

        /// <summary>Seite beim Kreisen: 1 oder -1.</summary>
        public float StrafeSign { get; internal set; } = 1f;

        /// <summary>Sekunden bis zum Seitenwechsel oder zum nächsten Gedanken.</summary>
        public float ThinkLeft { get; internal set; }

        /// <summary>Wegpunkte in Weltpixeln.</summary>
        public IReadOnlyList<Vec2> Path => PathList;

        /// <summary>Nächster Wegpunkt.</summary>
        public int PathIndex { get; internal set; }

        /// <summary>Sekunden bis zur nächsten erlaubten Wegsuche.</summary>
        public float RepathLeft { get; internal set; }

        /// <summary>Sekunden ohne nennenswerte Bewegung, obwohl sie laufen will.</summary>
        public float StuckSeconds { get; internal set; }

        /// <summary>Nächster Punkt der Wachroute oder der Suche.</summary>
        public int PatrolIndex { get; internal set; }

        /// <summary>Restliche Sekunden Umsehen an einem Punkt.</summary>
        public float LookLeft { get; internal set; }

        /// <summary>Restzeit des laufenden Funkrufs in Sekunden; 0 ohne Ruf.</summary>
        public float CallLeft { get; internal set; }

        /// <summary>Sekunden, bis sie wieder rufen darf.</summary>
        public float CallCooldown { get; internal set; }

        /// <summary>Sekunden bis zum nächsten Spezialangriff eines Cyberpsychos oder Sprung eines Elitegegners.</summary>
        public float SpecialCooldown { get; internal set; }

        /// <summary>Restliche Sekunden der laufenden Spezialwirkung (Sprint, Sprung).</summary>
        public float SpecialLeft { get; internal set; }

        /// <summary>Richtung der laufenden Spezialwirkung, Länge 1.</summary>
        public Vec2 SpecialDirection { get; internal set; }

        /// <summary>Hat ihren Dienst schon geleistet: Hinweis gegeben, Geisel befreit, Ware verkauft.</summary>
        public bool IsServed { get; internal set; }

        /// <summary>Die laufende Ansage gehört zu einem Spezialangriff; für sie gilt eine eigene Mindestdauer.</summary>
        public bool IsSpecialAttack { get; internal set; }

        /// <summary>Hat seine Wut schon gezeigt: Schild und mehr Schaden gibt es nur einmal.</summary>
        public bool IsEnraged { get; internal set; }

        /// <summary>Angesagter Sprint in Pixel je Sekunde; Null heißt: normales Laufen.</summary>
        public Vec2 DashVelocity { get; internal set; }

        /// <summary>Kennung des Bosses, der sie gerufen hat; 0 bei allen anderen.</summary>
        public int BossId { get; internal set; }

        /// <summary>Solange sie lebt, nimmt ihr Boss nur diesen Anteil des Schadens; 1 heißt: kein Schutz.</summary>
        public float BossGuardFactor { get; internal set; } = 1f;

        /// <summary>Ort, den der laufende Funkruf meldet; er friert beim Beginn des Rufs ein.</summary>
        public Vec2 CallPos { get; internal set; }

        /// <summary>Sekunden, bis sie wieder etwas sagen darf.</summary>
        public float BarkLeft { get; internal set; }

        /// <summary>Restliche Kampfzeit eines Tieres; ist sie um, ruht es.</summary>
        public float FightLeft { get; internal set; }

        /// <summary>Restliche Ruhezeit eines Tieres.</summary>
        public float RestLeft { get; internal set; }

        /// <summary>Bis zu diesem Zeitpunkt der Ebene zählen weitere Treffer an ihr nicht als neues Verbrechen.</summary>
        public float CrimeUntil { get; internal set; }

        /// <summary>Sekunden bis zum nächsten Gedanken, den sie von selbst ausspricht.</summary>
        public float ChatterLeft { get; internal set; }

        /// <summary>Gehackt: Läuft die Zeit als Verbündeter ab, brennt der Roboter durch, statt wieder Feind zu sein.</summary>
        public bool BurnsOut { get; internal set; }

        /// <summary>Seite im Bandenkrieg: 1 oder 2; 0 bei allen anderen.</summary>
        public int WarSide { get; internal set; }

        /// <summary>Läuft vom Bandenkrieg davon und will nur noch weg.</summary>
        public bool IsLeavingWar { get; internal set; }
    }
}
