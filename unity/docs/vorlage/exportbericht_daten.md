# Exportbericht: Zahlen und Texte

Stand: 2026-12-30. Skript: `unity/export/export_daten.py`, Ausgabe: `unity/export/roh/daten/` (60 JSON-Dateien).
Jede Datei hat `_kopf` (Herkunft als Modul.Name, Einheiten, Hinweis, Anzahl) und `daten`.

Allgemeine Einheiten: Längen px (48 px = 1 Kachel), Zeiten s, Tempo px/s, y zeigt nach unten, Farben RGB 0-255.

## Prüfwerte
Das Skript vergleicht sie bei jedem Lauf und bricht bei einer Abweichung ab.

| Wert | Soll | Ist |
|---|---|---|
| Schaden Raketenwerfer (`rocket`) | 88 | 88 |
| Schaden Katana | 27 | 27 |
| Leben Krampus / Nikolaus (vor Skalierung) | 2500 / 3100 | 2500 / 3100 |
| Waffen (Schuss + Nahkampf) | 22 | 14 + 8 |
| Gegnerarten (samt Zivilisten, Händlern, Bossen) | 31 | 31 |
| Mods / Klassen / Items | 20 / 7 / 9 | 20 / 7 / 9 |
| Affixe / Spruchgruppen / Tipps | 7 / 34 / 60 | 7 / 34 / 60 |
| BAL- / CALM-Werte | 473 / 12 | 473 / 12 |

## Tabellen
| Datei | Herkunft | Inhalt |
|---|---|---|
| waffen, nahkampf | data.WEAPONS, combat_fx, game.SHOT_SFX, data.CALM | 14 + 8 Waffen; `rateIst60Hz` = wirkliche Feuerrate, `gegner*` = dieselbe Waffe in Gegnerhand |
| schadensmatrix | data.DTYPES, BODY* | Faktor je Schadensart und Körper |
| klassen, helden | data.CLASSES, CLASS_ORDER, ABILITY_HINT | samt Fähigkeit und Startausrüstung; `santa` ist die Geheimklasse |
| mods, items, affixe | data, const, game | Namen, Texte, Preise, Wirkungszahlen der Items |
| gegner, gegner_skaliert | data.NPCS, actors | Grundwerte; Leben und Schaden je Ebene 1-10, solo und zu zweit |
| bosse, angriffsregeln, skalierung | data, actors | Angriffsansagen, Beschwörungen, Angriffsmarken, Faktoren je Ebene |
| balance | data.BAL | 269 Werte in 11 Themen |
| viertel, viertel_details, ebenen, ebenen_gemessen | const, districts, levelgen, stadtform, music | Farben, Musik, Raster; gemessen: Gegner, Aufträge und Funde aus je 8 erzeugten Ebenen |
| kacheln, props, wetter, dichte, musik, farben_oberflaeche | world, game, music, ui | Leben, Flächen, Licht, 7 Winterwetter, Obergrenzen |
| auftraege, preise, beute, lauf | levelgen, events, game, data | Lohn, Texte, Laden- und Dienstpreise, Klon-Chips, Startgeld |
| fahndung, vorfaelle, gangs | events, events_gangs | Sterne, Streifen, Zeiten, Reviere, Sprüche |
| optionen, tasten, meldungen, heiligabendmodus | settings, ui, inputs, game, meta | Vorgaben, Stufen, Wirkung je Stufe, Hilfetexte |
| konstanten_aus_code | Muster im Skript | Zahlen, die nur in Funktionen stehen, je mit Einheit und Quelle `datei:funktion`, in 63 Gruppen: Spieler, Rolle, Aufhelfen, Trefferstopp, Bossangriffe, Kamera, Split und weitere (samt `spaeter_` 463 Werte) |
| texte_sprueche, texte_dialoge, texte_tipps | data.BARKS, INTRO, OUTRO, CAMPFIRE, TIPS | vollständig |
| texte_code_* | Zeichenketten aus 11 Modulen | 874 Texte mit Art, Quelle und Farbe |
| spaeter_* (10 Dateien) | wie oben | Balance (161 Werte), Konstanten, Texte (387), Wetter, Optionen, Quickhack, Glücksautomat, Terminal-Hack, Bewohner, Rastentscheidungen, Auftragslohn nach Weg |

## Wirkliche Feuerrate
Die Pause zählt je Bild um 1/60 s herunter und rundet so auf ganze Bilder auf. `rateIst60Hz` bildet das nach:
Pistole 3,53 statt 3,6; Summer 10 statt 11; Laserkarabiner 4 statt 4,2; Schneefräse 15 statt 20; Schneekanone 4,62
statt 5; Kettensäge 12 statt 14; Katana 2,31 statt 2,4. Der Remake-Kern muss einen der beiden Werte bewusst wählen.

## Was fehlt oder zu beachten ist
- Nicht exportiert (Triage weg): Stadt-Netze, Preisgeflecht, Stadtpuls, Wärme, Jahreszeiten-Zwischenszenen, Spurensysteme
  (43 BAL-Werte zu Fuß-, Blut-, Tür-, Fenster- und Lampenspuren), Boss-Handel, neun Grafikregler, 219 Texte dazu.
- Strittig: Fesseln, Verhör, Ergeben und Funk-Check stehen in der Triage einmal als später, einmal als weg. Ihre Zahlen
  liegen in `spaeter_balance`, die Texte dieser Funktionen sind weggelassen.
- Rechenwege sind nicht exportiert, nur Zahlen. Formeln stehen in den Bereichsdokumenten `bereich_*.md`.
- `konstanten_aus_code` enthält die in den Bereichsdokumenten genannten Werte, aber keine lückenlose Liste aller Zahlen im
  Programmtext. Reine Zeichenmaße (Balken, Pfeile, Teilchenzahlen) fehlen mit Absicht.
- Texte aus dem Programm sind Vorlagen mit `%s`/`%d` oder `{...}`, zum Teil Bruchstücke, einige mit ae/oe/ue statt
  Umlaut. `pruefen: wahr` markiert Wörter weggelassener Mechaniken; die Markierung ist eine Wortsuche, kein Urteil.
- `texte_tipps` ist unbereinigt: Mehrere Tipps nennen weggelassene Mechaniken oder überholte Zahlen (W-19). Auch
  `tasten.hilfe` und einzelne Klassen- und Auftragstexte (Quickhack, Combo) sind anzupassen.
- `ebenen_gemessen` sind Mittelwerte aus wenigen Läufen, vor Affixen, Cyberpsychos, Gangs und Polizei.
- Abweichungen zu den Bereichsdokumenten: Es sind 31 Gegnerarten (bereich_gegner.md nennt 32) und 11 Kampfarten
  (dort 12); PROP_HP hat 34 und PROP_FOOTPRINT 32 Einträge (bereich_kernspiel.md nennt 31 und 30). Es gilt der Export.

## Geprüft
- Lauf ohne Fehler; alle 60 Dateien mit einem zweiten Skript als UTF-8-JSON gelesen, ohne BOM, mit LF.
- Namensprüfung im Skript grün und mit dem zweiten Skript über `roh/daten` wiederholt: kein Fund.
- Waffen, Gegner und alle 430 exportierten BAL-Werte noch einmal mit den importierten Modulen verglichen: 0 Abweichungen.
- Die Vorlage ist nach dem Lauf Byte für Byte unverändert (Prüfsummen).
- Nicht geprüft: ob jeder Wert im laufenden Spiel so wirkt; ob jede Texteinstufung (weg, später, prüfen) stimmt.
