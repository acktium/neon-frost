# Ein neues System - erst fragen

## Wann
Fast nie. Ein System läuft in jedem Schritt für das ganze Spiel. Für Waffen, Gegner, Wirkungen und Aufträge genügt ein Baustein.

## Dateien
- `Assets/NeonFrost/Core/Systems/<Name>System.cs` (neu)
- `Assets/NeonFrost/Core/Systems/Pipeline.cs`: die Reihenfolge
- `docs/systeme.md`: der Nachweis

## Schritte
1. Höre hier auf und frage die Brüder. Ein neues System braucht einen Wunsch mit Nummer (Regel A13, `../docs/gedaechtnis/WUENSCHE.md`).
2. Nenne ihnen in höchstens fünf Sätzen: was man im Spiel merkt, was dadurch komplizierter wird, welches System dafür entfallen könnte.
3. Prüfe vorher drei kleinere Wege: ein Wert (`wert-aendern`), ein Baustein (`baustein`), ein vorhandenes System, zu dem die Regel passt (`docs/systeme.md`). Etwas, das eine Figur eine Zeit lang hat, ist ein Zustand (`zustand`).
4. Erst nach einem Ja: Lies `docs/ARCHITEKTUR.md`, die Abschnitte zu Systemen und Reihenfolge.
5. Schreibe den Test, der ohne das System scheitert.
6. Lege die Klasse nach dem Muster von `CleanupSystem.cs` an und trage sie an genau einer Stelle in `Pipeline.cs` ein.
7. Begründe die Stelle in einem Kommentar: Was muss davor geschehen sein, was danach?
8. Trage das System mit Wunsch-Nummer in `docs/systeme.md` ein.

## Prüfen
`PRUEFEN.bat` im Ordner `unity`. Die letzte Zeile darf nicht mit `FEHLER` beginnen. Mehr als 24 Systeme oder ein fehlender Eintrag in `docs/systeme.md` sind ein Fehler (A13).

## Ansehen
Im Spiel sehen kann es nur ein Mensch: Unity öffnen und starten. Bis dahin heißt es im Bericht "gebaut und geprüft, nicht gespielt".

## Häufige Fehler
- "Es ist sauberer so": kein Grund. Der Grund ist ein Wunsch der Brüder.
- Das System merkt sich Zustand in eigenen Feldern: Zustand gehört in `Core/Model`.
- Zwei Systeme ändern dasselbe: Dafür gibt es Dienste.
- Die Grenze von 24 hochsetzen: verboten. Lege zwei Systeme zusammen.
