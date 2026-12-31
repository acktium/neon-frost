# Die Prüfung zeigt FEHLER

## Wann
`PRUEFEN.bat` endet mit `FEHLER`, und du sollst das in Ordnung bringen oder hast es gerade selbst ausgelöst.

## Dateien
- Die Datei, die in der Meldung unter `Wo:` steht. Sonst keine.
- Zum Nachschlagen: `docs/vorlage/bereich_*.md` und `export/roh/` (Zahlen der Vorlage), `ABWEICHUNGEN.md` (gewollte Änderungen)

## Schritte
1. Speichere die ganze Ausgabe in eine Datei außerhalb des Projekts und lies sie von oben, nicht von unten.
2. Steht dort `ZEITLIMIT`, war nur der Rechner zu langsam. Dann ist nichts kaputt: `AGENTS.md`, Abschnitt "Prüfen".
3. Behebe in dieser Reihenfolge: zuerst `Regeln` (Meldungen `A...`; einzeln in Sekunden mit `dotnet run --project dotnet/Tools -- rules`), dann `Bauen`, dann `Inhalte` (Meldungen `D...`), dann `Karten`, zuletzt `Tests`.
4. Hunderte gescheiterte Tests haben fast immer eine einzige Ursache weiter oben: Eine Inhaltsdatei lädt nicht. Sieh dir die Tests erst an, wenn die Stufe `Inhalte` ohne Fehler ist.
5. Öffne jede genannte Datei an der genannten Zeile. `Tu das:` sagt, was erlaubt ist, nicht immer, welcher Wert richtig ist.
6. Den richtigen Wert nie raten. Suche ihn der Reihe nach: im Git-Verlauf der Datei (`git log -p -- <datei>`), in `ABWEICHUNGEN.md`, in `docs/vorlage/`. Findest du ihn nirgends, frage oder nenne ihn im Bericht als Annahme.
7. Nimm nur den Fehler zurück. Lass Warnungen (`WARNUNG`) und alles andere stehen, auch wenn es dich stört.
8. Zwischendurch prüfst du Inhalte schnell mit `dotnet run --project dotnet/Tools -- explain weapon pistol`: Fehler dieser Datei stehen oben in der Ausgabe.

## Prüfen
`PRUEFEN.bat` im Ordner `unity`. Die letzte Zeile darf nicht mit `FEHLER` beginnen. Danach können neue Meldungen auftauchen, die vorher verdeckt waren: wieder bei Schritt 3 beginnen.

## Ansehen
Zähle im Bericht jede Stelle auf: Datei, vorher, nachher, woher du den richtigen Wert kennst.

## Häufige Fehler
- Den Test oder die Grenze ändern statt der Ursache: verboten.
- Einen erlaubten statt des richtigen Wertes eintragen: Die Prüfung wird grün, die Waffe ist trotzdem kaputt.
- Ein Test scheitert, der mit der Änderung nichts zu tun hat: Lass ihn allein laufen, `dotnet test dotnet/Core.Tests --filter <Testklasse>`. Ist er dann grün, lag es an der Last des Rechners. Nenne ihn im Bericht.
- Nebenbei aufräumen: Der Auftrag war, den Fehler zu beheben.
