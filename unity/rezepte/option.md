# Eine Option anlegen

## Wann
Die Brüder wollen etwas in den Einstellungen selbst wählen können.

## Dateien
- `Content/options/<kennung>.json` (neu): Name, Hilfe, Stufen
- Die Stelle in `Assets/NeonFrost/Presentation/`, die sich danach richtet

## Schritte
1. Lege sie an: `dotnet run --project dotnet/Tools -- new option snow_amount`.
2. Schreibe `name` und `help`. Die Hilfe sagt in einem Satz, was man merkt.
3. Setze `group` (Seite im Menü) und `order` (Platz darin). Vorhandene Gruppen stehen in `docs/felder.md`, Abschnitt `options`.
4. Beschreibe die Stufen unter `choices`: `id` englisch, `name` deutsch, `value` als Zahl. Mindestens eine Stufe ist wie das Spiel bisher.
5. Setze `defaultChoice` auf die Stufe, die dem bisherigen Verhalten entspricht.
6. Sieh dir an, wie eine vorhandene Option gelesen wird: `Settings.Value(ZoomOption)` in `Presentation/App/GameApp.cs`.
7. Frage deine Option an genau einer Stelle ab: `Settings.Value("snow_amount")` liefert die Zahl der Stufe, `Settings.Choice(...)` ihre `id`.
8. Schreibe einen Test in `dotnet/Presentation.Tests/`: Mit Stufe A geschieht etwas anderes als mit Stufe B. Vorbild: `App/GameAppTests.cs`.

## Prüfen
`PRUEFEN.bat` im Ordner `unity`. Die letzte Zeile darf nicht mit `FEHLER` beginnen.

## Ansehen
Im Spiel sehen kann es nur ein Mensch: Unity öffnen und starten. Bis dahin heißt es im Bericht "gebaut und geprüft, nicht gespielt". Menü öffnen, Stufe wechseln, Wirkung ohne Neustart sehen.

## Häufige Fehler
- Die Option steht im Menü und bewirkt nichts: Schritt 7 fehlt. Kein Prüfschritt merkt das, nur dein Test.
- Eine Option, die Spielregeln ändert: Der Kern kennt keine Einstellungen. Erst fragen; der Weg führt über `RunOptions`.
- Eine Option statt einer Entscheidung: Wenn niemand die andere Stufe will, lass sie weg.
- `defaultChoice` nennt keine der Stufen: Die Meldung zeigt die erlaubten.
