using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>
    /// Beschreibt einen angesagten Spezialangriff eines Cyberpsychos. Ein Treffer während der Ansage bricht ihn ab.
    /// Werte, die ein Angriff nicht braucht, fehlen in der Datei und sind 0.
    /// </summary>
    public sealed class PsychoAbilityDef : Def
    {
        internal PsychoAbilityDef(string id, FieldReader r) : base(id)
        {
            Name = r.Text("name", "Name in der Ansage");
            WindupSeconds = r.Float("windupSeconds", 0.1f, 5f, "sichtbare Ansage");
            CooldownSeconds = r.Float("cooldownSeconds", 0.5f, 60f, "Pause bis zum nächsten Spezialangriff");
            MinDistancePx = r.FloatOr("minDistancePx", 0f, 1000f, 0f, "kleinste Entfernung zum Ziel");
            MaxDistancePx = r.Float("maxDistancePx", 10f, 1000f, "größte Entfernung zum Ziel");
            SpeedPxPerSecond = r.FloatOr("speedPxPerSecond", 0f, 1500f, 0f, "Tempo des Sprungs");
            SprintSeconds = r.FloatOr("sprintSeconds", 0f, 10f, 0f, "Dauer des schnellen Laufs");
            DamageTakenFactor = r.FloatOr("damageTakenFactor", 0f, 1f, 1f, 
                "Schadensfaktor gegen ihn: im Ausweichsprint außer im Nahkampf, sonst immer außer bei Explosion und Strom");
            RadiusPx = r.FloatOr("radiusPx", 0f, 600f, 0f, "Radius der Druckwelle");
            Damage = r.FloatOr("damage", 0f, 200f, 0f, "Schaden vor den Zuschlägen des Cyberpsychos");
            KnockbackPxPerSecond = r.FloatOr("knockbackPxPerSecond", 0f, 2000f, 0f, "Rückstoß");
            AbilityJamSeconds = r.FloatOr("abilityJamSeconds", 0f, 20f, 0f, "so lange ist die Fähigkeit des Bruders gesperrt");
            FireJamSeconds = r.FloatOr("fireJamSeconds", 0f, 5f, 0f, "so lange kann der Bruder nicht schießen");
        }

        public string Name { get; }
        public float WindupSeconds { get; }
        public float CooldownSeconds { get; }
        public float MinDistancePx { get; }
        public float MaxDistancePx { get; }
        public float SpeedPxPerSecond { get; }
        public float SprintSeconds { get; }
        public float DamageTakenFactor { get; }
        public float RadiusPx { get; }
        public float Damage { get; }
        public float KnockbackPxPerSecond { get; }
        public float AbilityJamSeconds { get; }
        public float FireJamSeconds { get; }
    }
}
