namespace NeonFrost.Core.Defs
{
    /// <summary>Nennt die Schadensarten; wie sie auf Körper wirken, steht in tuning/combat.</summary>
    public enum DamageType
    {
        Kinetic,
        Energy,
        Shock,
        Fire,
        Cryo,
        Explosive,
        Blade,
        Blunt,
        Tranq
    }

    /// <summary>Nennt die Körperarten, auf die Schadensarten verschieden wirken.</summary>
    public enum BodyKind
    {
        Flesh,
        Armor,
        Robot
    }

    /// <summary>Nennt die Seiten, zu denen eine Figur gehören kann.</summary>
    public enum Faction
    {
        Civil,
        Gang,
        Corp,
        Law,
        Psycho
    }

    /// <summary>Nennt, wie viel Deckung ein Prop gibt.</summary>
    public enum CoverKind
    {
        None,

        /// <summary>Deckt nur Geduckte.</summary>
        Low,

        /// <summary>Deckt auch Stehende.</summary>
        High
    }

    /// <summary>Nennt die Werte eines Bruders, die Klassen und Implantate multiplizieren dürfen.</summary>
    public enum StatKind
    {
        MoveSpeed,
        DamageTaken,
        ExplosionDamageTaken,
        MeleeDamage,
        MeleeReach,
        RollCooldown,
        AbilityCooldown,
        ExplosionRadius,
        AmmoGain,
        CreditGain,
        CreditPickupRange,
        ReviveTime
    }

    /// <summary>Nennt die Stellung, die ein Gegner im Kampf sucht; die Abstände stehen in tuning/enemies.</summary>
    public enum CombatStance
    {
        /// <summary>Drückt nach vorn.</summary>
        Hunter,

        /// <summary>Hält kurzen Abstand und rückt nach.</summary>
        Close,

        /// <summary>Kreist und kommt von der Seite.</summary>
        Flanker,

        /// <summary>Hält Position auf Entfernung.</summary>
        Anchor,

        /// <summary>Jede zweite Figur ist Anker, die anderen kommen von der Seite.</summary>
        Mixed
    }

    /// <summary>Nennt, was eine Figur an ihrer Station anbietet.</summary>
    public enum ServiceKind
    {
        Shop,
        Bar,
        Music,
        Jobs,
        Doctor,
        Weapons,
        Armor
    }
}
