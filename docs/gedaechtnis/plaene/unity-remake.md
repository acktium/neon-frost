# Plan: Unity-Remake

Stand: 2026-12-30. Zustand: `unity/STAND.md`. Begründungen: E-0071, E-0072, E-0073. Bauplan: `unity/docs/ARCHITEKTUR.md`.

## Ziel
NEON FROST entsteht in Unity neu, als sauberer Neubau und nicht als Übersetzung: Die Spielregeln sind geprüftes, engine-freies C#, Inhalte sind Daten, Unity zeichnet nur. Der Aufbau soll so einfach und so streng geprüft sein, dass auch schwächere Agenten und ein Bruder ohne Programmiererfahrung mit seinem KI-Agenten sicher weiterbauen können.

## Anlass
W-48 (Unity-Remake), W-49 (Code, den schwächere Agenten weiterbauen können), W-47 (andere Geräte). Vorlage ist die Python-Fassung "Polishing 15" eines Bruders (rund 65.600 Zeilen; `game.py` 12.530 Zeilen, 422 abgefangene Fehler, 141 nachträglich überschriebene Zahlen). Sie ist spielbar (`SIM OK`, Menüs `ALL OK`), aber nicht mehr wartbar; ihr erster Unity-Versuch (Zweig `unity-port`) wiederholt das Muster.

## Grundsätze
- Neubau in kleinen, einzeln geprüften Schritten. Erst ein schmaler Durchstich durch alle Schichten, dann Breite.
- Was übernommen wird, entscheidet die Triage in `unity/docs/vorlage/` (MUSS / SPÄTER / WEG). Zahlen kommen aus dem ausgeführten Python-Code, nicht aus Kommentaren (L-73).
- Bewusste Abweichungen von der Vorlage stehen in `unity/ABWEICHUNGEN.md`.
- Die Schutzliste W-36 hat je Punkt einen Meilenstein und einen Test (Tabelle unten).
- "Fertig" heißt gespielt. Vorher: gebaut, geprüft, in Unity gesehen (W-18).

## Schritte

### M0 Fundament
- [x] Architektur festgelegt (`unity/docs/ARCHITEKTUR.md`), Spezifikation der Vorlage abgelegt (`unity/docs/vorlage/`) (30.12., ohne Fenster)
- [x] dotnet-Lösung, asmdef, Mathe, JSON-Leser mit deutschen Fehlermeldungen, Prüfbefehl `PRUEFEN.bat` mit Regeln A1 bis A16 (30.12., ohne Fenster)
- [x] Export aus Python: Zahlen und Texte, Bilder (PNG), Klänge (WAV), geprüfte Level-Varianten; Helden heißen Kai und Milo (30.12., ohne Fenster)
- [x] Alle Inhalte als geprüfte JSON-Dateien unter `unity/Content/`, Vertragstests über alle Inhalte (30.12., ohne Fenster)

### M1 Durchstich
- [x] Kern: zwei Brüder, Bewegung, Rolle, Schießen, Nahkampf, Schadensdienst, Schläger und Schütze mit Ansage, Angriffsfreigabe (W-10) (30.12., Tests ohne Fenster)
- [x] Presentation: Bildplan, Kamera, Splitscreen (W-01, W-40), HUD, Eingabe, Ton-Plan, Vorschau-PNG ohne Unity (30.12., Tests ohne Fenster)
- [x] Unity-Host: Projekt, eine Szene, Sprites, Licht, zwei Kameras, Eingabe, Ton; Windows-Build startet (31.12., Selbsttest ohne Fenster)

### M2 Ganze Ebene
- [x] Türen und Schlösser, Aufträge (töten, zerstören, benutzen, befreien), Aufzug, Niedergang, Aufhelfen, Klon-Chips (30.12., Tests ohne Fenster)
- [x] Schleichen, Verdacht, Alarm, Verstärkung; Bot spielt eine Ebene über dieselbe Eingabe wie ein Spieler (30.12., Tests ohne Fenster)

### M3 Lauf
- [x] Zehn Ebenen, fünf Viertel, Ebenenwechsel, Rast mit Lagerfeuer (W-37), Speichern und Fortsetzen (30.12., Tests ohne Fenster)
- [x] Menüs: Titel, Heldenwahl, Pause, Optionen, Ende; Sitzplatz und Split-Optionen (30.12., Tests ohne Fenster)

### M4 Breite
- [x] 22 Waffen, 7 Klassen mit Fähigkeiten, 20 Cyber-Mods, 9 Items, 7 Affixe (30.12., Tests ohne Fenster)
- [x] 31 Gegnerarten, beide Bosse (Ebene 6 und 10), Zerstörbares, Deckung, Automaten (30.12., Tests ohne Fenster)

### M5 Welt und Stimmung
- [x] Läden, Bars und Clubs, Doc, Gangs, Fahndung je Ebene, Vorfälle, Wetter (31.12., Tests und Standbilder)
- [x] Musik je Viertel, Licht und Nachbearbeitung, Trefferwirkung (31.12., Ton ungehört)

### M6 Abnahme
- [ ] Unity-Lizenz eingerichtet, Build auf dem Spielrechner, 60 Bilder je Sekunde im geteilten Bild
- [ ] Beide Brüder spielen; Protokoll auswerten; Balance nach echten Partien (W-20)

## Schutzliste W-36: wo sie landet

| Punkt | Meilenstein | Nachweis |
|---|---|---|
| Nähere Kamera, Zoom | M1 | Kameratest; Standbild |
| Ruhiger Kampf: Ansagen, langsame Gegnerkugeln, wenige Angreifer | M1 | `tuning/calm.json` als einzige Quelle, Ruhe-Test über alle Gegner |
| Splitscreen folgt der Trennrichtung, hält nie an | M1 | Tests des `SplitDirector` |
| Automatisches Nachladen | M1 | Waffentest |
| Kurier-Dash | M4 | Kennwert-Test (Weite, Dauer) |
| Verriegelte Türen, die Werkzeug brauchen | M2 | Türtest, Level-Prüfung |
| Deckung hinter Autos, Wände einreißen, Automaten | M4 | Geschoss- und Explosionstests |
| Zombie-Tanks, Netzläufer mit Fernhack | M4 | Vertragstests der Gegner und Klassen |
| Fahndungssterne nur je Ebene | M5 | Zustand je Ebene neu erzeugt (Test) |
| Bars und Clubs mit Gesprächspartnern | M5 | Interaktionstest |
| Lagerfeuer-Szene, Musik, beide Bosse | M3 bis M5 | Ablauftest; Urteil der Brüder |
| Gebiete spürbar verschieden, Licht, Details | M5 | Standbilder; Urteil der Brüder |

## Nicht Teil dieses Plans
- Die rund 50 Stadt-Netze, das Preisgeflecht aus 55 Faktoren, Jahreszeiten, Kameraneigung, Nachrichten-Laufband und Horizontstadt der Vorlage (Triage "WEG").
- Android- und Web-Fassung (W-47); der Aufbau hält sie offen, gebaut werden sie später.
- Änderungen an der Python-Fassung. Sie bleibt als spielbarer Vergleich unverändert.
- Commit, Push und Zusammenführen mit `main`: nur auf Bitte der Brüder (W-29).
