# WUENSCHE - Wünsche und Regeln der Brüder

Stand: 2026-12-26. Herkunftsnachweis zu den Einzeilern in AGENTS.md. Neues Dauerhaftes sofort sinngemäß mit Datum eintragen, nie als Zitat; Überholtes nicht umschreiben, sondern als abgelöst kennzeichnen.

Lesehilfe: Alle Daten 2026, Ortszeit. **Chat** = Nachricht der Brüder, sinngemäß wiedergegeben, nie Zitat. **Dialog** = Antwort im Rückfrage-Dialog vom 24.12. 17:55. **Feedback** = verdichtet aus dem Feedback der Spielabende (P1 = nach Partie 1, 24.12. 21:00; P2 = nach Partie 2, 23:23), nie Zitat. **Leitung** = vom Leitagenten gesetzt, von den Brüdern nicht ausdrücklich bestätigt, durchgehend so gehandhabt. Status: gilt / gilt, offen (noch nicht erfüllt) / abgelöst durch W-xx. E-Nummern: `entscheidungen/`.

## 1 Spielform (Grundauftrag, 24.12.)

### W-01 (gilt) Koop für genau zwei an einem PC: einer mit Tastatur und Maus, einer mit einem Controller
Chat 17:52, erste Nachricht: Es gibt nur einen Controller und eine Tastatur; einer spielt mit der Tastatur, der andere mit dem Controller, im Splitscreen oder auf einem gemeinsamen Bild, an einem PC. Dialog: dynamisch, ein Bild, das sich bei Trennung teilt.

### W-02 (gilt) 2D von oben mit 3D-Anmutung; Texturen und Figuren detailliert
Chat 17:57: Eine 2D-Welt mit einzelnen Elementen, die wie 3D wirken; Texturen und Figuren detailliert. Zuvor 17:52: 2D, weil 3D zu viel Entwicklungsaufwand wäre. Dialog: Top-Down.

### W-03 (gilt) Natives PC-Spiel in Python, kein Browser-Spiel; Bibliotheken erlaubt
Chat 17:57: Nicht unbedingt im Browser, weil ein direkt auf dem PC laufendes Spiel besser werden dürfte; Vorschlag Python, Bibliotheken für bessere Grafikeffekte sind willkommen. Anlass: Der erste Plan des Agenten war ein Browser-Spiel (E-0005).

### W-04 (gilt) Ein eigenes Spiel, keine Kopie; Vorbilder Streets of Rogue und Broforce
Chat 17:52: Streets of Rogue mögen die Brüder am meisten, Broforce darf mit einfließen. Konzepte dürfen als Anregung dienen, das Ergebnis soll etwas Eigenes sein.

### W-05 (gilt) Ein richtiges Spiel mit Tiefe, Überraschungen und Easter Eggs
Chat 17:52: Das Spiel soll überraschen und beeindrucken, Tiefe haben und ein paar Easter Eggs enthalten.

### W-06 (gilt) Cyberpunk im Winter: düster, aber mit Hoffnung und sehr schönen Momenten
Dialog, eigene Eingabe statt des angebotenen Weihnachts-Themas: Cyberpunk mit Winter und Schnee. Chat ca. 18:05: Düsteres Cyberpunk-Setting, in dem man trotzdem Hoffnung spürt und sehr schöne Momente erlebt. Weihnachten ist Beiwerk.

### W-07 (gilt) Die Helden sind zwei Brüder, den Besitzern nachempfunden und cool gestaltet
Chat ca. 18:05: Zwei Brüder als Hauptfiguren, und zwar coole. Wie sie aussehen, steht nur als Figuren in `sprites_chars.py`. Die Namen Kai (der Große, `big`) und Milo (der Kleine, `small`) wählte die Leitung; die Brüder haben sie nicht geändert. Klassen sind Ausrüstung, keine eigenen Figuren.

### W-08 (gilt) Alles auf Deutsch: Antworten an die Brüder und alle Texte im Spiel
Alle Nachrichten der Brüder sind deutsch; von Anfang an so gehandhabt.

## 2 Spielgefühl

### W-09 (gilt) Herausfordernd, aber nicht unfair
Dialog, eigene Eingabe statt der angebotenen Stufen „Roguelite fair“ oder „Roguelite hart“.

### W-10 (gilt) Das ganze Spiel ist ruhig und lesbar: schwerer ja, hektischer nie
Chat 21:17: Nicht nur die frühen Ebenen, das gesamte Spiel soll weniger hektisch sein; schwerer darf es werden. Ausformung (Leitung): Schwierigkeit über Gegner-Leben, Panzerung, Schadensarten, Stellung und Entscheidungen, nie über Tempo, Kugelhagel oder viele gleichzeitige Dinge. Ein Spieler sieht immer, was ihn bedroht, und hat Zeit zu reagieren, auf jeder Ebene und bei beiden Bossen. Im Zweifel gewinnt die ruhigere Variante. P2: Das langsamere Spiel wurde gelobt.

### W-11 (gilt) Das Waffensystem ist das Kernstück
Chat ca. 18:15: Ein durchdachtes Waffensystem ist sehr wichtig und ein großer Teil des Spiels: viele verschiedene Waffen mit coolen, einzigartigen Effekten, manche gegen bestimmte Gegner stärker; dazu Nahkampfwaffen, Schwerter und Cyber-Modifikationen zum Aufheben.

### W-12 (gilt) Waffen müssen Spaß machen: zu starke gezielt entschärfen, nie langweilig oder schwach machen
Feedback P1 und P2. Anlass: Flammenwerfer, später Polarstern und Kettensäge waren übermächtig; mehr Schwierigkeit ja, aber nicht auf Kosten der Waffen (E-0056).

### W-13 (gilt) Gegner tragen eigene Mods; dazu Cyberpsychos
Chat ca. 18:15: Manche Gegner sind durch Modifikationen stärker; andere haben eine Cyberpsychose und sind verrückt, extrem stark und unberechenbar. W-10 geht vor: "unberechenbar" darf nicht "hektisch" werden (E-0040).

### W-14 (gilt) Wetter ist cinematisch, wechselt in durchdachtem Rhythmus und bewirkt spürbar etwas
Chat ca. 18:10: Cinematische Wettereffekte (Regen, Sturm, Schnee, auch Sonne und Wolken), die sich dynamisch abwechseln; der Rhythmus soll durchdacht sein, die Pausen dazwischen nicht zu lang. P1: Ein Schneesturm darf die Sicht zeitweise stark nehmen. Ungefragt: Der Ruhe-Durchgang hat die Böe gemildert (E-0043); ob die Brüder sie wieder stärker wollen, ist offen.

### W-15 (gilt) Guter Soundtrack mit eigener Musik je Gebiet, aber Nebensache; die Stücke erzeugen die Brüder selbst
Chat ca. 18:30: Jede Ebene bekommt eigene Musik, das ist aber eine Nebensache für den Schluss. Der Agent liefert sieben Suno-Prompts, die Brüder erzeugen daraus die MP3-Dateien; Umgebungsklänge baut der Agent selbst ein. Ablage in `music/` (E-0015). Die Stücke sind mit einem Suno-Pro-Abo erstellt (Chat 26.12.).

### W-16 (gilt) Kompakt, aber mit Substanz: 2 bis 4 Stunden Spielzeit; Durchspielen soll etwas bringen
Chat 17:52: Kompakt, soll aber Spaß machen und genug zu spielen bieten; Spielzeit 2 bis 4 Stunden. P2: Speicherstände und Statistiken. Ein Durchlauf dauerte 64 und 49 Minuten; Spielzeit entsteht über Wiederholung (E-0057).

## 3 Qualität

### W-17 (gilt) Keine Fehler abliefern: vor jeder Übergabe testen und validieren
Chat 17:52: Keine Fehler, keine Bugs; testen, validieren und sicherstellen, dass es gut spielbar ist. Verhältnis zu W-23 (Deutung der Leitung): Tempo gilt für Ergebnisse, auf die die Brüder warten; Prüfung im Hintergrund hat sie nie gestört.

### W-18 (gilt) Jeder Bericht trennt, was geprüft ist (und wie) und was nicht
Leitung, seit 24.12. Grund: Kein Agent hat das Spiel je gespielt, einen Ton gehört oder `main.py` im sichtbaren Fenster gestartet; nur so wissen die Brüder, was sie selbst prüfen müssen.

### W-19 (gilt) Jeder deutsche Beschreibungstext im Spiel ist ein Versprechen und muss wahr sein
Leitung, nach einem Audit am 24.12. (18 Texte stimmten nicht). Bevorzugt den Code reparieren; nur wenn die Mechanik unvernünftig wäre, den Text ändern (bisher einmal: Abrissbirne, weil ein Schadensring die Waffe still verstärkt hätte). Mechanik und Text im selben Schritt ändern.

### W-20 (gilt) Balance folgt echten Partien der Brüder und dem Protokoll, nicht Bot-Zahlen
Leitung, 24.12. 19:39. Der Bot zielt perfekt, spielt ohne Taktik und weicht nie aus; seine Zahlen sind Gegenprobe, kein Urteil.

## 4 Zusammenarbeit

### W-21 (gilt) Der Hauptagent leitet die Programmierung selbst; Subagenten für Kreatives und Aufwendiges
Chat 17:52: Der Hauptagent leitet die Programmierung und nutzt Subagenten für besonders kreative oder aufwendige Teile.

### W-22 (gilt) Kurze Überblicke, keine langen Berichte
Chat ca. 18:00: Nach einer Stunde nur ein kurzer Überblick, was erreicht ist und wie das Spiel ist. Die Dreiteilung "drin / nicht drin / neue Tasten und Optionen" stammt von der Leitung: Neue Tasten werden sonst nicht gefunden (in Partie 1 benutzte niemand eine Klassen-Fähigkeit).

### W-23 (gilt) Warten die Brüder auf ein sichtbares Ergebnis, zählt Tempo
Chat 24.12. abends: mehrfach nach der Dauer gefragt, einmal um mehr Tempo gebeten, den langen Trailer-Lauf abgebrochen. Anlass: Für den Trailer waren 40 bis 50 Minuten angesagt; ein Schnellschnitt war in rund 12 Minuten fertig und wurde angenommen. Folge: in Minuten etwas Brauchbares liefern, Dauer ehrlich ansagen, lange Mehr-Agenten-Läufe nur, wenn sie nichts blockieren. "Ergebnisse, auf die sie warten" ist eine Deutung der Leitung.

### W-24 (gilt) Bei größeren Vorhaben nennen die Brüder das Ziel und lassen den Weg offen
Chat 25.12. 11:16: Beschrieben wird das Ziel, nicht der Weg; der Agent soll das Ziel herausfinden und mit bewährten Systemen anderer abgleichen. Konkret Genanntes bleibt verbindlich.

### W-25 (gilt) Spielende Brüder werden nie gestört
Leitung, in allen Aufträgen ab 24.12. 19:05. Läuft eine Partie auf demselben Rechner: nur Protokolle und Code lesen, nichts starten. Sonst, solange die Brüder am Rechner sind oder gleich spielen wollen: kein sichtbares Fenster, kein Ton, keine schweren Tests; höchstens ein Python-Prozess je Agent, Läufe unter etwa 90 Sekunden; den vollen `tools_sim.py` fährt nur, wer allein im Code ist. Ein Agent beendet nur selbst gestartete Programme. Grund: Die Brüder spielten am selben Laptop mit 1 bis 1,4 GB freiem Arbeitsspeicher; Tests ließen das Spiel ruckeln, ein Fenster nimmt den Fokus. Auf einem anderen Rechner mit den Brüdern neu klären.

### W-26 (gilt) Gebaut und gespielt wird nie gleichzeitig im selben Ordner
Leitung, ab 24.12. 21:10. Wird im Hauptordner gebaut, spielen die Brüder die letzte gesicherte Kopie (`stabil_vN/start.bat`, E-0023). Wird der Hauptordner gespielt, ändert dort niemand etwas; Korrekturen entstehen daneben und werden nach Spielende getestet übernommen. Kurz vor einer Partie nur die sichersten, geprüften Korrekturen. Startsignal erst nach bestandenem Abschlusstest. Mit Git ändert sich das Mittel, nicht die Regel.

### W-27 (gilt) Der Agent beobachtet echte Partien über das eingebaute Protokoll und wertet sie aus
Chat 19:44 und 19:45: Der Agent soll die Partie zur Analyse beobachten, möglichst von innen, wenn das schnell einbaubar ist. Protokoll je Spielstart in `logs/` (E-0021).

## 5 Privatsphäre

### W-28 (gilt) Die Sprach-Transkripte der Spielabende sind privat
Anordnung der Brüder. Nur lokal und nur für dieses Spiel auswerten, nie wörtlich zitieren, nie im Projekt oder einem Repository ablegen, nie in andere Dienste geben. Ins Projekt kommt nur verdichtetes Spiel-Feedback.

### W-29 (gilt) Name, E-Mail-Adresse und Projekt der Besitzer sind privat; Commit und Push nur auf ausdrückliche Bitte
Im Projekt stehen keine Klarnamen, E-Mail-Adressen, absoluten Benutzerpfade oder andere persönliche Angaben und nichts aus anderen Projekten; Aussagen der Brüder nur sinngemäß. Das Repository ist seit dem 26.12. öffentlich: auch in Commit-Texten nichts Privates und keine Links zu Claude-Sitzungen (Chat 26.12.). Ausformung (Leitung): vor allem, was nach außen geht oder schwer umkehrbar ist, erst fragen. Das gilt auch für lokale Commits: Das Gedächtnis-Konzept sah sie nach jedem abgeschlossenen Schritt vor, ausdrücklich gewünscht haben die Brüder das nicht (Frage in STAND.md).

## 6 Projekt und Weitergabe (25.12.)

### W-30 (gilt) Das Projekt hat ein Gedächtnis
Chat 25.12. 11:16: Programmieragenten und neue Chats sollen ihr Wissen behalten: Vorgaben, Verlauf und Gelerntes. Kontext soll nicht verloren gehen. Umsetzung: E-0061.

### W-31 (gilt) Der zweite Bruder öffnet den Ordner auf seinem Rechner, und Claude kann sofort arbeiten
Chat 25.12. 11:16: Öffnet der andere Bruder das Projekt bei sich, soll Claude den wichtigsten Kontext haben und direkt arbeiten können.

### W-32 (gilt) Das Wissen wird verdichtet; Markdown ist die Basis, anderes höchstens Ergänzung
Chat 25.12. 11:16: Von der großen Menge an Agenten-Ausgaben ist nur wenig wichtig; das wird verdichtet, mindestens in Markdown-Dateien. Andere Systeme sind als Ergänzung denkbar.

### W-33 (gilt) Alles zum Weiterarbeiten liegt im Projektordner; keine Anbindung an eine Cloud
Chat 25.12. 11:16: Alles liegt im Projekt, keine Bindung an eine Cloud, damit jederzeit weitergearbeitet werden kann. Einzige Ausnahme seit 26.12.: GitHub (W-46); jeder Klon bleibt vollständig.

### W-34 (gilt) Git wird eingeführt
Chat 25.12. 11:16. Das Einrichten im Projektordner haben die Brüder am 25.12. 11:45 mit freigegeben (siehe "Abgelöste und einmalige Aussagen"). Seit dem 25.12. abends ist der Projektordner ein lokales Repository (E-0062, E-0069). Aktuell: STAND.md.

### W-35 (gilt) Das Spiel wird als Datei weitergegeben und läuft auf einem anderen PC ohne Installation
Feedback P2 (E-0047). Am 25.12. abends als ZIP weitergegeben (E-0069). Das war ein Einzelauftrag, keine Dauererlaubnis zum Hochladen.

### W-46 (gilt) GitHub ist das gemeinsame Repository; schreiben dürfen nur die Brüder
Chat 26.12.: Ein öffentliches Repository, mit mehreren Zweigen; vorher persönliche Angaben und Chat-Zitate entfernen. Es startet privat (E-0070).

### W-47 (gilt, offen) Das Spiel soll auch auf anderen Geräten laufen: Android und Web
Chat 26.12.: Ein Bruder arbeitet an einer Android-Fassung; eine Web-Fassung soll Versionen direkt spielbar und teilbar machen. Das PC-Spiel bleibt die Hauptfassung (W-03). Ob Grafikeffekte, Klang und Tempo im Browser reichen, ist ungeprüft.

## 7 Dauerhafter Geschmack aus den Spielabenden (alles Feedback, keine Zitate)

### W-36 (gilt) Was den Brüdern gefallen hat, darf bei Umbauten nicht schlechter werden
Schutzliste P2: nähere Kamera; langsamerer, lesbarer Kampf (Ansagen, langsame Gegnerkugeln, wenige gleichzeitige Angreifer); Design, Details und Licht; spürbar unterschiedliche Gebiete; Deckung hinter Autos; verriegelte Türen, die Werkzeug brauchen; automatisches Nachladen; Netzläufer-Aufwertung; Splitscreen, der der Trennrichtung folgt; Fahndungssterne früher nur je Ebene, ersetzt durch W-46; Zombie-Tanks; Bars und Clubs mit Gesprächspartnern; Kurier-Dash. Schon P1: Lagerfeuer-Szene, Musik, beide Bosse, Wände einreißen, Automaten (Urteil damals 7 von 10).

### W-37 (gilt) Die Lagerfeuer-Szene ist der Maßstab für Stimmung; die Ebenen sollen genauso stark wirken
P1.

### W-38 (gilt, offen) Jedes Gebiet hat einen eigenen Look, jede Ebene eine eigene Form und Größe; das Finale spielt in einem hohen Turm
P1 und P2 (auch gangartige Ebenen, eine Ebene als Eingang in den Turm, mehr Gebäudearten statt gleicher Kästen). Umgesetzt in Runde 2 und 3 (E-0052). Offen: neue Gebäudearten und Themen-Details je Ebene.

### W-39 (gilt) Die Kamera ist nah, der Zoom einstellbar; das HUD verdeckt nie einen Bruder, den Aufzug oder ein Ziel
P1 (alles zu klein; Aufzug und Ecken unter dem HUD). Umgesetzt: Zoom (E-0027), Kamera über den Kartenrand, HUD blendet ab, statt zu verdecken.

### W-40 (gilt) Der Splitscreen ist ruhig, eindeutig und einstellbar; das Spiel hält dabei nie an
P1 (abrupter Wechsel, im Bosskampf ständiges Umschalten) und P2: weicher Übergang, sofort klar, welche Hälfte wem gehört; einstellbar sind Modus, Übergangstempo, Zoom im Split und Sitzplatz. Der Sitzplatz (wer links, wer rechts) war in P2 der wichtigste Punkt. Umgesetzt: E-0028, E-0048. Teilung oben/unten: erwogen, ein Bruder skeptisch, nicht gebaut.

### W-41 (gilt) Treffer haben Gewicht; die Controller-Vibration wird dabei nicht stärker
P1: Gegner reagieren sichtbar, Effekte und Klänge sind deutlich. Im Ruhe-Durchgang wieder etwas gedämpft, weil W-10 vorgeht.

### W-42 (gilt, offen) Überlegtes, ruhiges Vorgehen lohnt sich; nicht alles lässt sich durch Zerstören lösen
P1; mehr Zerstörbares nur mit dem jeweils richtigen Werkzeug. Umgesetzt: verriegelte Türen (E-0030), Boni für leises Vorgehen. Offen: mehr zerstörbare Objekte.

### W-43 (gilt) Die Welt lebt, bleibt aber im Hintergrund; Polizei kommt verlässlich und sichtbar, nie als Dauerzustand
P1 und P2 (Live-Ereignisse, Polizeikolonnen, große Gangs, Gangkriege; Polizei bei Verbrechen alle paar Minuten). Umgesetzt in Runde 2 und 3 (E-0043).

### W-44 (gilt, offen) Orte sind nützlich, Reden bringt Vorteile, friedliches Vorgehen wird belohnt, Geld braucht lohnende Ziele
P1 und P2. Gemessen: rund 3500 Credits blieben in Partie 1 übrig, 3328 in Partie 2 bei nur fünf Käufen. Runde 3 baute Geldziele; ob sie locken, zeigt die nächste Partie.

### W-45 (gilt, offen) Cyber-Mods sind selten und besonders, kommen nie doppelt, und es soll mehr verschiedene geben
P1. Der Zielwert 4 bis 6 Funde je Durchlauf stammt von der Leitung (gemessen 15 und 11). Dubletten behoben, Fundraten zweimal gesenkt. Offen: mehr verschiedene Mods (`data.MODS` hat 20, geprüft 2026-12-25).

### W-46 (gilt) Polizei: langsame Sterne bis sechs, MaxTac, Festungen und Knast-Chaos
Getippt 2026-12-26: Sterne langsamer, maximal sechs; bei sechs jagt MaxTac die Brüder wie Cyberpsychos, mit Terminator-Polizei. Jede Ebene minus zwei Sterne. Unter fünf Sternen kennt die Polizei die Position nicht dauerhaft, sondern Patrouillen und Razzien suchen. Nach vier oder mehr Sternen erscheinen in der nächsten Ebene riesige Polizei-Festungen mit Terminator-Wachen und Hochsicherheits-Knast. Gefangene Cyberpsychos befreien hilft gegen die Station; wer sie danach nicht tötet, riskiert ihre Flucht und Chaos auf der Ebene. Festungen sind sehr bedrohlich, düster, cyberpunk-modern und dystopisch, mit Horror-Räumen wie Knast und Folterkammer, kurzer Sichtdistanz und automatischem Nahzoom der Kamera.

### W-47 (gilt) Taktisches Hacking, Singleplayer, Grafik/Atmosphäre, Jahreszeiten
Getippt 2026-12-26: Hacking deutlich taktischer, auch unbemerkt in Festungen: Kameras, Sensoren, Türen, Alarme, Patrouillen-Routen, Drohnen/Türme, falsche Signale, Stromausfall, Knast-Schlösser, Kosten, Cooldowns, Entdeckungsrisiko, Gegenmaßnahmen und Koop-Taktik. Gesamtes Spiel auch Singleplayer: kein zweiter Spieler erforderlich, Balance und Klon-Chips solo angepasst, Auswahl klar. Grafik drastisch besser, aber Presets Niedrig/Mittel/Hoch/Ultra und Einzeloptionen für Licht, Schatten, Partikel, Neon/Reflexionen, Sichtdistanz, Nachbearbeitung, Render-Skalierung und Atmosphäre, gespeichert. Atmosphäre dystopisches Cyberpunk mit Neon, Wetter, Viertel-Licht, Festungs-Horror und Stadtleben, lesbar und skalierbar. Vor Spielstart Jahreszeiten Winter/Frühling/Sommer/Herbst plus Dynamisch; Dynamisch lässt Jahre vergehen, mit Wetter, Licht, Stadt, Dialogen und überspringbaren Story-Animationen zwischen Leveln.

### W-48 (gilt) Cyberpsychos gefährlicher, pre-baked 2.5D statt Raytracing
Getippt 2026-12-26: Cyberpsychos sollen deutlich gefährlicher für Bewohner werden und etwas stärker im 1v1 mit speziellen Fähigkeiten. Grafik mehr 3D als 2.5D-Gefühl, aber lieber wunderschöne pre-baked Lichtstimmung statt Raytracing: vorberechnetes Licht, Schatten, Neon-Glow, Reflexions-Andeutungen, Jahreszeiten- und Viertel-Look, Festungs-Horror und Tiefe als stimmiges Gesamtbild, lesbar und mit Grafik-Optionen skalierbar.

### W-49 (gilt) Stadtgedächtnis, belebte dynamische Welt, Atmosphäre maximal
Getippt 2026-12-26: Neuartige spannende Ideen einbauen und Atmosphäre auf neues Level heben, noch mehr als geplant, Welt viel belebter und dynamischer. Stadtgedächtnis in neuen Durchgängen erinnert an den letzten Durchgang: Plakate, Händler, Patrouillen, Hintertüren, Festungs-Folgen, gerettete oder verlorene Bewohner, Cyberpsycho-Chaos und Ruf bleiben sichtbar, ohne unfair zu werden. Dazu Polizei-Funk als Text, Hacking-Vorbereitung, Festungs-Übernahme mit Folgen, Jahreszeiten-Ereignisse, Cyberpsycho-Persönlichkeiten, pre-baked Licht-Dramaturgie je Viertel, stille Momente, Bewohner-Routinen, Märkte, Drohnen, Ereignisse, Reaktionen auf Fahndung/Cyberpsychos/Jahreszeiten/Stadtgedächtnis und Wetter mit Folgen. Alles stimmig und wunderschön, Grafik-Optionen respektieren, Singleplayer und Koop.

## Feedback-Punkte ohne eigene Kennung, die nicht erledigt sind
Erledigte Punkte sind im Code umgesetzt. Runde 3 hatten die Brüder am 25.12. noch nicht gespielt.
- P1: Fähigkeiten cooler (Runde 2: Fernhack, Tarnung, Sprunghieb; Kurier, Brecher, Straßendoc, Feuerwerker unverändert) · Flammenwerfer zündet rote Fässer nicht (Verbleib unklar, am Code prüfen) · Maus verließ das Fenster (in Runde 2 behoben, von Agenten nie im echten Fenster geprüft).
- P2: Nahkampf ging einmal nicht (Ursache ungeklärt) · Kurier-Fähigkeit spät verstanden (Runde 3: Erklärtexte, ungespielt).

## Abgelöste und einmalige Aussagen
- 24.12. 17:52: anderthalb Stunden Zeit für das Spiel. Abgelöst ca. 18:00: eine Stunde Entwicklung, dann spielen.
- 24.12. 17:52: Gespielt wird wahrscheinlich nur an diesem Abend. Abgelöst durch W-30, W-31, W-35.
- 24.12. 19:09: Trailer und ein Suno-Prompt dazu. Erledigt, abgenommen 19:35.
- 25.12. 11:16: Stand der Technik recherchieren, alle Chats einmal auswerten, daraus eine Wissensbasis aufbauen. Erledigt mit Recherche, Konzept und Grundstock dieses Gedächtnisses.
- 25.12. 11:45: Freigabe, das Projektgedächtnis mit genau der Teileliste aus E-0061 anzulegen und das Git-Repository im Projektordner einzurichten. Angeboten war, den Hook wegzulassen; die Brüder haben ihn nicht abgewählt.
- 25.12. 12:25: Arbeit anhalten. Einmalig; Runde 3 und der Gedächtnis-Aufbau wurden später fortgesetzt.

## Unklare Äußerungen (keine Regel daraus ableiten)
- Token-Verbrauch (24.12. 17:52): Die Leitung verstand die Äußerung als Wunsch, sparsam zu sein; sicher ist das nicht. Bei Bedarf nachfragen.
- Ob die Brüder große Mehr-Agenten-Läufe ausdrücklich wollen, ist nicht belegt. W-23 geht vor.
