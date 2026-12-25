# E-0057: Spielstand nur am Lagerfeuer; Profil hängt von außen an

Status: angenommen

Datum: 2026-12-25

## Kontext
Gewünscht: Speicherstände und Statistiken, damit Durchspielen etwas bringt (W-16).

## Optionen
Freies Speichern mitten in der Ebene · automatischer Stand je Ebene.

## Entscheidung
`meta.py` speichert im ersten Bild jeder neuen Ebene ab Ebene 2. Sieg und Game Over löschen den Stand; Beenden über die Pause behält ihn. `meta.py` umhüllt Methoden von außen wie die Telemetrie (E-0021) und zählt nur Spiele aus `meta.new_game` und `meta.continue_game`. Freischaltungen sind kosmetisch oder freiwillig. Grund: Roguelite bleiben, Balance nicht verschieben.

## Folgen
Werkzeuge, die `Game(...)` direkt aufrufen, schreiben nie in Profil oder Spielstand. Das Modul darf nicht „profile.py“ heißen: Im portablen Paket lüde Python sonst den Profiler der Standardbibliothek. Ungespielt (Stand 2026-12-25).
