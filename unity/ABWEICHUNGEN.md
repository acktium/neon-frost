# Abweichungen von der Vorlage

Jede Stelle, an der ein Inhalt des Remakes absichtlich anders ist als die Python-Vorlage. Was hier nicht steht, ist
unverändert übernommen. Neue Abweichung: eine Zeile mit Vorlage, Remake und Grund.
Die Herkunft jeder Zahl zeigt `export/roh_zu_content.py`.

## Ruhegrenzen (W-10)
Reißt ein Angriff eine Grenze aus `Content/tuning/calm.json`, ändert sich der Angriff, nicht die Grenze.

| Was | Vorlage | Remake | Grund |
|---|---|---|---|
| Laser von N.I.K.O.L.A.U.S., Kugeltempo | 420 px/s | 285 px/s | schneller als jede erlaubte Gegnerkugel |
| Laser von N.I.K.O.L.A.U.S., Reichweite | 798 px | 430 px | Treffer kämen von außerhalb des Bildes |
| Kugelring beider Bosse, Spirale, Reichweite | 544 px | 430 px | wie oben |
| Geschütz, Reichweite der Kugeln | 513 px | 430 px | wie oben |
| N.I.K.O.L.A.U.S., zweite Beschwörung | bei 33,3 % Leben | bei 50 % | lag nur 1,7 Prozentpunkte neben Phase drei |
| N.I.K.O.L.A.U.S., Raserei und Phase drei | 40 % und 35 % | beide bei 35 % | eine Wendung statt zwei kurz nacheinander |
| Affix `schnell` | mehr Tempo | gibt es nicht | widerspricht W-10 |
| Polizisten zugleich | 8 | 6 | weniger Gleichzeitigkeit |
| Fahndungssterne | 6 | 3 | mehr Sterne kommen laut Triage später |
| Polizei bei Fahndung | Fahrzeugkolonnen | Streifen zu Fuß, angekündigt; die Fahndung endet mit der Ebene | ruhiger und lesbar |
| Bossangriff | andere Gegner greifen weiter an | währenddessen greift sonst niemand an | immer nur eine Gefahr zu lesen |
| Gegner, die zugleich gegen die Brüder kämpfen | nicht verglichen | höchstens `maxFighters` (sechs); die übrigen halten Abstand, behalten die Brüder im Blick und rücken nach | in vollen Gang-Ecken waren es im Remake bis zu zehn; wer getroffen wird oder einen Bruder dicht vor sich hat, kämpft sofort |
| Schläger | Ausfallschritt vor dem Schlag | keiner | Tempo ist kein Mittel der Schwierigkeit |

## Rechenregeln
| Was | Vorlage | Remake | Grund |
|---|---|---|---|
| Feuerrate | Zahl in der Tabelle, vom Bildtakt gebremst | die wirkliche Rate bei 60 Bildern je Sekunde | fühlt sich gleich an, hängt nicht mehr am Bildtakt |
| Deckel für Angriffsboni (2,6) | die Kombo wirkt außerhalb des Deckels | gilt über alle Boni; nur der Überraschungsfaktor kommt wie bisher danach | keine Ausreißer, ehrlicher Text |
| Waffenfeld `auto` | steht in der Tabelle | entfällt | kein Code der Vorlage liest es |
| Polarstern, Rate | 1,0909 je Sekunde in der Tabelle | 0,7317 | Pause und Laden zusammen, wie es wirklich schoss |
| Polarstern, Rückstoß am Ziel | 140 px/s in der Tabelle | 300 px/s | der wirksame Wert der Vorlage |
| Lichterkette, Rückstoß am Ziel | 140 px/s in der Tabelle | keiner | wirkte in der Vorlage nie |
| Tannenfäller, Abkühlung | 0,45 je Sekunde als Anteil der vollen Hitze | 1,44 Sägesekunden je Sekunde | gleiche Wirkung in anderer Einheit (0,45 mal 3,2 s) |
| Reichweite im Nahkampf | Körperradius kommt in der Rechnung dazu | 13 px schon im Feld enthalten | gleiche Wirkung, eine Zahl |
| Raketen, Granaten, Geschenke | Direkttreffer und Explosion | nur die Explosion | sonst zählte ein Treffer doppelt |
| Trefferstopp, Mindestabstand | 0,3 s in der gespielten Fassung | 0,2 s wie im neuesten Code | am Gefühl zu prüfen |
| Datenchip ohne Implantat | eigener Betrag | gleiche Felder wie der Ersatz für ein doppeltes Implantat (`modFallbackCredits…`) | gleich hohe Beträge |
| Vibration "Sanft" | keine Zahl in den Rohdaten | halbe Stärke | eigene Annahme, am Gamepad zu prüfen |

## Umfang
| Was | Vorlage | Remake | Grund |
|---|---|---|---|
| Netzläufer: Trace und Gegenhack | jeder Hack erhöht die Spur, nahe Wachen verdoppeln sie | weggelassen; Alarm und Lärm stehen vorher gelb am Ziel | die Spur verschlechtert in der Vorlage nur Terminal-Modi, die es hier nicht gibt, und sinkt schneller, als Hacks sie füllen; ohne Wirkung wäre die Anzeige ein leeres Versprechen (W-19) |
| Netzläufer: wirkungslose Hacks | kosten Speicher und Abklingzeit | sind kein Ziel: Kurzschluss und Überhitzung am Terminal, zweites Abschalten, Mainframe-Störung ohne Kamera oder Geschütz im Umkreis, zweite Stromumleitung | nichts Wirkungsloses soll kosten |
| Netzläufer gegen Bosse | Betäubung 0,5 bis 2 s, vergisst das Ziel | Betäubung nach der Bossregel des Remakes, kein Vergessen; Übernahme und Systemreset lehnen ab, solange er gefeit ist | Bosse sollen nicht dauerhaft stillstehen |
| Netzläufer: Hackwechsel | X, am Gamepad Steuerkreuz hoch oder runter | X, am Gamepad nur Steuerkreuz hoch | runter ist Nachladen |
| Auftragswege | nennen Combos und Quickhacks | nennen nur, was es im Remake gibt | W-19 |
| Bosskampf als Auftrag | Sonderfall im Code | Auftragsart `boss` | ein Weg für alle Aufträge |
| Gegnerarten | 29 | 29; Scharfschützen, Schildträger, Werfer, Flammenwerfer, Hunde und Zombie-Tanks gab es dort nie | nichts erfunden |
| Rentier | Begleiter ohne eigenen Angriff | hat einen Angriff | kann als Verbündeter mitkämpfen |
| Gefallene | Leichen bleiben liegen und werden gefunden | nur ein beobachteter Tod alarmiert | erste Fassung |
| Verkleidung, Fesseln, Verhör, Ergeben | vorhanden | fehlt | erste Fassung |
| Leichen im Versteck | tragen und in Spind oder Container legen | fehlt | liegende Gefallene findet hier niemand; ohne Wirkung wäre es ein leeres Versprechen (W-19) |
| Boss und Versteck | sucht sich ein anderes Ziel | greift auch den Versteckten an und zerschlägt das Versteck | sonst stünde der Bosskampf still |
| Aufzug und Versteck | ein Versteckter zählt nicht | der Aufzug wartet, bis er aussteigt, und nennt ihn | niemand wird zurückgelassen |
| Lange gedrückte Aktionstaste | - | was mit vollem Halten erledigt ist, beginnt am selben Ding erst nach dem Loslassen neu | sonst stiege man ein und gleich wieder aus |
| Vorrang von Versteck und Lampe | wie jedes Ding | Verstecke für Schleichende gleich nach dem Aufhelfen, sonst nach den Türen; Lampen zuletzt und nur aus der Nähe | Spinde und Laternen stehen überall |
| Hell und dunkel | Helligkeit wirkt überall auf die Sicht, helle Orte sind gefährlicher | Dunkelheit hilft nur, wo eine Lampe gelöscht, zerschossen oder durch EMP aus ist | die Sicht auf unberührten Karten bleibt, wie sie abgestimmt ist |
| Razzia | eigener Trupp zusätzlich zur Streife | die nächste angekündigte Streife wird zur Razzia, niemand kommt dazu; sie sieht zuerst in Verstecken am gemeldeten Ort nach | W-10 |
| Waffenverkauf beim Laden | gibt es nicht | für 40 % des Preises | neu, Frage an die Brüder |
| Große Karte, Option Grafik-Stufe | vorhanden | fehlt | keine Taste, keine Wirkung (W-19) |
| Licht an Wänden | Wände werfen Schatten | Licht scheint durch | erste Fassung |
| Fahrzeuge | Streifen, SEK, Krankenwagen, Feuerwehr, Straßensperre | nur Streifenwagen: Durchfahrt als Vorfall und nach dem Bandenkrieg; Feuerwehr und Sanitäter kommen zu Fuß | erste Fassung; die Fahndung bleibt zu Fuß |
| Brand | an der Straße oder überall im Umkreis | nie neben Figuren oder am Aufzug; der Anmarsch der Feuerwehr führt nicht durch das Feuer | niemand verbrennt ohne Zutun der Brüder |
| Feuerwehr und Sanitäter | halten mit dem Wagen am Ort | tauchen außer Sicht auf und laufen hin; erst dann wird die Feuerwehr angekündigt | kein Versprechen ohne Einlösung (W-19) |
| Sanitäter | kommen zu jeder Leiche im Freien | kommen als Vorfall zum letzten Gefallenen, frühestens nach der üblichen Ruhezeit | höchstens ein Vorfall zugleich (W-10) |
| Sternsinger | singen 50 s, egal wo die Brüder sind | ihre Zeit läuft nur, wenn ein Bruder nah ist; spätestens nach der Frist aller Vorfälle gehen sie | sonst wären sie weg, bevor jemand den Baum erreicht |
| Glücksautomat, Platz | freie Stelle nach Zufall, oft gar keine | an einer freien Wand, sonst am Platz eines Möbelstücks; folgt allein aus der Karte; nur auf `e04_v03` ist kein Platz | die Räume sind eng, und kein Weg darf zugehen |
| Glücksautomat und Spendenbox, Schild | Leuchtschrift darüber | keine; der Automat hat ein eigenes Bild, der Segen steht an der Aktionstaste | erste Fassung |
| Glücksautomat, Statistik | zählt nur den Reingewinn | Einsatz zählt als ausgegeben, Auszahlung als verdient | wie jeder andere Kauf |
| Warme Orte für den stillen Moment | Tee-Automaten, Märkte und andere Orte | jedes Feuerfass; verbraucht wird es nur, wenn jemand verletzt war | Tee-Orte und Wärme gibt es hier nicht |
| Kommentare der Brüder | Räume, Nachrichten, Wetter, Festungen, Kälte | nur Räume | die übrigen Anlässe gibt es hier nicht oder noch nicht |
| Bestellter Bandenkrieg ohne freien Platz | entfällt still | wird später noch einmal versucht | der Auftrag ist ein Versprechen (W-19) |
| Kamera | leicht geneigt, mit Skyline am Horizont; die Maus schiebt das Bild | gerade von oben; Vorausblick nur in der eigenen Bildhälfte | URP 2D zeichnet flach; Umsehen mit der Maus ist eine Frage an die Brüder |
| Laufbild der Figuren | wechselt nach Zeit | wechselt nach zurückgelegtem Weg | niemand gleitet über den Boden |
| Aktionstaste | Prop immer vor Tür | die Tür, wenn der Bruder näher an ihr steht oder sie verschlossen ist und er das andere Ding nicht berührt | ein Schloss neben einem Automaten ließ sich sonst nicht öffnen |
| Aktionstaste, Waffe am Boden | Waffen kommen vor Dingen | eine selbst abgelegte Waffe kommt nach allem anderen; einen Schritt weiter ist sie wieder zu haben | sonst tauschte man vor einem Terminal endlos hin und her |

## Waffen und Bewegung
| Was | Vorlage | Remake | Grund |
|---|---|---|---|
| Querschläger | Wirkung im Text unvollständig | fliegt durch Gegner, und der Text sagt es | W-19 |
| Rückschlag am Schützen | im Code je Waffe | Feld `recoilPxPerSecond`: 70 bei Türöffner, Knallfrosch, Kartoffelwerfer, Bescherung, 110 beim Polarstern | Balance steht in JSON |
| Keule und Schockstab | betäuben jeden | betäuben die Brüder nicht | Kontrollverlust ist unfair (W-09) |
| Schlag gegen Dinge | trifft alles im Bogen | trifft nur das nächste Prop oder die nächste Kachel | lesbar |
| Ablenkungsflasche | landet sofort am Ziel | fliegt als Geschoss und ist erst beim Aufprall zu hören | sichtbar, was geschieht |
| Niederschlag von hinten | länger bei Schweren und Elite | überall gleich lang | eine Regel statt drei |
| Verdacht im Griff | kann bis zur Entdeckung steigen | höchstens 0,9 | ein begonnener Griff gelingt |
| Feuer im Regen | verlischt | brennt weiter | erste Fassung |
| Schneesturm-Böe | feste Sichtwerte | ein Wert `gustStrength` in `tuning/weather.json`, Vorgabe wie Vorlage | Frage an die Brüder (W-14) |
| Schuss während des Nachladens | gesperrt, bis das Magazin voll ist | ein angebrochenes Magazin schießt weiter und bricht das Nachladen ab | wer angegriffen wird, soll nicht wehrlos sein; am Gefühl zu prüfen |
| Klinge und Wichtel-Bot (`ninja`, `elfbot`) | greifen immer an | wie jede Konzernwache: erst bei Alarm, Provokation oder Sperrbereich | eine Regel für den Konzern, ruhiger (W-10); am Gefühl zu prüfen |
| Verstärkung | jeder dritte Mann ist auf frühen Ebenen eine Drohne | nie Drohnen | zu zweit kamen sie auch in der Vorlage nicht vor |
| Schutzzeit nach Laden in einen Rückfall | gleich | 2 s wie bei jedem Ebenenbeginn statt 3 s | der Spielstand merkt sich keinen Rückfall als Anlass |
| Zwei Verlangsamungen zugleich | die letzte gilt | die stärkere gilt, die längere Dauer auch | ein schwacher Treffer macht niemanden wieder schneller |
| Taste Nachladen | gibt es nicht | T, am Gamepad Steuerkreuz unten; von selbst lädt es wie bisher | reine Hilfe, Frage an die Brüder |
| Ruhezeit bis zum Nachladen | je Waffe | je Bruder; ein Wechsel setzt sie nicht zurück | eine Zahl statt zwei |
| Regen, sternklare Nacht | Sichtwerte draußen und drinnen | wirken nur im Freien auf die Sicht der Gegner; Lärm dämpft der Regen überall | drinnen gibt es kein Wetter |
| Rolle beim Halten der Aktionstaste | der Fortschritt bleibt stehen | er beginnt von vorn | die Rolle ist ein klarer Abbruch |
| Hinweis der Informantin ohne gesuchte Person | nur der Geheimraum | nennt den Träger einer Schlüsselkarte | sie verkauft nie eine leere Auskunft |
| Grundrisse im Turm (Ebene 10, Etagen 1 bis 4) | fünfmal derselbe Grundriss, 28 Figuren je Etage | vier eigene, kleinere Karten mit 6, 8, 9 und 10 Gegnern; niemand kämpft auf den Balkonen | jede Etage soll anders aussehen (W-38) und der Aufstieg ruhig bleiben (W-10) |
| Dach über Lobby und Turm | fragt für das ganze Bild, ob alle drinnen sind | gilt je Figur; sind alle drinnen, klingt das Wetter ganz aus | wer auf dem Vorplatz steht, hat weiter Wetter, sein Bruder in der Lobby nicht |
| Ansteckung durch einen Klon | schwebender Schriftzug | Sprechblase am Aufgestandenen | es gibt hier keine schwebenden Schriftzüge für Zustände |
| Verlassen und Fortsetzen | gab verbrauchte Klon-Chips zurück | verbraucht bleibt verbraucht | der freie Ausweg war eine bekannte Schwäche |
| Wann gespeichert wird | zu Beginn jeder Ebene, aber erst ab Ebene 2 | schon ab dem Beginn von Ebene 1, dazu am Lagerfeuer nach jeder Wahl und bei jedem verbrauchten Klon-Chip | es geht weniger verloren |
| Fortsetzen | würfelt die Karte der Ebene neu aus | dieselbe Karte wie vorher | der Spielstand ist reproduzierbar; Neuladen würfelt keine leichtere Karte |
| Ebene neu starten, Fahndung | behält Sterne und Verfolgungsdruck | beginnt ohne Sterne; die Spielzeit läuft wie in der Vorlage weiter | die Fahndung gehört hier zur Ebene, ein Neustart ist ihr Anfang; Frage an die Brüder |
| Seite im geteilten Bild, Text der Option | "folgt dieser Wahl" | sagt, dass links sitzt, wer links läuft, und die Wahl nur im Zweifel und bei "Immer geteilt" gilt | der alte Text stimmte nicht (W-19) |
| Statistik über alle Läufe | führt auch eine Liste der letzten zehn Läufe | ohne diese Liste | die Vorlage zeigt sie nirgends |
| Umgebung im Kampf | Viertel, Feuer und Neon werden an zwei Stellen hintereinander leiser | nur an einer Stelle (`tuning/audio.json`) | eine Zahl statt zwei |
| Feuer, Neon und Maschinen drinnen | pauschal 55 % leiser | gedämpft nach den Wänden dazwischen | ein Feuer im selben Raum bleibt nah |
| Klangbett nach Jahreszeit, Sonne, Stimmung | viele kleine Faktoren | nur Niederschlag, Sturm, Wind, Schnee, Nebel | kaum hörbar, kaum einstellbar |
| Sirene | Fahndungsmeldung ohne Ort, danach der Streifenwagen mit Ort | eine ohne Ort bei jedem neuen Stern, dazu eine je angekündigter Streife aus deren Richtung | man hört, woher sie kommt; Streifen gehen zu Fuß |
| Hinweise beim ersten Mal | einmal je Lauf | einmal je Lauf, nach einem Neustart des Programms im selben Lauf noch einmal | sie stehen nicht im Spielstand |
| Protokoll einer Partie | nennt auch, auf welchem Weg ein Auftrag gelöst wurde | nennt nur, dass er gelöst wurde | der Kern unterscheidet die Wege nicht |
| Ausprobieren mit `-ebene`, `-raum`, `-content` | schreibt in dieselben Dateien | eigene Dateien `probe_…` für Lauf, Statistik und Protokolle | eine Probe verfälscht keine Partie |
| Schritte, Menütöne, Sprechblasenton | eigene Rechenwege der Vorlage | neu gerechnet (`export/klaenge.py`), Menü leiser, tiefer und weicher | eigene Klänge statt Kopien, ruhiger (W-10) |
| Sprechblasenton | je Ort gesperrt | sehr leise, überall zusammen höchstens alle 0,2 s (`gapEverywhere`) | viele Stimmen zugleich nerven nicht (W-10) |
| Klang der Konzernverstärkung | Tür und Warnton bei der Ankunft | zusätzlich ein Warnton beim Ruf | man hört, dass jemand gerufen wurde; die Sirene gehört der Polizei |

## Anlass, Alarm und Auftritte (Stand 20)
| Was | Vorlage | Remake | Grund |
|---|---|---|---|
| Gang im eigenen Sperrbereich | zählt als Anlass | zählt nicht; Anlass sind Angriff, Alarm, Fahndung oder ein Ruf, bei Gangs mit Revier die Warnung an der Ecke | der Sperrbereich gehört dem Konzern |
| Geschütze | Regel offen | schießen nur bei Alarm oder im Sperrbereich | sie gehören dem Konzern, eine Regel für alle |
| Zeuge eines Todes | greift an | greift nur an, wenn ein Bruder oder Verbündeter schuld ist; sonst sucht er | nur wer etwas getan hat, bekommt Ärger |
| Zielhilfe | nur auf Feinde | auch auf friedliche Ziele eines offenen Auftrags | sie greifen nicht mehr von selbst an und müssen trotzdem zu treffen sein |
| Meldung "Warum greifen sie an" | je Seite höchstens alle 8 s | alle 20 s; der Grund des Alarms ersetzt die des Konzerns | ruhiger (W-10) |
| Vorstellung im End Tower | 1,8 s | 1,6 s wie bei jedem Boss | eine Zahl statt zwei |
| Auftritt, Innehalten | läuft ab | endet beim ersten Treffer oder wenn man in den Boss rollt; das Schild bleibt seine Zeit | niemand steht für Gratistreffer still |
| Auftritt hinter einer Tür | auch dort | nur im selben Raum oder im Freien bei freier Sicht | das Schild soll keinen Versteckten verraten |
| Auftritt, Platz des Schildes | fest | darunter, wenn oben ein Bruder, der Boss oder ein Auftragsziel steht | es verdeckt niemanden |
| Auftritt von MaxTac und Terminator | vorhanden | fehlt, es gibt sie hier nicht | siehe "Fehlt noch" |
| Zielperson unter einem geschlossenen Dach | - | Karte, Wegweiser und Zeichen zeigen die Mitte ihres Hauses | man weiß, wohin, aber nicht, wo sie steht |
| Hack-Rahmen und Wandgespür über Dächern | - | bleiben sichtbar | der Hack braucht Sicht, das Wandgespür ist genau diese Fähigkeit |

## Lagerfeuer, Terminal, Hilfen
| Was | Vorlage | Remake | Grund |
|---|---|---|---|
| Stadtgedächtnis | Werte je Viertel, wirken über alle Läufe | ein Satz Werte je Lauf, liegt im Spielstand | Festlegung der Projektleitung; jeder Lauf erzählt neu |
| Uneinig am Lagerfeuer | die erste Antwort gilt sofort | erst läuft eine kurze Frist zum Umentscheiden, dann gilt die linke Karte | niemand verliert durch einen Fehldruck |
| Frage nach einem Rückfall | kommt erneut | jede Ebene fragt nur, wenn sie zum ersten Mal ansteht | Zurückfallen soll keine Credits bringen |
| Mächtige Gangs | schicken einen eigenen Trupp | ihre Leute haben mehr Leben | W-10: niemand kommt zusätzlich |
| Wissen der Polizei | bestimmt Trupps und Wege | Faktor auf die Fahndung je Tat | dieselbe Richtung ohne mehr Gleichzeitigkeit |
| Freies Geleit | keine Gang-Welle | Gangs mit Revier sind auf der nächsten Ebene freundlich, bis man sie angreift | Wellen gibt es hier nicht |
| Spuren der Antwort | Nachricht, Gesicht, Preisgrund, veränderter Ort, Wärme | Nachricht, Gesicht, Preisgrund | feste Orte und Wärme gibt es hier nicht |
| Preisgrund | immer | nur, wenn der Preis sich wirklich ändert, mit der Antwort, die ihn bewegt | W-19 |
| Frage "Festung" | Polizeifestung | heißt "Wachposten" | Festungen gibt es hier nicht |
| Terminal | sieben Funktionen, Kosten und Zufallsrisiko | fünf: Sensoren, Türen, Geschütze, Ablenkung, Akte; ohne Kosten und Zufall | Blackout und Zellen brauchen eine Festung; Würfeln wäre nicht lesbar |
| Hilfestufe Sanft und Stark, Leben nach dem Aufhelfen | feste Werte 50 und 60 % | Faktor auf den Wert der Klasse | gleiche Wirkung, eine Regel |
| Figuren und Fahrzeuge | laufen teils durch Wagen | der Wagen ist fest; wer im Weg steht, weicht zur Seite | niemand wird überfahren, niemand klemmt |
| N.I.K.O.L.A.U.S., Spirale und Ringe der letzten Phase | 15 Kugeln je Arm alle 0,16 s, Ringe alle 0,75 s | Phase eins 8 alle 0,3 s, letzte Phase 7 alle 0,44 s, Ringe zu 14 Kugeln alle 2,1 s, Reichweite 350 px | höchstens 15 Kugeln zugleich, vorher bis 24 (W-10); dafür mehr Schaden je Kugel (Spirale 18 und 19 statt 14, Ringe 20 statt 18) |
| N.I.K.O.L.A.U.S., Laser | 32 Schüsse alle 0,07 s, Schaden 13 | 21 Schüsse alle 0,11 s, Schaden 19 | wie oben |
| Ebene 5, Karte `e05_v04` | acht Leute an einer Gang-Ecke | fünf an der Ecke, drei als eigener Posten im Süden | höchstens sechs statt neun zugleich im Kampf (W-10) |
| Ebene 5, Karten `e05_v01` und `e05_v05` | acht Leute an einer Gang-Ecke; die zweite Gang gleich neben einem bewachten Haus | fünf an der Ecke, drei als eigener Posten im Süden; die zweite Gang steht südlich des Platzes, weit weg von den Wachen | höchstens sechs statt neun zugleich im Kampf (W-10) |

## End Tower
| Was | Vorlage | Remake | Grund |
|---|---|---|---|
| Spitze | Boss, Nebenauftrag, 12 bis 15 Gegner | nur der Boss und 12 Gegner | ruhiger Aufstieg, ein Ziel (W-10) |
| Aufzugfahrt überspringen | einer genügt | erst, wenn beide es wollen | keiner verpasst das Gespräch |
| Musik im Turm und zu den Enden | eigene Stücke | Namen stehen bereit (`moments` in `music/music.json`); bis ein Stück eingetragen ist, spielt ein vorhandenes | Rechte an den neuen Stücken sind nicht geklärt |
| Alte Spielstände auf Ebene 10 | entfällt | beginnen in der Lobby | die Ebene hat jetzt fünf Etagen |
| Geschenk vom Lagerfeuer, Stadtnachricht | je Etage | nur auf der ersten Etage; zwischen den Etagen keine Rast | der Turm ist ein zusammenhängender Aufstieg |

## Dächer
| Was | Vorlage | Remake | Grund |
|---|---|---|---|
| Dach, wenn drinnen gekämpft wird | bleibt zu | 30 % durchscheinend | man sieht, woher geschossen wird (W-09) |
| Dach an der Tür | öffnet erst im Raum | öffnet schon in der Tür | ein Bruder ist nie verdeckt |
| Dachschnee in der Turmhalle | ja | nein | die Halle ist überdacht |
| Farbe der Dächer | dunkler | heller, jedes Haus mit eigenem festen Ton (`roofs.toneSpread`) | der Weg soll sich vom Dach abheben |
| Leben auf dem Dach | viele kleine Dinge, einige bewegt | je Flügel höchstens ein großes Motiv: Aufbau, Terrasse, Solarfeld oder Schornsteine | ruhig (W-10) und wenige Bilder je Ansicht (W-52) |

## Reise durchs Jahr
| Was | Vorlage | Remake | Grund |
|---|---|---|---|
| Jahreszeit | fest je Ebene | steht als `season` in `Content/floors`; Option "Immer Winter" | die Brüder können den alten Anblick behalten (W-51) |
| Wetterlagen | gemeinsamer Topf mit Gewichten je Jahreszeit | je Jahreszeit ein eigener Kreis von Zuständen, der Winter unverändert | "Immer Winter" gleicht dem Stand davor; Schnee im Sommer meldet schon der Lader |
| Eisnebel, Tauwetter | im Winter | gibt es nicht | der Winter sollte bleiben, wie er war |
| Eisflächen außerhalb des Winters | verschiedene Beläge | überall ein Ölfilm, so rutschig wie das Eis | man erkennt an einer Farbe, dass es rutscht |
| Weihnachtsbaum, Schneemann außerhalb des Winters | teils verschneit | geschmückter Stadtbaum mit Geschenken; Blumenkübel oder Kürbismann | die Wirkung bleibt, Text und Bild passen zur Jahreszeit (W-19) |
| Blüten und Laub in der Luft | viele, auch vor Figuren | wenige, unter allen Figuren, nie in Häusern | Lesbarkeit (W-10), Rechenzeit (W-52) |
| Musik am Stadtbaum, neue Stücke je Jahreszeit | eigene Stücke | Weihnachtslied nur im Winter, sonst die Musik der Ebene | die Rechte an den neuen Stücken sind nicht geklärt |
| Schrittklang | Schneeschritt auch bei dichtem Schneefall auf der Straße; Schankräume klingen drinnen | Schnee knirscht nur auf Schneekacheln, im Winter, unter freiem Himmel; Schankräume klingen nach Holz; Ölfilm klingt nass | man hört, was man sieht; Zuordnung in `tuning/audio.json`, `steps` |
| Spuren ohne Schnee | eigene Spuren | nur bei Regen | ohne Schnee und Nässe bleibt keine Spur |
| Betrunkener Weihnachtsmann außerhalb des Winters | nicht verglichen | kommt nur im Winter, sonst ein anderer Vorfall | Lesbarkeit der Jahreszeit |
| Spielstände von davor | - | laufen im Winter weiter | ein Lauf ändert sich nicht mittendrin |

## Enden und Aussicht

| Was | Vorlage | Hier | Warum |
|---|---|---|---|
| Geheimes Ende | in der Vorlage nicht erreichbar | nie gestritten, Vertrauen der Brüder hoch, Stadt gerettet, mindestens fünf Geheimräume | ein Ende, das niemand sehen kann, ist ein leeres Versprechen (W-19) |
| Letzte Entscheidung | keine gemeinsame | Abstimmung auf der Spitze nach dem Boss, wie am Lagerfeuer; "behalten" wiegt schwerer als eine Lagerfeuerfrage | die Brüder entscheiden das Ende zusammen; ohne sie wären böse Enden fast unerreichbar |
| Offenes Ende | keines | "Neon-Frühling", wenn kein anderes passt | jeder Lauf soll einen Ausgang haben, der stimmt |
| Vorrang | aus Texten erraten | feste Kennung, Reihenfolge in `tuning/endings.json` | prüfbar und einstellbar |
| Aussicht vom Turm | Stadt ringsum | Bildstreifen nördlich des Balkons auf den Etagen 1 bis 4; die Spitze hat keinen Balkon | wenige große Bilder, der Prozessor ist der Engpass |

## Fehlt noch
Was es in der Vorlage gibt und hier noch nicht. Diese Liste ist die einzige Stelle dafür: Wer etwas davon baut, streicht die Zeile; wer
etwas weglässt, trägt es ein. Quelle: Abschnitte SPAETER in `docs/vorlage/`. Was oben mit "fehlt" steht, gehört dazu.

**Welt und Haus**
- Fliegende Drohnen, schwebende Schilder und Leuchtkanten an Dächern; die Minikarte zeigt Innenräume statt geschlossener Häuser.
- Fenster öffnen und durchsteigen.
- Feste Orte je Viertel (Markt, Klinik, Bahnhof, Festung, Schiefer Baum) mit einer Wirkung; Ruheort und Entdeckungsort stehen in den Karten, tun aber nichts.
- Markttreiben, Plakate, Nachrichtentafeln.
- Stadt jenseits der Karte: Häuserblöcke, Lichter und Verkehr hinter dem Rand.
- Verschiedene Fassadenhöhen, abgeschrägte Hausecken, einstellbare Kamera-Neigung, Umsehen mit der Maus.
  Die Kamera-Neigung ist bewusst weggelassen: Auf dem Laptop bleibt dafür keine Reserve (W-52).
- Kleine Stadtdetails: Katze, Figuren hinter Fenstern.
- Karten entstehen nicht neu, es gibt fünf feste je Ebene.
- Eigene Klänge und Musik je Jahreszeit.

**Menschen und Geschichten**
- 15 benannte Bewohner, die die Brüder wiedererkennen.
- Ruf je Viertel; das Stadtgedächtnis gilt für die ganze Stadt.
- Kommentare der Brüder zu Wetter, Nachrichten und Kälte.
- Zuschauer, die bei Vorfällen stehen bleiben.
- Bosse friedlich lösen: verhandeln oder vertreiben. Auch N.I.K.O.L.A.U.S. lässt nicht mit sich reden.
- Eigene Leitfarbe je Etage im End Tower: Die Leitfarbe einer Ebene wird bisher nirgends gezeichnet.
- Belohnung je nach Lösungsweg eines Auftrags.

**Polizei und Vorfälle**
- Fahndung 4 bis 6 mit Großfahndung, MaxTac und Terminator.
- Polizeifestungen mit Gefangenen, Knast und Zellen; dazu Blackout und Zellen am Terminal.
- Polizei, Feuerwehr und Krankenwagen, die mit dem Wagen anrücken.
- Streife ohne Anlass; fremde Schießerei als Vorfall.

**Kampf und Schleichen**
- Frostbund-Kombo: zwei Fähigkeiten kurz nacheinander frieren alles ringsum ein; dazu der Beziehungswert dahinter.
- Nahkampf-Kombo: Der dritte Treffer hintereinander ist stärker.
- Verkleidung, Fesseln, Ergeben, Verhör, Körper tragen und verstecken, Leichenfunde.
- Funk-Kontrolle zwischen Wachen; angeschlagene Schützen gehen in Deckung.
- Helligkeit, Glas und niedrige Deckung als Sichtfaktoren überall.
- Pausen des Rentiers beim Mitkämpfen.
- Spur und Gegenhack des Netzläufers.
- Stiller Moment, der Abklingzeiten verkürzt.

**Bild und Ton**
- Schatten von Wänden im Licht, Atemwolken, Funkeln im Schnee, Lichtstrahlen, Regenringe, Rauch vor dem Lauf je nach Wetter.
- Geräusch-Hinweise als Text.

**Bedienung**
- Bildrate anzeigen, große Karte.
- Textgröße, Größe und Deckkraft der Anzeigen, Feindzeichen wählbar.
- Zweite Tastaturhälfte für den Mitspieler (W-01 verlangt sie nicht).
- Vorschau der Folgen in allen Rückfragen; ausführliche Statistik mit letzten Läufen.

## Texte (W-19)
| Was | Vorlage | Remake | Grund |
|---|---|---|---|
| Zahlen in Beschreibungen | ausgeschrieben | Platzhalter, die den Wert ziehen | Text und Mechanik können nicht auseinanderlaufen |
| EMP-Granate | nannte 20 s für alles | Roboter 5 s, Geschütze und Kameras 20 s | der alte Text stimmte nicht |
| Beschreibungen von Waffen, Implantaten, Items | teils ungenau | nach der wirklichen Mechanik berichtigt | W-19 |
| "Keycard" | englisch | Schlüsselkarte | W-08 |
| ae, oe, ue | teils Ersatzschreibung | echte Umlaute | W-08 |
| Drei Zeilen mit Ziffern in Intro und Sprüchen | feste Ziffern | ohne Ziffer oder mit Platzhalter | gleiche Regel für alle Texte |
| Ein Satz am Lagerfeuer | nennt eine persönliche Angabe | neutral | W-29 |
| Namen der Helden | aus der Vorlage | Kai und Milo | W-29 |
