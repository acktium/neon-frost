# Verträge des Spielkerns

Höchstens 200 Zeilen. Die Signaturen stehen im Code; hier steht, wo etwas hingehört und wie die Teile zusammenspielen. Widerspricht dieser Text dem Code, gilt der Code: Text berichtigen.

## 1. Welcher Bereich liegt wo
Pfade ab `Assets/NeonFrost/`. Tests liegen gespiegelt unter `dotnet/Core.Tests/<Ordner>/` und `dotnet/Presentation.Tests/<Ordner>/`.

| Bereich | Ordner und wichtigste Klassen |
|---|---|
| Schnittstelle, Zustand, Laden | `Core/Api`, `Core/Model`, `Core/Content`, `Core/Defs`, `Core/Registry`, `Systems/{Pipeline,FloorContext,CleanupSystem}` |
| Welt: Kollision, Sicht, Wege, Türen, Geräte, Kartenprüfung | `Core/World`, `Services/{TileService,PropDamageService}`, `Systems/DoorSystem`, `Interactions/DoorInteraction` |
| Kampf: Spieler, Waffen, Treffer, Zustände, Geschosse, Feuer | `Weapons`, `HitEffects`, `Services/{DamageService,HitRules,MotionService,PlayerModes,PlayerStats,StatusService,ZoneService}`, `Systems/{Player*,Weapon*,Projectile*,Zone*}` |
| Gegner: Wahrnehmung, Verhalten, Bosse, Alarm, Fahndung, Beute | `Brains`, `Services/{AlarmService,AttackDirector,FactionRules,LootService,Spawner}`, `Systems/{Perception*,Alarm*,Brain*,Movement*,Death*}` |
| Lauf: Aufträge, Aufhelfen, Aufzug, Stationen, Vorfälle, Rast, Wetter, Bot | `Objectives`, `Run`, `Services/{CreditService,HealService,RestService}`, `Systems/{Interaction*,Objective*,Revive*,Elevator*,World*,Weather*,Station*}` |
| Ausrüstung: Fähigkeiten, Items, Implantate, Gepäck | `Abilities`, `Items`, `Mods`, `Services/{LoadoutService,PassiveService,PickupService}` |
| Bild: Split, Kamera, Bildplan, Rückmeldung | `Presentation/{Camera,World,Frame,Feedback}` |
| Oberfläche: HUD, Menüs, Ton, Eingabe, Protokoll | `Presentation/{Hud,Menu,App,Audio,Input,Log}` |

Einen neuen Baustein trägst du in der Registry seines Ordners ein. Nennt ihn der Inhalt schon, steht er bis dahin in `Defs/Blocks/Planned<Familie>.cs`; dort streichst du ihn.

## 2. Zustand
- `RunState` (ein Lauf, wird gespeichert) → `FloorState` (eine Ebene, je Ebene neu) → `Player`, `Npc`, `Projectile`, `Prop`, `Door`, `Pickup`, `Zone`, `Objective`.
- Gemeinsame Felder stehen in `Core/Model/*.cs`. Alles, was nur ein Bereich braucht, steht in einer Zustandsklasse in `Core/Model/State/`; geändert wird sie nur dort, wo der Bereich zu Hause ist.
- `Player` trägt `Input, Motion, Weapons, Ability, Inventory, Mods, Revive, Interaction`; jede Figur trägt `Status` und `Passives`; `Npc` trägt `Brain`, `Origin` und als Boss `BossFight`; `FloorState` trägt `HitStop, Alarm, Police, Director, Defeat, Elevator, Weather, Stations`; `RunState` trägt `Wanted, Statistics, Rest`.
- Lesen darf jeder alles. Schreiben darf in eine fremde Zustandsklasse nur über einen Dienst dieses Bereichs.
- Verweise zwischen Dingen sind Kennungen (`int`); `floor.FindActor(id)` liefert null, wenn es sie nicht mehr gibt. Kennung 0 heißt niemand.
- Entfernen: `Removed = true`; `CleanupSystem` räumt am Ende des Schritts auf. Hinzufügen während eines Schritts: in `NewNpcs`, `NewProjectiles`, `NewPickups`, `NewZones` (über `Spawner`, `LootService`, `ZoneService`); sie spielen ab dem nächsten Schritt mit.

### So fügst du ein Feld hinzu
1. Gehört es zu deinem Bereich: in deine Zustandsklasse, `public X Name { get; internal set; }` mit einem deutschen Satz samt Einheit. Listen `internal List<T> NameList`, nach außen `IReadOnlyList<T> Name`.
2. Die Prüfsumme in `StateHash` nimmt es von selbst mit (Reflexion über öffentliche Eigenschaften).
3. Zeiten zählen in Sekunden abwärts, heißen `…Left` und enden bei 0.
4. Muss es den Lauf überdauern: `RunState` oder `BrotherLoadout`, dazu `SaveWriter`, `SaveCodec` und `LoadoutService`.
5. Eine Zahl zum Einstellen ist kein Feld im Zustand, sondern gehört in `Content/tuning/<thema>.json` und in die Klasse dazu in `Defs/Tuning`. Danach `dotnet run --project dotnet/Tools -- fields`.

## 3. Ein Schritt
`GameSession.Step`: Ereignisse leeren, `Tick++`, `Pipeline.Step`, dann `FloorState.Outcome` auswerten. Wer die Ebene beenden will, setzt `Outcome` (`Completed`, `Setback`, `Defeat`); nur `ElevatorSystem` und `ReviveSystem` tun das.

| # | System |
|---|---|
| 1 | Command |
| 2 | HitStop: setzt das Tempo des Schritts (`FloorContext.Dt`); in einem Trefferstopp läuft die Welt fast still weiter |
| 3 | Timer: Zustände, Abklingzeiten, Nachladen, Dauerwirkungen |
| 4 | Player: Modus, Bewegen, Zielen, Rolle, Niederschlag, Flasche |
| 5 | Weapon |
| 6 | Ability: Fähigkeiten und Items |
| 7 | Interaction: ein Ziel je Bruder |
| 8 | Perception |
| 9 | Alarm: Alarm, Verstärkung, Fahndung |
| 10 | Brain: `AttackDirector.Step`, dann denken |
| 11 | Movement: Figuren und Rückstoß |
| 12 | Projectile |
| 13 | Zone: Feuer, Explosionen; Ketten zünden mit Lunte (`barrelFuse…`) |
| 14 | Door: Türen, Geschütze, Kameras, Uhren gehackter Geräte |
| 15 | Death: Tote genau einmal abrechnen, `BrainReactions` |
| 16 | Objective |
| 17 | Revive: Niedergang, Chip, Rückfall |
| 18 | Elevator |
| 19 | WorldEvent |
| 20 | Weather |
| 21 | Cleanup |

Was davon geprüft ist, steht in `docs/systeme.md`. **Nach einer Tötung steht die Welt kurz fast still** (HitStop): Ein Test, der direkt danach etwas erwartet, wartet mit `StepUntil`, nicht mit `Step()`.

Jedes System: `internal static class XSystem { internal static void Step(FloorContext c) }`, ohne Felder. `FloorContext` bietet `Content, Tuning, Blocks, Run, Floor, Map, Input, Dt, Emit, Notice` und die Ströme `Outfit, Loot, Combat, Ai, World`.

## 4. Dienste
| Was du willst | Aufruf |
|---|---|
| Schaden machen | `DamageService.Apply(c, target, new HitRequest { Damage, Type, Side, SourceId, Pos, Direction, Flags, … })` → `HitResult` |
| heilen, Schild geben, aufstehen lassen | `HealService.Heal / AddShield / Revive` |
| Figur bewegen, stoßen, versetzen | `MotionService.Move / Push / Teleport` |
| Zustand geben oder nehmen | `StatusService.Start / StartWithStrength / End`; was es gibt, steht in `StatusTable` |
| Bruder in einen Modus bringen | `PlayerModes.Enter / Leave`; erlaubt? `PlayerRules.Can` |
| veränderlichen Wert lesen | `PlayerStats.Of(c, player, Stat.X, grundwert)` |
| Gegnerangriff | `AttackDirector.TryRequest` → `Announce` → `Aim` → (`plan.IsDue`) `CombatMoves.Execute` → `Finish` → `Release`; Abbruch `CancelAll` |
| Explosion, Feuer | `ZoneService.Explode / StartFire` |
| Prop, Kachel beschädigen | `PropDamageService.Damage`, `TileService.Damage / Replace`; Werkzeug (Säge, Durchschlag, Explosion) mit `isTool: true`, sonst prallen schwache Treffer an Schlössern ab |
| Lärm machen | `NoiseService.Make` |
| Alarm, Verbrechen | `AlarmService.Raise`, `WantedService.ReportCrime`; Treffer und Tote meldet `BrainReactions` von selbst |
| Figur erscheinen lassen | `Spawner.Spawn` |
| Fund, Beute | `LootService.Drop / DropFrom`; gewürfelt wird nur in `LootRolls`; aufnehmen `PickupService.TryTake` |
| Tür, Tresor öffnen | `DoorActions`, `PropActions.OpenSafe` (einziger Weg an der Station und durch harte Treffer) |
| Tascheninhalt verbrauchen | `Pockets.TryTake(player, PickupKeys.Keycard)` |
| Implantat einbauen | auf der Ebene `PassiveService.InstallMod`, in der Rast `LoadoutService.AddMod` |
| Credits | `CreditService.Earn / TrySpend / PriceOf` |
| Feind oder Freund | `FactionRules.IsHostileToBrothers / IsHostileTo / MayHurt` |
| Kollision, Sicht, Weg | `Collision.IsFree / FindBulletHit`, `LineOfSight.IsClear`, `PathFinder.TryFind` |

Regeln dazu:
- **Schadensreihenfolge** (Test je Stufe): Ausschlüsse; Bonus höchstens `MaxDamageFactor`; höchster Überraschungsfaktor; Körper bzw. Panzerung; ein Herkunftsfaktor; Schild; Leben; Folgen.
- `HitRequest.Damage` ist der Grundschaden samt fester Faktoren (Gegner, Elite). Verstärkungen der Brüder gehören in `BonusFactor`, damit der Deckel greift.
- `StatSheet`: höchstens drei Quellenarten je Wert (dauerhaft, vorübergehend, Umgebung).
- **Eine Ansage lügt nicht:** `CreatePlan` legt die Fläche fest, `Execute` trifft mit `use.Plan`. Eine eigene zweite Rechnung ist verboten.
- Nahrechte laufen ab (`BrawlerTimeoutSeconds`), damit ein anderer drankommt; Fernrechte dürfen verlängert werden.
- Geschosse fliegen in der Bodenebene: Kreis gegen Figuren, Mittelpunkt gegen Wände. Die Vorlage rechnete mit Brusthöhe; das ist eine bewusste Vereinfachung.
- Geschlossene Türen blockieren als Kachel. `PathFinder` geht trotzdem durch sie hindurch; durch verriegelte nur mit `PathQuery.CanOpenLocked`.
- `Spawner` rückt Figuren, die eine Karte zu nah an eine Wand setzt, beim Aufstellen frei.
- `BlockLibrary.Brain(kind)` ist bei Bossen null; ihr Ablauf steht in `BossBrain`. Jeder Aufrufer prüft das.

## 5. Bausteine
| Familie | Basis | Registry | Zustand liegt in |
|---|---|---|---|
| Waffenverhalten | `Weapons/Attack` | `AttackRegistry` | `WeaponState`, Geschoss, `AttackPlan` |
| Trefferwirkung | `HitEffects/HitEffect` | `HitEffectRegistry` | `StatusState` |
| Fähigkeit | `Abilities/Ability` | `AbilityRegistry` | `AbilityState` |
| Item | `Items/ItemUse` | `ItemUseRegistry` | `InventoryState` |
| Auftrag | `Objectives/ObjectiveGoal` | `ObjectiveRegistry` | `ObjectiveState` |
| Gegnerverhalten | `Brains/Brain` | `BrainRegistry` | `NpcBrainState` |
| Bossangriff | `Brains/BossAttacks/BossAttack` | `BossAttackRegistry` | `BossState` |
| Dauerwirkung | `Mods/Passive` | `PassiveRegistry` | `PassiveSlot` |

- `internal sealed class X : Basis`, Konstruktor `X(FieldReader r)`, nur `readonly`-Felder. Feldnamen und Grenzen übernimmst du aus der Zeile in `Planned…`; so bleibt das JSON gültig.
- `Refusal` (Fähigkeit, Item) gibt null, wenn es wirkte, sonst einen Textschlüssel oder "". HUD und Ausführung fragen dieselbe Methode.
- Fehlt ein Baustein, geschieht nichts Ersatzweises: Die Figur steht, die Waffe schießt nicht, `FloorState.NotProgrammed` nennt es, und `PRUEFEN.bat` druckt "Noch nicht programmiert". `BlockLibrary.CanAppear / CanOffer` halten Unfertiges aus Beute und Angeboten heraus.
- Neue Interaktion: Klasse von `Interactions/Interaction` ableiten; die Reihenfolge in `InteractionList` ist der Vorrang (Aufhelfen, Fund, Prop, Person, Tür). Ausnahme: Steht der Bruder näher an der Tür als am Prop, gilt die Tür.

## 6. So meldet man ein Ereignis
`c.Emit(new SimEvent(SimEventKind.X, sourceId, targetId, pos, dir, amount, amount2, key, flags))`. Welche Felder gelten, steht als Kommentar an jeder Art in `Api/SimEvent.cs`; genau die füllst du. Ereignisse sind für Bild, Ton und Vibration; Regeln lesen sie nie. Treffer, Tod von Props, Kachelwechsel, Heilung und Zustände melden die Dienste selbst, nicht der Aufrufer. Hinweise an die Brüder: `c.Notice("notices.name", brother)`. Eine neue Art bekommt in `SimEvent.cs` einen Kommentar, welche Felder gelten.

## 7. Schnittstelle nach außen
- `GameSession`: `StartRun(content, RunSetup)`, `Resume(content, SaveGame, RunOptions)`, `Phase`, `Run`, `Floor`, `Step(in TickInput)`, `Execute(in RunCommand)`, `CreateSave()`. Die Ereignisliste gilt nur bis zum nächsten `Step`.
- `CreateSave` liefert auf einer Ebene den Stand vom Ebenenbeginn, in der Rast den jetzigen, nach dem Ende null. `SaveGame.TryRead` prüft Text aus einer Datei.
- `Preview` beantwortet Anzeigefragen (Interaktion, Nachladen, Bereitschaft, Preis, Feind) und ändert nichts.
- Rast: `RestService.Begin` füllt die Angebote; `ChooseMod`, `BuyChip`, `FinishRest` kommen als `RunCommand`.

## 8. Darstellung
`GameApp.Update(in RawInput, float realDeltaSeconds)` → `Frame`, `Audio`, `Rumble`, `QuitRequested`. Ablauf: Geräte, `CommandLatch`, `AppFlow.Update`, 0 bis 4 Kernschritte, `FeedbackDirector`, Kamera, `PlanBuilder`, `AudioDirector`, `AppFlow.Paint`.
- Position im Bild: `Vec2.Lerp(PrevPos, Pos, alpha)`.
- Boden und Wände sind gewöhnliche `SpriteDraw` des sichtbaren Ausschnitts; `FloorPainter` und `WallPainter` merken sich ihre Kacheln, bis sich `TileMap.Version` ändert. Der Host hat keine eigene Kachelschicht.
- Gespeichert wird bei Phasenwechsel, in der Rast, beim Neustart der Ebene, beim Verlassen ins Hauptmenü und sofort bei jedem verbrauchten Klon-Chip. `CreateSave` verrechnet verbrauchte Chips; ein freier Ausweg über Beenden und Fortsetzen besteht nicht.
- `AudioPlan`: `Sounds` beginnen einmal, `Loops` sind Zielpegel (was fehlt, blendet aus), `Music` ist ein Wunsch mit Blendzeiten. Pegel sind fertig gerechnet.
- `AppSettings` fragt Optionen über ihre Kennung ab (`Choice("screen")`, `Value("zoom")`). `ISaveStore` speichert Text unter den Namen aus `SaveNames`.

## 9. Testhelfer (`dotnet/Core.Tests/Support`)
- `new TestWorld("####", "#A.n#", …)`: Ebene aus Zeichen (Legende in `TestMap`), `Step`, `StepUntil`, `Hit`, `MakeFight`, `Events`.
- `TestContent`: künstliche Waffen, Gegner und eine Klasse mit runden Zahlen; `Real` sind die echten Inhalte. Keine Balancezahl echter Inhalte in Tests.
- `SimDriver`: echte `GameSession` mit wiederholbaren Zufallseingaben. `StateHash.Of(run, floor)`: Prüfsumme.
- `Core.Tests/Integration/BotFights`: der Bot auf echten Karten mit einer Prüfung nach jedem Schritt. `CalmCheck.All`: alle Ruhegrenzen für einen Augenblick.
- Presentation.Tests bindet dieselben Dateien ein; `AppDriver` bedient das ganze Spiel über Tasten.
