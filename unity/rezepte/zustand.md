# Einen andauernden Zustand anlegen

## Wann
Eine getroffene Figur soll eine Zeit lang anders sein (vergiftet, markiert), und keiner der vorhandenen Zustände passt: brennt, gekühlt, eingefroren, betäubt, schläft, langsamer. Ein Zustand ist kein neues System; der Auftrag eines Bruders genügt.

## Dateien
- `Assets/NeonFrost/Core/Model/Kinds.cs`: Aufzählung `StatusKind`
- `Assets/NeonFrost/Core/Model/State/StatusTable.cs`: die eine Liste aller Zustände
- Eine Stelle, an der er wirkt (Schritt 3), eine, an der man ihn sieht (Schritt 4)
- Der Auslöser, meist eine Trefferwirkung: Rezept `baustein`

## Schritte
1. `Kinds.cs`: Hänge den Wert an `StatusKind` an.
2. `StatusTable.cs`: Eine Zeile mit Art, englischer Kennung und Ruhewert der Stärke (1 = Faktor ohne Wirkung). Dauer, Ende, Meldung und Rückkehr zum Ruhewert folgen daraus. Hat er eine Stärke, zum Beispiel 25 % mehr Schaden, beginnst du ihn mit `StatusService.StartWithStrength`, sonst mit `Start`. Beim zweiten Treffer gilt von selbst die längere Dauer und die stärkere Wirkung, nie beides zusammen.
3. Lass ihn an genau einer Stelle wirken:
   - Tempo: `SpeedFactor` in `Core/Systems/MovementSystem.cs` (Gegner), `Core/Services/PlayerStats.cs` (Brüder)
   - Schaden, den ein Gegner nimmt: letzte Zeile von `Compute` in `Core/Services/DamageService.cs`, als weiterer Faktor neben `body`. Das ist erlaubt; ergänze den Faktor bei Punkt 4 der Reihenfolge in `docs/ARCHITEKTUR.md`, Abschnitt 4.5
   - Schaden mit der Zeit: `Core/Systems/TimerSystem.cs`, Vorbild `StepBurn`
   Die Stärke liest du mit `target.Status.Strength(StatusKind.X)`.
4. Mach ihn sichtbar: `PaintStatus` in `Assets/NeonFrost/Presentation/World/ActorMarks.cs`. Für die Brüder ein Wort `hud.<kennung>` in `Content/texts/hud.json`; der Kasten zeigt es dann von selbst. Eigene Farbe: `Presentation/Hud/StatusLine.cs`.
5. Dauer und Stärke liest der Baustein, der ihn auslöst, aus JSON (`r.Float`). Im Dienst steht keine Zahl.
6. `StatusKindTests` prüft jede Zeile der Tabelle von selbst (Wort im HUD, Meldung, Ende, stärkere Quelle). Teste dazu, was nur deiner tut: Er beginnt durch einen Treffer, und er wirkt.
7. Schreibe eine Zeile in `ABWEICHUNGEN.md`, wenn die Vorlage ihn nicht kennt.

## Prüfen
Schnell: `dotnet test dotnet/Core.Tests --filter <Name>Tests`. Am Ende `PRUEFEN.bat` im Ordner `unity`. Die letzte Zeile darf nicht mit `FEHLER` beginnen.

## Ansehen
Im Spiel sehen kann es nur ein Mensch: Unity öffnen und starten. Bis dahin heißt es im Bericht "gebaut und geprüft, nicht gespielt".

## Häufige Fehler
- Alle Tests brechen mit "fehlt in StatusTable.All" ab: Schritt 2 vergessen.
- Die Wirkung ist doppelt so stark: Der Zustand wird an zwei Stellen gelesen.
- Der neue Zustand ist bei Gegnern unsichtbar: Schritt 4 vergessen. Eine Einfärbung der Figur steht in `Presentation/World/ActorPainter.cs`, dort gibt es je Zustand eine Farbe.
- Ein Bruder wird festgehalten: `Stun` und `Freeze` treffen mit Absicht nur Gegner. Das bleibt so.
