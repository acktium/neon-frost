# Vorgeschichte: 24. und 25. Dezember 2026

Einmalig aus den Chats dieser beiden Tage verdichtet, bevor es das Projektgedächtnis gab. Geschrieben am 2026-12-25. Diese Datei wird nicht mehr umgeschrieben, höchstens ergänzt; Laufendes steht im Monatsjournal daneben.

Lesehinweise: Uhrzeiten sind Ortszeit. Zahlen aus Partien stammen aus den Protokollen in `logs/`, Zahlen aus Tests vom Entwicklungsrechner (Laptop mit integrierter Grafik, 15,6 GB Arbeitsspeicher). Bot-Zahlen sind verrauscht und taugen nur als Vergleich. Was hier „geprüft“ heißt, wurde ohne Fenster oder am Standbild geprüft, nie von einem Agenten gespielt. Kennungen: W-xx steht in WUENSCHE.md, E-xxxx in `docs/gedaechtnis/entscheidungen/`.

## 1. Auftrag (24.12., 17:49 bis 18:04)

Um 17:52 gaben die Brüder den Auftrag: ein möglichst fertiges, fehlerfreies 2D-Koop-Spiel für zwei an einem PC (Tastatur mit Maus und ein Controller), nach den Vorbildern Streets of Rogue und Broforce, mit Tiefe, Easter Eggs und 2 bis 4 Stunden Spielzeit. Um 17:55 beantworteten sie vier Rückfragen: Ansicht von oben, dynamischer Splitscreen, Cyberpunk im Winter, herausfordernd aber nicht unfair. Um 17:57 ersetzten sie den Browser-Plan der Projektleitung durch ein natives Python-Spiel (E-0005). Bis etwa 18:40 kamen weitere Wünsche dazu: eine Stunde Entwicklung statt anderthalb und danach nur ein kurzer Überblick, zwei Brüder als Helden, Wetter, Waffensystem, Gegner mit Mods und Cyberpsychos, Soundtrack aus selbst erzeugten Stücken.

## 2. Grundversion (18:04 bis 18:45)

Die Projektleitung schrieb den gemeinsamen Vertrag und die Spiellogik selbst; parallel bauten sechs Subagenten je ein Modul (Shader, Welt-Grafik, Figuren, Klang, Levelgenerator, Oberfläche; E-0006, E-0007). Um 18:24 lief das Spiel erstmals im Fenster, mit nur 24 Bildern je Sekunde. Eine Minute später war VSync als Ursache gefunden: 33 bis 42 ms je Bild mit VSync, rund 11 ms ohne. Der Levelgenerator bestand 900 Ebenen ohne Fehler. Eine unabhängige Code-Durchsicht fand um 18:36 sechs echte Fehler; alle wurden behoben. Um 18:42 entstand auf Wunsch der Brüder die Sammeldatei PLAN.md, um 18:43 kam der erste Überblick: spielbar nach etwa 50 Minuten. Den vollen Dauertest auf dem Endstand brach das System wegen Speichermangel ab (1,3 von 15,6 GB frei); ersatzweise lief ein kürzerer Lauf über alle zehn Ebenen fehlerfrei. Um 18:43 wurde der Chat-Kontext der Leitung zum ersten Mal komprimiert.

## 3. Soundtrack, Hintergrundprüfung, Trailer, Qualitätsrunde (19:01 bis 19:40)

Um 19:01 lieferten die Brüder sieben selbst erzeugte Musikstücke; vier Minuten später waren sie eingebunden und in der Lautstärke angeglichen (E-0015). Ab 19:05 lief im Hintergrund ein Lauf mit acht Agenten: Umgebungsgeräusche je Gebiet, ein Durchspiel-Bot (`tools_bot.py`) und drei Code-Prüfungen mit Gegenprüfung. Bestätigt wurden 18 Beschreibungstexte, die mehr versprachen, als der Code hielt, und 8 Fehler in Darstellung und Ablauf; 10 Meldungen zu Missionen und KI blieben ohne ausgewertete Gegenprüfung. Der Bot schaffte zu zweit 40 von 40 Ebenen und verlor solo an beiden Bossen (4 von 4 Läufen).

Um 19:09 bestellten die Brüder einen Trailer. Der dafür gestartete mehrstufige Lauf war mit 40 bis 50 Minuten angesagt. Um 19:16 baten die Brüder um mehr Tempo, um 19:24 brachen sie den langen Lauf ab. Ein Schnellschnitt aus echtem Bot-Gameplay (`tools_quickcut.py`) war um 19:28 fertig (54,0 s Film, rund 12 Minuten Bauzeit) und wurde um 19:35 abgenommen. Daraus stammt W-23. In den Minuten danach baute die Leitung nur die acht sichersten geprüften Korrekturen ein, darunter Boss-Kontaktschaden mit Zeitsperre, kein Dauerfeuer bei Controllern ohne analoge Schultertasten und Regeneration ab Ebene 2. An der Balance änderte sie bewusst nichts (W-20).

## 4. Telemetrie und Partie 1 (19:44 bis 21:00)

Auf die Frage, ob der Agent beim Spielen zusehen könne, entstand in etwa fünf Minuten `telemetry.py` (E-0021). Partie 1 begann um 19:49 mit den Klassen Schatten und Netzläufer und endete nach 64 Minuten mit einem Sieg; die reine Ebenenzeit betrug 54 Minuten. Aus dem Protokoll: 60,1 Bilder je Sekunde im Schnitt, 17-mal zu Boden, 3 Klon-Chips verbraucht (2 bei K.R.A.M.P.U.S., 1 bei N.I.K.O.L.A.U.S.), am Ende 33 Mods bei beiden zusammen (15 davon aus Funden), 3516 Credits übrig, die Klassen-Fähigkeit kein einziges Mal benutzt, 70 Ruckler über 120 ms.

Die Zwischenbilanz um 20:17 fand die Ursache der Standbilder: ein Musikwechsel während einer Ausblendung (E-0064). Behoben wurden auch doppelte Mods aus Funden; neu kam ein Hinweis auf die Klassen-Fähigkeit. Ein Beobachter-Skript von außen wurde zweimal vom System beendet und nicht wieder gestartet.

Um 21:00 gaben die Brüder ihr Feedback, Gesamturteil 7 von 10. Gelobt: Lagerfeuer-Szene, Musik, beide Bosse, Wände einreißen, Automaten. Gewünscht: weicherer Splitscreen, nähere Kamera mit eigenem Zoom, ein HUD, das nichts verdeckt, mehr Trefferwirkung, schwerer ohne Hektik und ohne die Waffen zu verderben (der Flammenwerfer löste fast alles), mehr Taktik und Türen, die nicht einfach aufgehen, automatisches Nachladen, bessere Fähigkeiten, eine lebendige Welt mit Polizei und nützlichen Orten, ein eigener Look je Gebiet, das Finale in einem Turm.

## 5. Runde 2 (21:00 bis 21:55)

Um 21:04 wurde der Stand als `stabil_v1/` gesichert (E-0023); gegen 21:08 wurde der Kontext zum zweiten Mal komprimiert. Die Leitung bereitete Erweiterungspunkte (E-0024), einen gemeinsamen Renderpfad und das Standbild-Werkzeug `tools_look.py` vor und startete gegen 21:10 vier parallele Bau-Agenten (Kamera, Kampf, Welt, Gebiete), danach einen Integrator (E-0026). Ergebnis: Zoom (E-0027), weicher Splitscreen (E-0028), Kartensymbole, Trefferwirkung, Magazin mit automatischem Nachladen, entschärfter Flammenwerfer, seltene Mods, verriegelte Türen (E-0030), Beschuss unter Brüdern mit 25 % Schaden, Live-Ereignisse mit Fahndung, belebte Bars, Zombies aus Labor-Tanks, fünf Gebiets-Looks, der Turm als Innenraum. Der Integrator meldete gegen 21:55: Volltest (`tools_sim.py`) fehlerfrei in 9,6 Minuten, Bot zu zweit 20 von 20 Ebenen, Bildzeit 9,3 ms, geteilt 10,4 ms.

## 6. Ruhe-Durchgang (Wunsch 21:17, Arbeit 21:47 bis 22:17)

Um 21:17 wünschte ein Bruder, das ganze Spiel solle weniger hektisch sein, nicht nur die frühen Ebenen (W-10). Die laufenden Agenten waren nicht mehr erreichbar. Deshalb folgte von 21:47 bis 22:05 ein eigener Durchgang über Kampf und Welt (E-0040, E-0042, E-0043). Gemessen: mittleres Tempo der Gegnerkugeln 470 → 285 px/s; Kugeln im Bild auf Ebene 10 im Mittel 14,6 → 6,2 (Höchstwert 55 → 28); Vorfälle in 20 Sim-Minuten 18 → 9, davon während eines Kampfes gestartet 16 → 0. Nach eigenem Blick auf Standbilder korrigierte die Leitung überstrahlten Schnee unter Lampen und einen abgeschnittenen Missionshinweis. Um 22:17 war der Abschlusstest bestanden, der Stand als `stabil_v2/` gesichert und das Startsignal gegeben. Die Brüder hatten zweimal nach der Dauer gefragt: Runde 2 samt Ruhe-Durchgang brauchte rund 70 Minuten statt der angesagten 40 bis 50.

## 7. Partie 2, Lese-Prüfung, Korrekturen (22:20 bis 23:40)

Partie 2 begann um 22:20 mit Kurier und Netzläufer und endete gegen 23:20 mit einem Sieg; die reine Ebenenzeit betrug 43 Minuten. Aus dem Protokoll: 59,9 Bilder je Sekunde, keine echten Ruckler, 11-mal zu Boden, 2 Chips verbraucht, Fähigkeit 34-mal benutzt, Splitscreen in 56 % der Zeit, 29 Mods (11 aus Funden; das Ziel von 4 bis 6 wurde verfehlt), 3328 Credits übrig. Die Ebenen 7 und 8 waren in 155 und 139 s ohne Zu-Boden-Gehen durch. Die Fahndung war in 73 % der Zeit aktiv, weil jeder getötete Streifenpolizist sie verlängerte.

Während der Partie lief nur eine Lese-Prüfung mit vier Prüfern und vier Gegenprüfern: 13 bestätigte Fehler, kein Absturz darunter. Typisch waren Zustand, der beim Ebenenwechsel nicht zurückgesetzt wird, falsche Fraktionen neuer Figuren und fehlende Grenzen gegen Bosse. Die Korrekturen warteten im Nebenordner `_next/`; zwölf wurden um 23:25 übernommen. Dazu kamen drei Änderungen aus dem Protokoll: Fahndung repariert, Implantate seltener, spätes Spiel härter. Bis 23:40 lief der Volltest fehlerfrei; dieser Stand ist `stabil_v3/`.

## 8. Feedback 2 und Runde 3 (24.12. 23:23 bis 25.12. 12:25)

Um 23:23 kam das zweite Feedback. Gelobt: nähere Kamera, langsameres und lesbareres Spiel, Design und Licht, spürbar unterschiedliche Gebiete, Deckung hinter Autos, die Türen, das Nachladen, der Splitscreen nach Trennrichtung, Fahndungssterne nur je Ebene, Zombie-Tanks, belebte Bars. Dazu zehn Wünsche, zuvorderst der einstellbare Sitzplatz, dann mehr Balance, höchstens zwei Klon-Chips, Speicherstand und Statistik, eine eigene Form je Ebene, mehr Polizei und Gangs und der Auftrag, das Spiel als Datei für einen anderen PC zu schicken. Die Liste steht in `docs/gedaechtnis/plaene/runde-3.md`.

Gegen 23:40 startete Runde 3 mit fünf Bereichen, angesagt mit 60 bis 90 Minuten. Kurz vor Mitternacht ging der Laptop in den Ruhezustand; bis 11:10 Uhr am 25.12. stand alles still. Um 11:11 fragten die Brüder nach dem Stand. Der Integrator meldete gegen Mittag: Volltest fehlerfrei, Bot zu zweit 30 von 30 Ebenen, Bildzeit 5,5 bis 9,4 ms und damit nicht schlechter als `stabil_v3/`, Tempo der Gegnerkugeln unverändert. Gestiegen ist die Zahl der Gegner, die gleichzeitig kämpfen (Ebene 5 im Mittel 3,3 statt 2,1); das berührt W-10 und gehört an der nächsten Partie geprüft.

Um 12:25 hielten die Brüder die Arbeit an. Bau, Integrator, drei Prüfer und drei Gegenprüfer waren fertig; der Fixer wurde mitten in der Arbeit gestoppt. Der Hauptordner konnte damit halb eingearbeitete Korrekturen enthalten und war zu diesem Zeitpunkt nicht abschließend geprüft. Geprüft spielbar blieb `stabil_v3/`. Runde 3 hatte bis dahin kein Mensch gespielt.

## 9. Projektgedächtnis (25.12., ab 11:16)

Um 11:16 beschrieben die Brüder das Ziel: ein System im Projekt, mit dem neue Chats, andere Agenten und der zweite Bruder auf seinem Rechner sofort arbeiten können; verdichtet in Markdown, alles im Projektordner, keine Cloud, dazu Git (W-30 bis W-34). Es folgten eine Online-Recherche zum Stand der Technik, ein Entwurf und die Freigabe einer festen Teileliste (E-0061, E-0065 bis E-0068). Die Chats beider Tage wurden einmal ausgewertet: vorgefiltert, in Kandidatenlisten zerlegt, verdichtet und gegen den Code geprüft. Dabei zeigte sich, dass mehrere Zahlen in PLAN.md nicht mehr zum Code passten (zum Beispiel 3 statt 2 Klon-Chips, 2100 statt 2500 Leben für K.R.A.M.P.U.S.).

Die Schreibphase wurde um 12:25 mit angehalten und am Abend gegen 19 Uhr fortgesetzt; aus ihr stammen diese Datei und der Grundstock in `docs/gedaechtnis/`. Laut PLAN.md gab ein Bruder um 16:50 den Auftrag, danach alles zu Ende zu führen: Runde 3 abschließen und sichern, Git im Projektordner einrichten, das portable Paket neu bauen (E-0047) und dem anderen Bruder als Datei bereitstellen. Was davon erledigt ist, steht in STAND.md und im Monatsjournal.

## Was der Verlauf lehrt

- Der Chat-Kontext der Leitung hielt am 24.12. keine zwei Stunden. Beide Male ging es nur dank einer Datei im Projektordner ohne Rückfrage weiter.
- Der Ruhezustand des Laptops kostete eine Nacht. Bei langen Läufen bleibt der Rechner am Strom und wach.
- Zeitansagen wurden mehrfach überschritten (Trailer, Runde 2, Runde 3). Gemessene Richtwerte: Volltest 8 bis 10 Minuten, Integrationsprüfung etwa 40 Minuten, Paketbau etwa 5 Minuten.
- Kein Agent hat das Spiel je im sichtbaren Fenster gestartet, je einen Ton gehört oder ein echtes Gamepad benutzt. Diese Urteile können nur die Brüder geben.
