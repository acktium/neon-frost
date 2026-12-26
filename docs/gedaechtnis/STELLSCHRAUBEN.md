# STELLSCHRAUBEN

Stand: 2026-12-25. Wo nach einer Partie gedreht wird. Namen und Werte am 2026-12-25 aus dem Code gelesen.
Die Messwerte stammen aus Berichten vom 24. und 25.12. und sind nicht nachgemessen: Bot-Läufe (nur als
Vergleich, L-17) und Protokolle der zwei Partien. Runde 3 hat noch kein Mensch gespielt ("ungespielt").

Regeln beim Drehen:
1. Schwerer ja, hektischer nie (W-10): nichts macht Gegner oder Kugeln schneller oder zahlreicher.
   Der Affix `schnell` ist seit 2026-12-26 entfernt.
2. In `data.py` gilt die letzte Zuweisung (L-73); Kommentare an Zahlen sind teils veraltet.
3. Wer einen Wert ändert, zieht den deutschen Text mit (W-19).
4. Vorher und nachher messen (P-07, P-06), dann eine echte Partie (W-20).
5. Bosse: zuerst Schaden senken, nicht die Ansagezeiten; die tragen die Lesbarkeit.

| Schraube | Ort | Wert | Drehen bewirkt; zuletzt gemessen |
|---|---|---|---|
| Gegnerkugeln | `data.CALM` `proj_mult`, `proj_cap`, `proj_range` | 0,34 / 285 px/s / 430 px | Tempo und Reichweite. Ruhe-Durchgang: Kugeltempo 470 -> 285 px/s, Kugeln im Bild Ebene 10 im Mittel 14,6 -> 6,2. Bild zu voll: zuerst `proj_range` senken |
| Gegner-Leben und -Schaden | `data.CALM` `hp_base`, `hp_floor`, `dmg_base`, `dmg_floor` | 1,6 + 0,09 je Ebene / 1,45 + 0,09 | Härte ohne Hektik. Mit 0,06 / 0,07 liefen die Ebenen 7 und 8 in Partie 2 in 155 und 139 s ohne Niederschlag; 0,09 ungespielt |
| Lauftempo der Gegner | `data.NPCS[art]['speed']`; Faktoren in actors.py: `NPC.__init__` (Nahkämpfer x 0,9, Schützen x 0,85), `NPC.make_psycho` (x 1,3) | vor den Faktoren 88 (zombie) bis 250 (ninja) px/s; Krampus 128, Nikolaus 104; Brüder 210-265 | Nicht in `data.CALM`. Im Ruhe-Durchgang gesenkt (die Faktoren; Bosse von 150 und 120). Kein Tempo-Affix mehr (2026-12-26). Messen: P-07, Spalte `fastest enemy` |
| Gepanzerte, Elite | `data.CALM` `armor_chance`, `armor_floor`, `elite_late`; `data.BAL` `elite_mods`; Grundchance in `Game.load_floor` | 0,25 + 0,02 je Ebene / 0,10 ab Ebene 6 / 0,006 je Mod; 0,05 + 0,03 je Ebene | mehr zähe Gegner; nicht gemessen. Die späte Elite (combat_fx.py) wählt nie `schnell`, die Grundchance aus allen Affixen ohne `schnell` |
| Angreifer je Bruder | `NPC.token_free` (actors.py) | 2, ab Ebene 7: 3 | Kugeldichte. Runde 3: Gegner im Kampf Ebene 5 im Mittel 3,3 (davor 2,1), Ebene 8 2,9 (2,1), bei gleichem Kugeltempo; an W-10 prüfen |
| Klon-Chips, Rückfall | `data.CHIPS_MAX`, `SETBACKS_MAX`, `CHIP_PRICE` | 2 / 2 / 600 | Fehlertoleranz. Der Bot (startet mit 3 Chips) verbrauchte am Endboss bis zu 4 |
| Heilung | `data.BAL` `shield_delay`, `shield_rate`, `regen_cap`, `heal_loot_keep`, `heal_medkit` | 8 s / 2,5 / 0,6 / 0,65 / 55 | knappe Heilung, 2026-12-26 entschärft (Beute 0,45 auf 0,65, Medkit 45 auf 55); ungespielt |
| Bosse | Ebenen: `const.BOSS_FLOORS` (6 Krampus, 10 Nikolaus). `data.NPCS['krampus']`, `['nikolaus']` (`hp`); `data.BAL` `boss_dmg`, `boss_p3`, `boss_stun_max`, `boss_stun_cd` | 2500 / 3100; 1,12 / 0,35 / 0,5 s / 9 s | Bot-Niederschläge Runde 3: Krampus 0-3 (Ziel der Leitung für Runde 3 war 3-6: verfehlt, eher zu leicht), Nikolaus 4-10 |
| Gegner wachsen mit Mods der Brüder | `data.BAL` `mod_hp`, `mod_dmg`, `mod_max` | 0,03 / 0,012 je Mod, bis 16 | gleicht starke Ausrüstung aus; nicht einzeln gemessen |
| Verbündete | `data.BAL` `ally_dmg`, `hack_life`, `rudi_fight`, `rudi_rest` | 0,55 / 25 s / 30 s / 40 s | Stärke von Söldnerin, gehackten Robotern, Rentier; ungespielt |
| Polarstern, Kettensäge | `data.BAL` `rail_*`, `saw_*` | Aufladen 0,45 s, 3 Ziele; Hitze 3,2 s, Sperre 2,2 s | entschärft, ohne die Waffe zu verderben (W-12); ungespielt |
| Mod-Funde | Zufallsschwelle in `Game.add_pickup` | 10 % bleiben Mod | Seltenheit. Partie 1: 15 Funde, Partie 2: 11 (Ziel 4-6); danach gesenkt, ungemessen |
| Vorfälle | events.py `INCIDENT_FIRST`, `INCIDENT_EVERY`, `QUIET_AFTER_FIGHT` | 60-90 s / 100-160 s / 25 s | Ruhe der Welt. 20 Sim-Minuten: Vorfälle 18 -> 9, im Kampf gestartet 16 -> 0 |
| Polizei | events.py `STAR_HEAT`, `PATROL_EVERY`, `AMBIENT_PATROL_EVERY`, `RAID_EVERY`, `MAX_EVENT_COPS`; Zeugen/Hitze in `Events.on_crime` | Schwellen 2/5/9/14/20/28; Streutreffer 0,25, Diebstahl 0,7, Zivilisten-Kill 1,2, Polizisten-Kill 2,2, ohne Zeugen 20 %; Patrouille 55-85 s, Präsenz 85-135 s, Razzia 70-105 s ab 3 Sternen | W-46, ungespielt; W-10 über Angriffs-Tokens und langsame Terminator-Einheiten |
| Cyberpsychos | `actors.NPC.make_psycho`, `psycho_try_special`; `events.update_psychos` | Leben 355+82/Ebene, solo x0,78; Schaden x1,45, gegen Bewohner x1,85; Fähigkeiten angesagt 0,55-0,8 s, Cooldown 6-9 s; Berserker unter 35 % | W-48, ungespielt; W-10: kein Tempo, Ansage unterbrechbar |
| Pre-baked 2.5D | `settings.gfx_depth`, `gfx_prebaked`; `world._draw_floor_tile`, `game.draw_view`, `fx` Composite | Niedrig 1/1, Mittel 2/2, Hoch/Ultra 3/3 | Kein Raytracing-Hauptweg; AO gebacken, Lichtpools/Reflexionen optionsskaliert |
| Zombies, Blitze, Fahrzeuge | events.py `MAX_ZOMBIES`, `STRIKE_EVERY`, `VEH_SPEED` | 6 / 12-18 s / 170 px/s | nicht einzeln gemessen |
| Gangs | events_gangs.py `TERRITORY`, `WARN_TIME`, `WAR_CHANCE` | 215 px / 3 s / 0,55 | Gangs stehen teils nah am Weg: Revier kleiner, Warnung länger |
| Preise | events.py `PRICE` (Grundpreis, Zuschlag je Ebene), `levelgen.PRICES` | siehe Code | Beide Partien endeten mit über 3300 Credits; Geldziele seit Runde 3 ungespielt |
| Wetter | `class Weather` (game.py) `STATES` (Dauer), `GUST_FOG`, `GUST_DARK`, `GUST_SIGHT`, `MIN_INTENSE_GAP` | 0,72 / 0,22 / 0,6 / 3 | Soll die Böe wieder die Sicht nehmen: 0,85 / 0,3 (Vorschlag, ungeprüft) |
| Wackeln, Blitze | `Game.shake`; Blitz-Zeile in `Game.draw_view` | Faktor 0,6, höchstens 10 px; Faktor 0,55, höchstens 1,0 | Bildruhe; nie in Bewegung beurteilt |
| Umgebungslicht | `Game.draw` | 0,74, mit Strom 0,95 | gegen überstrahlten Schnee (L-32); nur an Standbildern |
| Zoom, Überblendung | settings.py `ZOOMS`, `BLENDS`, `DEFAULTS` | 1,0-1,7, Vorgabe 1,35; 0,30 / 0,55 / 0,90 s | Zoom 1,35 zeichnet rund 25 % billiger als 1,0; Bildzeit Runde 3: 5,5-9,4 ms, geteilt bis 10,2 |
| Wann das Bild teilt | Zahlen direkt in `Game.compute_views` (game.py), Anteile der logischen Ansicht (I-05); Zustand in `game._cs` | teilen bei Abstand über 0,80 Breite oder 0,62 Höhe nach 2,5 s, sofort ab 0,90 / 0,78; vereinen unter 0,50 und 0,34; Mindestdauer je Zustand 2,5 s, auf Boss-Ebenen 6 s vor dem Vereinen | Ruhe des Splits (W-40). Größere Abstände und längere Mindestdauer = seltener Wechsel. Wechsel je Minute nie gemessen, kein Werkzeug (L-18); beurteilen können es nur die Brüder oder das Protokoll (P-13) |
| Level-Form | `levelgen.ARCH` (`gap`, `hgaps`, `vgaps`); `levelgen.USE_ARCH` | 3 = Gasse, 5 = Straße; an | Gassen zu eng: `gap=4`. `USE_ARCH = False` baut überall klassisch |
| Heiligabend-Modus | meta.py `HEAT_HP`, `HEAT_MAX` | +15 % Leben je Stufe, 5 Stufen | freiwillig; ungespielt |
| Musik | music.py `VOLUME`; `music/levels.json` | 0,55; Faktor 0,71-1,0 je Stück | nur Pegel gemessen, nie gehört |
