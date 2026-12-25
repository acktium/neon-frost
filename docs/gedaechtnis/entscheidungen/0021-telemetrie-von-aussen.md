# E-0021: Telemetrie wird von außen angeklemmt

Status: angenommen

Datum: 2026-12-24

## Kontext
Kurz vor der ersten Partie fragten die Brüder, ob der Agent beim Spielen zusehen kann (W-27).

## Optionen
Log-Aufrufe in der Spiellogik · Methoden von außen umhüllen · Beobachter-Skript mit Bildschirmfotos.

## Entscheidung
`telemetry.py` umhüllt Methoden von `Game` und `Player` an der Klasse; `main.py` bindet es in try/except ein. Je Spielstart entsteht eine Protokolldatei in `logs/`. Grund: in fünf Minuten einbaubar; fällt das Protokoll aus, läuft das Spiel weiter. Der Beobachter von außen wurde verworfen: Das System beendete ihn zweimal wegen knappem Arbeitsspeicher.

## Folgen
Ändert jemand eine umhüllte Signatur, erscheint erst beim echten Start „telemetry off“. Testwerkzeuge hängen die Telemetrie nie an. `meta.py` nutzt dasselbe Muster (E-0057).
