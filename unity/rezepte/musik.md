# Ein Musikstück hinzufügen oder tauschen

## Wann
Ein Viertel, der Boss oder das Menü soll andere Musik bekommen. Einzelne Geräusche sind etwas anderes: `rezepte/klang.md`.

## Dateien
- `../music/<name>.mp3`: das Stück. Der Ordner liegt neben `unity`, beide Fassungen des Spiels benutzen ihn
- `Content/music/music.json`: wie lang, wie laut, wann es läuft

## Schritte
1. Lege die Datei in `../music/` ab, zum Beispiel `hafen_neu.mp3`. Kleine Buchstaben, keine Umlaute, keine Leerzeichen.
2. Miss sie: `dotnet run --project dotnet/Tools -- music`. Der Befehl ändert nichts; er druckt je Stück eine fertige Zeile.
3. Neu: Kopiere in `music.json` unter `tracks` einen Eintrag, gib ihm eine Kennung und trage `file`, `lengthSeconds` und `gain` aus der gedruckten Zeile ein. `volume` gehört nicht hinein; das Spiel rechnet es aus.
4. Getauscht: Datei unter demselben Namen ersetzen, dann `lengthSeconds` und `gain` des alten Eintrags anpassen.
5. Sag, wann es läuft: für Ebenen die Kennung bei `track` unter `districts`, für Boss, Menü und Lagerfeuer bei `id` unter `states`.
6. Miss noch einmal. Bei jedem benutzten Stück muss "stimmt mit music.json überein" stehen.

### Felder
| Feld | Bedeutung |
|---|---|
| `gain` | gleicht aus, wie laut das Stück aufgenommen ist; das leiseste hat 1. Kommt ein noch leiseres dazu, sinken alle anderen |
| `baseVolume` | Grundlautstärke aller Stücke; hier drehen, wenn die ganze Musik zu laut ist |
| `fadeOutSeconds`, `fadeInSeconds` | Aus- und Einblenden beim Wechsel in diesen Zustand |
| `duck` | so viel leiser wird die Musik im Kampf, damit Ansagen hörbar bleiben |

Alle Felder mit Grenzen: `docs/felder.md`, Abschnitt `music`.

## Prüfen
`PRUEFEN.bat` im Ordner `unity`. Die letzte Zeile darf nicht mit `FEHLER` beginnen. Ob die Datei da ist, prüft erst der Selbsttest beim Bauen (`BAUEN.bat`).

## Ansehen
Hören kann es nur ein Mensch. Sag im Bericht ausdrücklich, dass niemand die Musik im Spiel gehört hat.

## Häufige Fehler
- `gain` nach Gehör geraten: Miss es. Sonst springt die Lautstärke zwischen den Vierteln.
- Fremde Musik: nur eigene oder frei nutzbare. Das Repository ist öffentlich.
- Datei liegt da, ist aber nirgends eingetragen: Sie läuft nie. `menu.wav` und `trailer.mp3` gehören nicht zum Spiel.
