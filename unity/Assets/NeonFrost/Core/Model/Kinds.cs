namespace NeonFrost.Core.Model
{
    /// <summary>Benennt die beiden Brüder. Der Zahlenwert ist zugleich der Platz in TickInput: Big ist First, Small ist Second.</summary>
    public enum BrotherId
    {
        /// <summary>Kai, der Große.</summary>
        Big = 0,

        /// <summary>Milo, der Kleine.</summary>
        Small = 1
    }

    /// <summary>Nennt, was ein Bruder gerade tut. Genau einer gilt; was darin erlaubt ist, steht in Systems/PlayerRules.</summary>
    public enum PlayerMode
    {
        /// <summary>Steht oder läuft und darf alles.</summary>
        Free,

        /// <summary>Ausweichrolle: feste Richtung, abfallendes Tempo.</summary>
        Rolling,

        /// <summary>Schwung des Sprunghiebs nach einer Rolle.</summary>
        Leaping,

        /// <summary>Blitzschritt des Kuriers.</summary>
        Dashing,

        /// <summary>Rammbock des Brechers.</summary>
        Ramming,

        /// <summary>Hält ein Opfer im Griff (stiller Niederschlag). Das Halten der Aktionstaste ist kein eigener Modus.</summary>
        Channeling,

        Stunned,
        Frozen,
        Asleep,

        /// <summary>Liegt am Boden, bis jemand aufhilft oder ein Klon-Chip greift.</summary>
        Downed,

        /// <summary>Steckt in Spind oder Müllcontainer: unsichtbar, kann nur wieder aussteigen (HideoutService).</summary>
        Hidden
    }

    /// <summary>Nennt die Handlungen, die ein Modus erlauben oder sperren kann.</summary>
    public enum PlayerAction
    {
        Move,
        Shoot,
        Melee,
        Roll,
        Ability,
        Item,
        Interact,
        SwitchWeapon
    }

    /// <summary>Nennt den Gemütszustand einer Figur, die kein Bruder ist.</summary>
    public enum NpcMood
    {
        /// <summary>Weiß von nichts: steht, schlendert, läuft Streife.</summary>
        Calm,

        /// <summary>Hat etwas gehört oder jemanden verloren und sucht.</summary>
        Search,

        /// <summary>Hat ein Ziel und kämpft.</summary>
        Combat,

        /// <summary>Läuft vor Gefahr weg.</summary>
        Flee
    }

    /// <summary>Nennt die Zustände, die jeder Figur anhaften können. Jeder braucht eine Zeile in StatusTable.</summary>
    public enum StatusKind
    {
        /// <summary>Brennt: Feuerschaden je Takt.</summary>
        Burning,

        /// <summary>Gekühlt: langsamer; sammelt sich bis zum Einfrieren.</summary>
        Chilled,

        /// <summary>Eingefroren: steht still, Nahkampf trifft besonders hart.</summary>
        Frozen,

        /// <summary>Betäubt: steht still.</summary>
        Stunned,

        /// <summary>Schläft: steht still, wacht durch Schaden auf.</summary>
        Asleep,

        /// <summary>Verlangsamt ohne Kältestapel.</summary>
        Slowed
    }

    /// <summary>Nennt, wie es um einen Auftrag steht.</summary>
    public enum ObjectiveStatus
    {
        Open,
        Done,

        /// <summary>Nicht mehr erfüllbar (Geisel tot). Blockiert den Aufzug nicht.</summary>
        Failed
    }

    /// <summary>Nennt, womit diese Ebene endet; GameSession macht daraus die nächste Phase.</summary>
    public enum FloorOutcome
    {
        Running,

        /// <summary>Die Brüder sind mit dem Aufzug abgefahren.</summary>
        Completed,

        /// <summary>Beide lagen ohne Klon-Chip am Boden: eine Ebene zurück.</summary>
        Setback,

        /// <summary>Beide lagen ohne Klon-Chip und ohne erlaubten Rückfall am Boden.</summary>
        Defeat
    }
}
