# ARCHITEKTUR des Unity-Remakes

Stand: 2026-12-31. Verbindlich für alle, die in `unity/` arbeiten. Widerspricht dieser Text dem Code, ist einer von beiden falsch: melden, nicht still anpassen. Begründungen: `docs/gedaechtnis/entscheidungen/0071` bis `0073` im Projektordner.

## 1. Leitidee

1. **Das Spiel ist ein reines C#-Programm.** Aus Startzustand und Eingaben berechnet der Kern alle 1/60 s den nächsten Zustand. Er kennt Unity nicht und läuft mit `dotnet test`.
2. **Unity bekommt fertige Listen.** Eine zweite engine-freie Schicht (Presentation) entscheidet je Bild, welche Bilder, Lichter, Texte und Klänge wo erscheinen. Die Unity-Schicht (Host) zeichnet und spielt nur ab.
3. **Inhalte sind Daten.** Eine Waffe, ein Gegner, eine Option ist eine JSON-Datei mit strenger Prüfung und deutscher Fehlermeldung. Eine Waffe mit bekanntem Verhalten braucht keine Zeile C#.
4. **Der Compiler hält die Grenzen.** Unity kann den Spielzustand nicht ändern (`internal set`), der Kern kann Unity nicht benutzen (`noEngineReferences`).
5. **Ein Prüfbefehl.** `PRUEFEN.bat` sagt, ob alles in Ordnung ist, und nennt bei Fehlern Datei, Grund und nächsten Schritt auf Deutsch. Was nicht geprüft werden konnte, sagt er ausdrücklich.

## 2. Ordner

```
unity/                              Unity-Projekt (Unity 6000.7 LTS, URP 2D)
  AGENTS.md                         Regeln für Agenten (höchstens 100 Zeilen)
  ANLEITUNG.md                      für die Brüder: starten, beauftragen, prüfen, zurück
  STAND.md                          was gebaut, geprüft, gespielt ist (wird überschrieben)
  ABWEICHUNGEN.md                   jede bewusste Abweichung von der Vorlage: alt, neu, Grund
  PRUEFEN.bat  pruefen.sh           der eine Prüfbefehl
  SPIELEN.bat                       startet den letzten geprüften Build (W-26)
  AUSPROBIEREN.bat                  startet den Build mit dem aktuellen Content-Ordner
  docs/ARCHITEKTUR.md               diese Datei
  docs/felder.md                    ERZEUGT: alle JSON-Felder mit Einheit und Grenzen
  docs/systeme.md                   Systemliste: gebaut / geprüft / gespielt
  docs/vertraege.md                 welcher Bereich wo liegt, Dienste, Ereignisse, Testhelfer
  docs/levelformat.md               Aufbau der Leveldateien
  docs/vorlage/*.md                 Spezifikation: Regeln und Zahlen der Python-Vorlage je Bereich
  rezepte/*.md                      Schritt-für-Schritt: Waffe, Gegner, Auftrag, Option, Mod, Item, Wert ändern
  Content/                          ALLE Inhalte, bewusst außerhalb von Assets (kein .meta, kein Import)
    weapons/<id>.json   enemies/<id>.json   bosses/<id>.json   classes/<id>.json
    mods/<id>.json      items/<id>.json     props/<id>.json    affixes/<id>.json
    objectives/<id>.json  options/<id>.json  floors/<nn>.json  levels/e<nn>_v<nn>.json
    tuning/<thema>.json   texts/<thema>.json
    sprites/<gruppe>/<name>.png  sprites/sprites.json
    sounds/<id>.wav  sounds/sounds.json  music/music.json
    _vorlagen/                      kopierfertige Vorlagen, werden nicht geladen
  Assets/NeonFrost/
    Core/           NeonFrost.Core.asmdef (noEngineReferences)        Spielregeln
    Presentation/   NeonFrost.Presentation.asmdef (noEngineReferences) Bildplan, HUD, Menüs, Split, Ton, Eingabe
    Host/           NeonFrost.Host.asmdef                             einzige Schicht mit UnityEngine
    Editor/         NeonFrost.Editor.asmdef                           Setup, Build
  Assets/Settings/  URP-Assets aus der Unity-Vorlage "Universal 2D" (nicht von Hand ändern)
  Assets/Start.unity                einzige Szene, leer
  Packages/  ProjectSettings/       aus der Unity-Vorlage
  dotnet/                           für Unity unsichtbar
    NeonFrost.sln  NeonFrost.Pruefung.slnf  Directory.Build.props   (.slnf: was der Prüfbefehl baut und testet)
    Core/Core.csproj                netstandard2.1, C# 9, bindet Assets/NeonFrost/Core/**/*.cs ein
    Presentation/Presentation.csproj
    Core.Tests/  Presentation.Tests/  Tools.Tests/   net7.0, NUnit 3.14
    Tools/Tools.csproj              Konsole: check, rules, bot, campaign, levels, calm, speed, ttk, sounds, music, new, fields, explain, preview (alle mit Zusätzen: Aufruf ohne Befehl)
    HostCompile/HostCompile.csproj  übersetzt Host gegen die echten Unity-DLLs, falls Unity installiert ist
  export/                           einmalige Python-Exporter (Zahlen, Texte, Bilder, Klänge, Level)
```

Tests liegen nur unter `dotnet/`. Unity sieht sie nicht; so gibt es keinen Streit zwischen zwei NUnit-Fassungen.

## 3. Schichten und Abhängigkeiten

| Schicht | Namespace | darf benutzen | Durchsetzung |
|---|---|---|---|
| Core | `NeonFrost.Core.*` | nur .NET Standard 2.1 | asmdef `noEngineReferences`, csproj ohne Verweise |
| Presentation | `NeonFrost.Presentation.*` | Core (nur lesen) | Core-Setter sind `internal`; kein `InternalsVisibleTo` für Presentation |
| Host | `NeonFrost.Host` | Core, Presentation, UnityEngine, URP, Input System | asmdef |
| Editor | `NeonFrost.EditorTools` | Host, UnityEditor | asmdef, nur Editor-Plattform |
| Tools, Tests | `NeonFrost.Tools`, `*.Tests` | Core, Presentation | csproj; `InternalsVisibleTo` nur für `NeonFrost.Core.Tests` und `NeonFrost.Presentation.Tests` |

**Sprache:** höchstens C# 9, `netstandard2.1`. Verboten: `record`, `init`, `namespace X;`, `global using`, `required`, `System.Text.Json`, `PriorityQueue`, `Random.Shared`; im Spielcode auch `System.Linq` (Speichermüll). `Nullable` ist aus. Bezeichner englisch; Kommentare, Dokumentation und alle Spieltexte deutsch. Jede Klasse beginnt mit einem deutschen Satz, was sie tut.

## 4. Kern (Core)

### 4.1 Einheiten, Zeit, Zufall
- **Einheit:** Pixel der Vorlage. Eine Kachel = 48 px, y wächst nach unten. Alle Zahlen bleiben mit der Python-Fassung vergleichbar. Nur `Host/WorldUnits.cs` rechnet in Unity-Einheiten um (geteilt durch 48, y gespiegelt).
- **Zeit:** fester Schritt, `Sim.TickRate = 60`, `Sim.Dt = 1f/60f`. Zeiten sind `float`-Sekunden, die je Schritt um `Dt` sinken. Feuerpausen tragen ihren Rest weiter (`cooldown += interval`), damit eingetragene Rate = wirkliche Rate = angezeigte Rate (W-19).
- **Zahlen:** `float` und `MathF`. Gleicher Seed und gleiche Eingaben ergeben in derselben Laufzeit denselben Zustand. Bitgleichheit zwischen .NET und Unity wird nicht versprochen.
- **Zufall:** nur `NeonFrost.Core.Math.Rng` (PCG32) mit getrennten Strömen je Ebene (`Outfit, Loot, Combat, Ai, World`). Optik würfelt in Presentation mit eigenem Strom. `System.Random`, `DateTime`, `Guid`, `Stopwatch`, Dateien und Threads sind im Kern verboten.

### 4.2 Ordner im Kern
```
Core/
  Math/        Vec2, Rng, RectF, Geometry (Kreis/Rechteck/Strecke), MathUtil
  Content/     JsonReader, JsonValue, FieldReader, ContentProblem, ContentDb, ContentLoader, IContentSource, TextTable
  Defs/        WeaponDef, EnemyDef, BossDef, ClassDef, ModDef, ItemDef, PropDef, AffixDef, ObjectiveDef,
               OptionDef, FloorDef, LevelDef, Tuning/*.cs (je Thema eine typisierte Klasse)
  Model/       RunState, FloorState, Actor, Player, Npc, Projectile, Prop, Door, Pickup, Zone, Objective, TileMap, AttackPlan
    State/     je Bereich eine Zustandsklasse (WeaponState, StatusState, StatusTable, NpcBrainState, WeatherState ...)
  Api/         GameSession, PlayerCommand, TickInput, RunCommand, SimEvent, SimEventKind, Preview, SaveGame, RunSetup
  Registry/    BlockRegistry, GameBlocks (Katalog für den Lader), BlockLibrary (gebaute Bausteine je Inhalt), ProgrammedReport
  World/       Collision (Kreis gegen Kacheln und Prop-Rechtecke), PropGrid, LineOfSight, PathFinder, FloorBuilder,
               FreeSpot, LevelChecker (mit LevelSpawnCheck, LevelContentCheck), NavLayer/NavGrid (Wegenetz)
  Systems/     Pipeline.cs (die eine Reihenfolge), FloorContext, PlayerRules und je System eine Datei
  Services/    DamageService, HealService, MotionService, NoiseService, AttackDirector, FactionRules, StatSheet, LootService,
               StatusService, PlayerModes, PlayerStats, PassiveService, ZoneService, TileService, PropDamageService, Spawner,
               LoadoutService, PickupService, CreditService, AlarmService, RestService
  Weapons/     AttackRegistry + je Verhalten eine Datei (ProjectileAttack, BeamAttack, ChainAttack, MeleeArcAttack ...)
  HitEffects/  HitEffectRegistry + je Wirkung eine Datei (Burn, Freeze, Stun, Sleep, Lifesteal ...)
  Abilities/   AbilityRegistry + je Fähigkeit eine Datei
  Items/       ItemUseRegistry + je Item-Wirkung eine Datei
  Objectives/  ObjectiveRegistry + je Auftragstyp eine Datei
  Brains/      BrainRegistry + ShooterBrain, BrawlerBrain, CivilianBrain, BossBrain, BossAttacks/*.cs
  Mods/        PassiveRegistry + je Dauerwirkung eine Datei (Klassen, Implantate, Elite)
  Run/         Prices (alle Preise), Setback (Rückfall), Checkpoint, Bot (BotRun, BotBrother, BotRoute)
  Interactions/ InteractionList (Vorrang) + je Ziel der Aktionstaste eine Datei
```

### 4.3 Zustand: drei Lebensdauern
- **`RunState`** lebt einen Lauf lang und ist genau das, was gespeichert wird (Ebene, Seed, Credits, Klon-Chips, Rückfälle, Ausrüstung je Bruder, Statistik).
- **`FloorState`** lebt eine Ebene lang. Er wird je Ebene **neu erzeugt, nie zurückgesetzt**. Damit entfällt die Fehlerklasse "Zustand der alten Ebene lebt weiter" (L-60).
- **Darstellungszustand** (Partikel, Kamera, Meldungen) lebt in Presentation und ist nie Teil der Regeln.

Regeln für alle Model-Klassen:
- `public sealed class`, Eigenschaften `{ get; internal set; }`, Listen nach außen als `IReadOnlyList<T>`. Presentation, Host und Bot können nur lesen.
- Model-Klassen enthalten keine Spielregeln (höchstens abgeleitete Lesewerte wie `IsDowned`).
- Verweise zwischen Figuren nur als `int`-Kennung (`Id`), nie als Objektverweis in Geschossen oder Ereignissen. Listen sind aufsteigend nach `Id` sortiert.
- Während eines Schritts wird nichts aus Listen gelöscht, nur markiert (`Removed = true`); `CleanupSystem` räumt am Ende auf. Neue Figuren warten in einer Zugangsliste.
- Ein Geschoss trägt Waffe, Krit und Herkunft selbst (in der Vorlage las der Einschlag sie vom Schützen und lag nach einem Waffenwechsel falsch).

**Spieler als Automat:** `PlayerMode` = `Free, Rolling, Leaping, Dashing, Ramming, Channeling, Stunned, Frozen, Asleep, Downed`. `Systems/PlayerRules.cs` enthält eine Tabelle Modus × Aktion (Bewegen, Schießen, Nahkampf, Rolle, Fähigkeit, Item, Interagieren, Waffenwechsel). Nachladen und Abklingzeiten ticken immer.

### 4.4 Systeme und feste Reihenfolge
`Systems/Pipeline.cs` ist die einzige Stelle, die Systeme aufruft. Sie berechnet selbst nichts. Reihenfolge:

1. `CommandSystem` – Eingaben übernehmen, Druckkanten puffern
2. `HitStopSystem` – läuft ein Trefferstopp, geht die Welt nur mit 5 % Tempo weiter (`FloorContext.Dt`); jedes System rechnet darum mit `c.Dt`
3. `TimerSystem` – Status, Abklingzeiten, Nachladen, Brand-Ticks
4. `PlayerSystem` – Modus, Bewegung, Zielen, Rolle
5. `WeaponSystem` – Schießen, Nahkampf, Waffenwechsel
6. `AbilitySystem` – Fähigkeiten und Items
7. `InteractionSystem` – ein Ziel je Bruder; Aufhelfen hat Vorrang
8. `PerceptionSystem` – Lärm, Sichtkegel, Verdacht
9. `AlarmSystem` – Alarm, Verstärkung, Fahndung
10. `EntranceSystem` – Auftritte gefährlicher Gegner: einer nach dem anderen; `BrainSystem` lässt ihn so lange stillstehen
11. `BrainSystem` – Gegner denken (nur im Rechteck ±980 × ±720 px um einen Bruder), `AttackDirector` gibt Angriffe frei
12. `MovementSystem` – Gegner bewegen, Rückstoß
13. `ProjectileSystem` – gesweept: frühester Kontakt auf der Strecke
14. `ZoneSystem` – Feuerflächen, Explosions-Warteschlange (keine Rekursion), Kettenreaktion
15. `DoorSystem` – Türen, Geschütze, Kameras
16. `DeathSystem` – Tote einmal abräumen, Beute, Credits
17. `ObjectiveSystem` – Aufträge
18. `ReviveSystem` – Niedergang, Aufhelfen, Klon-Chip, Rückfall
19. `ElevatorSystem` – Abfahrt
20. `WorldEventSystem` – Vorfälle, Händler-Zustand
21. `WeatherSystem`
22. `CleanupSystem` – Markiertes entfernen, Zugänge einsortieren

Jedes System ist eine `static class` mit `internal static void Step(FloorContext c)`. Systeme haben keine Felder. `FloorContext` bündelt `RunState`, `FloorState`, `ContentDb`, Zufallsströme, Ereignispuffer und die Eingaben des Schritts. Höchstens 24 Systeme; ein neues braucht eine Wunsch-Nummer.

### 4.5 Die Dienste, an denen niemand vorbeikommt
- **`DamageService.Apply(FloorContext, in HitRequest) → HitResult`** ist der einzige Weg, Leben oder Schild zu senken; `HealService` der einzige, sie zu erhöhen. Reihenfolge:
  1. Ausschlüsse (Unverwundbarkeit; Brudertreffer nur durch Kugeln und Explosionen; Verbündete nie gegen Neutrale)
  2. Grundschaden × min(Deckel 2,6; Angriffsboni einschließlich Krit und Sprunghieb)
  3. × höchster Überraschungsfaktor (nie multipliziert)
  4. × Schadensart[Körper] bei Gegnern, Panzerung bei Brüdern (höchstens −42 %)
  5. bei Brüdern genau **ein** Herkunftsfaktor: Bruder 0,25 · eigene Explosion 0,45 · gegnerische Explosion 0,45 · sonst 1
  6. Schild vor Leben, dann Status, Rückstoß, Ereignis, Tod oder Niedergang
- **`MotionService`** ist der einzige Weg, `Pos` zu ändern (Kollision, Rückstoß, Teleport setzt `PrevPos = Pos`).
- **`AttackDirector`** vergibt alle Angriffsrechte (Schützen, Bedränger, Ansagen) und gibt sie bei Abbruch, Betäubung und Tod sofort frei; Bosse, Psychos und Geschütze zählen mit. Die Grenzen stehen in `Content/tuning/calm.json`. **W-10 liegt damit an einer Stelle.** Wie viele überhaupt zugleich kämpfen (`maxFighters`), regelt `Brains/FrontLine`; der Rest wartet mit Abstand (`Brain.IsHoldingBack`).
- **`AttackPlan`**: Form, Richtung, Sperrzeitpunkt und Trefferzone eines angesagten Angriffs. Die Zeichnung der Ansage und der Treffer benutzen dasselbe Objekt; eine Ansage kann nicht lügen.
- **`StatSheet`** berechnet jeden veränderlichen Wert (Tempo, Schaden, Abklingzeit, Preis) aus Grundwert und benannten Quellen. `Explain` liefert "Tempo 297 = 265 × 1,12 (Reflexbeine)". Mehr als drei Quellenarten je Wert sind ein Fehler.
- **`Preview`**: reine Funktionen für das HUD; Regeln wie `Refusal` und `PriceOf` benutzt auch die Ausführung; "Wirkungsloses verbraucht nichts" gilt so von selbst. `Preview` würfelt nie und ändert nichts.

### 4.6 Verhalten als Baustein
Acht Familien: `Attack` (Waffenverhalten), `HitEffect`, `Ability`, `ItemUse`, `ObjectiveGoal`, `Brain`, `BossAttack`, `Passive` (Dauerwirkung). Jede Familie hat:
- eine Schnittstelle bzw. abstrakte Basisklasse im Familienordner,
- **eine Datei je Baustein**, Klassenname = Dateiname,
- **eine Registry-Datei** mit einer Zeile je Baustein: `Register("stun", r => new Stun(r))`. Ein Test meldet jeden Baustein, der dort fehlt, samt der Zeile, die einzutragen ist.

Bausteine lesen ihre Zahlen im Konstruktor aus einem `FieldReader` (JSON: `"onHit": [ { "type": "stun", "seconds": 0.7 } ]`), sind danach unveränderlich und kennen einander nicht. Laufender Zustand gehört an `Player`, `Npc` oder `Objective`. In JSON gibt es keine Bedingungen und keine Formeln: Braucht etwas ein "wenn", ist es eine C#-Klasse.

### 4.7 Schnittstelle nach außen (`Api/`)
```csharp
[Flags] public enum Buttons { None = 0, Fire = 1, Melee = 2, Dodge = 4, Interact = 8, Ability = 16,
    SwitchGun = 32, UseItem = 64, NextItem = 128, PrevItem = 256, Sneak = 512, Distract = 1024,
    Reload = 2048, NextHack = 4096 }

public readonly struct PlayerCommand {      // je Bruder und Schritt
    public readonly Vec2 Move;              // Länge höchstens 1
    public readonly Vec2 Aim;               // Zielpunkt in Weltpixeln (Maus) oder Richtung (Stick), siehe AimIsPoint
    public readonly bool AimIsPoint;        // true: Maus, keine Zielhilfe
    public readonly Buttons Held;           // gehalten
    public readonly Buttons Pressed;        // Druckkante, genau einmal
}
public readonly struct TickInput { public readonly PlayerCommand First, Second; }

public sealed class GameSession {
    public static GameSession StartRun(ContentDb content, RunSetup setup);
    public static GameSession Resume(ContentDb content, SaveGame save, RunOptions options = null);
    public SessionPhase Phase { get; }              // Floor, Rest, Elevator, GameOver, Victory
    public RunState Run { get; }
    public FloorState Floor { get; }
    public IReadOnlyList<SimEvent> Step(in TickInput input);   // Liste gilt bis zum nächsten Step
    public CommandResult Execute(in RunCommand command);       // selten: Mod wählen, Chip kaufen, Rast beenden, Optionen
    public SaveGame CreateSave();
}
public readonly struct SimEvent {           // flach, ohne Speicheranforderung
    public readonly SimEventKind Kind;      // Hit, Shot, Swing, Death, Explosion, WindupStarted, DoorChanged,
                                            // TileChanged, Notice, Sound, PickedUp, ObjectiveChanged ...
    public readonly int SourceId, TargetId;
    public readonly Vec2 Pos, Dir;
    public readonly float Amount, Amount2;
    public readonly string Key;             // Klang-, Text- oder Inhaltskennung
    public readonly HitFlags Flags;
}
```
Spieler, Bot, Tests und Wiederholung laufen über denselben Weg: `Step(TickInput)`.

### 4.8 Fehler im Kern
Der Kern wirft Ausnahmen, statt Ersatzwerte zu liefern. Kein System schaltet sich selbst ab. `catch` ist im Kern verboten (Ausnahme: `Content/`, wo aus Lesefehlern `ContentProblem`-Einträge werden).

## 5. Inhalte (Content)

- **Format:** JSON, UTF-8, Feldnamen englisch, Texte deutsch. Kennung = Dateiname ohne Endung; sie steht nicht noch einmal in der Datei. Zahlen tragen die Einheit im Namen, wo sie nicht offensichtlich ist (`reloadSeconds`, `rangePx`).
- **Lesen:** `JsonReader` (eigener kleiner Parser mit Zeile und Spalte, keine Bibliothek) und `FieldReader`. Jedes Feld wird mit Grenzen und deutscher Beschreibung gelesen: `r.Float("reloadSeconds", 0.1f, 6f, "Nachladezeit")`. Der Aufruf ist die **einzige Quelle** für Grenze, Fehlermeldung und die erzeugte `docs/felder.md`.
- **Prüfung beim Laden, alle Fehler gesammelt:** (1) JSON lesbar, (2) unbekanntes Feld ist ein Fehler mit Vorschlag "Meintest du …?", (3) Pflichtfeld fehlt oder Wert außerhalb der Grenzen – stille Vorgabewerte gibt es nicht, (4) Verweise (Bild, Klang, Waffe, Text) vorhanden, (5) Fachregeln, vor allem die Ruhegrenzen aus `tuning/calm.json`.
- **Meldungsform (überall gleich):**
  ```
  FEHLER D3 - Wert außerhalb der Grenzen
    Wo:      Content/weapons/smg.json, Zeile 8, Feld reloadSeconds
    Ist:     12      Erlaubt: 0,1 bis 6 (Nachladezeit in Sekunden)
    Folge:   Die Waffe wäre im Kampf unbrauchbar.
    Tu das:  Setze einen Wert zwischen 0,1 und 6.
    Sag deinem Agenten: "Behebe D3 bei smg."
  ```
- **Eine Quelle je Zahl.** Balance ohne Gegenstand liegt in `tuning/<thema>.json`, je Datei eine typisierte Klasse in `Defs/Tuning/`. Zahlen außer 0, 1, 2, 0,5 und −1 gehören nicht in Systeme und Bausteine, sondern in JSON oder in eine benannte Konstante mit Kommentar.
- **Texte:** Beschreibungen stehen beim Gegenstand und ziehen ihre Zahlen aus Platzhaltern (`{damage}`, `{reloadSeconds}`); eine nackte Ziffer im Beschreibungstext ist ein Fehler (W-19). Übrige Texte liegen in `texts/*.json`; Code verweist über `TextKey`. Tastennamen sind Platzhalter `{key:interact}`.
- **Ladeweg:** `ContentLoader.Load(IContentSource) → ContentLoadResult` (ContentDb **oder** Fehlerliste); Werkzeuge nehmen `Load(IContentSource, ContentReadContext)` und lesen Fehler und Feldliste aus dem Kontext. Tests, Bot, Editor und Build nutzen denselben Lader. Im Spiel zeigt der Host die Liste als Fehlerseite statt halb zu starten.
- **Bilder:** PNG unter `Content/sprites/`, Kennung = Pfad ohne Endung (`chars/thug/down_0`). `sprites.json` trägt Größe und Ankerpunkt. Leuchtebene als eigenes Bild `<name>_glow.png`. Der Host lädt sie zur Laufzeit und packt sie in Atlanten; es gibt keinen Unity-Import.
- **Level:** geprüfte Varianten als Daten (`levels/e03_v02.json`), zunächst aus der Python-Fassung exportiert. `LevelChecker` rechnet mit denselben Prop-Körpern wie das Spiel; kein Auftragsziel darf verstellt sein. Ein Generator kann später hinter `ILevelSource` treten.

## 6. Presentation (engine-frei)

```
Presentation/
  App/      GameApp (der eine Einstieg), AppFlow (Bildschirme), ISaveStore, AppSettings, PlayerProfile (Statistik)
  Input/    RawInput, InputMapper, Bindings, DeviceSeats, CommandLatch
  Frame/    FramePlan, ViewPlan, SpriteDraw, LightDraw, UiItem, SpriteCatalog, PlanBuilder
  World/    FloorPainter, WallPainter, PropPainter, ActorPainter, ProjectilePainter, TelegraphPainter, EffectPainter
  Camera/   SplitDirector, CameraDirector
  Hud/      HudPainter, ToastQueue, MinimapPainter
  Menu/     MenuList, Screens/*.cs (Titel, Auswahl, Rast, Pause, Optionen, Ende)
  Audio/    AudioDirector, MusicDirector, AudioPlan
  Feedback/ FeedbackDirector (Wackeln, Zahlen, Blitze, Vibration)
  Log/      SessionLog (Protokoll einer Partie), LogFile
  Diagnose/ PictureScene, PicturePilot, StartPlaces, PictureEdits: nur für den Bildtest des Hosts, das Spiel benutzt sie nicht
```

- **`ISaveStore`**: Der Host bewahrt Texte auf, Presentation entscheidet, was darin steht. Ist ein geladener Text unbrauchbar, legt `TryRecover` ihn beiseite und liefert die Sicherung davor; Falsch heißt, es gibt keine mehr. Nie selbst löschen.
- **Wegenetze:** Nach jedem Laden einer Ebene ruft die App `GameSession.Prepare()`. Es rechnet nur vor, was sonst beim ersten langen Weg ruckelte, und ändert am Lauf nichts; Bot und Tests lassen es weg.

- **`GameApp.Update(in RawInput input, float realDeltaSeconds)`** ist der einzige Einstieg für Unity, Menütests und Vorschau. Er führt 0 bis 4 Kernschritte aus, gibt Druckkanten an genau einen Schritt und füllt danach `Frame` (FramePlan), `Audio` (AudioPlan) und `Rumble`.
- **`FramePlan`**: 1 bis 2 `ViewPlan` (Bildschirmrechteck, Kameramitte, Zoom, Umgebungslicht, Liste `SpriteDraw`, Liste `LightDraw`, Wetter), dazu eine `UiItem`-Liste in logischen 1280×720 und Nachbearbeitungswerte. `SpriteDraw` = Bildkennung, Ort, Größe, Drehung, Farbe, Ebene, Sortier-y, Leuchten, Trefferblitz. Listen werden wiederverwendet (kein Speichermüll je Bild).
- **Statische Welt:** Boden und Wände sind gewöhnliche `SpriteDraw` des sichtbaren Ausschnitts; `FloorPainter` und `WallPainter` merken sich ihre Kacheln, bis sich `TileMap.Version` ändert. Der Host hat keine eigene Kachelschicht.
- **`SplitDirector`** (W-01, W-40): teilen bei Abstand > 0,80 Breite oder > 0,62 Höhe, frühestens 2,5 s **nach dem letzten Wechsel**; sofort ab 0,90 / 0,78; vereinen unter 0,50 und 0,34 nach 2,5 s, im Bosskampf 6 s. Blendwert 0..1 mit Übergang 0,30 / 0,55 / 0,90 s; bei Blend 0 zeigen beide Hälften dasselbe Bild, dann gleiten die Ziele auseinander: kein Sprung, kein Halt. Links ist, wer weiter links steht; bei unklarer Trennung entscheidet der Sitzplatz; im Split wird nie getauscht. Werte in `tuning/split.json`.
- **HUD und Menüs** sind `UiItem`-Listen (Fläche, Balken, Bild, Text). `HudPainter` darf keinen Bruder, den Aufzug oder ein Ziel verdecken (Test). Menüs navigiert `MenuList` aus demselben Eingabestrom; kein Unity-EventSystem.
- **Eingabe:** Der Host füllt nur `RawInput` (Tasten, Maus, Gamepads mit stabiler Kennung). Belegung, Totzone, Sitzplatz und Umbelegung liegen in `Input/`.
- **Ton:** `AudioDirector` übersetzt Ereignisse in `AudioPlan` (Klang, Pegel, Panorama, Dämpfung hinter Wänden, Mindestabstände, Ducking). Hörer ist der nächste stehende Bruder.
- **Vorschau ohne Unity:** `Tools preview` zeichnet einen `FramePlan` als PNG (ohne Licht-Feinheiten und Bloom). Das ist eine Layoutkontrolle, kein Farburteil.

## 7. Host (Unity)

Ziel: höchstens etwa 35 Dateien und 3.000 Zeilen (davon rund 300 für den Bildtest in `Diagnose/`), keine Spielregel, keine Handarbeit im Inspector, kein Prefab, kein Szenen-YAML.

- `Boot.cs` startet per `[RuntimeInitializeOnLoadMethod]`, lädt die Inhalte und baut alles aus Code. `GameHost.Update` ist das **einzige** `Update()` im Projekt: `InputReader.Read → GameApp.Update → FrameRenderer.Apply → AudioPlayer.Apply`.
- `ContentFolder` (im Editor `unity/Content`, im Build `StreamingAssets/Content`), `SpriteStore` (PNG laden, Atlas packen, Point-Filter, 48 px je Einheit), `SpritePool` (auch für den Boden), `LightPool` (URP `Light2D`), `UiRenderer` (uGUI aus Code, gepoolt), `CameraRig` (zwei Kameras, `camera.rect`), `PostFx`, `WeatherView`, `AudioPlayer` (WAV laden, 24 Quellen, Musik mit Überblendung), `InputReader` (Input System, Geräte direkt), `SaveFiles`, `ErrorScreen`.
- Figur aus bis zu drei Renderern: Farbe (beleuchtet), Leuchtebene (unbeleuchtet, additiv, für Bloom), weiße Silhouette für den Trefferblitz. Die Welt zeichnet ein eigener Shader (`NeonFrostLit`), der das Licht der URP weich begrenzt.
- Verboten im Host: `GameObject.Find`, `SendMessage`, `Shader.Find` ohne Rückfall, altes `Input.GetKey`, `Time.timeScale`, `async void`, veränderliche `static`-Felder, mehr als ein `Update()`.
- `Editor/Setup.cs` richtet Szene und Projekteinstellungen ein, `Editor/Build.cs` baut nach `Builds/pruefung/`; nur ein bestandener Lauf wird nach `Builds/spielen/` kopiert (W-26).

## 8. Leitplanken

Jede Regel hat eine Nummer, eine automatische Prüfung in `Tools check` und eine deutsche Meldung mit Lösungsweg.

| Nr. | Regel |
|---|---|
| A1 | Abhängigkeiten nur nach unten (Abschnitt 3) |
| A2 | Datei höchstens 400 Zeilen (Warnung ab 300), Zeile höchstens 140 Zeichen. Keine Ausnahmeliste: zerlegen statt verstecken. Kein `partial`, kein `#region` |
| A3 | Model: kein öffentlicher Setter, keine öffentlichen veränderlichen Listen |
| A4 | Keine veränderlichen `static`-Felder (Core, Presentation, Host) |
| A5 | `Hp`/`Shield` ändert nur `DamageService`/`HealService`, `Pos` nur `MotionService` |
| A6 | Zufall nur aus den Strömen des `FloorContext`; `new Rng` nur dort, in `GameSession` und in `Rng`. Im Kern verboten: `DateTime`, `System.Random`, `Guid`, `Stopwatch`, `File`, `Thread`, `Console`, `catch` (außer `Content/`) |
| A7 | Balance-Zahlen stehen in JSON; im Code nur technische Konstanten mit Kommentar. Geprüft in Systemen, Diensten, `World`, Interaktionen und Bausteinen. Verhaltenszahlen (Sekunden, Chancen, Reichweiten, Tempo, Sterne) auch als Konstante nicht, dort und bei Lesezeiten in HUD und Menü (`A7-WERT`). Frei sind `Run` (Bot) und Zeichenmaße der Presentation |
| A8 | `catch` nur in benannten Dateien (Speichern, Inhalte lesen, Geräte, oberste Schleife), nie leer |
| A9 | Ein Baustein je Datei, in der Registry eingetragen, ohne veränderlichen Zustand |
| A10 | Bausteine kennen einander nicht; sie nutzen nur Dienste |
| A11 | Kein `foreach` über `Dictionary`/`HashSet` im Kern außer `Content/` (Reihenfolge wäre zufällig) |
| A12 | Host-Verbote (Abschnitt 7); Host höchstens 3.000 Zeilen |
| A13 | Höchstens 24 Systeme; neues System nur mit Wunsch-Nummer |
| A14 | Jeder Inhalt lädt fehlerfrei; jeder Verweis zeigt auf Vorhandenes; jeder Textschlüssel existiert |
| A15 | Keine Klarnamen echter Personen, keine Benutzerpfade (W-29). Die Helden heißen Kai und Milo |
| A16 | Keine Runden-, Paket- oder Besitzernamen im Code; der Verlauf gehört in Git |

## 9. Prüfen

`PRUEFEN.bat` (Linux: `pruefen.sh`) ruft `dotnet run --project dotnet/Tools -- check` auf.
- **Schnell (Vorgabe):** Regeln A1–A16, Bauen, alle Inhalte laden, Level-Prüfung (Erreichbarkeit, Pflichtinhalte, Maße), Klangprüfung, alle Tests, Kurz-Bot (Ebene 1, zwei Startzahlen). Sind die Inhalte kaputt, zählen gescheiterte Tests zusammen als ein Fund `FOLGE`.
- **Voll (`PRUEFEN.bat voll`):** dazu Bot über alle Ebenen und die Ruhe im Kampf gegen `dotnet/Tools/messwerte.json`. Ein festgesteckter Bot ist ein Fehler, ein toter nur ein Hinweis. Mit installiertem Unity wird der Host in beiden Fällen übersetzt; bauen kann nur `BAUEN.bat`.
- **Zeitlimit:** Ein Schritt darf 20 Minuten dauern; auf einem ausgelasteten Rechner `NF_ZEITLIMIT_MINUTEN=60` setzen. Überschritten heißt die letzte Zeile `FEHLER (1) - zuerst: ZEITLIMIT in dotnet`; das ist kein Fund am Projekt.
- Genau eine letzte Zeile:
  - `ALLES GUT` – nur wenn auch der Unity-Teil geprüft wurde
  - `TEILWEISE GEPRÜFT: Spielregeln gut, Unity-Teil NICHT geprüft`
  - `FEHLER (n) - zuerst: <Kennung> in <Datei>`

Tests laufen klassenweise nebeneinander (`ParallelTests.cs`): kein gemeinsamer veränderlicher Zustand in Tests und Testhelfern.

Testarten: Einheiten (eine Regel), Vertrag (ein Test läuft über **alle** Inhalte einer Art, auch über jede neue Waffe), Eigenschaften (feste Seeds: niemand in Wänden, Schaden endlich, Angriffsrechte nie überschritten, `Preview` ändert nichts), Level (jede Datei), Bot (spielt über `PlayerCommand`), Ruhe (W-10: Gegnerkugeln, Ansagen, Angreiferzahl gegen `tuning/calm.json`).

**Vier Stufen von "fertig":** gebaut (übersetzt, Prüfbefehl ohne Fehler) → geprüft (eigener Test, der ohne die Änderung rot war) → in Unity gesehen → **gespielt** (ein Bruder, mit Datum). Nur die letzte heißt "fertig" (W-18).

## 10. Arbeiten zu mehreren

- Arbeiten mehrere Agenten zugleich, bekommt jede Datei für diese Zeit genau einen Bearbeiter. `Api/`, `Model/`, `Pipeline.cs`, `FramePlan.cs`, `RawInput.cs`, csproj und asmdef ändert nur, wer die Arbeit verteilt. Wer was hatte, steht nicht im Code (A16).
- Wer parallel baut, setzt die Umgebungsvariable `NF_BUILD_ID=<paketname>`; dann landen `bin/` und `obj/` in eigenen Ordnern und blockieren niemanden.
- Übersetzungsfehler in fremden Dateien: kurz warten und erneut versuchen, nie fremde Dateien reparieren, sondern melden.
