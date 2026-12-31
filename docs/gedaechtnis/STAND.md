# STAND

Stand: 2026-12-31, abends (Projektleitung, Runde 1 des Remake-Ausbaus). Zeigt der Ordner etwas anderes, gilt der Ordner.

## Zwei Fassungen
- **Python-Fassung (gespielt wird diese):** Zweig `main` = Runde 3, Tag `stabil_v4`. Start: `NEON FROST starten.bat`. Unverändert seit dem 26.12.
- **Unity-Remake:** Ordner `unity/`, Zweig `unity-remake`. Einstieg: `unity/AGENTS.md`, Bauplan `unity/docs/ARCHITEKTUR.md`, Plan `plaene/unity-remake.md`, Gründe E-0071 bis E-0073, Stand im Einzelnen `unity/STAND.md`.

## Python-Fassung
- Geprüft ohne Fenster (25.12.): Volltest `SIM OK`, Menüs `ALL OK`, Bot 30/30 Ebenen, Standbilder.
- NICHT geprüft: Runde 3 hat noch niemand gespielt; kein Ton, kein Gamepad; Balance nur per Bot.
- Bekannte Schwächen: Heilung und Klon-Chips auf den Ebenen 5 und 10 eventuell zu hart; freier Ausweg über Pause > Hauptmenü; Affix `schnell` widerspricht W-10.
- Die Weiterentwicklung eines Bruders ("Polishing 15", 65.600 Zeilen) kam am 30.12. als ZIP. Sie läuft (`SIM OK`, `ALL OK`), liegt aber nicht im Repository (enthält Klarnamen). Sie ist die Vorlage des Remakes.

## Unity-Remake
- **Runde 1 fertig (31.12. abends):** Der erste Stand sah schwächer aus als die Vorlage ("Polishing 15"), obwohl alle Tests grün waren. Nachgeholt: Stadt in Menü und Lagerfeuer, Schrift, HUD, Dächer (E-0074), Licht, Wetter, vier Hacks, Verstecke, lebende Welt, Lagerfeuerfragen (E-0075), Terminal, Hilfestufen, Grafikstufe und Bildrate (W-52). Spielen: `unity/BAUEN.bat`, dann `unity/SPIELEN.bat`.
- **Geprüft:** 1.431 Kern- und 530 Oberflächentests, Regeln samt Klarnamen, Unity-Bau mit Selbsttest, 23 Standbilder einzeln angesehen. Ergebnis der ganzen Prüfung: `unity/STAND.md`.
- **NICHT geprüft:** Niemand hat es gespielt, gehört oder im echten Fenster gesehen; kein Gamepad.
- **Bildrate** auf dem Laptop rund 20 bis 29 ms ohne Fenster; Ziel 30 Bilder je Sekunde, einzelne Ausreißer, Ursache offen (`unity/docs/unity-host.md`).
- Was gegenüber der Vorlage fehlt: `unity/ABWEICHUNGEN.md`, "Fehlt noch". Mängel: `unity/STAND.md`.
- Zweig `unity-remake`; Hochladen dorthin ist freigegeben, `main` bleibt die Python-Fassung.

## Nächste Schritte
1. Die Brüder spielen den Unity-Build; danach Balance nach dem Protokoll (W-20).
2. Runde 2 = Stand 20 (W-51): `plaene/stand-20.md`. End Tower und Karten sind in Kopien begonnen.
3. Die 13 neuen Musikstücke der Python-Fassung kommen erst ins Projekt, wenn die Brüder die Rechte geklärt haben; bis dahin nicht kopieren.

## Offene Fragen an die Brüder
- Gilt für das Remake: Unity statt Python (W-03, E-0005) und Bilddateien statt erzeugter Grafik (E-0006)? Angenommen: ja (E-0071).
- Soll das Remake später auf `main` zusammengeführt werden oder ein eigener Zweig bleiben?
- Die Zweige `kombiniert` und `unity-port` auf GitHub enthalten echte Vornamen als Heldennamen; das Repository ist öffentlich. Bereinigen?
- Eigene Musikstücke für Weihnachtsbaum, Game Over und Lagerfeuer, oder die bisherigen behalten?
- Schneesturm-Böe: Sicht nehmen wie in der Vorlage (W-14)? Teilung oben/unten als Option?
- Remake: Darf ein Schuss das Nachladen abbrechen (Vorlage: nein)? Sollen Klinge und Wichtel-Bot sofort angreifen (Vorlage: ja, Remake: ruhiger)? Waffenverkauf im Laden behalten?
- Unity ist zweimal installiert (unter Programme und im Hub-Ordner): Welche Installation soll bleiben?
- Alte Fragen bleiben: von selbst lokal committen? Gilt W-25 auch auf dem zweiten Rechner?
