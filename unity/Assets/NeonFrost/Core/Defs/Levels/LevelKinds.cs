namespace NeonFrost.Core.Defs.Levels
{
    /// <summary>Nennt, was jenseits der Karte zu sehen ist.</summary>
    public enum Surroundings
    {
        Roof,
        Water,
        Sky
    }

    /// <summary>Nennt die Arten von Räumen und Gebäuden.</summary>
    public enum RoomKind
    {
        Home,
        Bar,
        Shop,
        Office,
        Lab,
        Vault,
        Factory,
        Hideout,
        Police,
        Bank,
        Secret,
        Arena
    }

    /// <summary>Nennt die besondere Nutzung eines Raums.</summary>
    public enum RoomUse
    {
        None,
        Shop,
        Bar,
        Club,
        Clinic,
        WeaponShop
    }

    /// <summary>Nennt die Arten von Gebieten.</summary>
    public enum ZoneKind
    {
        Start,
        Safe,
        GangTerritory,
        DanceFloor,
        Arena,
        Secret,
        Lobby,

        /// <summary>Balkon einer Turm-Etage: Nördlich davon liegt die Aussicht.</summary>
        Balcony
    }

    /// <summary>Nennt, wie die Wand läuft, in der eine Tür sitzt.</summary>
    public enum WallDirection
    {
        Horizontal,
        Vertical
    }

    /// <summary>Nennt, wohin eine verriegelte Tür führt.</summary>
    public enum LockedArea
    {
        None,
        Vault,
        Cell,
        Restricted
    }

    /// <summary>Nennt Orte, an denen man jemanden ansprechen oder etwas benutzen kann.</summary>
    public enum StationKind
    {
        Shop,
        Bar,
        Fixer,
        Mercenary,
        Doc,
        WeaponDealer,
        Armorer,
        Vending,
        Atm,
        Terminal
    }

    /// <summary>Nennt die Sicherheitsgeräte.</summary>
    public enum SecurityKind
    {
        Camera,
        Turret
    }

    /// <summary>Nennt, was eine Figur tut, solange nichts geschieht.</summary>
    public enum SpawnBehavior
    {
        Idle,
        Wander,
        Guard,
        Patrol
    }

    /// <summary>Nennt die besondere Aufgabe einer Figur.</summary>
    public enum SpawnRole
    {
        None,
        Target,
        Boss,
        Hostage,
        Keyholder,
        Psycho,
        GangLeader,
        Guest,
        Informant,

        /// <summary>Sternsinger; er kommt nur im Spiel dazu, nie aus einer Karte.</summary>
        Singer
    }

    /// <summary>Nennt die beiden Brüder in Dateien: big ist Kai, small ist Milo.</summary>
    public enum BrotherSlot
    {
        Big,
        Small
    }
}
