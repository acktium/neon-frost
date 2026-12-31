# Systeme und Bausteine: was fertig ist

Vier Stufen: **gebaut** (übersetzt, Prüfbefehl ohne Fehler), **geprüft** (eigener Test), **in Unity gesehen**, **gespielt** (ein Bruder, mit Datum). Balance und Spielgefühl gelten erst nach einer echten Partie (W-20).

Stand: 2026-12-31. **Gespielt: nichts.** In Unity gesehen sind nur Standbilder aus dem Bildtest (Welt, Licht, Figuren, HUD, Menüs); Bewegung, Ton und Steuerung hat dort niemand erlebt.

## Systeme (Reihenfolge der Pipeline)
Alle 22 Systeme sind gebaut. "Integration" meint `Core.Tests/Integration`: Der Bot kämpft auf echten Karten; dabei steht niemand in einer Wand, die Ruhegrenzen halten, und derselbe Seed ergibt denselben Lauf. `Core.Tests/Review` und `Presentation.Tests/Review` prüfen quer über alles: wilde Eingaben auf allen 50 Karten, Zerstören von allem ohne Sackgasse, Speichern und Laden an jeder Ebene, jeder Bosskampf auf jeder seiner Karten, dazu 38 Prüfungen von Vorlageregeln.

| System | geprüft durch | bekannte Lücke |
|---|---|---|
| Command, Timer | RollTests, GameSessionTests, ShootingTests | - |
| HitStop | BlastAndHitStopTests | - |
| Player | RollTests, MovementTests, PlayerActionTests | Griff an Robotern ohne Test |
| Weapon, Projectile, Zone | WeaponContractTests (alle 22 Waffen), AttackBlockTests, HitEffectTests, ShootingTests, CombatParityTests | - |
| Ability | AbilityTests, DashTests, HackTests, HackProgramTests, ItemTests | Server sind nicht hackbar |
| Interaction (auch Verstecke und Lampen) | HoldingTests, HideoutTests, HideoutHuntTests, LampTests, DoorTests, StationTests, SecretRoomTests, PickupTests, ReviveTests, InteractionOrderTests | mehrere Stationen ohne eigenen Test (Geldautomat, Polizeibestechung) |
| Perception, Alarm, Brain | PerceptionTests, CoverTests, HostilityTests, AlarmTests, ReinforcementTests, WantedTests, PoliceSearchTests, RaidTests, EveryEnemyTests, SpecialRoleTests, PsychoCounterTests, CalmTests, PeopleTests | niemand findet liegende Leichen; Polizei kommt zu Fuß; Verstärkung ohne Drohnen |
| Entrance (Auftritte, W-51) | EntranceTests, EntranceViewTests | Lesbarkeit in Bewegung hat niemand gesehen |
| Movement | MovementTests, CollisionTests, Integration | - |
| Door (auch Geschütz und Kamera) | DoorTests, PropTests | Zellenbarriere nur über den Bot geprüft; Ducken hinter niedriger Deckung zählt für Geschütz und Kamera nicht |
| Death, Beute | LootTests, LootRuleTests, FloorLootTests, EnemyAttackTests | - |
| Objective, Elevator | ObjectiveTests, RunFlowTests, Integration (Ebene 1 bis zum Aufzug) | - |
| Revive (Chips, Rückfall) | ReviveTests, RunFlowTests, MenuFlowTests | - |
| WorldEvent (auch Klon-Ausbruch, Gang-Reviere, Bandenkrieg, Streifenwagen), Weather | WorldEventTests, IncidentLockTests, OutbreakTests, RoofTests, GangCornerTests, GangWarTests, TrafficTests | - |
| Cleanup | FloorBuilderTests | - |

## Vorfälle und Buchführung
Kein eigenes System: Sie laufen in den Systemen oben oder nur in Presentation. Keiner davon ist je gespielt worden.

| Was | Wo im Code | Stellwerte | geprüft durch |
|---|---|---|---|
| Klon-Ausbruch: Klone kommen, stecken Besiegte an | `Systems/WorldOutbreak` | `tuning/outbreak.json` | OutbreakTests |
| Gang-Reviere: Anführer und Leute stehen an ihrer Ecke | `Systems/Gang*` | `tuning/gangs.json` | GangCornerTests |
| Bandenkrieg: zwei Gangs, bis zu zwölf Kämpfer, danach Streife | `Systems/GangWar*` | `tuning/gangs.json` | GangWarTests |
| Friedliche Vorfälle: betrunkener Weihnachtsmann, Sternsinger, Brand mit Feuerwehr, Sanitäter | `Systems/Street*`, `Systems/StationCity` | `tuning/city.json` | StreetLifeTests, CityPainterTests |
| Weihnachtssegen, Glücksautomat | `Systems/Station{Blessing,Slot}`, `World/SlotSpot` | `tuning/city.json` | CityServiceTests |
| Raumkommentare, stiller Moment am Feuerfass | `Systems/{RoomTalk,QuietMoment}` | `tuning/city.json`, `texts/rooms.json` | RoomTalkTests |
| Verkehr: Streifenwagen mit Durchfahrt, Ansage, Aufprall | `Systems/Traffic*` | `tuning/wanted.json` (`vehicle…`) | TrafficTests |
| Verstecke: einsteigen, Zeugen, Suche, Herausziehen | `Services/Hideout*`, `Interactions/HideoutInteraction` | `tuning/hideout.json`; Haltezeiten am Prop | HideoutTests, HideoutHuntTests, HideoutViewTests |
| Abstimmung auf der Spitze und Enden | `Run/EndingRules`, `Api/CityFate`, `Presentation/Menu/Screens/{SummitScreen,EndScreen}` | `tuning/endings.json`, `texts/endings.json` | EndingTests, EndingScreenTests |
| Frage am Lagerfeuer und Stadtgedächtnis (Spuren, Folgen, Werte für die Enden) | `Services/{CampfireService,CityEffects}`, `Systems/CityEcho`, `Api/{CampfirePreview,CityFate}` | `tuning/campfire.json`, `texts/campfire.json` | CampfireTests, RestTests |
| Terminal: fünf Funktionen, Wahl mit der Hack-Taste | `Systems/TerminalService` | `tuning/terminal.json` | TerminalTests |
| Hilfestufe; Heiligabend-Modus nach Siegen | `Defs/Tuning/AssistTuning`, `Services/Spawner` | `tuning/assist.json`, `tuning/run.json` (`holiday…`) | ChoiceTests, CampfireTests, OptionTests |
| Lampen: Schalter, Dunkelheit, Spur einer gelöschten Lampe | `Services/Lamp*`, `Interactions/LampInteraction` | `tuning/lamps.json` | LampTests |
| Razzia: Streife sieht in Verstecken nach | `Systems/AlarmRaid` | `tuning/wanted.json` (`raid…`) | RaidTests |
| Verhalten der Figuren: Umherlaufen, Mitkämpfen, Kreisen, Warten | `Brains` | `tuning/behavior.json` | CalmTests, PeopleTests, HostilityTests |
| Profil über alle Läufe, geheime Klasse | `Presentation/App/{PlayerProfile,ProfileBook}` | - | ProfileTests |
| Sitzungsprotokoll `protokoll_1` bis `protokoll_20` | `Presentation/Log` | - | SessionLogTests; auf der Festplatte noch nicht gesehen |

## Baustein-Familien
Alle Bausteine, die der Inhalt nennt, sind programmiert; die `Planned…`-Listen sind leer. Fehlt später einer, nennt ihn `PRUEFEN.bat` ("Noch nicht programmiert").

| Familie | geprüft durch |
|---|---|
| Waffenverhalten, Trefferwirkung | WeaponContractTests, AttackBlockTests, HitEffectTests |
| Gegnerverhalten, Bossangriffe | EveryEnemyTests, SpecialRoleTests, BossTests, BossBodyTests |
| Dauerwirkung (Implantate, Affixe, Klassen) | PassiveTests, AffixTests, GearContractTests |
| Fähigkeit, Item | AbilityTests, HackTests, ItemTests |
| Auftrag | ObjectiveTests |

## Darstellung (ohne Unity)
| Teil | geprüft durch | nicht gebaut |
|---|---|---|
| GameApp, StepClock | GameAppTests, WholeGameTests (Titel bis Partie, dann Zufallseingaben) | - |
| PlanBuilder, Maler für Welt, Ansagen, Effekte, Licht, Wetter | PlanBuilderTests, RealLevelTests, TelegraphTests, LightAndWeatherTests, CombatSignsTests; Standbilder mit `preview` | Schatten an Wänden, abgeschrägte Ecken |
| PlayerProfile, ProfileBook, Statistikseite | ProfileTests, MenuPromiseTests, OptionTests | - |
| Kamera, Split, Eingabe | eigene Tests; Werte aus Content | - |
| Aktionszeile (Name, Preis, Grund) | PromptTests, DoorTests | - |
| FeedbackDirector | FeedbackTests | - |
| HUD, Menüs, Rast, Ende, Optionen | Presentation.Tests/Ui | große Karte, Option Grafik-Stufe |
| Ton und Musikwahl | Presentation.Tests/Audio, SoundEventTests | - |

## Stellwerte ohne Wirkung
Diese Felder lädt das Spiel, aber keine Regel liest sie: Wer sie ändert, ändert im Spiel nichts. In `Content/tuning` wirkt sonst jedes Feld.
- `combat.json`: `sustainedDamageByTier` wirkt nur in der Prüfung: ContentContractTests hält jede Waffe in diesem Band.
- `sounds.json`: `category`, `volumeMin`, `volumeMax`, `pitchJitter`, `variantRates` (Herkunftsangaben; die Varianten sind schon in die WAV-Dateien gerechnet)
- Karten, Props, Bilder und Aufträge: beschreibende Felder ohne Leser, zum Beispiel `ways` bei Aufträgen, `quietPx` und `discoveryPx` bei Karten, `exitHoldSeconds` und `footprintTilesX`/`Y` bei Props, Handpunkte in `sprites.json`

## Unity-Host
Gebaut mit Unity 6000.7.1f1; Selbsttest und Bildtest bestehen. `PRUEFEN.bat` übersetzt ihn gegen die Unity-DLLs und lässt 46 Tests seiner Klassen laufen. Ohne Fenster, ohne Ton, ohne Gamepad geprüft. Prüfliste: `docs/unity-host.md`.

## Werkzeuge
`dotnet run --project dotnet/Tools -- <befehl>`; ohne Befehl kommt die Liste.

| Befehl | Zweck |
|---|---|
| `check`, `rules` | alles prüfen (bequemer: `PRUEFEN.bat`); nur die Regeln |
| `levels [karte]`, `bot [--ebene n] [--etage n] [--karte e07_v02] [--seed 1,2]`, `campaign` | Karte messen und prüfen; Ebenen oder ganze Läufe spielen lassen |
| `calm`, `speed`, `ttk` | Ruhe im Kampf, Rechenzeit je Schritt, Zeit bis zum Sieg |
| `sounds`, `music` | Klänge und Musik gegen ihre Einträge messen |
| `new`, `explain`, `fields` | aus Vorlage anlegen; Felder, Folgen, Kaufweg und Fundstellen; `docs/felder.md` schreiben |
| `preview` | Bild einer Szene als PNG, ohne Unity |
