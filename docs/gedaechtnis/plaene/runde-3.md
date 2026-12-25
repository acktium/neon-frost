# Plan: Runde 3 (aus dem Feedback nach Partie 2)

Angelegt am 2026-12-25 aus PLAN.md, Abschnitte „FEEDBACK RUNDE 2“ und „Runde 3 läuft“.

**Status 2026-12-25, 19:50 Uhr (Projektleitung): gebaut, zusammengeführt, geprüft, korrigiert und als Tag `stabil_v4` gesichert.** Ein Haken heißt: gebaut und ohne Fenster geprüft. Gespielt hat Runde 3 noch niemand. Der Fixer, der am 25.12. um 12:25 mitten in der Arbeit angehalten wurde, hatte alle neun Korrekturen schon eingetragen; ein zweiter Durchgang am Abend hat jede nachgelesen und getestet (68 Prüfungen, Volltest `SIM OK`). Maßgeblich für den heutigen Zustand ist STAND.md.

## Ziel

Die zehn Punkte aus dem Feedback nach Partie 2 (24.12., 23:23) umsetzen, ohne zu verschlechtern, was gelobt wurde (W-36), und ohne das Spiel hektischer zu machen (W-10). Danach das Spiel als Datei für einen zweiten PC weitergeben (W-35).

## Ausgangslage: Feedback nach Partie 2 (verdichtet, in der Reihenfolge der Betonung)

1. Sehr wichtig: einstellbar, wer links und wer rechts sitzt, samt Lebensanzeige.
2. Mehr Optionen für die dynamische Sicht: Tempo des Übergangs; beim Teilen sofort klar, welche Hälfte wem gehört; im Split weiter herauszoomen; das Spiel dabei nicht anhalten. Eine Teilung oben/unten wurde erwogen, ein Bruder war skeptisch.
3. Laternen blockieren zu viel, im Turm stehen Säulen im Weg; das Fadenkreuz ist zu dünn.
4. Deutlich mehr Balance: Polarstern und Kettensäge zu stark, dauernd volle Leben, der Rentier-Verbündete erledigt alles, N.I.K.O.L.A.U.S. zu leicht.
5. Höchstens 2 Klon-Chips; liegen beide am Boden, lieber eine Ebene zurück als ganz von vorn.
6. Speicherstände und Statistiken, damit Durchspielen etwas bringt.
7. Jede Ebene mit eigener Form und Größe; eine Ebene als Eingang in den Turm; auch gangartige Ebenen; mehr Gebäudearten.
8. Polizeikolonnen, große Gangs, Bandenkriege; die Polizei kam nicht verlässlich; Geld braucht Ziele (3328 Credits blieben übrig).
9. Kleines: Nahkampf ging einmal nicht; anfangs kaum Munition und Waffen; die Kurier-Fähigkeit wurde spät verstanden.
10. Auftrag: das Spiel als Datei schicken, die auf einem anderen PC läuft.

## Bereich A: Sitzplatz, Splitscreen, Fadenkreuz (Punkte 1, 2, 3)

- [x] Option Sitzplatz: HUD-Feld auf der eigenen Seite, in „Immer geteilt“ auch die Bildhälfte (E-0048)
- [x] Beim Teilen zeigt jede Hälfte ihren Besitzer (Farbrand, Namensschild, Farbstreifen), ohne das Spiel anzuhalten
- [x] Optionen für Übergangstempo und Zoom im Split
- [x] Dickeres Fadenkreuz mit Größenwahl
- [x] HUD-Felder blenden ab, wenn ein Bruder, der Aufzug oder ein Ziel darunter liegt
- [ ] Teilung oben/unten, nur falls sauber machbar (nicht begonnen; braucht Ansichten mit y-Versatz und Licht je Hälfte)

## Bereich B: Balance und Klon-Chips (Punkte 4, 5, 9)

- [x] Messung vorher und nachher mit `tools_calm.py` (feste Ausrüstung, Zeit bis zum Kill)
- [x] Polarstern und Kettensäge entschärft, ohne sie zu verderben (W-12, E-0056)
- [x] Heilung knapp: Schild, Regeneration, Heil-Beute
- [x] Verbündete helfen, tragen aber nicht
- [x] Bosse wieder Höhepunkt ohne Hektik: nicht durchdashbar, nicht dauerhaft betäubbar, neue lesbare Angriffe
- [x] Höchstens 2 Klon-Chips; ohne Chip eine Ebene zurück (E-0055)
- [x] Nahkampf-Meldung geklärt; mehr Munition und eine Waffe auf den Ebenen 1 bis 3; Fähigkeiten verständlich erklärt

## Bereich C: Spielstand und Statistik (Punkt 6)

- [x] Automatischer Spielstand am Lagerfeuer; „Fortsetzen“ im Titel mit Gerätewahl (E-0057)
- [x] Profil mit Statistik-Seite; Zusammenfassung bei Sieg und Game Over
- [x] Freischaltungen, die die Balance nicht verschieben
- [x] `tools_ui_test.py` deckt die neuen Menüeinträge ab (Fortsetzen, Statistik, Zusammenfassungen; das Optionen-Untermenü nicht)

## Bereich D: Level-Formen (Punkte 7, 3)

- [x] Laternen, Sternsäulen und Hydranten blockieren nicht mehr
- [x] Sicherheitsnetz: Rückfall auf die klassische Karte; Validator über 40 Startwerte je Ebene ohne ungültiges Level (E-0052)
- [x] Eigenes Layout je Ebene
- [x] Ebene 9 beginnt draußen vor dem Turm; Ebene 10 mit großer, freier Boss-Halle
- [x] Erreichbare Schlüsselkarte auf jeder Ebene (E-0030)
- [ ] Mehr Gebäudearten und Themen-Details je Ebene (nicht gebaut)

## Bereich E: Polizei, Gangs, Geld (Punkt 8)

- [x] Polizei kommt verlässlich und sichtbar, zieht mit Meldung ab; Kolonne nach Sternen; jeder Stern nennt seinen Grund
- [x] Benannte Gangs mit Revier, Warnung und Boss
- [x] Bandenkrieg als ein großes, angekündigtes Ereignis je Ebene
- [x] Geldziele, die locken (W-44)
- [x] Ruhe-Regeln eingehalten und gemessen (E-0043)

## Abschluss

- [x] Integrator allein im Code: Volltest, Bot auf allen Ebenen, Menüs, Spielstand, Standbilder, Bildzeit und Tempo gegen `stabil_v3/`
- [x] Review mit Gegenprüfung; bestätigte Befunde vom Fixer eingebaut
- [x] Danach erneut Volltest; Standbilder selbst angesehen
- [x] Geprüften Stand gesichert (E-0023 oder Git, E-0062)
- [x] Portables Paket neu gebaut und im Paket geprüft, mit LIESMICH (E-0047, Punkt 10)
- [x] Kurzbericht an die Brüder: was drin ist, was nicht, neue Tasten und Optionen (W-22)
- [ ] Von den Brüdern gespielt; Protokoll ausgewertet und mit ihrem Eindruck abgeglichen (W-20, W-27)

## Nicht Teil dieses Plans

Mehr verschiedene Cyber-Mods (W-45), mehr Zerstörbares mit Werkzeug (W-42), der nie benutzte Controller-Weg über SDL und die offenen Abweichungen zwischen Text und Code. Das sind eigene offene Punkte außerhalb dieser Runde.
