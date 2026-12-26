# E-0070: GitHub ist das gemeinsame Repository; erst privat, dann öffentlich

Status: angenommen

Datum: 2026-12-26

## Kontext
Beide Brüder entwickeln: einer baut eine Android-Fassung, eine Web-Fassung ist angedacht. Es fehlte ein Rückweg für Änderungen (E-0069).

## Optionen
Weiter ZIP und `git bundle` · privates Repository · öffentliches Repository, in das nur die Brüder schreiben.

## Entscheidung
Repository `neon-frost` auf GitHub. Es startet privat; auf öffentlich stellt es erst ein Bruder nach gemeinsamer Durchsicht. Zweige: `main` (immer spielbar und geprüft), `android`, `web`, dazu kurze Zweige je Vorhaben. Schreiben dürfen nur die Brüder. Keine Lizenzdatei: Alle Rechte bleiben bei ihnen. Die ZIP zum Spielen (P-15) gehört unter "Releases", nicht in die Historie.

## Folgen
Vor jedem Push auf Privates prüfen (W-29): Was einmal öffentlich war, lässt sich nicht zurückholen. Push nur auf Bitte. Am 26.12. öffentlich gestellt, `main` ist gegen Löschen und Überschreiben geschützt. Der Verlauf wurde vorher bereinigt; wer auf der ZIP vom 25.12. weitergebaut hat, setzt seine Commits um: `git rebase --onto origin/main 95dd41a <zweig>`.
