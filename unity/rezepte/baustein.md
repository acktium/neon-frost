# Einen Baustein programmieren

## Wann
Ein Inhalt braucht ein Verhalten, das es noch nicht gibt. Prüfe zuerst in `docs/felder.md`, ob ein vorhandener Baustein mit anderen Werten reicht. Ein Baustein ist kein neues System (Regel A13): Der Auftrag eines Bruders genügt.

## Dateien
- `Assets/NeonFrost/Core/<Familie>/<Name>.cs` (neu) und die Registry daneben
- `dotnet/Core.Tests/<Familie>/<Name>Tests.cs` (neu)
- `docs/felder.md` (wird erzeugt), `docs/systeme.md` (Stand)

## Schritte
1. Wähle die Familie: `attack`, `hit_effect`, `ability`, `item_use`, `objective`, `brain`, `boss_attack`, `passive`.
2. Lege ihn an: `dotnet run --project dotnet/Tools -- new block hit_effect Poison`. Der Befehl legt Klasse und Test an und trägt ihn in die Registry ein.
3. Sagt der Befehl "war schon geplant": Übernimm die Felder aus `Core/Defs/Blocks/Planned....cs` und lösche dort den Eintrag.
4. Lies einen vorhandenen Baustein, am besten aus derselben Familie: `Stun`, `ProjectileAttack`, `BrawlerBrain`, `StatFactor`.
5. Schreibe zuerst den Test: eine kleine Karte aus Zeichen, ein paar Schritte, eine Prüfung, was man im Spiel merkt. Vorbild: `dotnet/Core.Tests/Systems/ShootingTests.cs`, dort steht auch, wie man eine Testwaffe nur für einen Test umschreibt. Kartenzeichen: `Support/TestMap.cs`.
6. Lies im Konstruktor jede Zahl mit `r.Float(...)`: Name, kleinster Wert, größter Wert, deutsche Bedeutung. Keine Zahl im übrigen Code (A7).
7. Lass nur diesen Test laufen: `dotnet test dotnet/Core.Tests --filter PoisonTests`. Er muss jetzt rot sein und am Ende grün. Das dauert viel kürzer als `PRUEFEN.bat`.
8. Programmiere die Wirkung über Dienste aus `Core/Services`: `DamageService.Apply(c, ...)`, `HealService.Heal(c, ...)`, `MotionService.Push(c, ...)`, `StatusService.Start(c, ...)` und andere. `c` ist der `FloorContext`.
9. Ersetze den Platzhaltersatz über der Klasse durch einen Satz, was der Baustein tut.
10. Erneuere die Feldliste: `dotnet run --project dotnet/Tools -- fields`. Trage den Baustein in `docs/systeme.md` ein.
11. Benutze ihn in einem Inhalt: `{ "type": "poison", ... }`.

### Eine Wirkung, die andauert
Brennt, gekühlt, eingefroren, betäubt, schläft, langsamer gibt es schon: `StatusService.Start(c, ...)`, langsamer mit `StatusService.Slow(c, ...)`. Alles andere (Gift, Markierung): zuerst Rezept `zustand`, dann hier weiter.

## Prüfen
`PRUEFEN.bat` im Ordner `unity`. Die letzte Zeile darf nicht mit `FEHLER` beginnen. Vorher muss dein Test einmal rot gewesen sein.

## Ansehen
`dotnet run --project dotnet/Tools -- explain weapon <kennung>` zeigt die neuen Felder und meldet kein `ACHTUNG` mehr. Im Spiel sehen kann es nur ein Mensch: Unity öffnen und starten. Bis dahin heißt es im Bericht "gebaut und geprüft, nicht gespielt".

## Häufige Fehler
- A5: Leben, Schild oder Ort direkt gesetzt. Nimm den Dienst aus der Meldung.
- A9: Ein Feld im Baustein, das sich ändert. Zustand gehört in das Modell, denn ein Baustein dient vielen Figuren zugleich.
- A10: Ein Baustein benutzt einen anderen. Gemeinsames gehört in einen Dienst.
- Feldliste veraltet: Schritt 10 fehlt.
- Zufall aus `System.Random`: Nimm `c.Combat`, `c.Loot`, `c.Ai` oder `c.World`, sonst ist kein Lauf wiederholbar.
