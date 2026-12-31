# LEKTIONEN

Stand: 2026-12-30. Fallstricke, die schon Zeit gekostet haben; je Thema das Teuerste zuerst. Neue
Einträge sofort, mit der nächsten freien Nummer (Lücken sind Absicht).

Klammer am Ende = geprüft am. `C` am Code nachgelesen, `L` durch Lauf bestätigt, `Chat` ungeprüft aus
Agentenberichten, `Erf` Erfahrung aus der Zusammenarbeit. "Im Code" = Abhilfe ist eingebaut; der Eintrag
bleibt, damit das Muster nicht wiederkommt.
Verweise: P-xx ABLAEUFE.md, I-xx ARCHITEKTUR.md, W-xx WUENSCHE.md, E-xxxx entscheidungen/.

## 1 Rechner und Umgebung

**L-03 Ruhezustand hält alles an.** Symptom: Runde 3 stand eine Nacht still; ein Lauf meldete 3562 s
statt 1,7 s. Ursache: Der Laptop schlief; Agenten ruhen mit, Wanduhr-Messungen zählen
weiter. Abhilfe: bei langen Läufen Laptop am Strom und offen; bei unplausiblen Zeiten zuerst den
Ruhezustand ausschließen. [2026-12-25 Erf]

**L-02 Knapper Arbeitsspeicher beendet Läufe.** Symptom: Volltests und ein Beobachter-Skript wurden vom
System beendet. Ursache: Von 15,6 GB waren zeitweise nur 1-1,4 GB frei. Abhilfe: nur ein Python-Prozess
gleichzeitig; P-02 und P-04 statt P-03; nichts Schweres, während gespielt wird. [2026-12-24 Erf]

**L-01 VSync ist absichtlich aus.** Symptom: 24 Bilder/s im Fenster (33-42 ms je Bild) bei 11 ms
Rechenzeit. Ursache: Mit VSync blockiert der Bildwechsel auf der Intel Iris Xe; warum, wurde nie geklärt.
Abhilfe: Der Takt kommt von `clock.tick`; nur `--vsync` schaltet es ein. Nicht "reparieren".
[2026-12-25 C; Messwerte Chat]

**L-04 Bildzeiten gelten nur im Vergleich.** Symptom: Werte schwanken bis Faktor 3 (Drosselung, parallele
Agenten); F12-Screenshots zeigen 4-6 Bilder/s, weil das Speichern länger dauert als ein Bild. Abhilfe:
gegen einen Vergleichsstand direkt davor oder danach messen, allein im Code. [2026-12-25 L: Schnelltest
zeichnet allein in 4,2 ms, neben anderen Agenten in 10,1 ms]

**L-05 Die `.venv` ist nicht übertragbar.** Ursache: `.venv/pyvenv.cfg` zeigt mit absolutem Pfad auf das
Python des Entwicklungsrechners; eine requirements-Datei fehlt. Abhilfe: P-20 oder das portable Paket.
[2026-12-25 C]

**L-07 Gemischte Zeilenenden.** 15 Spieldateien haben CRLF, die übrigen LF, drei sind in sich gemischt
(`game.py`, `actors.py`, `sprites_world.py`). Automatische Umwandlung (Editor, git `autocrlf`) erzeugt
Scheindiffs und bricht exakte Ersetzungen. Abhilfe: nie umformatieren, keine Umwandlung in
`.gitattributes`. [2026-12-25 C]

## 2 Testen und Messen

**L-10 Ausfälle sind still.** Symptom: Das Spiel läuft, aber eine ganze Funktion fehlt (Treffer-Effekte,
Ereignisse, Speicherstand). Ursache: I-15, alles Optionale fängt seine Fehler ab und schreibt nur eine
Konsolenzeile. Abhilfe: Ausgabe jedes Laufs nach `failed|missing| off|unavailable` durchsuchen (z. B.
`extension ... failed to attach`, `hook ... failed`, `telemetry off`, `profile off`). [2026-12-25 C]

**L-13 Manche Werkzeuge öffnen ein Fenster oder spielen Ton** (verletzt W-25). Sichtbares Fenster:
`main.py` (auch `--demo`), `start.bat`, `tools_flow.py`, `tools_shot.py`, `tools_prof.py`,
`tools_fx_test.py`. Fenster außerhalb des Bildschirms, ohne Fokus und Ton: `tools_look.py`,
`tools_quickcut.py`. Ohne beides: `tools_sim.py`, `tools_final.py`, `tools_bot.py`, `tools_calm.py`,
`tools_ui_test.py`, `tools_audio_test.py --env`. Falle: `tools_hitch.py` und `tools_audio_test.py` ohne
`--env` öffnen das echte Audiogerät und können hörbar werden; davor `SDL_AUDIODRIVER=dummy` setzen.
[2026-12-25 C]

**L-23 Geprüft heißt nicht gespielt.** Headless-Tests decken nicht ab: echtes Fenster, echtes Gamepad,
Klang, Balance für Menschen. `main.py` hat bis 25.12. kein Agent mit Fenster gestartet. Standbilder
selbst ansehen. [2026-12-25 Erf]

**L-17 Bot-Zahlen taugen nur als Vergleich vorher/nachher.** Der Bot zielt perfekt, weicht nie einer
Ansage aus, bricht jede verriegelte Tür im Nahkampf auf und startet mit 3 Klon-Chips (Spiel: 2). Er
braucht 35-185 s je Ebene, Menschen 4-9 Minuten. Unterschiede unter etwa 30 % sind Rauschen.
Balance-Urteile brauchen eine echte Partie (W-20). [2026-12-25 C: Chips; Streuung Chat]

**L-18 Bot und Tempo-Messung zeichnen nichts.** `tools_bot.py` und `tools_calm.py` rufen nie `Game.draw`;
die Split-Entscheidung (`Game.compute_views`) läuft dort nicht. Bildlogik (Split, Kamera, Zoom) üben nur
`tools_sim.py` (Zufallseingaben) und `tools_look.py` (`mode=apart every=1`, P-08). Wie oft das Bild
wechselt, misst kein Werkzeug; das zeigen nur das Protokoll einer Partie (P-13) und die Brüder.
[2026-12-25 C]

**L-11 `SIM OK` sagt nichts über Telemetrie, Statistik, Speicherstand.** Ursache: Nur `main.py` hängt
`telemetry` und `meta` an (I-07); Werkzeuge erzeugen `Game(...)` direkt. Abhilfe: `tools_ui_test.py` und
ein eigener Lauf über `meta.new_game` / `meta.continue_game`. [2026-12-25 C]

**L-19 `tools_levelgen_test.py` meldet seit Runde 3 Fehlalarme.** Ursache: Es prüft Annahmen des alten
Generators und zählt Laternen und Hydranten als Hindernis. Maßgeblich ist `levelgen.validate` (P-09).
[2026-12-25 C]

## 3 Zustand und wiederkehrende Fehlermuster

**L-60 `game.time` beginnt auf jeder Ebene bei 0, die Objekte bleiben.** Symptom (zweimal): ab Ebene 2
keine Regeneration; später kein Treffer-Ton und kein Treffer-Stopp. Ursache: `load_floor` setzt die Zeit
zurück, `Game` und `Player` leben weiter; alte Zeitstempel machen Differenzen minutenlang negativ.
Abhilfe: jeden Stempel an Game oder Player je Ebene zurücksetzen (`load_floor` oder `floor_hook`); für
die Laufzeit `Game.total_time`. Zeit-Effekte immer auch auf Ebene 2 prüfen. [2026-12-25 C]

**L-62 Jeder neue Zustand muss die Sonderfälle überstehen.** Prüfliste: Solo, ein Bruder am Boden,
Geheimklasse `santa`, Split, jede Zoomstufe, getauschte Sitzplätze, Rückfall um eine Ebene, Fortsetzen,
Ebene 2 und höher, "Ebene neu starten". Zustand je Ebene gehört in `load_floor`. [2026-12-24 Erf]

**L-73 In `data.py` gilt die letzte Zuweisung.** Symptom: Ein geänderter Wert wirkt nicht. Ursache: Die
Datei wird nur durch Anhängen geändert; spätere Blöcke überschreiben frühere (Krampus-Leben steht dreimal,
`CALM.update(...)` weiter unten). Abhilfe: vor jeder Änderung die LETZTE Zuweisung suchen. Kommentare an
Zahlen sind teils veraltet. [2026-12-25 C]

**L-74 Beschreibungstexte sind Versprechen (W-19).** Ein Audit fand 18 falsche Texte. Abhilfe: bevorzugt
den Code an den Text anpassen; wer eine Mechanik ändert, zieht den Text im selben Schritt nach.
[2026-12-24 Erf]

**L-75 Kein Modul darf wie eines der Standardbibliothek heißen.** Symptom: Im portablen Paket hätte
`import profile` den Python-Profiler geladen: kein Speicherstand, keine Statistik. Ursache: Dort steht
`python311.zip` im Suchpfad vor dem Spielordner. Abhilfe (im Code): Das Modul heißt `meta.py`. Nachstellen:
Python mit `-I` starten. [2026-12-25 C]

**L-65 Objekte nie über `id()` merken.** Symptom: Spätere Tode wurden zufällig übersehen. Ursache: Tote
NPCs werden entfernt, Python vergibt die id neu. Abhilfe (im Code): Objekt markieren (`n._ev_seen = True`),
auch Ereignis-NPCs, die per `dead = True` nur abziehen; sonst zählen sie als Kills. [2026-12-25 C]

**L-64 Ein vorgeschalteter allgemeiner Behandler schluckt Spezialfälle.** Symptom: Der Obdachlose nahm
keine Spende mehr. Ursache: `events.npc_interact` meldete für jede NPC-Art mit Sprüchen "erledigt".
Abhilfe: neue NPC-Arten mit eigener Interaktion dort ausnehmen. [2026-12-25 C]

## 4 Bild und Kamera

**L-30 Nie `convert()` oder `convert_alpha()`.** Ursache: Das Fenster ist ein OpenGL-Fenster, eine
pygame-Anzeigefläche gibt es nicht. Abhilfe: Flächen mit `pygame.SRCALPHA` anlegen. [2026-12-25 C]

**L-35 Welt und Oberfläche haben verschiedene Maßstäbe.** Symptom: Namensschild, Marker oder Fadenkreuz
sitzen falsch, im Split seitlich versetzt. Ursache: Code nimmt 1280x720 Weltansicht an. Abhilfe: Formeln
in ARCHITEKTUR.md (I-05); `v.vid` ist der Spielerindex, die Bildschirmseite steht in `v.side`.
[2026-12-25 C]

**L-38 Haken dürfen Ansichtsdaten erst nach dem ersten Zeichnen einer Ebene trauen.** Symptom: In "Nie
geteilt" wurden die Brüder im ersten Bild einer Ebene versetzt, teils in Gebäude. Ursache: Nach
`load_floor` kommt erst `update`, dann `draw`; `game.views` gehört noch zur alten Ebene. Abhilfe (im
Code): `_keep_in_view` wartet. Positionen nie direkt setzen, immer über `world.move`. [2026-12-25 C]

**L-34 In der Pause läuft `draw`, aber nicht `update`.** Symptom: Welt hinter dem Pausenmenü zitterte.
Merke: Was nur in `update` abklingt, friert ein; `present.draw_game(paused=True)` nullt Wackeln und Blitz.
[2026-12-25 C]

**L-32 Helles gehört nicht in die Leucht-Ebene.** Symptom: Boss wurde beim Treffer zum weißen Fleck;
Schnee unter Laternen fast weiß. Ursache: `glow` wird durch Bloom vervielfacht; helle Kachel plus Licht
addiert sich. Abhilfe: Silhouetten halbtransparent auf `frame`; Lichtwerte in STELLSCHRAUBEN.md. Nur an
Standbildern beurteilt. [2026-12-25 C]

**L-42 Das Kachel-Thema ist modulweiter Zustand.** Wer Kacheln zeichnet, ohne vorher eine `World` zu
bauen, bekommt das zuletzt gesetzte Thema: vorher `gfx.set_district(d)`. Magenta im Bild = unbekannter
Sprite (Platzhalter statt Fehler). [2026-12-25 C]

## 5 Ton

**L-50 Musikwechsel während eines Fade-outs friert das Spiel ein.** Symptom: Standbilder von 0,5-0,9 s.
Ursache: SDL_mixer blockiert beim Laden, solange ein Stück ausblendet (915 ms gemessen). Abhilfe (im
Code, E-0064): `music._play` ruft vor `load` immer `stop()` (danach 4 ms). [2026-12-25 C]

**L-51 Geänderter Klang braucht ein neues Versionskürzel** (`audio._VERSION`, für Kulissen
`audio._ENV_VERSION`); sonst lädt das Spiel den alten Cache aus `.cache/audio/`. [2026-12-25 C]

**L-52 `music/levels.json` gehört zu den Musikdateien.** Fehlt der Eintrag, gilt Faktor 0,85 und das
Stück beginnt nach einer Unterbrechung von vorn. Nach neuen Dateien `PY tools_music_levels.py`.
[2026-12-25 C]

**L-54 `.cache/` löschen kostet die Geheimklasse:** `ui.py` speichert die Freischaltung in
`.cache/save.json`. [2026-12-25 C]

## 6 Kampf und Welt

**L-80 Neue Figuren bekommen die falsche Seite.** Symptome: Gerufene Boss-Helfer griffen den Boss an;
bewaffnete Neutrale trafen die Brüder; Verbündete griffen Polizisten an; Polizei blieb die ganze Ebene
feindlich. Ursache: Fraktion vom NPC-Typ geerbt, Zustand `combat` als "Feind" gelesen, Flag ohne
Rücksetzung. Abhilfe: Regeln in I-10; bei jeder neuen Figur `bullet_hits`, `npc_enemies`,
`hostile_to_players` durchgehen. [2026-12-25 C]

**L-100 Eine Strafe darf sich nicht selbst nähren.** Symptom: Fahndung 73 % der Zeit aktiv (Partie 2).
Ursache: Jeder getötete Streifenpolizist erhöhte sie und setzte ihre Uhr zurück. Abhilfe (im Code):
Notwehr gegen Streifen meldet kein Verbrechen. [2026-12-25 C]

**L-71 Jede Betäubungsquelle gegen Bosse braucht eine Grenze.** Symptom: Ein Netzläufer hielt den Endboss
dauerhaft betäubt. Ursache: Betäubte NPCs verlassen `NPC.update` vor `boss_update`. Abhilfe (im Code):
`data.BAL['boss_stun_max']`, `['boss_stun_cd']`. Ebenso: Kontaktschaden nie je Bild (0,8 s Sperre je
Spieler), sonst hängt er an der Bildrate. [2026-12-25 C]

**L-102 Jedes Welt-System braucht die Prüfungen "Boss-Ebene" und "drinnen".** Symptom: Krankenwagen mit
Sirene fuhr durchs Gebäude. Achtung: `game.indoor` ist ein Schalter fürs ganze Spiel (Ebene 9: wahr erst,
wenn alle Brüder drin sind); je Position `districts.is_indoor(game, x, y)`. Nicht jede Ebene hat
Fahrstraßen (`level['streets']`). [2026-12-25 C]

**L-88 Verriegelte Türen geben nur Werkzeug nach** (`world.damage_tile`: unter 55 Schaden nur mit
`tool=True`). Wer Türregeln oder Levelerzeugung ändert, erhält einen Ausweg (Nahkampf oder erreichbare
Schlüsselkarte). Die Karte prüft `levelgen.validate`, nicht der Bot. [2026-12-25 C]

**L-122 Das Sicherheitsnetz des Levelgenerators arbeitet still.** Scheitert ein eigenes Layout, baut
`levelgen.generate` ohne Meldung die klassische Karte; prüfen mit `level.get('arch')`. Zwei Listen
gehören zusammen: `world.NONBLOCK_PROPS` und `levelgen.WALKABLE_PROPS`. [2026-12-25 C, L]

## 7 Eingabe und Spielstand

**L-130 Kein Agent hat je ein echtes Gamepad getestet.** Behoben nach Meldung der Brüder: Dauerfeuer bei
Pads ohne Trigger-Achsen; Figur tot nach Wiederverbinden (`inputs._add_pad` vergibt den alten Platz).
Andere Pads als das Xbox-artige der Brüder sind ungeprüft. [2026-12-25 C]

**L-140 Der Spielstand nimmt einfache Attribute automatisch mit** (Regel in I-14). Wer neuen Lauf-Zustand
falsch benennt, verliert ihn beim Fortsetzen oder speichert Ebenen-Zustand mit. Der Spielordner muss
beschreibbar sein; Werkzeuge schreiben nie in Profil oder Spielstand. [2026-12-25 C]

## 8 Arbeiten mit Subagenten

**L-150 Parallele Agenten überschreiben sich Dateien.** Symptom: Änderungen verschwanden, das Spiel war
kurz kaputt. Ursache: ganze Datei gelesen und neu geschrieben. Abhilfe: je Datei oder Funktion ein
Besitzer; nur kleine exakte Ersetzungen; `const.py` und `data.py` nur anhängen; erst die Definition, dann
die Nutzung; fremde Änderungen nie zurücknehmen. [2026-12-24 Erf]

**L-153 Prüfer irren öfter bei der Korrektur als beim Befund.** 36 von 36 Befunden stimmten, mehrere
Korrekturvorschläge hatten Nebenwirkungen. Abhilfe: jede Korrektur gegen alle Aufrufer gegenprüfen.
Zufallstest und Bot finden Abstürze, keine Logikfehler; die fand jedes Mal erst ein Review (6, 36, 13
Befunde). [2026-12-24 Erf]

**L-152 Laufende Agenten sind nicht erreichbar.** Ein Wunsch, der während eines Laufs eintrifft: sofort
schriftlich festhalten und als Pflichtschritt danach einplanen. [2026-12-24 Erf]

**L-160 Das mitgelieferte Python hat einen eigenen Suchpfad** (`runtime/python/python311._pth`): erst
die Standardbibliothek, dann der Wurzelordner (L-75); Umgebungsvariablen wie `PYTHONPATH` wirken dort
nicht. Was mit `.venv` läuft, vor der Weitergabe auch mit `runtime/python/python.exe` prüfen (P-15).
[2026-12-25 C, L: Importe]

## 9 Unity-Remake (Ordner `unity/`)

**L-170 Die Vorlage "Polishing 15" enthält Klarnamen und eine persönliche Angabe** (Heldentabelle,
Dialoge, Kommentare). Abhilfe: Exportskripte lesen die Namen zur Laufzeit und ersetzen sie durch Kai und
Milo; danach mit einer Namensliste AUSSERHALB des Projekts suchen (`NF_NAMENSLISTE`, sonst meldet der
Prüfbefehl nur "Klarnamen: nicht geprüft"). Ein Rest stand trotzdem in den Rohdaten; erst die
Gegenprüfung fand ihn. [2026-12-30 L]

**L-171 `.bat`-Dateien mit Umlauten brechen** unter `chcp 65001` (cmd.exe verschluckt Zeichen, Befehle
werden zerhackt). Abhilfe: `.bat` in `unity/` bleiben ASCII mit CRLF. [2026-12-30 Chat]

**L-172 Der Namespace `NeonFrost.Core.Math` verdeckt `System.Math`.** Im Kern `MathF` benutzen oder
`System.Math` ausschreiben. [2026-12-30 Chat]

**L-173 Tests dürfen nicht an Zahlen echter Inhalte hängen.** Eine neue Waffe per JSON ließ einen Test
rot werden, der genau 22 Waffen verlangte. Abhilfe: Mindestzahlen und Vertragstests über alle Inhalte;
feste Zahlen nur als benannte Kennwerte. [2026-12-30 L]

**L-174 Parallele Pakete an einem C#-Kern brauchen getrennte Kopien.** Im selben Ordner bricht jeder
Zwischenstand den Bau der anderen. Abhilfe: erst Verträge und Durchstich von einem Agenten, dann je Paket
eine Kopie von `unity/` mit eigenem Dateibesitz, am Ende ein Zusammenführer. `NF_BUILD_ID` trennt nur
die Bauordner, nicht die Quellen. [2026-12-30 Erf]

**L-175 `winget install` für den Unity-Editor wartet auf die Windows-Sicherheitsabfrage.** Aus der Ferne
nicht zu bestätigen; die Personal-Lizenz braucht zusätzlich eine Anmeldung im Hub. winget legt den Editor
im Programme-Ordner unter `Unity <Fassung>` ab, nicht im Hub-Ordner. [2026-12-30 L]

**L-176 Tests einzelner Pakete finden Fehler im Zusammenspiel nicht.** Erst der Bot auf echten Karten
fand den Absturz neben Bossen, nicht zu öffnende Schlösser und Figuren in der Wand. Abhilfe: nach jeder
Zusammenführung zuerst `dotnet run --project dotnet/Tools -- bot` mit mehreren Seeds. [2026-12-30 L]

**L-177 `dotnet test --no-build` meldet nach einem Übersetzungsfehler scheinbar grün** (es läuft die
alte DLL). Erst die Bauausgabe lesen, dann das Testergebnis; `NF_BUILD_ID` auch bei `--no-build` setzen.
[2026-12-30 L]

**L-178 Ein Stellwert in `unity/Content/tuning` kann ohne Leser im Code bleiben,** ohne dass eine Prüfung
anschlägt (so bremste der Schneesturm nicht). Die bekannten stehen in `unity/docs/systeme.md`. In den
Rohdaten des Exports sind zudem Namen vertauscht (Zielhilfe Maus/Stick): bei Zweifeln die Zeile der
Vorlage nachsehen. [2026-12-30 L]

**L-179 Berichte paralleler Prüfer sind Momentaufnahmen.** Zwei meldeten rote Tests, der dritte einen
sauberen Lauf. Nur ein eigener vollständiger Prüflauf vor der ersten Änderung zeigt den Ausgangsstand.
[2026-12-30 L]

**L-180 Der Trefferstopp hält die Welt an.** Tests, die nach einer Tötung etwas erwarten, warten mit
`StepUntil` statt genau einen Schritt. Tests laufen klassenweise parallel: Testhelfer ohne gemeinsamen
veränderlichen Zustand. [2026-12-30 L]

**L-181 Eine Kopie von `unity/` zum Ausprobieren braucht den Ordner `music/` daneben** und keine der
Unity-Ordner `Library`, `Temp`, `Logs`. [2026-12-30 Erf]

**L-182 Unity ohne `ProjectSettings/ProjectVersion.txt` öffnet das Projekt als Umzug** und trägt rund
40 Standardpakete ein (auch Analytics und Käufe). `ProjectSettings/` und alle `.meta` gehören deshalb
ins Repository; Abhilfe sonst: Manifest kürzen, `packages-lock.json` löschen, neu einrichten.
[2026-12-31 L]

**L-183 Unity 6000.7 warnt bei jedem static-Feld (UAL0010/UAL0013).** Der Kern darf keine
Unity-Attribute tragen und hat keine veränderlichen statics: je Assembly mit `csc.rsp` (`-nowarn`)
neben der asmdef abgeschaltet. [2026-12-31 L]

**L-184 Im Batchmodus zeichnet Unity Kameras nicht von selbst.** Ohne `Camera.Render()` und
`Canvas.ForceUpdateCanvases()` sind alle Bilder schwarz und der Lauf meldet trotzdem Erfolg. Ansehen
ohne zu stören: `Builds/spielen/NEON FROST.exe -batchmode -bildtest <ordner>`, dann die PNGs selbst
ansehen (`unity/docs/unity-host.md`). [2026-12-31 L]

**L-185 Das Remake rechnet im Farbraum Gamma mit eigenem Licht-Shader.** In Linear waren die Lampen
der Vorlage fast unsichtbar, Tonemapping wusch das Bild aus. Ein Wechsel des Farbraums übersetzt alle
Shader neu (rund 20 Minuten). [2026-12-31 L]

**L-186 Mehrere volle Prüfläufe zugleich reißen das Zeitlimit der Teststufe** und sahen wie ein
Absturz aus; die Kern-Tests brauchten dann 25 statt 3 Minuten. Volltests nacheinander fahren, bei
Paketen in Kopien `NF_ZEITLIMIT_MINUTEN` hochsetzen und Unity nie daneben bauen (erster Bau rund eine
Stunde, danach eine Viertelstunde). [2026-12-31 L]

**L-187 Schwächere Agenten scheitern am Abbrechen, nicht am Bauen.** Ein Zeitlimit, das wie ein
Fehler aussieht, oder eine Regel mit "erst fragen" genügen, damit nichts entsteht. Jede Verbotsregel
nennt, was erlaubt ist und was ohne Antwort gilt (Annahme treffen und nennen); Schnellprüfungen stehen
vor der vollen Prüfung. "Ohne FEHLER" heißt nicht gut: eine fast leere Karte bestand. [2026-12-31 L]

**L-188 Ein Abgleich Bereich für Bereich gegen die Vorlage fand 182 Abweichungen,** die 1.416 grüne
Tests nicht zeigten (ganze Vorfälle fehlten, Texte versprachen Wirkungsloses). Nach einem Neubau
immer so abgleichen; Behebungen danach von anderen Agenten widerlegen lassen, weil Pakete ihre Tests
meist erst nach dem Code schreiben. [2026-12-31 L]

**L-189 Pakete in Kopien führt `git merge-file` je Datei zusammen** (Basis, Ziel, Paket). Zehn Pakete
ergaben rund 530 saubere Übernahmen und 60 Konflikte, fast alle an Listenenden (Ereignisarten,
Stellwert-Klassen, Textdateien). Erzeugte Dateien (`docs/felder.md`) nie mischen, sondern neu erzeugen.
[2026-12-31 L]

**L-190 Grüne Tests sagen nichts über das Aussehen.** Das erste Remake bestand 1.900 Tests, und
trotzdem fehlten die Stadt im Hauptmenü und Hinweise an Personen; der Bruder sah es sofort. Vor jeder
Übergabe Bildpaare Vorlage gegen Remake ansehen, und was Agenten als offen melden, sofort in "Fehlt
noch" (`unity/ABWEICHUNGEN.md`) übertragen: die einzige Liste für Fehlendes. [2026-12-31 L]

**L-191 Tausende Einzeldateien machen den ersten Start langsam.** Der Virenscanner prüft jede: 2.537
PNG brauchten beim ersten Lesen 62,6 s, beim zweiten 1,7 s. Der Bau packt sie darum in `bilder.pack`
(`ImagePack`); im Projekt bleiben Einzeldateien. [2026-12-31 L]

**L-192 Zu wenig Arbeitsspeicher sieht wie ein Hänger aus.** Mit 600 MB frei blieb Unity schon beim
Start über 200 s stehen. Bei Hängern zuerst den freien Speicher ansehen, höchstens zwei bauende
Agenten zugleich, fremde Programme nicht schließen. [2026-12-31 L]

**L-193 Der volle Bildexport überschreibt von Hand gesetzte Werte** (`glowStrength` in
`sprites.json`). Neue Bilder nur mit ergänzenden Skripten wie `export/menuebilder.py` holen. Nach einem
Schriftwechsel `FontWidths` neu erzeugen, sonst stimmen alle Textbreiten nicht. [2026-12-31 L]

**L-194 `Interaction.TargetId` ist nur während des Haltens gesetzt.** Wer wissen will, wovor ein Bruder
steht, fragt `InteractionList.TryFind`. Sonst schaltete X am Terminal Hack und Terminal zugleich.
[2026-12-31 L]

**L-195 Bildzeiten nur im Wechsel vorher/nachher und ohne fremde Last messen.** Neben laufenden Tests
schwankte derselbe Bau zwischen 25 und 50 ms. [2026-12-31 L]

**L-196 Das Punktlicht von URP fällt schneller ab als die Lampen der Vorlage** und macht Straßen
schwarz. Abhilfe: `Light2D` vom Typ Sprite mit eigenem Lichtbild (`LightPool`). Ob ein Ort überdacht
ist, sagt `FloorState.IsRoofed`; `TileDef.IsOutdoor` gilt nur je Kachelart. [2026-12-31 L]

**L-197 `calm` mit acht statt zwei Startzahlen messen.** Erst so fiel auf, dass im End Tower bis zu
acht Gegner zugleich kämpften. "Geschafft" beim Bot sagt nichts über Ruhe. [2026-12-31 L]

**L-198 Wird eine Inhaltsregel strenger, auch `TempProject` in `Tools.Tests` ändern.** Es kürzt die
Inhalte per Textersetzung; der Fehler zeigt sich nur als "Inhalte laden nicht fehlerfrei". [2026-12-31 L]

**L-199 Karten der Turm-Etagen 1 bis 4 nur über `unity/export/turm` ändern,** nie das JSON: Der
nächste Lauf des Skripts überschreibt Handarbeit. [2026-12-31 L]

**L-200 Verschneite Bilder brauchen eine Fassung unter `sprites/season/mild/`,** sonst liegt im Sommer
Schnee. Der Test findet nur Bilder, die schon eine haben. Texte: Endung `_mild`. [2026-12-31 L]

**L-201 Ein Eintrag in `tracks` (`music.json`) ohne Datei bricht den Unity-Bau ab.** Gewünschte, noch
fehlende Stücke gehören in `moments`; dort spielt so lange das Ersatzstück. [2026-12-31 L]

**L-202 Sobald eine Regel eine Statistikzahl liest, muss die Zahl einen Rückfall aushalten.** Geheimräume
zählten nach einem Rückfall doppelt und schalteten das geheime Ende frei. [2026-12-31 L]

**L-203 Reichweiten über 48 px (eine Wand) brauchen eine Sichtprüfung.** Mit 74 px ließ sich ein Tresor
von draußen durch die Hauswand knacken. [2026-12-31 L]

**L-204 Die Vorschau (`preview`) zeichnet mit einer breiteren Ersatzschrift.** Überlaufender Text ist dort
kein Befund, dunkle Flächen dagegen zeigt erst der Bildtest in Unity richtig. [2026-12-31 L]

**L-205 Höchstens sechs Gegner kämpfen zugleich, der Rest wartet sichtbar** (`FrontLine`, `maxFighters`);
`AttackDirector` begrenzt nur Angriffsrechte. Beim Platztausch nie jemanden mit Angriffsrecht
zurückschicken, sonst steigt die Kugelzahl. [2026-12-31 L]
