using System;
using NeonFrost.Core.Math;

namespace NeonFrost.Core.Api
{
    /// <summary>
    /// Nennt, was in einem Schritt geschah. Ereignisse sind für Bild, Ton und Vibration da; Regeln lesen sie nie.
    /// Zu jeder Art steht, welche Felder von SimEvent gelten. Source und Target sind Kennungen, 0 heißt niemand.
    /// </summary>
    public enum SimEventKind
    {
        // Kampf
        /// <summary>Treffer an einer Figur. Source, Target, Pos, Dir, Amount = verlorenes Leben, Amount2 = verlorener Schild,
        /// Key = Schadensart in Kleinbuchstaben, Flags. Kam nichts an, steht der Grund in Flags und Amount ist 0.</summary>
        Hit,

        /// <summary>Schuss. Source, Pos = Mündung, Dir, Key = Waffe; ein Ereignis je Schuss, nicht je Schrotkugel.</summary>
        Shot,

        /// <summary>Schlag. Source, Pos, Dir, Amount = Reichweite px, Amount2 = halber Winkel, Key = Waffe.</summary>
        Swing,

        /// <summary>Ein Geschoss endet ohne Treffer an einer Figur. Source, Pos, Dir, Key = Kachelart oder Propart.</summary>
        Impact,

        /// <summary>
        /// Ein Geschoss prallt ab oder wird zurückgeworfen. Source, Target = wer abwehrt oder 0, Pos, Dir = neue
        /// Richtung.
        /// </summary>
        Deflected,

        /// <summary>Strahl oder Blitz von Pos nach Pos + Dir. Source, Target, Key = Waffe.</summary>
        Beam,

        /// <summary>Explosion. Source, Pos, Amount = Radius px, Amount2 = Schaden in der Mitte.</summary>
        Explosion,

        /// <summary>Feuerfläche entsteht. Source, Pos, Amount = Radius px, Amount2 = Sekunden.</summary>
        FireStarted,

        /// <summary>Ansage beginnt; die Form steht im AttackPlan der Quelle. Source, Target, Pos, Dir, Amount = Sekunden.</summary>
        WindupStarted,

        /// <summary>Ansage endet ohne Angriff. Source, Pos.</summary>
        WindupCancelled,

        /// <summary>
        /// Figur stirbt. Source = Täter, Target, Pos, Dir = Richtung des letzten Treffers, Amount = Tempo des Rückstoßes in
        /// px je Sekunde, Key = Art, Flags.
        /// </summary>
        Death,

        /// <summary>Kurzer Stillstand beginnt. Amount = Sekunden.</summary>
        HitStop,

        // Brüder
        /// <summary>Bruder geht zu Boden. Source = Täter, Target, Pos.</summary>
        Downed,

        /// <summary>Bruder steht wieder. Source = Helfer oder 0, Target, Pos, Key = revive, chip, cloud oder second.</summary>
        Revived,

        /// <summary>Leben oder Schild kommt dazu. Source, Target, Pos, Amount = Leben, Amount2 = Schild.</summary>
        Healed,

        /// <summary>Bruder rollt los. Source, Pos, Dir.</summary>
        Roll,

        /// <summary>Hörbarer Schritt. Source, Pos, Amount = Hörweite px, Key = Kachelart.</summary>
        Footstep,

        /// <summary>Nachladen beginnt. Source, Amount = Sekunden, Key = Waffe.</summary>
        ReloadStarted,

        /// <summary>Nachladen fertig. Source, Key = Waffe.</summary>
        ReloadFinished,

        /// <summary>Abzug ohne Munition. Source, Key = Waffe.</summary>
        EmptyClick,

        /// <summary>Andere Waffe in der Hand. Source, Key = Waffe.</summary>
        WeaponSwitched,

        /// <summary>Fähigkeit gewirkt. Source, Pos, Dir, Amount = Radius oder Weite px, Key = Klasse.</summary>
        AbilityUsed,

        /// <summary>Fähigkeit wieder bereit. Source.</summary>
        AbilityReady,

        /// <summary>Item benutzt. Source, Pos, Key = Item.</summary>
        ItemUsed,

        /// <summary>Handlung ging nicht, nichts verbraucht. Source, Key = Textschlüssel.</summary>
        Refused,

        // Zustände
        /// <summary>
        /// Zustand beginnt oder wird verlängert. Source, Target, Amount = Restsekunden, Amount2 = 1, wenn er neu
        /// ist, Key = Zustand in Kleinbuchstaben.
        /// </summary>
        StatusStarted,

        /// <summary>Zustand endet. Target, Key = Zustand in Kleinbuchstaben.</summary>
        StatusEnded,

        /// <summary>Tarnung beginnt (Amount = Sekunden) oder bricht (Amount = 0). Source.</summary>
        CloakChanged,

        // Gegner
        /// <summary>Gegner entdeckt einen Bruder. Source, Target, Pos, Key = Anlass aus AttackReasons oder leer.</summary>
        Spotted,

        /// <summary>Gegner ruft Hilfe: Amount = Sekunden bis zum Funkspruch, 0 = Ruf abgesetzt. Source, Pos.</summary>
        CallForHelp,

        /// <summary>Alarm beginnt (Amount = Sekunden, Key = Anlass aus AlarmReasons) oder endet (0). Source, Pos.</summary>
        AlarmChanged,

        /// <summary>Verstärkung ist gerufen. Pos = gemeldeter Ort, Amount = Zahl, Amount2 = Sekunden bis zur Ankunft.</summary>
        Reinforcement,

        /// <summary>Fahndungssterne geändert. Amount = Sterne, Amount2 = vorher.</summary>
        WantedChanged,

        /// <summary>
        /// Verbrechen wurde gemeldet. Source = Täter, Target = Opfer, Pos, Key = Art, Amount = Zahl der Zeugen,
        /// Amount2 = 1, wenn das Opfer Polizist war.
        /// </summary>
        Crime,

        /// <summary>Figur sagt etwas. Source, Key = Schlüssel aus barks, Amount = Nummer der Zeile, Amount2 = Sekunden.</summary>
        Bark,

        /// <summary>Boss wacht auf. Source, Pos.</summary>
        BossAwake,

        /// <summary>Boss wechselt die Phase. Source, Pos, Amount = Phase ab 1, Key = Textschlüssel.</summary>
        BossPhase,

        /// <summary>Figur erscheint. Source, Pos, Key = Art.</summary>
        Spawned,

        /// <summary>Figur wechselt die Seite: Amount = Sekunden als Verbündeter, 0 = wieder fremd. Source = Bruder, Target.</summary>
        AllyChanged,

        // Welt
        /// <summary>Tür geht auf oder zu. Source, Target = Tür, Pos, Amount = 1 offen, 0 zu.</summary>
        DoorChanged,

        /// <summary>Schloss ist auf. Source, Target = Tür oder Prop, Pos.</summary>
        Unlocked,

        /// <summary>
        /// Kachel ist eine andere. Target = 1, wenn sie ein Fenster war, sonst 0, Pos = Mitte, Amount = Kachel x,
        /// Amount2 = Kachel y, Key = neue Kachelart.
        /// </summary>
        TileChanged,

        /// <summary>Prop zerstört. Source, Target, Pos, Key = Art.</summary>
        PropDestroyed,

        /// <summary>Prop benutzt, geöffnet oder gehackt. Source, Target, Pos, Key = Art.</summary>
        PropUsed,

        /// <summary>Gerät aus (Amount = Sekunden) oder wieder an (0). Source, Target, Pos.</summary>
        DeviceChanged,

        /// <summary>Fund fällt heraus. Target, Pos, Amount = Menge, Key = Item.</summary>
        LootDropped,

        /// <summary>Fund aufgehoben oder gekauft. Source, Target, Pos, Amount = Menge, Amount2 = Preis, Key = Item.</summary>
        PickedUp,

        /// <summary>Geldbeutel geändert. Source, Amount = Unterschied, Amount2 = neuer Stand.</summary>
        CreditsChanged,

        /// <summary>Wetter wechselt. Amount = Sekunden Überblendung, Key = neuer Zustand.</summary>
        WeatherChanged,

        /// <summary>Blitz: Ansage (Amount = Sekunden) oder Einschlag (0). Pos, Amount2 = Radius px.</summary>
        Lightning,

        // Lauf
        /// <summary>
        /// Auftrag geändert. Target = Auftrag, Amount = erledigte Ziele, Amount2 = nötige Ziele, Key = open, done oder
        /// failed.
        /// </summary>
        ObjectiveChanged,

        /// <summary>Aufzug hat Strom. Pos.</summary>
        ElevatorOpened,

        /// <summary>Abfahrt. Pos.</summary>
        ElevatorLeft,

        /// <summary>
        /// Klon-Chip verbraucht oder bekommen. Amount = Unterschied, Amount2 = neuer Stand, Key = used, bought oder boss.
        /// </summary>
        ChipsChanged,

        /// <summary>Implantat eingebaut. Source, Key = Implantat.</summary>
        ModInstalled,

        /// <summary>
        /// Hinweis für die Brüder. Source = betroffener Bruder oder 0, Key = Textschlüssel, Amount = Wichtigkeit 0 bis
        /// 3. Geht es um eine Gang: Target = ihre Nummer (GangCorner.Number), Amount2 = Zahl für den Text.
        /// </summary>
        Notice,

        /// <summary>Klang ohne eigenes Ereignis. Source, Pos, Key = Klang aus sounds, Amount = Faktor auf seine Lautstärke.</summary>
        Sound,

        /// <summary>Bild wackelt. Pos, Dir = Richtung oder 0, Amount = Stärke 0 bis 1.</summary>
        Shake,

        /// <summary>Verriegelte Tür hält einem Treffer stand. Source = Bruder, Pos = Mitte der Tür.</summary>
        DoorHeld,

        /// <summary>Wetterleuchten: Der ganze Himmel blitzt auf, ohne Einschlag; der Donner folgt als Sound.</summary>
        SkyFlash,

        /// <summary>
        /// Gerufene Verstärkung: Key = soon (Amount2 = Restsekunden), arrived (Pos = Eingang) oder cancelled. Amount = Zahl.
        /// </summary>
        ReinforcementStage,

        /// <summary>Eine Streife kommt. Pos = wo sie erscheint, Amount = Sekunden bis dahin.</summary>
        PatrolAnnounced,

        /// <summary>Der nächste Zeuge meldet eine Tat. Source = Zeuge, Target = Täter, Pos = Ort des Zeugen.</summary>
        WitnessReported,

        /// <summary>Alle lagen ohne Klon-Chip: Rückfall. Amount = Ebene, auf der es weitergeht, Amount2 = verlorene Credits.</summary>
        FellBack,

        /// <summary>Die Leine ("Nie geteilt") bremst einen Bruder; in jedem Schritt, solange er weiter will. Source.</summary>
        HeldBack,

        /// <summary>Bruder blättert durch seine Items. Source, Key = Item, das jetzt gewählt ist.</summary>
        ItemSelected,

        /// <summary>Netzläufer wählt einen anderen Hack. Source, Pos, Amount = Nummer in HackProgram.</summary>
        HackChanged
    }

    /// <summary>Beschreibt einen Treffer oder Tod genauer. Dieselben Kennzeichen trägt schon die Anfrage an DamageService.</summary>
    [Flags]
    public enum HitFlags
    {
        None = 0,
        Crit = 1,

        /// <summary>Schadensart wirkt an diesem Körper besonders gut.</summary>
        Strong = 2,

        /// <summary>Schadensart wirkt an diesem Körper schlecht.</summary>
        Weak = 4,

        /// <summary>Ein Überraschungsfaktor galt.</summary>
        Surprise = 8,

        Melee = 16,
        Explosion = 32,

        /// <summary>Schaden über Zeit: Brand, Feuerfläche.</summary>
        OverTime = 64,

        /// <summary>Sprunghieb.</summary>
        Leap = 128,

        /// <summary>Zurückgeworfenes Geschoss.</summary>
        Deflected = 256,

        /// <summary>Ein Bruder traf den anderen.</summary>
        Friendly = 512,

        /// <summary>Der Schild fing alles ab.</summary>
        Shielded = 1024,

        /// <summary>Nichts kam an: Schutz nach Rolle, Aufhelfen, Ebenenbeginn.</summary>
        Invulnerable = 2048,

        /// <summary>Nichts kam an: Diese Figur ist gegen diese Art gefeit.</summary>
        Immune = 4096,

        /// <summary>Der Treffer war tödlich oder warf den Bruder um.</summary>
        Lethal = 8192,

        /// <summary>Boss oder Cyberpsycho getroffen.</summary>
        Boss = 16384,

        /// <summary>Elitegegner getroffen.</summary>
        Elite = 32768
    }

    /// <summary>Trägt ein Ereignis eines Schritts: flach, ohne Speicheranforderung. Welche Felder gelten, sagt SimEventKind.</summary>
    public readonly struct SimEvent
    {
        public readonly SimEventKind Kind;
        public readonly int SourceId;
        public readonly int TargetId;

        /// <summary>Ort in Weltpixeln.</summary>
        public readonly Vec2 Pos;

        public readonly Vec2 Dir;
        public readonly float Amount;
        public readonly float Amount2;

        /// <summary>Klang-, Text- oder Inhaltskennung; nie null.</summary>
        public readonly string Key;

        public readonly HitFlags Flags;

        public SimEvent(SimEventKind kind, int sourceId = 0, int targetId = 0, Vec2 pos = default, Vec2 dir = default,
            float amount = 0f, float amount2 = 0f, string key = "", HitFlags flags = HitFlags.None)
        {
            Kind = kind;
            SourceId = sourceId;
            TargetId = targetId;
            Pos = pos;
            Dir = dir;
            Amount = amount;
            Amount2 = amount2;
            Key = key;
            Flags = flags;
        }

        public override string ToString()
        {
            return Kind + " " + SourceId + "->" + TargetId + " " + Key + " " + Amount;
        }
    }
}
