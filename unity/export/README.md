# unity/export

**Altbestand. Nicht mehr ausführen.** Diese Skripte haben die Inhalte einmal aus der Python-Vorlage geholt und bleiben nur als
Herkunftsnachweis liegen. Keine Prüfung ruft sie auf, niemand pflegt sie, und `roh/` kennt spätere Änderungen nicht: Ein neuer
Lauf würde neuere Felder und jede Handarbeit in `unity/Content` verlieren. Neue Inhalte entstehen mit
`dotnet run --project dotnet/Tools -- new`, neue Karten nach `docs/levelformat.md`; Klänge prüft `sounds`, Musik misst `music`.

Hier liegen die Skripte, die Zahlen, Texte, Bilder, Töne und Ebenen aus der Python-Vorlage holten, und ihre Rohdaten.

Der Export ist einmalig. Danach sind die JSON-Dateien unter `unity/Content` die Quelle: Werte werden dort geändert,
nicht hier. Ein neuer Lauf von `export_daten.py` überschreibt nur die Rohdaten. Vorsicht bei `export_bilder.py`,
`export_ton.py` und `export_level.py`: Sie schreiben direkt nach `unity/Content` und überschreiben dort Handarbeit.

Ausnahmen sind `menuebilder.py` und `jahreszeitenbilder.py`. `menuebilder.py` zeichnet den Schmuck der Menüs (Pfeile, Schloss, Suchscheinwerfer, kleine Gesichter)
und ergänzt nur diese Einträge in `Content/sprites/sprites.json`. Aufruf im Ordner `unity`: `PY -I export/menuebilder.py Content`.
`jahreszeitenbilder.py` (gleicher Aufruf) zeichnet `Content/sprites/season/` und die Dachmotive: dieselben Bilder ohne Schnee,
dazu Wiese, Laub, Ölfilm, Stadtbaum. Neue verschneite Bilder brauchen dort eine Fassung ohne Schnee. Es überschreibt nur diese
Bilder; Einträge und Leuchtstärken in `sprites.json` bleiben.

Lebendig ist außerdem `turm/`: Dort sind die Karten der vier unteren Turm-Etagen von Ebene 10 gezeichnet. Es liest nur eigene
Dateien. Aufruf im Ordner `unity`: `PY -I export/turm/turm_karten.py Content`. Es ersetzt die vier Karten `e10_<etage>_v01`;
wer eine davon von Hand ändert, trägt die Änderung auch dort ein.

Ebenso lebendig ist `klaenge.py`: Es rechnet die Schritte (außer Schnee), die Menütöne und den Sprechblasenton und druckt Messwerte.
Aufruf im Ordner `unity`: `PY -I export/klaenge.py Content`. Es überschreibt nur diese WAV-Dateien; `sounds.json` bleibt Handarbeit.

## Ordner
- `export_daten.py`: Zahlen und Texte nach `roh/daten/` (eine JSON-Datei je Tabelle). Bericht: `unity/docs/vorlage/exportbericht_daten.md`
- `export_bilder.py`, `export_ton.py`, `export_level.py`: eigene Skripte; Aufruf und Ziel stehen in ihrem Kopf, Berichte
  daneben in `unity/docs/vorlage/`
- `roh_zu_content.py` (mit `roh_zu_content_texte.py` und `roh_zu_content_werte.py`): machte aus `roh/` einmalig die
  JSON-Dateien unter `unity/Content`. Ohne `--ueberschreiben` lässt es vorhandene Dateien stehen; mit dem Schalter
  gingen spätere Änderungen von Hand verloren.
- `roh/`: Ausgaben der Skripte. Nicht von Hand ändern.

## Starten (nur zum Nachvollziehen, mit einem Zielordner außerhalb des Projekts)
`PY` ist der Interpreter des Projekts (`.venv/Scripts/python.exe`), `<VORLAGE>` der Ordner der Python-Vorlage. Der
Arbeitsordner darf nicht die Vorlage sein.

    SDL_VIDEODRIVER=dummy SDL_AUDIODRIVER=dummy PY -I -B unity/export/export_daten.py <VORLAGE> unity/export/roh/daten

- Es öffnet sich kein Fenster und es kommt kein Ton. Die Vorlage wird nur gelesen (`-B` verhindert Cache-Dateien).
- Dauer: unter einer Minute. Erfolg: letzte Zeile `EXPORT OK ... Namensprüfung grün`, Rückgabewert 0.
- Der Zielordner gehört dem Skript: Alte `*.json` darin werden zu Beginn gelöscht.
- `ABBRUCH: Prüfwerte` heißt: andere Fassung der Vorlage. `ABBRUCH: Konstanten` heißt: Eine Zahl steht im Programmtext
  nicht mehr an der erwarteten Stelle; das Muster in `KONSTANTEN` anpassen, nie den Wert eintippen.

## Regeln
- Die Helden heißen Kai (`big`) und Milo (`small`). Die Namen der Vorlage liest das Skript zur Laufzeit, ersetzt sie und
  prüft am Ende jede Datei. Sie dürfen in keiner Datei des Projekts stehen (W-29).
- Dateien mit `spaeter_` gehören zu Mechaniken, die laut Plan erst später kommen oder noch strittig sind.
