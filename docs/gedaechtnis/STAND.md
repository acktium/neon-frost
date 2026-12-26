# STAND

Stand: 2026-12-25, 19:50 Uhr (Projektleitung, nach Runde 3). Zeigt der Ordner etwas anderes, gilt der Ordner.

## Was spielbar ist
- Hauptordner = Runde 3, committet, Tag `stabil_v4`. Start: `NEON FROST starten.bat`.
- Geprüft ohne Fenster: Volltest `SIM OK`, Menüs `ALL OK`, Bot 30/30 Ebenen, 68 Prüfungen der neun Review-Korrekturen, Standbilder von sechs Ebenen und dem geteilten Bild.
- NICHT geprüft: Runde 3 hat noch niemand gespielt; `main.py` lief seither nie im echten Fenster; kein Ton, kein Gamepad; Balance nur per Bot.
- Rückfall: Tag `stabil_v3` (Stand nach Partie 2).

## Runde 3 (Haken und Lücken: `plaene/runde-3.md`)
- Nicht drin: Teilung oben/unten, neue Gebäudearten und Themen-Details.
- Bekannte Schwächen: Heilung halbiert und nur 2 Klon-Chips kann auf den Ebenen 5 und 10 zu hart sein (STELLSCHRAUBEN.md). Pause > Hauptmenü > Fortsetzen ist ein freier Ausweg, wenn beide am Boden liegen. Auf Ebene 9 erscheinen manche Ereignisse noch in der Lobby. Der Affix `schnell` widerspricht W-10.

## Gedächtnis, Git, Weitergabe
- Gedächtnis vollständig (E-0061), `GEDAECHTNIS OK`. Kaltstart-Test: 20 Fragen, keine falsch, 3 unsicher, Ursachen behoben; zweiter Durchlauf steht aus. Ob Claude Code den Start-Hook wirklich ausführt, ist ungeprüft (`/hooks`).
- Git: lokales Repository, Zweig `main`, Tags `stabil_v1` bis `stabil_v4` (E-0069). Gemeinsames Repository auf GitHub, seit dem 26.12. öffentlich (E-0070); Commit-Texte ohne Sitzungs-Links (W-29). Web-Fassung: Zweig `web`.
- Weitergegeben am 25.12. als ZIP des ganzen Projekts mit `runtime/` (Einzelauftrag, W-35). Im entpackten Paket geprüft (P-15).
- Die alte Sammeldatei PLAN.md liegt nur auf dem Entwicklungsrechner unter `archiv/` (privat, reist nicht mit).

## Web-Fassung (Zweig `web`, E-0071)
- Läuft im Browser mit vollem Bild und Ton; Start: `Web-Version starten.bat`, Aufbau: `web/README.md`.
- Geprüft im unsichtbaren Chromium: Menü, Klassenwahl, Kampf, Pause, Spielstand über Neuladen, fünf Ebenen. Nicht geprüft: von Menschen gespielt, Klang gehört, echter Controller, echtes Handy, Firefox, ganzer Durchlauf.
- Online: https://acktium.github.io/neon-frost/ (jeder Push auf `web` veröffentlicht). Am Handy mit Touch-Steuerung, vorerst Einzelspieler (Chat 26.12.).

## Nächste Schritte
1. Die Brüder spielen Runde 3; danach Protokoll auswerten (P-13) und Balance nachstellen (W-20), zuerst Heilung und Chips.
2. Zweiter Rechner: ZIP entpacken und spielen. Zum Weiterbauen den Ordner mit Claude Code öffnen, ihm vertrauen, Hook prüfen, Kaltstart-Test wiederholen (KALTSTART.md).
3. Die bekannten Schwächen oben, je nach Urteil der Brüder. Danach: mehr Cyber-Mods (W-45), mehr Zerstörbares (W-42).

## Offene Fragen an die Brüder
- AGENTS.md und WUENSCHE.md einmal gegenlesen: stimmt das so?
- Sollen Agenten nach jedem fertigen Schritt von selbst lokal committen? Bis zur Antwort nur auf Bitte (W-29).
- Soll die Schneesturm-Böe wieder die Sicht nehmen (W-14)? Soll der Affix `schnell` bleiben (W-10)?
- Gilt W-25 (kein Fenster, ein Prozess) auch auf dem zweiten Rechner?
