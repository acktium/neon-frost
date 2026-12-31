# STAND des Unity-Remakes

Stand: 2026-12-31, nachts, Runde 2 des Ausbaus (Stand 20). Höchstens 60 Zeilen, wird überschrieben. Einzelheiten je System: `docs/systeme.md`.

**Kurz: Das Spiel ist gebaut, geprüft und in Standbildern angesehen. Gespielt, gehört oder im echten Fenster gesehen hat es niemand.**

## Gebaut
- Kern: 22 Systeme, 10 Ebenen auf 54 Karten vom Start bis zum Sieg, zwei Bosse, Klassen, Implantate, Items, Aufträge, Läden, Alarm, Fahndung, Wetter, Vorfälle (Klon-Ausbruch, Gang-Reviere, Bandenkrieg, Streifenwagen, Weihnachtsmann, Sternsinger, Brand, Sanitäter), Weihnachtssegen, Glücksautomat, Rast, Klon-Chips, Rückfall, Speichern.
- End Tower auf Ebene 10: fünf Etagen (`stages` in `Content/floors/10.json`), jede ein Speicherpunkt, Aufzugfahrten mit Gespräch, Aussicht vom Balkon, Boss und gemeinsame Abstimmung auf der Spitze, sechs Ausgänge (E-0076, E-0078).
- Presentation: Bildplan, Splitscreen, Kamera, HUD, Menüs, Optionen, Statistik, Ton- und Musikwahl, Vibration, Protokoll einer Partie.
- Host für Unity samt `BAUEN.bat`, `SPIELEN.bat`, `AUSPROBIEREN.bat`.
- Werkzeuge: `PRUEFEN.bat`, Bot, Messungen, Vorschaubilder, Vorlagen (auch Karten), 19 Rezepte.

- Neu in Runde 1: eigene Schrift und gerahmte Menüs, Stadt im Hauptmenü und am Lagerfeuer, Dächer, Licht der Vorlage, vier Hacks, Verstecke, Lichtschalter, lebende Welt (Clubs, Markt, Taxis, Funde), Frage am Lagerfeuer mit Stadtgedächtnis, fünf Funktionen am Terminal, Hilfestufe, Heiligabend-Modus, Goldspur, Grafikstufe und Bildrate. Was fehlt, steht in `ABWEICHUNGEN.md` unter "Fehlt noch".
- Neu in Runde 2: Reise durchs Jahr (Jahreszeit je Ebene mit eigenem Wetter, Boden, Bäumen und Dächern; Option "Jahreszeiten"), hellere Dächer mit Terrassen, Solarfeldern und Schornsteinen.
- Neu in Runde 2, Angriff nur mit Grund (W-51): Gangs und Konzern brauchen auf jeder Ebene einen Anlass, Meldungen nennen ihn; Vorwarnung im Sperrbereich; Auftritte von Bossen, Cyberpsychos und Elite-SWAT; Aktionstaste mit Auftrag zuerst; weniger Zahlen und Zeichen; Dächer verraten keine Gegner.
- Neu in Runde 2, Töne: fünf Schrittklänge nach Boden, Dach, Jahreszeit und Regen (`steps` in `tuning/audio.json`), weichere Menütöne, leiser Sprechblasenton; erzeugt mit `export/klaenge.py`. Gemessen, von niemandem gehört.

## Geprüft, und wie
- `PRUEFEN` am 31.12.2026 nachts mit Namensliste: `ALLES GUT`. Darin 2.487 Tests, 49 Tests der Host-Klassen, 54 Karten ohne Fehler, 159 Klangdateien gemessen, letzter Unity-Bau aktuell.
- `BAUEN.bat` mit Unity 6000.7.1f1: `BAU BESTANDEN` samt Selbsttest.
- Bot: `campaign` mit zwei Startzahlen bis zum Sieg ohne Rückfall; einzeln (`bot`, drei Startzahlen) 41 von 42 Ebenen und Etagen, der Fehlschlag am Endboss. Für die Balance zählt das nicht (W-20): Er weicht Ansagen nicht aus.
- Unabhängige Gegenprüfung der vier Pakete; ihre Funde sind behoben.

## In Unity gesehen
- 34 Szenen aus dem Bildtest (ohne Fenster) erzeugt und angesehen (einige aus dem Bau kurz davor): Menüs, Kampf, geteiltes Bild, Bosse, Auftritt, Revier, Jahreszeiten mit Regen, Gewitter und Nebel, vier Turm-Etagen. Bewegung zeigen sie nicht. In `fahrzeug` kommt seit der Änderung an `e05_v01` keine Streife mehr ins Bild: Szene anpassen. Enden, Abstimmung und Aufzugfahrt sind nur in der Vorschau gesehen, nicht in Unity.

## NICHT geprüft
- Spielgefühl, Schwierigkeit, Lesbarkeit in Bewegung; Ton und Musik; echte Gamepads; das Bild im echten Fenster; der Play-Knopf im Editor.
- Bildrate ohne Fenster, 1920 x 1080, Intel Arc A350M: im Mittel 19 ms (eine Ansicht), 25 ms (geteilt), schlechtestes 1 % 34 und 46 ms, Ursache offen. Ziel auf diesem Laptop: 33 ms (W-52). Der Turm ist nicht gemessen. Einzelheiten: `docs/unity-host.md`.

## Bekannte Mängel
- Volle Gang-Ecken: Höchstens sechs kämpfen zugleich, bis zu vier warten mit Abstand (`FrontLine`). In `calm` mit acht Startzahlen waren es einmal kurz sieben (`e07_v01`). Ob die Wartenden im Bild klug wirken, hat niemand gesehen.
- Krampus (Ebene 6) hält mit seinen Ringen im Mittel einer Sekunde bis zu 18 Kugeln in der Luft; N.I.K.O.L.A.U.S. höchstens 15.
- Beute in einer Türschwelle kann verdeckt sein.
- Enge Lücken: Große Gegner kommen nicht überall durch, wo die Brüder durchpassen.
- Lärm: Der Tannenfäller ruft Verstärkung, der Polarstern nie. Ob das so bleiben soll, zeigt das Spielen.
- Textregeln sind umgehbar: A5 sieht `MaxHealth` und `Knockback` nicht, A8 lässt `catch { return; }` zu, A7 erkennt Verhaltenszahlen nur am Namen.
- Der Rechenweg eines Wertes (`StatSheet.Explain`, nur für Tests und Werkzeuge) enthält deutsche Wörter im Code; die Prüfung nennt sie als Warnung.
- Konstruktoren über 60 Zeilen: `CombatTuning`, `FeedbackTuning`, `PlayerTuning`, `EnemyTuning`, `WantedTuning`.
- `BAUEN.bat` kann beim Einrichten hängen: Steht in `Builds/unity.log` "EINRICHTEN OK" und der Prozess rechnet nicht mehr, Unity beenden und neu bauen.
- Die Python-Exporter in `export/` kennen die hier ergänzten Felder nicht: nicht mehr über `Content/` laufen lassen.

## Nächste Schritte
1. Die Brüder spielen eine Partie mit `SPIELEN.bat`. Danach Balance anhand des Protokolls (Ort: `ANLEITUNG.md`).
2. Bildrate im echten Fenster messen, `-vsync` vergleichen.

## Fragen an die Brüder
- **Tasten:** Nachladen auf T und Steuerkreuz unten? Darf ein Schuss das Nachladen abbrechen? Soll die Maus das Bild zum Umsehen verschieben?
- **Fahndung:** Soll "Ebene neu starten" die Sterne behalten wie in der Vorlage?
- **Bild:** Wer sitzt links, der weiter links läuft (jetzt) oder immer derselbe? Dunkelheit ohne Strom, Wetterleuchten, Schneesturm-Böe, Nebel: stärker oder schwächer? Ist die Zahl der Meldungen angenehm?
- **Kampf:** Reichen Heilung und Munition? Bosse antworten auf Rollen: fair? Sind bis zu zwölf Kämpfer im Bandenkrieg und bis zu fünf Klone noch ruhig genug? Sollen Klinge und Wichtel-Bot sofort angreifen wie in der Vorlage?
- **Laden:** Waffenverkauf behalten?
