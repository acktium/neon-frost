# Einen Text ändern

## Wann
Ein Name, eine Beschreibung, ein Spruch, ein Hinweis oder ein Menütext soll anders lauten.

## Dateien
- Name und Beschreibung eines Dings: in seiner eigenen Datei, `Content/<art>/<kennung>.json`, Felder `name` und `description`
- Aufträge: `Content/objectives/<kennung>.json`, Felder `titles`, `descriptions`, `ways`
- Alles andere: `Content/texts/<thema>.json`

## Schritte
1. Suche ein Stück des alten Textes in `Content/`. Kommt er mehrmals vor, entscheide nach dem Ordner, welcher gemeint ist.
2. Ändere nur den Text zwischen den Anführungszeichen. Kennungen (links vom Doppelpunkt) bleiben.
3. Zahlen nie tippen, sondern als Platzhalter: `{use.seconds}` steht für das Feld `seconds` im Objekt `use` derselben Datei.
4. Umrechnungen stehen hinter einem Doppelpunkt: `:percent` (0.4 wird 40), `:bonus` (1.2 wird 20), `:reduction` (0.8 wird 20), `:meters` (Pixel in Meter).
5. Verspricht der neue Text etwas anderes als vorher, ändere im selben Schritt auch die Werte (Rezept `wert-aendern`).
6. In `Content/texts/` darf ein Eintrag mehrere Texte haben; das Spiel wählt einen. Einen weiteren mit Komma anhängen.

## Prüfen
`PRUEFEN.bat` im Ordner `unity`. Die letzte Zeile darf nicht mit `FEHLER` beginnen.

## Ansehen
`dotnet run --project dotnet/Tools -- explain item molotov` zeigt unter "So steht es im Spiel" den fertigen Text mit eingesetzten Zahlen. Das geht bei Waffen, Items, Implantaten und Elite-Implantaten.

## Häufige Fehler
- Anführungszeichen im Text: als `\"` schreiben oder ganz weglassen.
- Falscher Platzhalter: Die Meldung nennt ihn. Die Feldnamen stehen in `docs/felder.md`.
- Tastennamen tippen: Tasten lassen sich umbelegen. Schreibe `{key:interact}` wie in `Content/texts/tips.json`.
- `ae`, `oe`, `ue`: Spieltexte haben echte Umlaute. Datei als UTF-8 speichern.
- Der Text steht im C#-Code: Das ist ein Fehler. Verschiebe ihn nach `Content/texts/`.
- Echte Namen in Texten: nie. Die Helden heißen Kai und Milo.
