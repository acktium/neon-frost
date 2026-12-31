# STAND

Stand: 2026-12-31, mittags (Projektleitung, Unity-Remake abgeschlossen). Zeigt der Ordner etwas anderes, gilt der Ordner.

## Zwei Fassungen
- **Python-Fassung (gespielt wird diese):** Zweig `main` = Runde 3, Tag `stabil_v4`. Start: `NEON FROST starten.bat`. Unverändert seit dem 26.12.
- **Unity-Remake:** Ordner `unity/`, Zweig `unity-remake`. Einstieg: `unity/AGENTS.md`, Bauplan `unity/docs/ARCHITEKTUR.md`, Plan `plaene/unity-remake.md`, Gründe E-0071 bis E-0073, Stand im Einzelnen `unity/STAND.md`.

## Python-Fassung
- Geprüft ohne Fenster (25.12.): Volltest `SIM OK`, Menüs `ALL OK`, Bot 30/30 Ebenen, Standbilder.
- NICHT geprüft: Runde 3 hat noch niemand gespielt; kein Ton, kein Gamepad; Balance nur per Bot.
- Bekannte Schwächen: Heilung und Klon-Chips auf den Ebenen 5 und 10 eventuell zu hart; freier Ausweg über Pause > Hauptmenü; Affix `schnell` widerspricht W-10.
- Die Weiterentwicklung eines Bruders ("Polishing 15", 65.600 Zeilen) kam am 30.12. als ZIP. Sie läuft (`SIM OK`, `ALL OK`), liegt aber nicht im Repository (enthält Klarnamen). Sie ist die Vorlage des Remakes.

## Unity-Remake
- **Fertig gebaut auf dem Stand von "Polishing 15" (31.12.):** Kern, Oberfläche, Unity-Teil, Werkzeuge, 19 Rezepte. Spielen: erst `unity/BAUEN.bat`, dann `unity/SPIELEN.bat`.
- **Geprüft:** `PRUEFEN` endet mit "ALLES GUT" (1.884 Tests, 46 Host-Tests, 50 Karten, Klarnamen ohne Fund, Unity-Bau aktuell), von der Leitung nachgefahren. Bot: sechs ganze Läufe bis zum Sieg; einzelne Ebenen mit Startausrüstung 56 von 60, Verluste nur am Boss der Ebene 10.
- **Abgleich mit der Vorlage:** 182 Abweichungen gefunden, bearbeitet und von vier Prüfern gegengelesen; was bewusst anders ist, steht in `unity/ABWEICHUNGEN.md`.
- **In Unity gesehen:** 23 Standbilder ohne Fenster (`-bildtest`).
- **NICHT geprüft:** Niemand hat es gespielt, gehört oder im echten Fenster gesehen; kein Gamepad. Bildrate ohne Fenster im geteilten Bild 15 ms im Mittel (Ziel 16,7), einzelne Ausreißer darüber, Ursache offen.
- **Mängel im Einzelnen:** `unity/STAND.md` (z. B. Ebenen-Schild verdeckt den Boss auf Ebene 10, E tauscht die Waffe vor einem Terminal).
- Zweig `unity-remake`; Hochladen zu GitHub am 31.12. freigegeben, `main` bleibt die Python-Fassung.

## Nächste Schritte
1. Die Brüder spielen den Unity-Build; danach Balance nach dem Protokoll (W-20) und Bildrate im echten Fenster messen.
2. Polishing 16 bis 20 und der End Tower entstehen beim anderen Bruder noch in Python. Empfehlung: Delta-Liste jetzt, Umsetzung in Unity erst nach dessen PC-Abnahme. Von den Brüdern noch nicht bestätigt.

## Offene Fragen an die Brüder
- Gilt für das Remake: Unity statt Python (W-03, E-0005) und Bilddateien statt erzeugter Grafik (E-0006)? Angenommen: ja (E-0071).
- Soll das Remake später auf `main` zusammengeführt werden oder ein eigener Zweig bleiben?
- Die Zweige `kombiniert` und `unity-port` auf GitHub enthalten echte Vornamen als Heldennamen; das Repository ist öffentlich. Bereinigen?
- Eigene Musikstücke für Weihnachtsbaum, Game Over und Lagerfeuer, oder die bisherigen behalten?
- Schneesturm-Böe: Sicht nehmen wie in der Vorlage (W-14)? Teilung oben/unten als Option?
- Remake: Darf ein Schuss das Nachladen abbrechen (Vorlage: nein)? Sollen Klinge und Wichtel-Bot sofort angreifen (Vorlage: ja, Remake: ruhiger)? Waffenverkauf im Laden behalten?
- Unity ist zweimal installiert (unter Programme und im Hub-Ordner): Welche Installation soll bleiben?
- Alte Fragen bleiben: von selbst lokal committen? Gilt W-25 auch auf dem zweiten Rechner?
