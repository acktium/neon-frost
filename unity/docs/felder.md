# Alle Felder der Inhaltsdateien

ERZEUGT mit `Tools fields`. Nicht von Hand ändern: Die Angaben stehen beim Lesen des Feldes im Code.

## Auftragsart destroy

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `prop` | Verweis | Kennung aus props | ja | Art der Ziele |

## Auftragsart free

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `captive` | Verweis | Kennung aus enemies | ja | Art der Figur |

## Auftragsart hunt

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `faction` | Auswahl | civil, gang, corp, law, psycho | ja | gesuchte Seite |
| `count` | ganze Zahl | 1 bis 50 | ja | so viele auf jeden Fall |
| `floorsPerExtra` | ganze Zahl | 1 bis 10 | ja | je so viele Ebenen einer mehr |

## Auftragsart interact

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `prop` | Verweis | Kennung aus props | ja | Art des Ziels |
| `raisesAlarm` | Ja/Nein | true oder false | ja | löst beim Abschluss Alarm aus |

## Auftragsart kill

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `targetHealthFactor` | Kommazahl | 1 bis 5 | ja | Lebensfaktor des Ziels |
| `targetAffixes` | Verweis-Liste | 1 bis 7 Kennungen aus affixes | ja | mögliche Implantate des Ziels |

## Bossangriff bomb_carpet

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `weight` | ganze Zahl | 1 bis 10 | ja | Gewicht bei der Auswahl |
| `mayRepeat` | Ja/Nein | true oder false | nein, sonst false | darf zweimal nacheinander kommen |
| `minDistancePx` | Kommazahl | 0 bis 2000 | nein, sonst 0 | kleinste Entfernung zum Ziel für diesen Angriff in Pixeln |
| `maxDistancePx` | Kommazahl | 0 bis 2000 | nein, sonst 2000 | größte Entfernung zum Ziel für diesen Angriff in Pixeln |
| `announceSeconds` | Kommazahl | 0,1 bis 5 | ja | sichtbare Ansage, bevor etwas geschieht in Sekunden |
| `recoverySeconds` | Kommazahl | 0 bis 10 | ja | Erholung danach: Der Boss steht still und ist angreifbar in Sekunden |
| `rows` | ganze Zahl | 1 bis 6 | ja | Reihen |
| `bombsPerRow` | ganze Zahl | 1 bis 8 | ja | Geschenke je Reihe |
| `firstRowPx` | Kommazahl | 0 bis 600 | ja | Abstand der ersten Reihe zum Boss in Pixeln |
| `rowGapPx` | Kommazahl | 50 bis 400 | ja | Abstand der Reihen in Pixeln |
| `bombGapPx` | Kommazahl | 50 bis 500 | ja | Abstand der Geschenke in einer Reihe in Pixeln |
| `fuseSeconds` | Kommazahl | 0,5 bis 5 | ja | Zünder der ersten Reihe nach der Ansage in Sekunden |
| `fuseStepSeconds` | Kommazahl | 0 bis 2 | ja | späterer Zünder jeder weiteren Reihe in Sekunden |
| `radiusPx` | Kommazahl | 20 bis 200 | ja | Radius jedes Einschlags in Pixeln |
| `damage` | Kommazahl | 1 bis 200 | ja | Schaden je Einschlag |

## Bossangriff bullet_ring

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `weight` | ganze Zahl | 1 bis 10 | ja | Gewicht bei der Auswahl |
| `mayRepeat` | Ja/Nein | true oder false | nein, sonst false | darf zweimal nacheinander kommen |
| `minDistancePx` | Kommazahl | 0 bis 2000 | nein, sonst 0 | kleinste Entfernung zum Ziel für diesen Angriff in Pixeln |
| `maxDistancePx` | Kommazahl | 0 bis 2000 | nein, sonst 2000 | größte Entfernung zum Ziel für diesen Angriff in Pixeln |
| `announceSeconds` | Kommazahl | 0,1 bis 5 | ja | sichtbare Ansage, bevor etwas geschieht in Sekunden |
| `recoverySeconds` | Kommazahl | 0 bis 10 | ja | Erholung danach: Der Boss steht still und ist angreifbar in Sekunden |
| `rings` | ganze Zahl | 1 bis 5 | ja | Ringe |
| `ringGapSeconds` | Kommazahl | 0,3 bis 3 | ja | Abstand zweier Ringe in Sekunden |
| `bulletsPerRing` | ganze Zahl | 3 bis 24 | ja | Kugeln je Ring |
| `projectileSpeedPxPerSecond` | Kommazahl | 50 bis 1000 | ja | Tempo der Kugeln in Pixeln je Sekunde |
| `projectileRangePx` | Kommazahl | 50 bis 2000 | ja | Flugweite der Kugeln in Pixeln |
| `projectileRadiusPx` | Kommazahl | 1 bis 20 | ja | Trefferradius der Kugeln in Pixeln |
| `damage` | Kommazahl | 1 bis 200 | ja | Schaden je Kugel |
| `damageType` | Auswahl | kinetic, energy, shock, fire, cryo, explosive, blade, blunt, tranq | ja | Schadensart |

## Bossangriff bullet_spiral

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `weight` | ganze Zahl | 1 bis 10 | ja | Gewicht bei der Auswahl |
| `mayRepeat` | Ja/Nein | true oder false | nein, sonst false | darf zweimal nacheinander kommen |
| `minDistancePx` | Kommazahl | 0 bis 2000 | nein, sonst 0 | kleinste Entfernung zum Ziel für diesen Angriff in Pixeln |
| `maxDistancePx` | Kommazahl | 0 bis 2000 | nein, sonst 2000 | größte Entfernung zum Ziel für diesen Angriff in Pixeln |
| `announceSeconds` | Kommazahl | 0,1 bis 5 | ja | sichtbare Ansage, bevor etwas geschieht in Sekunden |
| `recoverySeconds` | Kommazahl | 0 bis 10 | ja | Erholung danach: Der Boss steht still und ist angreifbar in Sekunden |
| `arms` | ganze Zahl | 1 bis 5 | ja | Arme |
| `turnDegreesPerSecond` | Kommazahl | 5 bis 180 | ja | Drehung in Grad je Sekunde |
| `shotsPerArm` | ganze Zahl | 1 bis 40 | ja | Kugeln je Arm |
| `shotGapSeconds` | Kommazahl | 0,05 bis 1 | ja | Abstand der Kugeln eines Arms in Sekunden |
| `projectileSpeedPxPerSecond` | Kommazahl | 50 bis 1000 | ja | Tempo der Kugeln in Pixeln je Sekunde |
| `projectileRangePx` | Kommazahl | 50 bis 2000 | ja | Flugweite der Kugeln in Pixeln |
| `projectileRadiusPx` | Kommazahl | 1 bis 20 | ja | Trefferradius der Kugeln in Pixeln |
| `damage` | Kommazahl | 1 bis 200 | ja | Schaden je Kugel |

## Bossangriff chain_pull

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `weight` | ganze Zahl | 1 bis 10 | ja | Gewicht bei der Auswahl |
| `mayRepeat` | Ja/Nein | true oder false | nein, sonst false | darf zweimal nacheinander kommen |
| `minDistancePx` | Kommazahl | 0 bis 2000 | nein, sonst 0 | kleinste Entfernung zum Ziel für diesen Angriff in Pixeln |
| `maxDistancePx` | Kommazahl | 0 bis 2000 | nein, sonst 2000 | größte Entfernung zum Ziel für diesen Angriff in Pixeln |
| `announceSeconds` | Kommazahl | 0,1 bis 5 | ja | sichtbare Ansage, bevor etwas geschieht in Sekunden |
| `recoverySeconds` | Kommazahl | 0 bis 10 | ja | Erholung danach: Der Boss steht still und ist angreifbar in Sekunden |
| `lockSeconds` | Kommazahl | 0 bis 5 | ja | Zeitpunkt in der Ansage, ab dem die Richtung feststeht in Sekunden |
| `lengthPx` | Kommazahl | 50 bis 1000 | ja | Länge der Kette in Pixeln |
| `halfWidthPx` | Kommazahl | 5 bis 100 | ja | Trefferbreite nach jeder Seite in Pixeln |
| `damage` | Kommazahl | 1 bis 200 | ja | Schaden |

## Bossangriff charge

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `weight` | ganze Zahl | 1 bis 10 | ja | Gewicht bei der Auswahl |
| `mayRepeat` | Ja/Nein | true oder false | nein, sonst false | darf zweimal nacheinander kommen |
| `minDistancePx` | Kommazahl | 0 bis 2000 | nein, sonst 0 | kleinste Entfernung zum Ziel für diesen Angriff in Pixeln |
| `maxDistancePx` | Kommazahl | 0 bis 2000 | nein, sonst 2000 | größte Entfernung zum Ziel für diesen Angriff in Pixeln |
| `announceSeconds` | Kommazahl | 0,1 bis 5 | ja | sichtbare Ansage, bevor etwas geschieht in Sekunden |
| `recoverySeconds` | Kommazahl | 0 bis 10 | ja | Erholung danach: Der Boss steht still und ist angreifbar in Sekunden |
| `lockSeconds` | Kommazahl | 0 bis 5 | ja | Zeitpunkt in der Ansage, ab dem die Richtung feststeht in Sekunden |
| `runSeconds` | Kommazahl | 0,1 bis 3 | ja | Dauer des Laufs in Sekunden |
| `speedPxPerSecond` | Kommazahl | 100 bis 900 | ja | Lauftempo in Pixeln je Sekunde |
| `damage` | Kommazahl | 1 bis 200 | ja | Schaden |
| `hitMarginPx` | Kommazahl | 0 bis 100 | ja | Trefferabstand über den Bossradius hinaus in Pixeln |
| `knockbackPxPerSecond` | Kommazahl | 0 bis 2000 | ja | Rückstoß in Pixeln je Sekunde |
| `wallRecoverySeconds` | Kommazahl | 0 bis 10 | ja | Erholung nach einem Lauf gegen die Wand in Sekunden |

## Bossangriff laser_sweep

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `weight` | ganze Zahl | 1 bis 10 | ja | Gewicht bei der Auswahl |
| `mayRepeat` | Ja/Nein | true oder false | nein, sonst false | darf zweimal nacheinander kommen |
| `minDistancePx` | Kommazahl | 0 bis 2000 | nein, sonst 0 | kleinste Entfernung zum Ziel für diesen Angriff in Pixeln |
| `maxDistancePx` | Kommazahl | 0 bis 2000 | nein, sonst 2000 | größte Entfernung zum Ziel für diesen Angriff in Pixeln |
| `announceSeconds` | Kommazahl | 0,1 bis 5 | ja | sichtbare Ansage, bevor etwas geschieht in Sekunden |
| `recoverySeconds` | Kommazahl | 0 bis 10 | ja | Erholung danach: Der Boss steht still und ist angreifbar in Sekunden |
| `lockSeconds` | Kommazahl | 0 bis 5 | ja | Zeitpunkt in der Ansage, ab dem die Richtung feststeht in Sekunden |
| `startOffsetDegrees` | Kommazahl | 0 bis 180 | ja | Startwinkel neben dem Ziel in Grad |
| `turnDegreesPerSecond` | Kommazahl | 5 bis 180 | ja | Drehung in Grad je Sekunde |
| `shots` | ganze Zahl | 1 bis 60 | ja | Schüsse |
| `shotGapSeconds` | Kommazahl | 0,03 bis 1 | ja | Abstand der Schüsse in Sekunden |
| `projectileSpeedPxPerSecond` | Kommazahl | 50 bis 1000 | ja | Tempo der Schüsse in Pixeln je Sekunde |
| `projectileRangePx` | Kommazahl | 50 bis 2000 | ja | Flugweite der Schüsse in Pixeln |
| `projectileRadiusPx` | Kommazahl | 1 bis 20 | ja | Trefferradius der Schüsse in Pixeln |
| `damage` | Kommazahl | 1 bis 200 | ja | Schaden je Schuss |

## Bossangriff mortar

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `weight` | ganze Zahl | 1 bis 10 | ja | Gewicht bei der Auswahl |
| `mayRepeat` | Ja/Nein | true oder false | nein, sonst false | darf zweimal nacheinander kommen |
| `minDistancePx` | Kommazahl | 0 bis 2000 | nein, sonst 0 | kleinste Entfernung zum Ziel für diesen Angriff in Pixeln |
| `maxDistancePx` | Kommazahl | 0 bis 2000 | nein, sonst 2000 | größte Entfernung zum Ziel für diesen Angriff in Pixeln |
| `announceSeconds` | Kommazahl | 0,1 bis 5 | ja | sichtbare Ansage, bevor etwas geschieht in Sekunden |
| `recoverySeconds` | Kommazahl | 0 bis 10 | ja | Erholung danach: Der Boss steht still und ist angreifbar in Sekunden |
| `marksPerBrother` | ganze Zahl | 1 bis 5 | ja | Marken je Bruder |
| `fuseSeconds` | Kommazahl | 0,5 bis 5 | ja | Zünder der ersten Marke nach der Ansage in Sekunden |
| `fuseStepSeconds` | Kommazahl | 0 bis 2 | ja | späterer Zünder jeder weiteren Marke in Sekunden |
| `scatterMinPx` | Kommazahl | 0 bis 300 | ja | kleinster Abstand der weiteren Marken zum Bruder in Pixeln |
| `scatterMaxPx` | Kommazahl | 0 bis 300 | ja | größter Abstand der weiteren Marken zum Bruder in Pixeln |
| `radiusPx` | Kommazahl | 20 bis 200 | ja | Radius jedes Einschlags in Pixeln |
| `damage` | Kommazahl | 1 bis 200 | ja | Schaden je Einschlag |

## Bossangriff stomp

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `weight` | ganze Zahl | 1 bis 10 | ja | Gewicht bei der Auswahl |
| `mayRepeat` | Ja/Nein | true oder false | nein, sonst false | darf zweimal nacheinander kommen |
| `minDistancePx` | Kommazahl | 0 bis 2000 | nein, sonst 0 | kleinste Entfernung zum Ziel für diesen Angriff in Pixeln |
| `maxDistancePx` | Kommazahl | 0 bis 2000 | nein, sonst 2000 | größte Entfernung zum Ziel für diesen Angriff in Pixeln |
| `announceSeconds` | Kommazahl | 0,1 bis 5 | ja | sichtbare Ansage, bevor etwas geschieht in Sekunden |
| `recoverySeconds` | Kommazahl | 0 bis 10 | ja | Erholung danach: Der Boss steht still und ist angreifbar in Sekunden |
| `radiusPx` | Kommazahl | 30 bis 400 | ja | Radius in Pixeln |
| `damage` | Kommazahl | 1 bis 200 | ja | Schaden |
| `knockbackPxPerSecond` | Kommazahl | 0 bis 2000 | ja | Rückstoß in Pixeln je Sekunde |

## Dauerwirkung ambusher

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `damageFactor` | Kommazahl | 1 bis 5 | ja | Überraschungsfaktor |

## Dauerwirkung armor_skin

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `healthFactor` | Kommazahl | 1 bis 5 | ja | Lebensfaktor |

## Dauerwirkung bouncing_bullets

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `bounces` | ganze Zahl | 1 bis 5 | ja | Abpraller |

## Dauerwirkung brother_bond

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `rangePx` | Kommazahl | 50 bis 1000 | ja | größter Abstand der Brüder in Pixeln |
| `damageFactor` | Kommazahl | 1 bis 3 | ja | Schadensfaktor |
| `damageTakenFactor` | Kommazahl | 0,1 bis 1 | ja | Faktor auf erlittenen Schaden |

## Dauerwirkung chill_attacks

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `chillSeconds` | Kommazahl | 0,1 bis 10 | ja | Kälte je Treffer in Sekunden |

## Dauerwirkung companion_drone

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `damage` | Kommazahl | 1 bis 50 | ja | Schaden je Schuss |
| `intervalSeconds` | Kommazahl | 0,1 bis 5 | ja | Abstand der Schüsse in Sekunden |
| `retrySeconds` | Kommazahl | 0,05 bis 5 | ja | neue Zielsuche, wenn keines da ist in Sekunden |
| `rangePx` | Kommazahl | 50 bis 1000 | ja | Reichweite mit Sichtlinie in Pixeln |
| `speedPxPerSecond` | Kommazahl | 50 bis 2000 | ja | Geschosstempo in Pixeln je Sekunde |

## Dauerwirkung crit

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `chance` | Kommazahl | 0 bis 1 | ja | Anteil der Treffer |
| `damageFactor` | Kommazahl | 1 bis 5 | ja | Schadensfaktor |

## Dauerwirkung death_explosion

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `radiusPx` | Kommazahl | 10 bis 300 | ja | Radius in Pixeln |
| `damage` | Kommazahl | 1 bis 200 | ja | Explosivschaden |

## Dauerwirkung death_frost

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `radiusPx` | Kommazahl | 10 bis 300 | ja | Radius in Pixeln |
| `chillSeconds` | Kommazahl | 0,1 bis 10 | ja | Kälte in der Nähe in Sekunden |

## Dauerwirkung drain

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `damageFraction` | Kommazahl | 0,05 bis 1 | ja | geheilter Anteil des Schadens |

## Dauerwirkung enemy_sense

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `halfWidthPx` | Kommazahl | 50 bis 2000 | ja | Sichtweite nach links und rechts in Pixeln |
| `halfHeightPx` | Kommazahl | 50 bis 2000 | ja | Sichtweite nach oben und unten in Pixeln |

## Dauerwirkung fast_hacking

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `doorSeconds` | Kommazahl | 0 bis 10 | ja | Haltezeit an verriegelten Türen in Sekunden |
| `machineSeconds` | Kommazahl | 0 bis 10 | ja | Haltezeit an Safe, Terminal und Geldautomat in Sekunden |
| `mainframeSeconds` | Kommazahl | 0 bis 10 | ja | Haltezeit am Mainframe in Sekunden |

## Dauerwirkung free_shot

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `chance` | Kommazahl | 0 bis 1 | ja | Anteil der Schüsse |

## Dauerwirkung frost_hits

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `slowSeconds` | Kommazahl | 0,1 bis 10 | ja | Dauer der Bremse in Sekunden |
| `bossSlowSeconds` | Kommazahl | 0 bis 10 | ja | Dauer der Bremse bei Bossen und Cyberpsychos in Sekunden |
| `speedFactor` | Kommazahl | 0,1 bis 1 | ja | Tempofaktor des Ziels |
| `freezeChance` | Kommazahl | 0 bis 1 | ja | Anteil der Treffer, die einfrieren |
| `freezeSeconds` | Kommazahl | 0 bis 10 | ja | Dauer des Einfrierens in Sekunden |

## Dauerwirkung kill_explosion

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `chance` | Kommazahl | 0 bis 1 | ja | Anteil der Tötungen |
| `radiusPx` | Kommazahl | 10 bis 300 | ja | Radius in Pixeln |
| `damage` | Kommazahl | 1 bis 200 | ja | Explosivschaden |

## Dauerwirkung kill_heal

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `health` | Kommazahl | 1 bis 50 | ja | Lebenspunkte |
| `cooldownSeconds` | Kommazahl | 0 bis 20 | ja | Mindestabstand zwischen zwei Heilungen in Sekunden |

## Dauerwirkung leaper

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `cooldownSeconds` | Kommazahl | 1 bis 30 | ja | Abstand der Sprünge in Sekunden |
| `meleeMinPx` | Kommazahl | 0 bis 600 | ja | kleinste Entfernung für den Sprung eines Nahkämpfers in Pixeln |
| `meleeMaxPx` | Kommazahl | 0 bis 600 | ja | größte Entfernung für den Sprung eines Nahkämpfers in Pixeln |
| `rangedBelowPx` | Kommazahl | 0 bis 600 | ja | Schützen springen weg, wenn ein Bruder näher ist in Pixeln |
| `meleeLeapPxPerSecond` | Kommazahl | 50 bis 1500 | ja | Sprungtempo eines Nahkämpfers in Pixeln je Sekunde |
| `rangedLeapPxPerSecond` | Kommazahl | 50 bis 1500 | ja | Sprungtempo eines Schützen in Pixeln je Sekunde |
| `landingPauseSeconds` | Kommazahl | 0 bis 5 | ja | so lange nach dem Landen beginnt keine Ansage in Sekunden |

## Dauerwirkung low_health_rage

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `belowHealthFraction` | Kommazahl | 0,05 bis 1 | ja | wirkt unter diesem Lebensanteil |
| `damageFactor` | Kommazahl | 1 bis 3 | ja | Schadensfaktor |
| `speedFactor` | Kommazahl | 1 bis 2 | ja | Tempofaktor |

## Dauerwirkung max_health

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `amount` | Kommazahl | 1 bis 200 | ja | zusätzliches höchstes Leben |
| `healNow` | Kommazahl | 0 bis 200 | ja | sofort geheilte Lebenspunkte |

## Dauerwirkung near_invisible

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `nearPx` | Kommazahl | 20 bis 600 | ja | Abstand, ab dem er sichtbar wird in Pixeln |
| `farOpacity` | Kommazahl | 0,02 bis 1 | ja | Deckkraft in der Ferne |
| `nearOpacity` | Kommazahl | 0,02 bis 1 | ja | Deckkraft in der Nähe |
| `hurtVisibleSeconds` | Kommazahl | 0 bis 5 | ja | so lange ist er nach einem Treffer ganz zu sehen in Sekunden |

## Dauerwirkung regenerate

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `delaySeconds` | Kommazahl | 0 bis 60 | ja | Zeit ohne Treffer in Sekunden |
| `healthPerSecond` | Kommazahl | 0,1 bis 20 | ja | Lebenspunkte je Sekunde |
| `maxHealthFraction` | Kommazahl | 0,05 bis 1 | ja | heilt höchstens bis zu diesem Lebensanteil |

## Dauerwirkung second_life

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `healthFraction` | Kommazahl | 0,05 bis 1 | ja | Lebensanteil danach |
| `invulnerableSeconds` | Kommazahl | 0 bis 10 | ja | Unverwundbarkeit danach in Sekunden |

## Dauerwirkung shield_emitter

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `shield` | Kommazahl | 1 bis 200 | ja | Schildpunkte |
| `delaySeconds` | Kommazahl | 0 bis 60 | ja | Zeit ohne Treffer bis zum Nachladen in Sekunden |
| `shieldPerSecond` | Kommazahl | 0,1 bis 100 | ja | Schildpunkte je Sekunde |

## Dauerwirkung stat_factor

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `stat` | Auswahl | moveSpeed, damageTaken, explosionDamageTaken, meleeDamage, meleeReach, rollCooldown, abilityCooldown, explosionRadius, ammoGain, creditGain, creditPickupRange, reviveTime | ja | veränderter Wert |
| `factor` | Kommazahl | 0,05 bis 5 | ja | Faktor |

## Dauerwirkung thorns

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `damage` | Kommazahl | 1 bis 100 | ja | Schockschaden |

## Fähigkeit charge

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `seconds` | Kommazahl | 0,1 bis 2 | ja | Dauer |
| `speedPxPerSecond` | Kommazahl | 200 bis 1200 | ja | Tempo in Pixeln je Sekunde |
| `damage` | Kommazahl | 0 bis 300 | ja | Wucht je Gegner |
| `hitMarginPx` | Kommazahl | 0 bis 100 | ja | Trefferabstand über den Gegnerradius hinaus in Pixeln |
| `knockbackPxPerSecond` | Kommazahl | 0 bis 2000 | ja | Rückstoß in Pixeln je Sekunde |
| `propDamage` | Kommazahl | 0 bis 1000 | ja | Schaden an Props |
| `invulnerableSeconds` | Kommazahl | 0 bis 3 | ja | Unverwundbarkeit in Sekunden |
| `noiseRadiusPx` | Kommazahl | 0 bis 2000 | ja | Hörweite in Pixeln |
| `exitPxPerSecond` | Kommazahl | 0 bis 1200 | ja | Tempo, mit dem er danach ausläuft in Pixeln je Sekunde |

## Fähigkeit cloak

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `seconds` | Kommazahl | 0,5 bis 30 | ja | Dauer |
| `minGainSeconds` | Kommazahl | 0 bis 30 | ja | so viel muss ein zweiter Einsatz die Wirkung wenigstens verlängern in Sekunden |
| `speedFactor` | Kommazahl | 0,5 bis 2 | ja | Tempofaktor während der Tarnung |
| `ambushDamageFactor` | Kommazahl | 1 bis 5 | ja | Überraschungsfaktor des ersten Angriffs |
| `enemySearchSeconds` | Kommazahl | 0 bis 20 | ja | so lange suchen Gegner, die ihr Ziel verloren haben in Sekunden |

## Fähigkeit dash

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `distancePx` | Kommazahl | 50 bis 500 | ja | Weite in Pixeln |
| `damage` | Kommazahl | 0 bis 200 | ja | Schaden je Gegner auf der Linie |
| `damageType` | Auswahl | kinetic, energy, shock, fire, cryo, explosive, blade, blunt, tranq | ja | Schadensart |
| `hitHalfWidthPx` | Kommazahl | 5 bis 100 | ja | Trefferbreite nach jeder Seite der Linie in Pixeln |
| `invulnerableSeconds` | Kommazahl | 0 bis 2 | ja | Unverwundbarkeit in Sekunden |
| `bossBouncePxPerSecond` | Kommazahl | 0 bis 1500 | ja | so stark wirft ein Boss zurück in Pixeln je Sekunde |

## Fähigkeit gifts

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `giftCount` | ganze Zahl | 1 bis 12 | ja | Sprenggeschenke |
| `damage` | Kommazahl | 1 bis 300 | ja | Explosivschaden je Geschenk |
| `radiusPx` | Kommazahl | 10 bis 300 | ja | Radius jeder Explosion in Pixeln |
| `stepDegrees` | Kommazahl | 1 bis 60 | ja | Winkel zwischen zwei Geschenken in Grad |
| `speedPxPerSecond` | Kommazahl | 50 bis 1000 | ja | Wurftempo in Pixeln je Sekunde |
| `flightSeconds` | Kommazahl | 0,1 bis 5 | ja | Zeit bis zur Zündung in Sekunden |
| `packCount` | ganze Zahl | 0 bis 10 | ja | Päckchen hinter dem Bruder |
| `packItems` | Verweis-Liste | 1 bis 20 Kennungen aus pickups | ja | möglicher Inhalt der Päckchen, gleich wahrscheinlich |

## Fähigkeit hack

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `rangePx` | Kommazahl | 50 bis 1000 | ja | Reichweite mit Sichtlinie in Pixeln |
| `coneRadians` | Kommazahl | 0,05 bis 3,14 | ja | halber Öffnungswinkel, in dem ein Ziel zählt |
| `closeRangePx` | Kommazahl | 0 bis 500 | ja | näher muss man nicht genau hinsehen in Pixeln |
| `memoryMax` | Kommazahl | 1 bis 50 | ja | Speicher für Hacks (RAM) |
| `memoryPerSecond` | Kommazahl | 0 bis 10 | ja | Speicher, der je Sekunde nachlädt |
| `memoryCosts` | Objekt | ein Objekt { ... } | ja | Speicherkosten je Zielart |
| `memoryCosts.person` | Kommazahl | 0 bis 50 | ja | Speicherkosten für ungepanzerte Menschen |
| `memoryCosts.armored` | Kommazahl | 0 bis 50 | ja | Speicherkosten für gepanzerte Menschen |
| `memoryCosts.psycho` | Kommazahl | 0 bis 50 | ja | Speicherkosten für Cyberpsychos |
| `memoryCosts.boss` | Kommazahl | 0 bis 50 | ja | Speicherkosten für Bosse |
| `memoryCosts.robot` | Kommazahl | 0 bis 50 | ja | Speicherkosten für Roboter |
| `memoryCosts.turret` | Kommazahl | 0 bis 50 | ja | Speicherkosten für Geschütze |
| `memoryCosts.camera` | Kommazahl | 0 bis 50 | ja | Speicherkosten für Kameras |
| `memoryCosts.door` | Kommazahl | 0 bis 50 | ja | Speicherkosten für verriegelte Türen |
| `memoryCosts.safe` | Kommazahl | 0 bis 50 | ja | Speicherkosten für Safes |
| `memoryCosts.terminal` | Kommazahl | 0 bis 50 | ja | Speicherkosten für Terminals |
| `memoryCosts.atm` | Kommazahl | 0 bis 50 | ja | Speicherkosten für Geldautomaten |
| `memoryCosts.vending` | Kommazahl | 0 bis 50 | ja | Speicherkosten für Automaten |
| `memoryCosts.generator` | Kommazahl | 0 bis 50 | ja | Speicherkosten für Generatoren |
| `memoryCosts.mainframe` | Kommazahl | 0 bis 50 | ja | Speicherkosten für den Mainframe |
| `memoryCosts.surcharge` | Kommazahl | 0 bis 20 | ja | Aufschlag: Übernahme und Systemreset an Figuren, Übernahme an Geschütz und Mainframe, Systemreset an Generator und Mainframe |
| `memoryCosts.max` | Kommazahl | 1 bis 50 | ja | mehr kostet kein Hack |
| `figures` | Objekt | ein Objekt { ... } | ja | Wirkung der vier Hacks an Figuren |
| `figures.allySeconds` | Kommazahl | 1 bis 120 | ja | Übernahme: so lange kämpft ein Roboter für die Brüder, dann brennt er durch in Sekunden |
| `figures.allyStunSeconds` | Kommazahl | 0 bis 5 | ja | Übernahme: so lange steht ein Roboter erst still in Sekunden |
| `figures.jamStunSeconds` | Kommazahl | 0 bis 10 | ja | Übernahme an allen anderen: Betäubung in Sekunden |
| `figures.jamPauseSeconds` | Kommazahl | 0 bis 30 | ja | Übernahme an allen anderen: so lange greifen sie im Kampf nicht an in Sekunden |
| `figures.jamSearchSeconds` | Kommazahl | 0 bis 60 | ja | Übernahme an allen anderen: so lange suchen sie danach in Sekunden |
| `figures.shortStunSeconds` | Kommazahl | 0 bis 10 | ja | Kurzschluss: Betäubung in Sekunden |
| `figures.shortDamage` | Kommazahl | 0 bis 200 | ja | Kurzschluss: Schockschaden |
| `figures.burnSeconds` | Kommazahl | 0 bis 20 | ja | Überhitzung: Brand in Sekunden |
| `figures.heatDamage` | Kommazahl | 0 bis 200 | ja | Überhitzung: Feuerschaden sofort |
| `figures.heatStunSeconds` | Kommazahl | 0 bis 10 | ja | Überhitzung: Betäubung in Sekunden |
| `figures.resetStunSeconds` | Kommazahl | 0 bis 20 | ja | Systemreset: Betäubung in Sekunden |
| `figures.resetSearchSeconds` | Kommazahl | 0 bis 60 | ja | Systemreset: so lange suchen sie danach in Sekunden |
| `devices` | Objekt | ein Objekt { ... } | ja | Wirkung der vier Hacks an Türen und Geräten |
| `devices.turretAllySeconds` | Kommazahl | 1 bis 120 | ja | Übernahme: so lange schießt ein Geschütz für die Brüder in Sekunden |
| `devices.turretRestSeconds` | Kommazahl | 0 bis 60 | ja | so lange ist es danach aus in Sekunden |
| `devices.shortOffSeconds` | Kommazahl | 0 bis 300 | ja | Kurzschluss: so lange sind Geschütz und Kamera aus in Sekunden |
| `devices.resetOffSeconds` | Kommazahl | 0 bis 300 | ja | Systemreset: so lange sind Geschütz und Kamera aus in Sekunden |
| `devices.turretHeatDamage` | Kommazahl | 0 bis 1000 | ja | Überhitzung: Schaden am Geschütz |
| `devices.cameraHeatDamage` | Kommazahl | 0 bis 1000 | ja | Überhitzung: Schaden an der Kamera |
| `devices.generatorOffSeconds` | Kommazahl | 0 bis 300 | ja | Übernahme: so lange ist ein Generator dunkel in Sekunden |
| `devices.generatorCredits` | ganze Zahl | 0 bis 1000 | ja | Übernahme: Credits aus dem Generator, einmal |
| `devices.generatorCreditsPerFloor` | ganze Zahl | 0 bis 100 | ja | dazu je Ebene |
| `devices.generatorShortDamage` | Kommazahl | 0 bis 1000 | ja | Kurzschluss: Schaden am Generator |
| `devices.generatorHeatDamage` | Kommazahl | 0 bis 1000 | ja | Überhitzung: Schaden am Generator |
| `devices.generatorResetDamage` | Kommazahl | 0 bis 1000 | ja | Systemreset: Schaden am Generator |
| `devices.terminalCreditsMin` | ganze Zahl | 0 bis 1000 | ja | wenigste Credits aus einem Terminal |
| `devices.terminalCreditsMax` | ganze Zahl | 18 bis 1000 | ja | meiste Credits aus einem Terminal |
| `devices.terminalRadiusPx` | Kommazahl | 0 bis 5000 | ja | so weit schaltet ein Terminal Kameras und Geschütze aus in Pixeln |
| `devices.terminalOffSeconds` | Kommazahl | 0 bis 300 | ja | so lange bleiben sie aus in Sekunden |
| `devices.atmCredits` | ganze Zahl | 0 bis 1000 | ja | Credits aus einem Geldautomaten |
| `devices.atmCreditsPerFloor` | ganze Zahl | 0 bis 100 | ja | dazu je Ebene |
| `devices.mainframeRadiusPx` | Kommazahl | 0 bis 5000 | ja | Kurzschluss und Überhitzung am Mainframe: so weit gehen Kameras und Geschütze aus in Pixeln |
| `devices.mainframeShortSeconds` | Kommazahl | 0 bis 300 | ja | Kurzschluss: so lange bleiben sie aus in Sekunden |
| `devices.mainframeHeatSeconds` | Kommazahl | 0 bis 300 | ja | Überhitzung: so lange bleiben sie aus in Sekunden |
| `devices.doorNoisePx` | Kommazahl | 0 bis 2000 | ja | Überhitzung einer Tür: Hörweite in Pixeln |
| `devices.vendingNoisePx` | Kommazahl | 0 bis 2000 | ja | Überhitzung eines Automaten: Hörweite in Pixeln |

## Fähigkeit heal_cloud

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `radiusPx` | Kommazahl | 50 bis 600 | ja | Radius in Pixeln |
| `health` | Kommazahl | 1 bis 200 | ja | Lebenspunkte je Bruder |
| `reviveHealthFraction` | Kommazahl | 0,05 bis 1 | ja | Lebensanteil eines aufgestellten Bruders |

## Fähigkeit throw_charge

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `damage` | Kommazahl | 1 bis 300 | ja | Explosivschaden |
| `radiusPx` | Kommazahl | 10 bis 300 | ja | Radius der Explosion in Pixeln |
| `speedPxPerSecond` | Kommazahl | 50 bis 1000 | ja | Wurftempo in Pixeln je Sekunde |
| `flightSeconds` | Kommazahl | 0,1 bis 5 | ja | Zeit bis zur Zündung in Sekunden |
| `bounces` | ganze Zahl | 0 bis 10 | ja | Abpraller |
| `projectileRadiusPx` | Kommazahl | 1 bis 20 | ja | Trefferradius der Ladung in Pixeln |

## Gegnerverhalten brawler

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `stance` | Auswahl | hunter, close, flanker, anchor, mixed | ja | Stellung im Kampf |
| `onlyWhenProvoked` | Ja/Nein | true oder false | nein, sonst false | greift nur an, wenn die Brüder etwas verbrochen haben oder zuerst angreifen |
| `attacksEveryone` | Ja/Nein | true oder false | nein, sonst false | greift alle Lebenden an, nicht nur die Brüder |

## Gegnerverhalten civilian

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `reportsCrimes` | Ja/Nein | true oder false | ja | meldet beobachtete Verbrechen |

## Gegnerverhalten mercenary

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `leashPx` | Kommazahl | 50 bis 1000 | ja | größter Abstand zu den Brüdern in Pixeln |

## Gegnerverhalten pet

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `fightSeconds` | Kommazahl | 1 bis 120 | ja | Kampfzeit in Sekunden |
| `restSeconds` | Kommazahl | 1 bis 120 | ja | Ruhezeit danach in Sekunden |
| `leashPx` | Kommazahl | 50 bis 1000 | ja | größter Abstand zu den Brüdern in Pixeln |

## Gegnerverhalten service

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `service` | Auswahl | shop, bar, music, jobs, doctor, weapons, armor | ja | Angebot |

## Gegnerverhalten shooter

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `stance` | Auswahl | hunter, close, flanker, anchor, mixed | ja | Stellung im Kampf |
| `shotsPerAttack` | ganze Zahl | 1 bis 5 | ja | Schüsse je Angriff |
| `shotGapSeconds` | Kommazahl | 0,1 bis 1 | nein, sonst 0,22 | Abstand der Schüsse eines Angriffs in Sekunden |
| `onlyWhenProvoked` | Ja/Nein | true oder false | nein, sonst false | greift nur an, wenn die Brüder etwas verbrochen haben oder zuerst angreifen |

## Item-Wirkung add_shield

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `shield` | Kommazahl | 1 bis 200 | ja | Schildpunkte |
| `maxShield` | Kommazahl | 1 bis 200 | ja | höchster Schild durch dieses Item |

## Item-Wirkung heal

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `health` | Kommazahl | 1 bis 200 | ja | Lebenspunkte |

## Item-Wirkung mulled_wine

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `health` | Kommazahl | 0 bis 200 | ja | Lebenspunkte |
| `seconds` | Kommazahl | 1 bis 120 | ja | Dauer der Wirkung |
| `minGainSeconds` | Kommazahl | 0 bis 30 | ja | so viel muss ein zweiter Einsatz die Wirkung wenigstens verlängern in Sekunden |
| `damageFactor` | Kommazahl | 1 bis 3 | ja | Schadensfaktor |
| `aimSwayDegrees` | Kommazahl | 0 bis 15 | ja | Schwanken beim Zielen nach jeder Seite in Grad |

## Item-Wirkung stimulate

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `seconds` | Kommazahl | 1 bis 120 | ja | Dauer der Wirkung |
| `minGainSeconds` | Kommazahl | 0 bis 30 | ja | so viel muss ein zweiter Einsatz die Wirkung wenigstens verlängern in Sekunden |
| `speedFactor` | Kommazahl | 1 bis 2 | ja | Tempofaktor |
| `abilityRechargeFactor` | Kommazahl | 1 bis 5 | ja | Faktor auf das Laden der Fähigkeit |

## Item-Wirkung throw_emp

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `robotRadiusPx` | Kommazahl | 10 bis 500 | ja | Radius gegen Roboter in Pixeln |
| `deviceRadiusPx` | Kommazahl | 10 bis 500 | ja | Radius gegen Geschütze, Kameras, Generatoren, Laternen und Neonschilder in Pixeln |
| `doorRadiusPx` | Kommazahl | 0 bis 500 | ja | Radius, in dem verriegelte Türen aufgehen in Pixeln |
| `robotStunSeconds` | Kommazahl | 0 bis 60 | ja | Betäubung von Robotern in Sekunden |
| `bossStunSeconds` | Kommazahl | 0 bis 5 | ja | Betäubung von Roboter-Bossen in Sekunden |
| `robotDamage` | Kommazahl | 0 bis 300 | ja | Schockschaden an Robotern |
| `deviceOffSeconds` | Kommazahl | 0 bis 120 | ja | so lange bleiben Geräte aus in Sekunden |
| `generatorDamage` | Kommazahl | 0 bis 500 | ja | Schaden an Generatoren |
| `throwSpeedPxPerSecond` | Kommazahl | 50 bis 1000 | ja | Wurftempo in Pixeln je Sekunde |
| `flightSeconds` | Kommazahl | 0,1 bis 5 | ja | Flugzeit bis zur Zündung in Sekunden |
| `bounces` | ganze Zahl | 0 bis 10 | ja | Abpraller |

## Item-Wirkung throw_explosive

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `damage` | Kommazahl | 1 bis 300 | ja | Explosivschaden |
| `radiusPx` | Kommazahl | 10 bis 300 | ja | Radius der Explosion in Pixeln |
| `throwSpeedPxPerSecond` | Kommazahl | 50 bis 1000 | ja | Wurftempo in Pixeln je Sekunde |
| `flightSeconds` | Kommazahl | 0,1 bis 5 | ja | Flugzeit bis zur Zündung in Sekunden |
| `bounces` | ganze Zahl | 0 bis 10 | ja | Abpraller |

## Item-Wirkung throw_fire

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `radiusPx` | Kommazahl | 10 bis 300 | ja | Radius des Feuers in Pixeln |
| `seconds` | Kommazahl | 0,5 bis 30 | ja | Brenndauer des Teppichs |
| `throwSpeedPxPerSecond` | Kommazahl | 50 bis 1000 | ja | Wurftempo in Pixeln je Sekunde |
| `flightSeconds` | Kommazahl | 0,1 bis 5 | ja | Flugzeit bis zur Zündung in Sekunden |
| `bounces` | ganze Zahl | 0 bis 10 | ja | Abpraller |

## Trefferwirkung breach

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `tileDamage` | Kommazahl | 1 bis 500 | ja | Schaden an einer Kachel je Treffer |

## Trefferwirkung burn

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `secondsPerHit` | Kommazahl | 0,01 bis 10 | ja | Branddauer, die ein Treffer dazugibt |
| `maxSeconds` | Kommazahl | 0,1 bis 20 | ja | längste Branddauer durch diese Waffe in Sekunden |

## Trefferwirkung chill

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `chillSeconds` | Kommazahl | 0,1 bis 5 | ja | Kälte je Treffer in Sekunden |
| `freezeAtChillSeconds` | Kommazahl | 0,1 bis 10 | ja | gesammelte Kälte, ab der das Ziel einfriert in Sekunden |
| `freezeSeconds` | Kommazahl | 0,5 bis 10 | ja | Dauer des Einfrierens in Sekunden |

## Trefferwirkung drop_loot

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `chance` | Kommazahl | 0 bis 1 | ja | Anteil der Einschläge mit Fund |
| `items` | Verweis-Liste | 1 bis 20 Kennungen aus pickups | ja | mögliche Funde, gleich wahrscheinlich |

## Trefferwirkung explode

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `radiusPx` | Kommazahl | 10 bis 300 | ja | Radius der Explosion in Pixeln |
| `tileDamageChance` | Kommazahl | 0 bis 1 | nein, sonst 1 | Anteil der Explosionen, die Wände und Türen beschädigen |

## Trefferwirkung freeze

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `freezeSeconds` | Kommazahl | 0,5 bis 10 | ja | Dauer des Einfrierens in Sekunden |
| `bossSlowSeconds` | Kommazahl | 0 bis 10 | ja | Dauer der Verlangsamung bei Bossen und Cyberpsychos in Sekunden |

## Trefferwirkung lifesteal

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `healthPerKill` | Kommazahl | 1 bis 50 | ja | Lebenspunkte je Tötung |
| `cooldownSeconds` | Kommazahl | 0 bis 20 | ja | Mindestabstand zwischen zwei Heilungen in Sekunden |

## Trefferwirkung sleep

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `fleshSeconds` | Kommazahl | 0 bis 60 | ja | Schlafdauer ohne Panzerung in Sekunden |
| `armorSeconds` | Kommazahl | 0 bis 60 | ja | Schlafdauer mit Panzerung in Sekunden |

## Trefferwirkung stun

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `seconds` | Kommazahl | 0,1 bis 5 | ja | Dauer der Betäubung |

## Waffenverhalten beam

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `chargeSeconds` | Kommazahl | 0 bis 2 | ja | Aufladen vor dem Schuss in Sekunden |
| `chargeSpeedFactor` | Kommazahl | 0,1 bis 1 | ja | Tempofaktor des Trägers beim Aufladen |
| `rangePx` | Kommazahl | 50 bis 2000 | ja | Länge des Strahls in Pixeln |
| `halfWidthPx` | Kommazahl | 1 bis 40 | ja | Trefferbreite nach jeder Seite in Pixeln |
| `maxTargets` | ganze Zahl | 1 bis 20 | ja | höchstens getroffene Gegner |
| `damageFactorPerTarget` | Kommazahl | 0,1 bis 1 | ja | Schadensfaktor für jeden weiteren Gegner |
| `damageFactorBehindWall` | Kommazahl | 0 bis 1 | ja | Schadensfaktor hinter einer Wand |

## Waffenverhalten chain

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `rangePx` | Kommazahl | 50 bis 1000 | ja | Reichweite bis zum ersten Ziel in Pixeln |
| `jumpRangePx` | Kommazahl | 20 bis 600 | ja | Sprungweite zum nächsten Ziel in Pixeln |
| `maxTargets` | ganze Zahl | 1 bis 10 | ja | höchstens getroffene Ziele |
| `damageFactorPerJump` | Kommazahl | 0,1 bis 1 | ja | Schadensfaktor je Sprung |
| `aimHalfAngleDegrees` | Kommazahl | 1 bis 90 | ja | Zielkegel nach jeder Seite für das erste Ziel in Grad |

## Waffenverhalten cone

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `spreadDegrees` | Kommazahl | 0 bis 45 | ja | Kegel nach jeder Seite in Grad |
| `speedPxPerSecond` | Kommazahl | 50 bis 1000 | ja | Tempo der Flammen in Pixeln je Sekunde |
| `rangePx` | Kommazahl | 50 bis 500 | ja | Reichweite in Pixeln |
| `radiusPx` | Kommazahl | 1 bis 30 | ja | Trefferradius einer Flamme in Pixeln |
| `maxTargets` | ganze Zahl | 1 bis 10 | ja | getroffene Figuren je Flamme |
| `farDamageFactor` | Kommazahl | 0 bis 1 | ja | Schadensfaktor am Ende der Reichweite |
| `sprite` | Verweis | Kennung aus sprites | ja | Bild der Flamme |

## Waffenverhalten lob

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `speedPxPerSecond` | Kommazahl | 50 bis 1000 | ja | Wurftempo in Pixeln je Sekunde |
| `spreadDegrees` | Kommazahl | 0 bis 45 | ja | Streuung nach jeder Seite in Grad |
| `flightSeconds` | Kommazahl | 0,1 bis 5 | ja | Zeit bis zur Zündung in Sekunden |
| `bounces` | ganze Zahl | 0 bis 10 | ja | Abpraller, bevor sie sofort zündet |
| `radiusPx` | Kommazahl | 1 bis 20 | ja | Trefferradius der Granate in Pixeln |
| `sprite` | Verweis | Kennung aus sprites | ja | Bild der Granate |

## Waffenverhalten melee_arc

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `reachPx` | Kommazahl | 20 bis 150 | ja | Reichweite ab Körpermitte in Pixeln |
| `arcDegrees` | Kommazahl | 20 bis 360 | ja | ganzer Winkel des Schwungs in Grad |
| `deflectsBullets` | Ja/Nein | true oder false | nein, sonst false | wehrt Kugeln während des Schwungs ab |
| `sprite` | Verweis | Kennung aus sprites | ja | Bild des Schwungs |

## Waffenverhalten melee_saw

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `reachPx` | Kommazahl | 20 bis 150 | ja | Reichweite ab Körpermitte in Pixeln |
| `arcDegrees` | Kommazahl | 20 bis 360 | ja | ganzer Winkel des Schnitts in Grad |
| `heatSeconds` | Kommazahl | 0,5 bis 10 | ja | Dauerbetrieb bis zur Überhitzung in Sekunden |
| `lockSeconds` | Kommazahl | 0 bis 10 | ja | Zwangspause nach der Überhitzung in Sekunden |
| `coolPerSecond` | Kommazahl | 0 bis 5 | ja | abgebaute Hitze je Sekunde Pause, gemessen in Sekunden Dauerbetrieb |
| `sprite` | Verweis | Kennung aus sprites | ja | Bild des Schnitts |

## Waffenverhalten projectile

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `projectilesPerShot` | ganze Zahl | 1 bis 12 | ja | Geschosse je Schuss |
| `spreadDegrees` | Kommazahl | 0 bis 45 | ja | Streuung nach jeder Seite in Grad |
| `speedPxPerSecond` | Kommazahl | 50 bis 2000 | ja | Geschosstempo in Pixeln je Sekunde |
| `rangePx` | Kommazahl | 50 bis 2000 | ja | Flugweite in Pixeln |
| `radiusPx` | Kommazahl | 1 bis 20 | ja | Trefferradius des Geschosses in Pixeln |
| `bounces` | ganze Zahl | 0 bis 10 | nein, sonst 0 | Abpraller an Wänden |
| `piercesActors` | Ja/Nein | true oder false | nein, sonst false | fliegt durch getroffene Figuren weiter |
| `minSpeedFactor` | Kommazahl | 0,5 bis 1 | nein, sonst 1 | langsamstes Geschoss als Faktor auf das Tempo |
| `maxSpeedFactor` | Kommazahl | 1 bis 2 | nein, sonst 1 | schnellstes Geschoss als Faktor auf das Tempo |
| `spinUpSeconds` | Kommazahl | 0 bis 2 | nein, sonst 0 | Anlauf vor dem ersten Schuss in Sekunden |
| `chargeSpeedFactor` | Kommazahl | 0,1 bis 1 | nein, sonst 1 | Tempofaktor des Trägers beim Anlaufen und Feuern |
| `sprite` | Verweis | Kennung aus sprites | ja | Bild des Geschosses |

## affixes

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `name` | Text | Text, nicht leer | ja | Name über dem Kopf |
| `description` | Text | Text, nicht leer | ja | Beschreibung mit Platzhaltern |
| `color` | Text | Text, nicht leer | ja | Farbe der Anzeige als #rrggbb |
| `passives` | Objekt-Liste | 0 bis 4 Objekte | nein, sonst leer | Dauerwirkungen |
| `passives[].type` | Text | Text, nicht leer | ja | Art des Bausteins (Dauerwirkung) |

## bosses

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `name` | Text | Text, nicht leer | ja | Name im Spiel |
| `character` | Verweis | Kennung aus characters | ja | Figurensatz |
| `health` | Kommazahl | 100 bis 20000 | ja | Leben ohne Zuschläge |
| `speedPxPerSecond` | Kommazahl | 20 bis 300 | ja | Grundtempo in Pixeln je Sekunde |
| `radiusPx` | Kommazahl | 10 bis 80 | ja | Körperradius in Pixeln |
| `body` | Auswahl | flesh, armor, robot | ja | Körperart für die Schadensmatrix |
| `faction` | Auswahl | civil, gang, corp, law, psycho | ja | Seite |
| `sightPx` | Kommazahl | 50 bis 2000 | ja | Sichtweite in Pixeln |
| `wakePx` | Kommazahl | 50 bis 2000 | ja | erwacht, wenn ein Bruder mit Sichtlinie so nah ist in Pixeln |
| `creditsMin` | ganze Zahl | 0 bis 1000 | ja | wenigste Credits beim Tod |
| `creditsMax` | ganze Zahl | 0 bis 1000 | ja | meiste Credits beim Tod |
| `touchDamage` | Kommazahl | 0 bis 100 | ja | Schaden bei Berührung außerhalb der Erholung |
| `touchPauseSeconds` | Kommazahl | 0,1 bis 5 | ja | Mindestabstand zweier Berührungsschäden je Bruder in Sekunden |
| `firstAttackSeconds` | Kommazahl | 0 bis 10 | ja | Zeit vom Erwachen bis zum ersten Angriff in Sekunden |
| `approachSeconds` | Kommazahl | 0 bis 5 | ja | Annäherung zwischen Erholung und nächster Ansage in Sekunden |
| `approachUntilPx` | Kommazahl | 0 bis 500 | ja | nähert sich, bis der Abstand so klein ist in Pixeln |
| `roarSound` | Verweis | Kennung aus sounds | ja | Klang beim Ansagen großer Angriffe |
| `deathSound` | Verweis | Kennung aus sounds | ja | Klang beim Tod |
| `phases` | Objekt-Liste | 1 bis 5 Objekte | ja | Kampfabschnitte, absteigend nach Leben |
| `phases[].fromHealthFraction` | Kommazahl | 0,05 bis 1 | ja | gilt, sobald das Leben auf diesen Anteil fällt |
| `phases[].damageFactor` | Kommazahl | 1 bis 2 | ja | Faktor auf den Schaden aller Angriffe |
| `phases[].notice` | Verweis | Kennung aus texts | nein, sonst leer | Meldung beim Beginn der Phase |
| `phases[].attacks` | Objekt-Liste | 2 bis 8 Objekte | ja | Angriffe dieser Phase |
| `phases[].attacks[].type` | Text | Text, nicht leer | ja | Art des Bausteins (Bossangriff) |
| `summons` | Objekt-Liste | 0 bis 5 Objekte | nein, sonst leer | Helfer, die der Boss ruft |
| `summons[].atHealthFraction` | Kommazahl | 0,05 bis 0,95 | ja | Lebensanteil, bei dem gerufen wird |
| `summons[].enemies` | Verweis-Liste | 1 bis 4 Kennungen aus enemies | ja | Arten der Helfer, reihum |
| `summons[].countSolo` | ganze Zahl | 1 bis 8 | ja | Helfer für einen Bruder |
| `summons[].countCoop` | ganze Zahl | 1 bis 8 | ja | Helfer für zwei Brüder |
| `summons[].stunSeconds` | Kommazahl | 0 bis 5 | ja | so lange stehen die Helfer nach der Ankunft still in Sekunden |
| `summons[].healthFactor` | Kommazahl | 0,5 bis 3 | nein, sonst 1 | Lebensfaktor der Helfer |
| `summons[].bossDamageTakenFactor` | Kommazahl | 0 bis 1 | nein, sonst 1 | Schaden am Boss, solange Helfer leben |
| `summons[].endNotice` | Verweis | Kennung aus texts | nein, sonst leer | Meldung, wenn der letzte schützende Helfer gefallen ist |
| `rollAnswer` | Objekt-Liste | 1 Objekte | ja | Antwort mit Ansage, wenn ein Bruder in ihn hineinrollt |
| `rollAnswer[].type` | Text | Text, nicht leer | ja | Art des Bausteins (Bossangriff) |

## classes

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `name` | Text | Text, nicht leer | ja | Name im Spiel |
| `hidden` | Ja/Nein | true oder false | nein, sonst false | Geheimklasse, die in der Auswahl fehlt |
| `order` | ganze Zahl | 0 bis 50 | ja | Platz in der Auswahl |
| `health` | Kommazahl | 1 bis 500 | ja | Leben zu Beginn |
| `speedPxPerSecond` | Kommazahl | 100 bis 400 | ja | Lauftempo in Pixeln je Sekunde |
| `guns` | Verweis-Liste | 1 bis 3 Kennungen aus weapons | ja | Schusswaffen zu Beginn; die erste ist in der Hand |
| `melee` | Verweis | Kennung aus weapons | ja | Nahkampfwaffe zu Beginn |
| `items` | Verweis-Liste | 0 bis 6 Kennungen aus items | ja | Items zu Beginn |
| `characters` | Objekt | ein Objekt { ... } | ja | Figurensätze |
| `characters.big` | Verweis | Kennung aus characters | ja | Figurensatz für Kai |
| `characters.small` | Verweis | Kennung aus characters | ja | Figurensatz für Milo |
| `portraits` | Objekt | ein Objekt { ... } | ja | Porträts |
| `portraits.big` | Verweis | Kennung aus sprites | ja | Porträt für Kai |
| `portraits.small` | Verweis | Kennung aus sprites | ja | Porträt für Milo |
| `abilityName` | Text | Text, nicht leer | ja | Name der Fähigkeit |
| `abilityDescription` | Text | Text, nicht leer | ja | Beschreibung der Fähigkeit mit Platzhaltern |
| `abilityHint` | Text | Text, nicht leer | ja | Kurzhinweis im Spiel mit Platzhaltern |
| `passiveDescription` | Text | Text, nicht leer | ja | Beschreibung der Dauerwirkungen mit Platzhaltern |
| `abilityCooldownSeconds` | Kommazahl | 0,5 bis 60 | ja | Wartezeit der Fähigkeit; läuft nur bei Wirkung in Sekunden |
| `abilitySound` | Verweis | Kennung aus sounds | ja | Klang der Fähigkeit |
| `ability` | Objekt | ein Objekt { ... } | ja | Fähigkeit |
| `ability.type` | Text | Text, nicht leer | ja | Art des Bausteins (Fähigkeit) |
| `passives` | Objekt-Liste | 0 bis 8 Objekte | nein, sonst leer | Dauerwirkungen |
| `passives[].type` | Text | Text, nicht leer | ja | Art des Bausteins (Dauerwirkung) |

## enemies

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `name` | Text | Text, nicht leer | ja | Name im Spiel |
| `characters` | Verweis-Liste | 1 bis 12 Kennungen aus characters | ja | Figurensätze; je Figur wird einer gewählt |
| `health` | Kommazahl | 1 bis 1000 | ja | Leben auf Ebene 1 ohne Zuschläge |
| `speedPxPerSecond` | Kommazahl | 20 bis 300 | ja | Grundtempo in Pixeln je Sekunde |
| `radiusPx` | Kommazahl | 6 bis 30 | ja | Körperradius in Pixeln |
| `scale` | Kommazahl | 0,3 bis 2 | nein, sonst 1 | Größe der Zeichnung |
| `body` | Auswahl | flesh, armor, robot | ja | Körperart für die Schadensmatrix |
| `faction` | Auswahl | civil, gang, corp, law, psycho | ja | Seite |
| `sightPx` | Kommazahl | 50 bis 1000 | ja | Sichtweite in Pixeln |
| `creditsMin` | ganze Zahl | 0 bis 500 | ja | wenigste Credits beim Tod |
| `creditsMax` | ganze Zahl | 0 bis 500 | ja | meiste Credits beim Tod |
| `flying` | Ja/Nein | true oder false | nein, sonst false | schwebt über Props |
| `canBeElite` | Ja/Nein | true oder false | nein, sonst false | kann auf späten Ebenen beim Bau der Ebene ein Affix bekommen |
| `deathSound` | Verweis | Kennung aus sounds | ja | Klang beim Tod |
| `barks` | Verweis | Kennung aus texts | nein, sonst leer | Sprüche dieser Figur |
| `brain` | Objekt | ein Objekt { ... } | ja | Verhalten |
| `brain.type` | Text | Text, nicht leer | ja | Art des Bausteins (Gegnerverhalten) |
| `attack` | Objekt | ein Objekt { ... } | nein, sonst nicht vorhanden | Angriff; fehlt bei Unbewaffneten |
| `attack.weapon` | Verweis | Kennung aus weapons | ja | Waffe, von der Schaden, Klang und Bild kommen |
| `attack.damageFactor` | Kommazahl | 0,05 bis 3 | ja | Faktor auf den Waffenschaden |
| `attack.windupSeconds` | Kommazahl | 0,1 bis 3 | ja | sichtbare Ansage vor dem Angriff in Sekunden |
| `attack.pauseMinSeconds` | Kommazahl | 0,3 bis 10 | ja | kürzeste Pause nach einem Angriff in Sekunden |
| `attack.pauseMaxSeconds` | Kommazahl | 0,3 bis 10 | ja | längste Pause nach einem Angriff in Sekunden |
| `attack.shot` | Objekt | ein Objekt { ... } | nein, sonst nicht vorhanden | Geschosse in Gegnerhand; fehlt bei Nahkämpfern |
| `attack.shot.projectileSpeedPxPerSecond` | Kommazahl | 50 bis 1000 | ja | Tempo der Kugeln in Pixeln je Sekunde |
| `attack.shot.projectileRangePx` | Kommazahl | 50 bis 2000 | ja | Flugweite der Kugeln in Pixeln |
| `attack.shot.projectilesPerShot` | ganze Zahl | 1 bis 8 | ja | Kugeln je Schuss |
| `attack.shot.spreadDegrees` | Kommazahl | 0 bis 45 | ja | Streuung nach jeder Seite in Grad |

## floors

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `number` | ganze Zahl | 1 bis 99 | ja | Nummer der Ebene, wie im Dateinamen |
| `name` | Text | Text, nicht leer | ja | Name der Ebene |
| `districtName` | Text | Text, nicht leer | ja | Name des Viertels im Spiel |
| `district` | Text | Text, nicht leer | ja | Viertel: undercity, neon_bazaar, frost_harbor, corporate, north_tower |
| `season` | Auswahl | winter, spring, summer, autumn | nein, sonst winter | Jahreszeit dieser Ebene auf der Reise durchs Jahr |
| `boss` | Verweis | Kennung aus bosses | nein, sonst leer | Boss dieser Ebene |
| `track` | Verweis | Kennung aus music | ja | Musikstück |
| `stages` | Objekt-Liste | 0 bis 9 Objekte | nein, sonst leer | Etagen von unten nach oben, statt levels; der Boss wartet nur auf der letzten |
| `levels` | Verweis-Liste | 1 bis 20 Kennungen aus levels | ja | Level-Varianten; je Lauf wird eine gewählt. Entfällt mit stages |
| `objectives` | Verweis-Liste | 1 bis 10 Kennungen aus objectives | ja | Auftragsarten, die hier vorkommen |
| `enemyMix` | Zahlen-Tabelle | ein Objekt mit einem Eintrag je Kennung | ja | Bewohner und Gegner mit ihrer Häufigkeit über alle Varianten |
| `ambientLight` | Zahlen-Liste | 3 Zahlen, je 0 bis 2 | ja | Umgebungslicht als Anteil Rot, Grün, Blau |
| `accentColor` | Text | Text, nicht leer | ja | Leitfarbe des Viertels als #rrggbb |
| `bulbColors` | Text-Liste | 1 bis 10 Texte | ja | Farben der Lichterketten als #rrggbb |
| `windowColor` | Text | Text, nicht leer | ja | Farbe erleuchteter Fenster als #rrggbb |
| `laneColors` | Text-Liste | 2 Texte | ja | Farben der Neonbahnen um die Häuser, abwechselnd; die zweite trägt auch der Hauptweg als #rrggbb |
| `landmarkColor` | Text | Text, nicht leer | ja | Farbe des Bodenbilds am Wahrzeichen als #rrggbb |
| `stages[].id` | Text | Text, nicht leer | ja | Kennung der Etage, zum Beispiel lobby |
| `stages[].name` | Text | Text, nicht leer | ja | Name der Etage im Spiel |
| `stages[].levels` | Verweis-Liste | 1 bis 20 Kennungen aus levels | ja | Karten dieser Etage; je Lauf wird eine gewählt |

## items

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `name` | Text | Text, nicht leer | ja | Name im Spiel |
| `description` | Text | Text, nicht leer | ja | Beschreibung mit Platzhaltern |
| `icon` | Verweis | Kennung aus sprites | ja | Bild |
| `shopPriceCredits` | ganze Zahl | 1 bis 1000 | ja | Grundpreis im Laden in Credits |
| `lootWeight` | ganze Zahl | 0 bis 10 | ja | Gewicht in zufälliger Beute; 0 heißt nie |
| `vendingWeight` | ganze Zahl | 0 bis 10 | ja | Gewicht im Automaten; 0 heißt nie |
| `sound` | Verweis | Kennung aus sounds | ja | Klang beim Benutzen |
| `use` | Objekt | ein Objekt { ... } | ja | Wirkung beim Benutzen |
| `use.type` | Text | Text, nicht leer | ja | Art des Bausteins (Item-Wirkung) |

## levels

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `formatVersion` | ganze Zahl | 1 bis 1 | ja | Fassung des Levelformats |
| `floor` | ganze Zahl | 1 bis 99 | ja | Ebene |
| `stage` | Text | Text, nicht leer | nein, sonst leer | Kennung der Turm-Etage; fehlt bei einer ganzen Ebene und an der Spitze des Turms |
| `name` | Text | Text, nicht leer | ja | Anzeigename |
| `district` | ganze Zahl | 1 bis 5 | ja | Viertel, gezählt ab 1 |
| `theme` | Text | Text, nicht leer | ja | Kennung des Viertels: undercity, neon_bazaar, frost_harbor, corporate oder north_tower |
| `widthTiles` | ganze Zahl | 10 bis 400 | ja | Breite in Kacheln |
| `heightTiles` | ganze Zahl | 10 bis 400 | ja | Höhe in Kacheln |
| `tileSizePx` | ganze Zahl | 8 bis 256 | ja | Kantenlänge einer Kachel in Pixeln |
| `surroundings` | Auswahl | roof, water, sky | ja | was jenseits der Karte zu sehen ist |
| `weather` | Objekt | ein Objekt { ... } | ja | Wetter auf dieser Ebene |
| `weather.outdoor` | Ja/Nein | true oder false | ja | false: Die ganze Ebene ist überdacht |
| `weather.roofedTileRects` | Zahlen-Zeilen | 0 bis 400 Zeilen aus je 4 Zahlen, je 0 bis 400 | ja | überdachte Bereiche [x, y, Breite, Höhe] in Kacheln |
| `legend` | Text-Tabelle | ein Objekt mit einem Eintrag je Kennung | ja | Kachelart je Zeichen |
| `tiles` | Text-Liste | 1 bis 400 Texte | ja | eine Zeile je Kachelreihe |
| `startPoints` | Objekt-Liste | 2 Objekte | ja | Startpunkt je Bruder |
| `startPoints[].player` | Auswahl | big, small | ja | big ist Kai, small ist Milo |
| `startPoints[].xPx` | Kommazahl | 0 bis 20000 | ja | Ort von links in Pixeln |
| `startPoints[].yPx` | Kommazahl | 0 bis 20000 | ja | Ort von oben in Pixeln |
| `elevator` | Objekt | ein Objekt { ... } | ja | Abfahrt |
| `elevator.xPx` | Kommazahl | 0 bis 20000 | ja | Ort von links in Pixeln |
| `elevator.yPx` | Kommazahl | 0 bis 20000 | ja | Ort von oben in Pixeln |
| `elevator.tileRect` | Zahlen-Liste | 4 Zahlen, je 0 bis 400 | ja | belegte Kacheln [x, y, Breite, Höhe] in Kacheln |
| `elevator.prop` | Text | Text, nicht leer | ja | Prop des Aufzugs |
| `landmarks` | Objekt | ein Objekt { ... } | ja | besondere Orte |
| `landmarks.mainPx` | Zahlen-Liste | 2 Zahlen, je 0 bis 20000 | ja | Wahrzeichen [x, y] in Pixeln |
| `landmarks.quietPx` | Zahlen-Liste | 2 Zahlen, je 0 bis 20000 | ja | Ruheort [x, y] in Pixeln |
| `landmarks.discoveryPx` | Zahlen-Liste | 2 Zahlen, je 0 bis 20000 | ja | Entdeckungsort [x, y] in Pixeln |
| `objectives` | Objekt-Liste | 0 bis 5000 Objekte | ja | Aufträge |
| `objectives[].type` | Verweis | Kennung aus objectives | ja | Auftragsart |
| `objectives[].tag` | Text | Text, nicht leer | ja | Marke, die Ziele und Kartenträger tragen |
| `objectives[].room` | ganze Zahl | 0 bis 400 | ja | Raum des Auftrags |
| `objectives[].target` | Text | Text, nicht leer | nein, sonst leer | Name der Zielperson, für {target} in den Texten der Auftragsart |
| `objectives[].props` | Text-Liste | 0 bis 20 Texte | ja | Props, die Ziel sind |
| `objectives[].spawns` | Text-Liste | 0 bis 20 Texte | ja | Figuren, die Ziel sind |
| `rooms` | Objekt-Liste | 0 bis 5000 Objekte | ja | Räume |
| `rooms[].id` | ganze Zahl | 0 bis 400 | ja | Nummer des Raums |
| `rooms[].kind` | Auswahl | home, bar, shop, office, lab, vault, factory, hideout, police, bank, secret, arena | ja | Art des Raums |
| `rooms[].tileRect` | Zahlen-Liste | 4 Zahlen, je 0 bis 400 | ja | Innenraum ohne Wände [x, y, Breite, Höhe] in Kacheln |
| `rooms[].owner` | Auswahl | civil, gang, corp, law, psycho | ja | Besitzer |
| `rooms[].restricted` | Ja/Nein | true oder false | ja | Betreten macht verdächtig |
| `rooms[].use` | Auswahl | none, shop, bar, club, clinic, weaponShop | nein, sonst none | besondere Nutzung |
| `buildings` | Objekt-Liste | 0 bis 5000 Objekte | ja | Häuser |
| `buildings[].kind` | Auswahl | home, bar, shop, office, lab, vault, factory, hideout, police, bank, secret, arena | ja | Art des Hauses |
| `buildings[].owner` | Auswahl | civil, gang, corp, law, psycho | ja | Besitzer |
| `buildings[].restricted` | Ja/Nein | true oder false | ja | Betreten macht verdächtig |
| `buildings[].rooms` | Zahlen-Liste | 1 bis 400 Zahlen, je 0 bis 400 | ja | Nummern der Räume |
| `buildings[].outerTileRects` | Zahlen-Zeilen | 1 bis 400 Zeilen aus je 4 Zahlen, je 0 bis 400 | ja | Außenmaße mit Wänden [x, y, Breite, Höhe] in Kacheln |
| `cutCorners` | Objekt-Liste | 0 bis 5000 Objekte | ja | abgeschrägte Hausecken |
| `cutCorners[].tileX` | ganze Zahl | 0 bis 400 | ja | Kachel von links |
| `cutCorners[].tileY` | ganze Zahl | 0 bis 400 | ja | Kachel von oben |
| `cutCorners[].towards` | Zahlen-Liste | 2 Zahlen, je -1 bis 1 | ja | Richtung ins Haus [dx, dy] |
| `zones` | Objekt-Liste | 0 bis 5000 Objekte | ja | Gebiete |
| `zones[].kind` | Auswahl | start, safe, gangTerritory, danceFloor, arena, secret, lobby, balcony | ja | Art des Gebiets |
| `zones[].xPx` | Kommazahl | 0 bis 20000 | ja | Ort von links in Pixeln |
| `zones[].yPx` | Kommazahl | 0 bis 20000 | ja | Ort von oben in Pixeln |
| `zones[].radiusPx` | Kommazahl | 1 bis 20000 | nein, sonst 0 | Radius eines Kreises in Pixeln |
| `zones[].room` | ganze Zahl | 0 bis 400 | nein, sonst -1 | Nummer des Raums; fehlt im Freien |
| `zones[].widthPx` | Kommazahl | 1 bis 20000 | ja | Breite eines Rechtecks in Pixeln |
| `zones[].heightPx` | Kommazahl | 1 bis 20000 | ja | Höhe eines Rechtecks in Pixeln |
| `zones[].group` | Text | Text, nicht leer | ja | Kennung der Gang-Gruppe in dieser Datei |
| `zones[].name` | Text | Text, nicht leer | ja | Name der Gang |
| `zones[].color` | Text | Text, nicht leer | ja | Farbe der Gang als #rrggbb |
| `doors` | Objekt-Liste | 0 bis 5000 Objekte | ja | Türen |
| `doors[].id` | Text | Text, nicht leer | ja | Kennung in dieser Datei |
| `doors[].tileX` | ganze Zahl | 0 bis 400 | ja | Kachel von links |
| `doors[].tileY` | ganze Zahl | 0 bis 400 | ja | Kachel von oben |
| `doors[].wall` | Auswahl | horizontal, vertical | ja | Richtung der Wand |
| `doors[].locked` | Ja/Nein | true oder false | ja | verriegelt |
| `doors[].rooms` | Zahlen-Liste | 0 bis 2 Zahlen, je 0 bis 400 | ja | angrenzende Räume |
| `doors[].outsideTile` | Zahlen-Liste | 2 Zahlen, je 0 bis 400 | ja | Kachel vor der Außentür |
| `doors[].front` | Ja/Nein | true oder false | ja | Vordereingang |
| `doors[].leadsTo` | Auswahl | none, vault, cell, restricted | nein, sonst none | was die verriegelte Tür schützt |
| `doors[].barrierProp` | Text | Text, nicht leer | nein, sonst leer | Energiebarriere, die mit dieser Tür aufgeht |
| `stations` | Objekt-Liste | 0 bis 5000 Objekte | ja | Orte zum Ansprechen und Benutzen |
| `stations[].kind` | Auswahl | shop, bar, fixer, mercenary, doc, weaponDealer, armorer, vending, atm, terminal | ja | Angebot |
| `stations[].xPx` | Kommazahl | 0 bis 20000 | ja | Ort von links in Pixeln |
| `stations[].yPx` | Kommazahl | 0 bis 20000 | ja | Ort von oben in Pixeln |
| `stations[].room` | ganze Zahl | 0 bis 400 | nein, sonst -1 | Nummer des Raums; fehlt im Freien |
| `stations[].spawn` | Text | Text, nicht leer | nein, sonst leer | Figur an der Station |
| `stations[].prop` | Text | Text, nicht leer | nein, sonst leer | Gerät an der Station |
| `stations[].offerSlotsPx` | Zahlen-Zeilen | 0 bis 400 Zeilen aus je 2 Zahlen, je 0 bis 20000 | nein, sonst leer | Plätze für ausliegende Ware [x, y] |
| `security` | Objekt-Liste | 0 bis 5000 Objekte | ja | Kameras und Geschütze |
| `spawns` | Objekt-Liste | 0 bis 5000 Objekte | ja | Figuren |
| `spawns[].id` | Text | Text, nicht leer | ja | Kennung in dieser Datei |
| `spawns[].kind` | Verweis | Kennung aus actors | ja | Art der Figur |
| `spawns[].xPx` | Kommazahl | 0 bis 20000 | ja | Ort von links in Pixeln |
| `spawns[].yPx` | Kommazahl | 0 bis 20000 | ja | Ort von oben in Pixeln |
| `spawns[].faction` | Auswahl | civil, gang, corp, law, psycho | ja | Seite |
| `spawns[].behavior` | Auswahl | idle, wander, guard, patrol | ja | Verhalten, solange nichts geschieht |
| `spawns[].room` | ganze Zahl | 0 bis 400 | nein, sonst -1 | Nummer des Raums; fehlt im Freien |
| `spawns[].group` | Text | Text, nicht leer | nein, sonst leer | Gang-Gruppe |
| `spawns[].facingDeg` | Kommazahl | 0 bis 360 | nein, sonst 90 | Anfangsblick in Grad; 90 ist unten |
| `spawns[].role` | Auswahl | none, target, boss, hostage, keyholder, psycho, gangLeader, guest, informant, singer | nein, sonst none | besondere Aufgabe |
| `spawns[].tag` | Text | Text, nicht leer | nein, sonst leer | Marke des Auftrags |
| `spawns[].patrolPx` | Zahlen-Zeilen | 0 bis 400 Zeilen aus je 2 Zahlen, je 0 bis 20000 | nein, sonst leer | Wachroute als Punkte [x, y] |
| `spawns[].drops` | Verweis | Kennung aus pickups | nein, sonst leer | fällt beim Tod sicher |
| `spawns[].armorPlates` | Ja/Nein | true oder false | nein, sonst false | trägt Platten: Körper zählt als Panzerung |
| `spawns[].psychoAbility` | Verweis | Kennung aus psychoAbilities | nein, sonst leer | Spezialangriff eines Cyberpsychos |
| `spawns[].affixes` | Verweis-Liste | 1 bis 7 Kennungen aus affixes | ja | Elite-Implantate |
| `pickups` | Objekt-Liste | 0 bis 5000 Objekte | ja | Funde und Waren |
| `pickups[].item` | Verweis | Kennung aus pickups | ja | was dort liegt |
| `pickups[].xPx` | Kommazahl | 0 bis 20000 | ja | Ort von links in Pixeln |
| `pickups[].yPx` | Kommazahl | 0 bis 20000 | ja | Ort von oben in Pixeln |
| `pickups[].priceCredits` | ganze Zahl | 0 bis 5000 | nein, sonst 0 | Preis im Laden; 0 heißt frei |
| `pickups[].amount` | ganze Zahl | 0 bis 1000 | nein, sonst 0 | Menge; 0 heißt eins, bei Credits der Betrag aus tuning/loot |
| `pickups[].earlyGun` | Ja/Nein | true oder false | nein, sonst false | Waffe nahe dem Start: statt item liegt dort eine aus tuning/loot, die noch kein Bruder trägt |
| `props` | Objekt-Liste | 0 bis 5000 Objekte | ja | Props |
| `props[].id` | Text | Text, nicht leer | ja | Kennung in dieser Datei |
| `props[].kind` | Verweis | Kennung aus props | ja | Art des Props |
| `props[].xPx` | Kommazahl | 0 bis 20000 | ja | Ort von links in Pixeln |
| `props[].yPx` | Kommazahl | 0 bis 20000 | ja | Ort von oben in Pixeln |
| `props[].rotationDeg` | Kommazahl | 0 bis 360 | ja | Drehung in Grad |
| `props[].variant` | ganze Zahl | 0 bis 20 | ja | Bildvariante ab 0 |
| `props[].room` | ganze Zahl | 0 bis 400 | nein, sonst -1 | Nummer des Raums; fehlt im Freien |
| `props[].tag` | Text | Text, nicht leer | nein, sonst leer | Marke des Auftrags |
| `lights` | Objekt-Liste | 0 bis 5000 Objekte | ja | ruhende Lichter |
| `lights[].prop` | Text | Text, nicht leer | ja | Quelle; ist sie zerstört, geht das Licht aus |
| `lights[].xPx` | Kommazahl | 0 bis 20000 | ja | Ort von links in Pixeln |
| `lights[].yPx` | Kommazahl | 0 bis 20000 | ja | Ort von oben in Pixeln |
| `lights[].radiusPx` | Kommazahl | 1 bis 2000 | ja | Radius in Pixeln |
| `lights[].color` | Text | Text, nicht leer | ja | Farbe als #rrggbb |
| `lights[].intensity` | Kommazahl | 0 bis 5 | ja | Stärke |
| `seed` | ganze Zahl | 0 bis 2147483647 | nein, sonst 0 | Startwert des Generators, nur Herkunft |
| `checked` | Ja/Nein | true oder false | nein, sonst true | Karte ist geprüft; false sperrt eine unfertige Karte |
| `check` | Objekt | ein Objekt { ... } | nein, sonst nicht vorhanden | was der Generator geprüft hat, nur Herkunft |
| `check.startPoints` | ganze Zahl | 0 bis 5000 | ja | Zahl der geprüften Einträge |
| `check.objectiveTargets` | ganze Zahl | 0 bis 5000 | ja | Zahl der geprüften Einträge |
| `check.stations` | ganze Zahl | 0 bis 5000 | ja | Zahl der geprüften Einträge |
| `check.rooms` | ganze Zahl | 0 bis 5000 | ja | Zahl der geprüften Einträge |
| `check.pickups` | ganze Zahl | 0 bis 5000 | ja | Zahl der geprüften Einträge |
| `check.spawns` | ganze Zahl | 0 bis 5000 | ja | Zahl der geprüften Einträge |
| `check.elevator` | Ja/Nein | true oder false | ja | Aufzug ist erreichbar |
| `check.keycardWithoutLockedDoor` | Ja/Nein | true oder false | ja | eine Schlüsselkarte ist ohne verriegelte Tür erreichbar |
| `check.roomShareReachable` | Kommazahl | 0 bis 1 | ja | erreichbarer Anteil jedes Raums |
| `check.checkRadiusPx` | Kommazahl | 1 bis 100 | ja | Radius des Prüfkreises in Pixeln |
| `check.gridPx` | Kommazahl | 1 bis 48 | ja | Raster der Prüfung in Pixeln |
| `check.reachPx` | Kommazahl | 1 bis 200 | ja | so nah muss man herankommen in Pixeln |
| `repairs` | Objekt-Liste | 0 bis 5000 Objekte | nein, sonst leer | Möbel, die im Weg standen und entfernt wurden |
| `repairs[].removed` | Text | Text, nicht leer | ja | Art des Möbels |
| `repairs[].tileX` | ganze Zahl | 0 bis 400 | ja | Kachel von links |
| `repairs[].tileY` | ganze Zahl | 0 bis 400 | ja | Kachel von oben |
| `repairs[].blocked` | Text | Text, nicht leer | ja | was dadurch versperrt war |
| `movedSpawns` | ganze Zahl | 0 bis 5000 | nein, sonst 0 | Zahl versetzter Figuren |
| `droppedSpawns` | ganze Zahl | 0 bis 5000 | nein, sonst 0 | Zahl gestrichener Figuren |
| `security[].kind` | Auswahl | camera, turret | ja | Gerät |
| `security[].prop` | Text | Text, nicht leer | ja | Prop des Geräts |
| `security[].xPx` | Kommazahl | 0 bis 20000 | ja | Ort von links in Pixeln |
| `security[].yPx` | Kommazahl | 0 bis 20000 | ja | Ort von oben in Pixeln |
| `security[].facingDeg` | Kommazahl | 0 bis 360 | nein, sonst 90 | Anfangsblick in Grad; 90 ist unten |

## mods

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `name` | Text | Text, nicht leer | ja | Name im Spiel |
| `description` | Text | Text, nicht leer | ja | Beschreibung mit Platzhaltern |
| `color` | Text | Text, nicht leer | ja | Farbe von Rahmen und Meldung als #rrggbb |
| `icon` | Verweis | Kennung aus sprites | ja | Bild |
| `passives` | Objekt-Liste | 0 bis 4 Objekte | nein, sonst leer | Dauerwirkungen |
| `passives[].type` | Text | Text, nicht leer | ja | Art des Bausteins (Dauerwirkung) |

## music

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `baseVolume` | Kommazahl | 0 bis 1 | ja | Grundlautstärke der Musik |
| `maxVolume` | Kommazahl | 0 bis 1 | ja | höchste Lautstärke der Musik |
| `cancelFadeSeconds` | Kommazahl | 0 bis 10 | ja | Blende, wenn ein Stück zurückkehrt, das noch ausklingt in Sekunden |
| `resumePosition` | Ja/Nein | true oder false | ja | ein Stück geht dort weiter, wo es unterbrochen wurde |
| `treeRadiusPx` | Kommazahl | 0 bis 2000 | ja | so nah am Weihnachtsbaum beginnt seine Musik in Pixeln |
| `treeReleasePx` | Kommazahl | 0 bis 2000 | ja | so fern vom Weihnachtsbaum endet sie in Pixeln |
| `duck` | Objekt | ein Objekt { ... } | ja | Zurücktreten im Kampf |
| `duck.boss` | Kommazahl | 0 bis 1 | ja | Lautstärkefaktor im Bosskampf |
| `duck.combatBase` | Kommazahl | 0 bis 1 | ja | Lautstärkefaktor im Kampf |
| `duck.combatPerAttacker` | Kommazahl | 0 bis 1 | ja | Abzug je Angreifer |
| `duck.maxAttackers` | ganze Zahl | 0 bis 50 | ja | höchstens gezählte Angreifer |
| `duck.combatPerWindup` | Kommazahl | 0 bis 1 | ja | Abzug je laufender Ansage |
| `duck.maxWindups` | ganze Zahl | 0 bis 50 | ja | höchstens gezählte Ansagen |
| `duck.combatFloor` | Kommazahl | 0 bis 1 | ja | leiser wird die Musik im Kampf nie |
| `duck.attackSeconds` | Kommazahl | 0 bis 10 | ja | Zeitkonstante beim Zurücktreten: so lange für 63 % des Wegs in Sekunden |
| `duck.releaseSeconds` | Kommazahl | 0 bis 10 | ja | Zeitkonstante der Rückkehr: so lange für 63 % des Wegs in Sekunden |
| `tracks` | Objekt-Tabelle | ein Objekt mit einem Eintrag je Kennung | ja | Musikstücke |
| `tracks.<kennung>.file` | Text | Text, nicht leer | ja | Datei in music/ |
| `tracks.<kennung>.lengthSeconds` | Kommazahl | 1 bis 3600 | ja | Länge in Sekunden |
| `tracks.<kennung>.gain` | Kommazahl | 0 bis 2 | ja | Ausgleich der Lautheit |
| `states` | Objekt-Tabelle | ein Objekt mit einem Eintrag je Kennung | ja | Musik je Spielzustand |
| `states.<kennung>.source` | Auswahl | track, district, sound | ja | Herkunft der Musik |
| `states.<kennung>.fadeOutSeconds` | Kommazahl | 0 bis 30 | ja | Ausblenden der alten Musik in Sekunden |
| `states.<kennung>.fadeInSeconds` | Kommazahl | 0 bis 30 | ja | Einblenden der neuen Musik in Sekunden |
| `states.<kennung>.id` | Verweis | Kennung aus music | ja | Stück oder Schleife |
| `states.<kennung>.id` | Verweis | Kennung aus sounds | ja | Stück oder Schleife |
| `moments` | Objekt-Tabelle | ein Objekt mit einem Eintrag je Kennung | ja | besondere Augenblicke; steht unter demselben Namen ein Stück in tracks, spielt es, sonst die Musik von state |
| `moments.<kennung>.state` | Text | Text, nicht leer | ja | Zustand aus states: seine Blenden und, ohne eigenes Stück, seine Musik |
| `districts` | Objekt-Liste | 1 bis 50 Objekte | ja | Musik je Viertel |
| `districts[].track` | Verweis | Kennung aus music | ja | Stück |
| `districts[].floors` | Zahlen-Liste | 1 bis 20 Zahlen, je 1 bis 99 | ja | Ebenen des Viertels |

## objectives

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `name` | Text | Text, nicht leer | ja | Kurzname der Auftragsart |
| `titles` | Text-Liste | 1 bis 6 Texte | ja | Titel; {target} ist der Name des Ziels |
| `descriptions` | Text-Liste | 1 bis 6 Texte | ja | Beschreibungen |
| `ways` | Text-Liste | 1 bis 5 Texte | ja | Hinweise auf Lösungswege |
| `rewardCredits` | ganze Zahl | 0 bis 1000 | ja | Lohn in Credits |
| `rewardCreditsPerFloor` | ganze Zahl | 0 bis 500 | nein, sonst 0 | Lohn je Ebene zusätzlich |
| `side` | Ja/Nein | true oder false | nein, sonst false | Nebenauftrag: der Aufzug wartet nicht auf ihn |
| `goal` | Objekt | ein Objekt { ... } | ja | wann der Auftrag erledigt ist |
| `goal.type` | Text | Text, nicht leer | ja | Art des Bausteins (Auftragsart) |
| `titlesMild` | Text-Liste | 3 Texte | ja | Titel außerhalb des Winters, gleich viele wie titles; fehlt: dieselben |
| `descriptionsMild` | Text-Liste | 3 Texte | ja | Beschreibungen außerhalb des Winters, gleich viele wie descriptions; fehlt: dieselben |

## options

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `name` | Text | Text, nicht leer | ja | Name im Menü |
| `help` | Text | Text, nicht leer | ja | Hilfetext unter der Zeile |
| `group` | Auswahl | picture, comfort, sound, controls | ja | Abschnitt im Menü |
| `order` | ganze Zahl | 0 bis 100 | ja | Platz im Abschnitt |
| `defaultChoice` | Text | Text, nicht leer | ja | Kennung der voreingestellten Stufe |
| `choices` | Objekt-Liste | 2 bis 20 Objekte | ja | wählbare Stufen |
| `choices[].id` | Text | Text, nicht leer | ja | Kennung, die in den Einstellungen gespeichert wird |
| `choices[].name` | Text | Text, nicht leer | ja | Name im Menü |
| `choices[].value` | Kommazahl | 0 bis 10 | nein, sonst 1 | Zahlenwert der Stufe, zum Beispiel Faktor, Zoom oder Dauer in Sekunden |
| `choices[].lightFactor` | Kommazahl | 0 bis 1 | nein, sonst 1 | Faktor auf Lichtblitze der Welt |
| `choices[].hurtFactor` | Kommazahl | 0 bis 1 | nein, sonst 1 | Faktor auf die Trefferwarnung am Bildrand |

## props

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `name` | Text | Text, nicht leer | ja | Name im Spiel |
| `sprites` | Verweis-Liste | 1 bis 12 Kennungen aus sprites | ja | Bilder je Variante; die Variante im Level zählt ab 0 |
| `blocksMovement` | Ja/Nein | true oder false | ja | versperrt den Weg |
| `blocksBullets` | Ja/Nein | true oder false | ja | hält Kugeln auf |
| `blocksSight` | Ja/Nein | true oder false | ja | versperrt die Sicht |
| `cover` | Auswahl | none, low, high | ja | Deckung |
| `footprintTilesX` | ganze Zahl | 1 bis 6 | ja | belegte Kacheln in der Breite |
| `footprintTilesY` | ganze Zahl | 1 bis 6 | ja | belegte Kacheln in der Tiefe |
| `destructible` | Ja/Nein | true oder false | ja | kann kaputtgehen |
| `health` | Kommazahl | 1 bis 2000 | ja | Haltbarkeit |
| `body` | Objekt | ein Objekt { ... } | nein, sonst nicht vorhanden | Körper relativ zum Fußpunkt; fehlt, wenn man hindurchgeht |
| `body.xPx` | Kommazahl | -200 bis 200 | ja | linke Kante in Pixeln |
| `body.yPx` | Kommazahl | -200 bis 200 | ja | obere Kante in Pixeln |
| `body.widthPx` | Kommazahl | 1 bis 400 | ja | Breite in Pixeln |
| `body.heightPx` | Kommazahl | 1 bis 400 | ja | Tiefe in Pixeln |
| `explosion` | Objekt | ein Objekt { ... } | nein, sonst nicht vorhanden | Explosion bei Zerstörung |
| `light` | Objekt | ein Objekt { ... } | nein, sonst nicht vorhanden | Lichtquelle |
| `light.xPx` | Kommazahl | -200 bis 200 | ja | Versatz nach rechts in Pixeln |
| `light.yPx` | Kommazahl | -200 bis 200 | ja | Versatz nach unten in Pixeln |
| `light.radiusPx` | Kommazahl | 10 bis 1000 | ja | Radius in Pixeln |
| `light.intensity` | Kommazahl | 0 bis 3 | ja | Stärke |
| `light.openIntensity` | Kommazahl | 0 bis 3 | nein, sonst 0 | Stärke, sobald der Aufzug offen ist |
| `light.colors` | Text-Liste | 1 bis 12 Texte | ja | Farbe je Variante; eine Farbe gilt für alle als #rrggbb |
| `interaction` | Objekt | ein Objekt { ... } | nein, sonst nicht vorhanden | was Interagieren bewirkt |
| `interaction.kind` | Auswahl | lightSwitch, vending, atm, terminal, mainframe, safe, hideout, christmasTree, elevator, cellBarrier, shopDisplay, gift, slot | ja | Art der Interaktion |
| `interaction.holdSeconds` | Kommazahl | 0 bis 20 | nein, sonst 0 | so lange muss Interagieren gehalten werden in Sekunden |
| `interaction.credits` | ganze Zahl | 0 bis 1000 | ja | Beute beim Aufbrechen |
| `interaction.hackerCredits` | ganze Zahl | 0 bis 1000 | ja | Beute beim Hacken |
| `interaction.isCrime` | Ja/Nein | true oder false | ja | zählt als Verbrechen |
| `turret` | Objekt | ein Objekt { ... } | nein, sonst nicht vorhanden | Werte eines Geschützes |
| `camera` | Objekt | ein Objekt { ... } | nein, sonst nicht vorhanden | Werte einer Kamera |
| `lootOnDestroy` | Objekt-Liste | 0 bis 6 Objekte | nein, sonst leer | Beute bei Zerstörung; jeder Eintrag würfelt für sich |
| `lootOnDestroy[].chance` | Kommazahl | 0 bis 1 | ja | Anteil der Zerstörungen mit diesem Fund |
| `lootOnDestroy[].items` | Verweis-Liste | 1 bis 20 Kennungen aus pickups | ja | mögliche Funde, gleich wahrscheinlich |
| `lootOnDestroy[].amountMin` | ganze Zahl | 1 bis 500 | nein, sonst 1 | kleinste Menge |
| `lootOnDestroy[].amountMax` | ganze Zahl | 1 bis 500 | nein, sonst 1 | größte Menge |
| `lootOnDestroy[].onlyIfUnused` | Ja/Nein | true oder false | nein, sonst false | nur, wenn vorher niemand das Prop benutzt hat |
| `breakSound` | Verweis | Kennung aus sounds | nein, sonst leer | Klang beim Zerbrechen; fehlt er, gilt der aus tuning/audio.json |
| `breakSoundFactor` | Kommazahl | 0 bis 2 | nein, sonst 1 | Faktor auf dessen Lautstärke; 0 heißt still |
| `explosion.radiusPx` | Kommazahl | 10 bis 300 | ja | Radius in Pixeln |
| `explosion.damage` | Kommazahl | 1 bis 300 | ja | Explosivschaden |
| `camera.rangePx` | Kommazahl | 50 bis 1000 | ja | Reichweite mit Sichtlinie in Pixeln |
| `camera.detectSeconds` | Kommazahl | 0,1 bis 10 | ja | Zeit bis zum Alarm in Sekunden |
| `camera.forgetSeconds` | Kommazahl | 0,1 bis 20 | ja | Zeit, bis ein halber Verdacht vergessen ist in Sekunden |
| `interaction.exitHoldSeconds` | Kommazahl | 0 bis 10 | ja | Haltezeit beim Aussteigen in Sekunden |
| `interaction.radiusPx` | Kommazahl | 10 bis 300 | ja | beide Brüder müssen so nah stehen in Pixeln |
| `interaction.radiusPx` | Kommazahl | 5 bis 200 | ja | so nah geht es von selbst auf in Pixeln |
| `interaction.creditsMin` | ganze Zahl | 0 bis 1000 | ja | wenigste Credits |
| `interaction.creditsMax` | ganze Zahl | 0 bis 1000 | ja | meiste Credits |
| `interaction.creditsChance` | Kommazahl | 0 bis 1 | ja | Anteil der Geschenke mit Credits |
| `interaction.itemChance` | Kommazahl | 0 bis 1 | ja | Anteil der Geschenke mit einem Item |
| `interaction.weaponChance` | Kommazahl | 0 bis 1 | ja | Anteil der Geschenke mit einer Waffe; in allen übrigen steckt ein Implantat |
| `interaction.raisesAlarm` | Ja/Nein | true oder false | ja | löst beim Abschluss Alarm aus |
| `interaction.opensAtHitDamage` | Kommazahl | 1 bis 500 | ja | springt durch einen Treffer mit so viel Schaden auf |
| `interaction.noiseRadiusPx` | Kommazahl | 0 bis 2000 | ja | Hörweite beim Knacken in Pixeln |
| `turret.rangePx` | Kommazahl | 50 bis 1000 | ja | Reichweite mit Sichtlinie in Pixeln |
| `turret.turnDegreesPerSecond` | Kommazahl | 10 bis 720 | ja | Drehtempo in Grad je Sekunde |
| `turret.lockArcDegrees` | Kommazahl | 1 bis 90 | ja | Winkel, ab dem das Anvisieren beginnt in Grad |
| `turret.lockSeconds` | Kommazahl | 0,1 bis 5 | ja | Anvisieren mit sichtbarer Ziellinie in Sekunden |
| `turret.cooldownSeconds` | Kommazahl | 0,1 bis 5 | ja | Abstand der Schüsse in Sekunden |
| `turret.projectileSpeedPxPerSecond` | Kommazahl | 50 bis 1000 | ja | Tempo feindlicher Kugeln in Pixeln je Sekunde |
| `turret.projectileRangePx` | Kommazahl | 50 bis 2000 | ja | Flugweite feindlicher Kugeln in Pixeln |
| `turret.damage` | Kommazahl | 0,5 bis 100 | ja | Schaden |
| `turret.damagePerFloor` | Kommazahl | 0 bis 20 | ja | zusätzlicher Schaden je Ebene |
| `turret.hostileDamageFactor` | Kommazahl | 0,1 bis 5 | ja | Schadensfaktor gegen die Brüder |
| `turret.aimFreezeSeconds` | Kommazahl | 0 bis 5 | ja | so lange vor dem Schuss steht die Ziellinie still in Sekunden |
| `turret.allyCooldownSeconds` | Kommazahl | 0,1 bis 5 | ja | Abstand der Schüsse für die Brüder in Sekunden |
| `turret.allyProjectileSpeedPxPerSecond` | Kommazahl | 50 bis 1000 | ja | Tempo der Kugeln für die Brüder in Pixeln je Sekunde |
| `interaction.priceCredits` | ganze Zahl | 1 bis 500 | ja | Preis in Credits |
| `interaction.emptyChance` | Kommazahl | 0 bis 1 | ja | Anteil der Käufe, nach denen der Automat leer ist |

## sounds

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `sounds` | Objekt-Tabelle | ein Objekt mit einem Eintrag je Kennung | ja | Klänge nach Kennung |
| `sounds.<kennung>.category` | Auswahl | weapon, hit, ui, voice, world, loop | ja | Klanggruppe |
| `sounds.<kennung>.files` | Text-Liste | 1 bis 20 Texte | ja | Dateien in sounds/, je Abspielen wird eine gewählt |
| `sounds.<kennung>.loop` | Ja/Nein | true oder false | ja | läuft ohne Ende |
| `sounds.<kennung>.volume` | Kommazahl | 0 bis 1 | ja | übliche Lautstärke |
| `sounds.<kennung>.lengthSeconds` | Kommazahl | 0,01 bis 600 | ja | Länge der längsten Datei in Sekunden |
| `sounds.<kennung>.volumeMin` | Kommazahl | 0 bis 1 | ja | leiseste Lautstärke im Spiel |
| `sounds.<kennung>.volumeMax` | Kommazahl | 0 bis 1 | ja | lauteste Lautstärke im Spiel |
| `sounds.<kennung>.pitchJitter` | Kommazahl | 0 bis 1 | ja | zufällige Tonhöhe als Anteil |
| `sounds.<kennung>.variantRates` | Zahlen-Liste | 0 bis 20 Zahlen, je 0,1 bis 4 | ja | Abspieltempo je Datei |
| `sounds.<kennung>.minGapSeconds` | Kommazahl | 0 bis 10 | ja | Wiederholsperre in Sekunden |
| `sounds.<kennung>.gapEverywhere` | Ja/Nein | true oder false | nein, sonst false | die Wiederholsperre gilt überall statt je Ort |
| `sounds.<kennung>.priority` | ganze Zahl | 0 bis 100 | ja | Vorrang bei Platzmangel; höher gewinnt |
| `sounds.<kennung>.mandatory` | Ja/Nein | true oder false | ja | darf nie wegfallen |
| `sounds.<kennung>.radiusPx` | Kommazahl | 0 bis 5000 | ja | Hörweite in Pixeln |
| `sounds.<kennung>.wallKeep` | Kommazahl | 0 bis 1 | ja | Anteil der Lautstärke, der je Wand bleibt |
| `sounds.<kennung>.minGain` | Kommazahl | 0 bis 1 | nein, sonst 0 | leiser wird der Klang nie, egal wie fern |
| `sounds.<kennung>.group` | Text | Text, nicht leer | ja | Gruppe der Schleife (weather, bed, emitter, indoor, music) |
| `sounds.<kennung>.district` | ganze Zahl | -1 bis 20 | nein, sonst -1 | nur in diesem Viertel, gezählt ab 0; -1 heißt überall |
| `sounds.<kennung>.glidePerSecond` | Kommazahl | 0 bis 20 | nein, sonst 0 | Lautstärkeänderung je Sekunde |
| `sounds.<kennung>.radiusPx` | Kommazahl | 0 bis 5000 | nein, sonst 0 | Hörweite; 0 heißt überall gleich laut in Pixeln |
| `sounds.<kennung>.propKinds` | Verweis-Liste | 1 bis 20 Kennungen aus props | ja | Props, von denen die Schleife kommt |

## sprites

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `tiles` | Objekt | ein Objekt { ... } | ja | Maße der Kachelbilder |
| `tiles.pixelsPerTile` | ganze Zahl | 8 bis 256 | ja | Bildpunkte je Kachel |
| `tiles.wallHeightPx` | ganze Zahl | 0 bis 256 | ja | sichtbare Wandhöhe in Pixeln |
| `tiles.wallTopOffsetY` | ganze Zahl | -256 bis 256 | ja | Versatz der Wandkrone nach unten |
| `tiles.wallFaceOffsetY` | ganze Zahl | -256 bis 256 | ja | Versatz der Wandfläche nach unten |
| `tiles.wallTopBits` | Objekt | ein Objekt { ... } | ja | Wertigkeit der Nachbarn in der Nummer der Wandkrone |
| `tiles.wallTopBits.north` | ganze Zahl | 1 bis 8 | ja | Nachbar im Norden |
| `tiles.wallTopBits.east` | ganze Zahl | 1 bis 8 | ja | Nachbar im Osten |
| `tiles.wallTopBits.south` | ganze Zahl | 1 bis 8 | ja | Nachbar im Süden |
| `tiles.wallTopBits.west` | ganze Zahl | 1 bis 8 | ja | Nachbar im Westen |
| `tiles.districts` | Text-Liste | 1 bis 20 Texte | ja | Kachelsätze in der Reihenfolge der Viertel |
| `characters` | Objekt-Tabelle | ein Objekt mit einem Eintrag je Kennung | ja | Figurensätze |
| `characters.<kennung>.directions` | Text-Liste | 1 bis 8 Texte | ja | Blickrichtungen im Dateinamen |
| `characters.<kennung>.idleFrames` | ganze Zahl | 1 bis 16 | ja | Bilder im Stand |
| `characters.<kennung>.walkFrames` | ganze Zahl | 1 bis 16 | ja | Bilder beim Laufen |
| `characters.<kennung>.leftMirrorsRight` | Ja/Nein | true oder false | ja | links ist das gespiegelte rechte Bild |
| `characters.<kennung>.headX` | Kommazahl | 0 bis 500 | ja | Kopfmitte von links in Bildpunkten |
| `characters.<kennung>.headY` | Kommazahl | 0 bis 500 | ja | Kopfmitte von oben in Bildpunkten |
| `characters.<kennung>.handX` | Kommazahl | 0 bis 500 | ja | Hand von links in Bildpunkten |
| `characters.<kennung>.handY` | Kommazahl | 0 bis 500 | ja | Hand von oben in Bildpunkten |
| `characters.<kennung>.corpse` | Verweis | Kennung aus sprites | ja | Bild am Boden |
| `characters.<kennung>.flying` | Ja/Nein | true oder false | ja | schwebt |
| `props` | Objekt-Tabelle | ein Objekt mit einem Eintrag je Kennung | ja | Bildvarianten der Props |
| `props.<kennung>.kind` | Verweis | Kennung aus props | ja | Art des Props |
| `props.<kennung>.variant` | ganze Zahl | 0 bis 50 | ja | Nummer der Variante |
| `props.<kennung>.variants` | ganze Zahl | 1 bis 50 | ja | Zahl der Varianten |
| `props.<kennung>.flat` | Ja/Nein | true oder false | ja | liegt flach und verdeckt nichts |
| `props.<kennung>.destroyed` | Verweis | Kennung aus sprites | ja | Bild nach der Zerstörung oder null |
| `props.<kennung>.district` | Text | Text, nicht leer | nein, sonst leer | nur in diesem Viertel |
| `props.<kennung>.glowStrength` | Kommazahl | 0 bis 1 | nein, sonst 1 | Stärke der Leuchtebene; Schrift wird bei voller Stärke unlesbar |
| `sprites` | Objekt-Liste | 1 bis 20000 Objekte | ja | alle Bilder |
| `sprites[].id` | Text | Text, nicht leer | ja | Pfad ohne Endung, zugleich die Kennung |
| `sprites[].width` | ganze Zahl | 1 bis 4096 | ja | Breite des Bildes in Bildpunkten |
| `sprites[].height` | ganze Zahl | 1 bis 4096 | ja | Höhe des Bildes in Bildpunkten |
| `sprites[].anchorX` | Kommazahl | -4096 bis 4096 | ja | Ankerpunkt von links in Bildpunkten |
| `sprites[].anchorY` | Kommazahl | -4096 bis 4096 | ja | Ankerpunkt von oben in Bildpunkten |
| `sprites[].glow` | Ja/Nein | true oder false | ja | es gibt dazu ein Bild <id>_glow |
| `sprites[].additive` | Ja/Nein | true oder false | nein, sonst false | wird als Licht addiert |

## texts

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `runtimePlaceholders` | Text-Liste | 0 bis 20 Texte | nein, sonst leer | Platzhalter, die erst das Spiel füllt |
| `entries` | Textlisten-Tabelle | ein Objekt mit einem Eintrag je Kennung | ja | Einträge dieses Themas; je Eintrag eine Liste von Fassungen |

## tuning/alarm

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `alarmSeconds` | Kommazahl | 1 bis 120 | ja | Dauer eines Alarms in Sekunden |
| `alarmRadiusPx` | Kommazahl | 50 bis 5000 | ja | so weit weckt ein Alarm Gegner in Pixeln |
| `callSeconds` | Kommazahl | 0 bis 20 | ja | Funkruf eines Menschen, bis die Meldung ankommt; Betäuben bricht ihn ab in Sekunden |
| `robotCallSeconds` | Kommazahl | 0 bis 20 | ja | Funkruf eines Roboters in Sekunden |
| `shoutRadiusPx` | Kommazahl | 0 bis 2000 | ja | so weit hört man den Ruf sofort in Pixeln |
| `radioRadiusPx` | Kommazahl | 0 bis 5000 | ja | so weit reicht die Funkmeldung in Pixeln |
| `callCooldownSeconds` | Kommazahl | 0 bis 120 | ja | Pause bis zum nächsten Funkruf in Sekunden |
| `reinforcementNoise` | Kommazahl | 0 bis 100 | ja | gesammelter Lärm im Sperrbereich, der Verstärkung ruft |
| `reinforcementNoiseDecayPerSecond` | Kommazahl | 0 bis 20 | ja | Lärm, der je Sekunde vergessen wird |
| `reinforcementExplosionNoise` | Kommazahl | 0 bis 100 | ja | Lärm einer Explosion |
| `reinforcementMinNoiseRadiusPx` | Kommazahl | 0 bis 3000 | ja | erst ab dieser Hörweite zählt ein Schuss in Pixeln |
| `reinforcementEtaSeconds` | Kommazahl | 1 bis 120 | ja | angesagte Zeit bis zur Ankunft in Sekunden |
| `reinforcementCount` | ganze Zahl | 1 bis 10 | ja | Gegner je Verstärkung |
| `reinforcementLateFloor` | ganze Zahl | 1 bis 20 | ja | ab dieser Ebene kommt einer mehr |
| `reinforcementHeavyFloor` | ganze Zahl | 1 bis 20 | ja | ab dieser Ebene ist ein Schwerer dabei |
| `reinforcementMinDistancePx` | Kommazahl | 0 bis 3000 | ja | so weit entfernt von jedem Bruder kommt sie herein in Pixeln |
| `gangCallFactor` | Kommazahl | 0 bis 5 | ja | Zeitfaktor auf den Funkruf einer Gang |
| `reinforcementNoisePerShot` | Kommazahl | 0 bis 20 | ja | Lärm eines Schusses, geteilt durch die Schüsse je Sekunde; höchstens 1 |
| `reinforcementSearchSeconds` | Kommazahl | 0 bis 120 | ja | so lange sucht die Verstärkung am gemeldeten Ort in Sekunden |
| `reinforcementEntryMinPx` | Kommazahl | 0 bis 3000 | ja | die Tür, durch die Verstärkung kommt, liegt mindestens so weit vom gemeldeten Ort in Pixeln |
| `reinforcementEntryMaxPx` | Kommazahl | 0 bis 3000 | ja | und höchstens so weit in Pixeln |
| `reinforcementOpenMinPx` | Kommazahl | 0 bis 3000 | ja | ohne passende Tür: kleinster Abstand des Eingangs zum gemeldeten Ort in Pixeln |
| `reinforcementOpenMaxPx` | Kommazahl | 0 bis 3000 | ja | ohne passende Tür: größter Abstand in Pixeln |
| `reinforcementRetrySeconds` | Kommazahl | 0,1 bis 60 | ja | ohne freien Eingang: Zeit bis zum nächsten Versuch in Sekunden |
| `reinforcementRetryMax` | ganze Zahl | 0 bis 20 | ja | so viele weitere Versuche, dann kommt sie nicht durch |
| `reinforcementReminderSeconds` | Kommazahl | 0 bis 120 | ja | so lange vor der Ankunft kommt die zweite Ansage in Sekunden |
| `loudShotMinPerSecond` | Kommazahl | 0,05 bis 10 | ja | ein lauter Schuss zählt umso weniger, je schneller die Waffe feuert; langsamer als so zählt keiner mehr |
| `reinforcementHeavyEvery` | ganze Zahl | 1 bis 20 | ja | jeder wievielte Mann der Verstärkung ein Schwerer ist |

## tuning/assist

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `normal` | Objekt | ein Objekt { ... } | ja | Vorgabe: das Spiel, wie es gedacht ist |
| `normal.damageTakenFactor` | Kommazahl | 0,1 bis 1 | ja | Faktor auf Schaden durch Gegner und Umwelt |
| `normal.reviveSecondsFactor` | Kommazahl | 0,1 bis 1 | ja | Faktor auf die Dauer des Aufhelfens |
| `normal.reviveHealthFactor` | Kommazahl | 1 bis 3 | ja | Faktor auf das Leben nach dem Aufhelfen |
| `gentle` | Objekt | ein Objekt { ... } | ja | Hilfe Sanft |
| `gentle.damageTakenFactor` | Kommazahl | 0,1 bis 1 | ja | Faktor auf Schaden durch Gegner und Umwelt |
| `gentle.reviveSecondsFactor` | Kommazahl | 0,1 bis 1 | ja | Faktor auf die Dauer des Aufhelfens |
| `gentle.reviveHealthFactor` | Kommazahl | 1 bis 3 | ja | Faktor auf das Leben nach dem Aufhelfen |
| `strong` | Objekt | ein Objekt { ... } | ja | Hilfe Stark |
| `strong.damageTakenFactor` | Kommazahl | 0,1 bis 1 | ja | Faktor auf Schaden durch Gegner und Umwelt |
| `strong.reviveSecondsFactor` | Kommazahl | 0,1 bis 1 | ja | Faktor auf die Dauer des Aufhelfens |
| `strong.reviveHealthFactor` | Kommazahl | 1 bis 3 | ja | Faktor auf das Leben nach dem Aufhelfen |

## tuning/audio

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `maxVoices` | ganze Zahl | 4 bis 64 | ja | höchstens so viele einmalige Klänge zugleich |
| `minAudibleGain` | Kommazahl | 0 bis 0,1 | ja | leisere Klänge entfallen ganz |
| `effectFactor` | Kommazahl | 0 bis 1 | ja | Pegelfaktor auf alle einmaligen Klänge |
| `ambienceFactor` | Kommazahl | 0 bis 1 | ja | Pegelfaktor auf alle Umgebungsschleifen |
| `gridPx` | Kommazahl | 8 bis 500 | ja | Klänge derselben Art gelten in diesem Raster als derselbe Ort in Pixeln |
| `impactGapSeconds` | Kommazahl | 0 bis 1 | ja | Mindestabstand aller Einschläge zusammen in Sekunden |
| `bigExplosionPx` | Kommazahl | 1 bis 1000 | ja | ab diesem Radius klingt eine Explosion groß in Pixeln |
| `impactFactor` | Kommazahl | 0 bis 1 | ja | Pegelfaktor für Einschläge in Stein und Holz |
| `indoorStepFactor` | Kommazahl | 0 bis 1 | ja | Pegelfaktor für Schritte drinnen |
| `npcStepFactor` | Kommazahl | 0 bis 1 | ja | Pegelfaktor für Schritte anderer Figuren |
| `steps` | Objekt | ein Objekt { ... } | ja | welcher Schritt auf welchem Boden klingt |
| `steps.indoorSound` | Verweis | Kennung aus sounds | ja | Schritt drinnen auf gewöhnlichem Boden |
| `steps.outdoorSound` | Verweis | Kennung aus sounds | ja | Schritt im Freien auf trockenem Boden |
| `steps.wetSound` | Verweis | Kennung aus sounds | ja | Schritt im Freien bei Regen |
| `steps.wetFromRain` | Kommazahl | 0 bis 1 | ja | ab dieser Regenstärke klingt der Boden nass |
| `steps.sneakFactor` | Kommazahl | 0 bis 1 | ja | Pegelfaktor beim Schleichen |
| `steps.grounds` | Objekt-Liste | 0 bis 20 Objekte | ja | Böden mit eigenem Schritt; sie gehen dem Regen vor |
| `steps.grounds[].tiles` | Text-Liste | 1 bis 20 Texte | ja | Kacheln aus tuning/tiles.json |
| `steps.grounds[].sound` | Verweis | Kennung aus sounds | nein, sonst leer | Schritt auf diesen Kacheln; ohne Angabe wie auf gewöhnlichem Boden |
| `steps.grounds[].winterSound` | Verweis | Kennung aus sounds | nein, sonst leer | Schritt im Winter; ohne Angabe gilt sound |
| `metalKinds` | Text-Liste | 0 bis 60 Texte | ja | Kacheln und Props, die beim Einschlag metallisch klingen |
| `nearFraction` | Kommazahl | 0,01 bis 1 | ja | Anteil der Hörweite, bei dem der halbe Pegel erreicht ist |
| `nearPower` | Kommazahl | 0,5 bis 4 | ja | Steilheit des Abfalls mit der Entfernung |
| `edgeFraction` | Kommazahl | 0 bis 0,99 | ja | ab diesem Anteil der Hörweite blendet der Klang aus |
| `edgePower` | Kommazahl | 0,1 bis 4 | ja | Steilheit dieses Ausblendens |
| `maxWalls` | ganze Zahl | 1 bis 20 | ja | höchstens gezählte Wände |
| `maxWindows` | ganze Zahl | 1 bis 20 | ja | höchstens gezählte Fenster |
| `windowKeep` | Kommazahl | 0 bis 1 | ja | Pegelanteil, der je Fenster bleibt |
| `roomKeep` | Kommazahl | 0 bis 1 | ja | Pegelanteil, der bleibt, wenn nur einer drinnen ist |
| `wallMuffle` | Kommazahl | 0 bis 1 | ja | Dumpfheit je Wand |
| `windowMuffle` | Kommazahl | 0 bis 1 | ja | Dumpfheit je Fenster |
| `roomMuffle` | Kommazahl | 0 bis 1 | ja | Dumpfheit, wenn nur einer drinnen ist |
| `panMax` | Kommazahl | 0 bis 1 | ja | stärkstes Panorama naher Klänge |
| `panHalfPx` | Kommazahl | 1 bis 2000 | ja | seitlicher Abstand für das halbe Panorama in Pixeln |
| `panDepthPx` | Kommazahl | 1 bis 5000 | ja | senkrechter Abstand, der das Panorama halbiert in Pixeln |
| `panMuffleLoss` | Kommazahl | 0 bis 1 | ja | so viel Panorama nimmt volle Dumpfheit |
| `farPanMax` | Kommazahl | 0 bis 1 | ja | stärkstes Panorama von Pflichtklängen außerhalb der Hörweite |
| `farPanHalfPx` | Kommazahl | 1 bis 2000 | ja | seitlicher Abstand für dessen halbes Panorama in Pixeln |
| `duckCombat` | Kommazahl | 0 bis 1 | ja | Pegelfaktor des Wetters im Kampf |
| `duckBoss` | Kommazahl | 0 bis 1 | ja | Pegelfaktor des Wetters im Bosskampf |
| `duckEmitterKeep` | Kommazahl | 0 bis 1 | ja | Anteil, den Feuer und Neon im Kampf sicher behalten |
| `duckBedKeep` | Kommazahl | 0 bis 1 | ja | Anteil, den das Bett des Viertels im Kampf sicher behält |
| `insideSeconds` | Kommazahl | 0,01 bis 5 | ja | Zeitkonstante beim Wechsel zwischen drinnen und draußen in Sekunden |
| `bedInsideLoss` | Kommazahl | 0 bis 1 | ja | so viel leiser ist das Bett des Viertels drinnen |
| `windInsideLoss` | Kommazahl | 0 bis 1 | ja | so viel leiser ist Wind drinnen |
| `rainInsideLoss` | Kommazahl | 0 bis 1 | ja | so viel leiser ist Regen drinnen |
| `stormInsideLoss` | Kommazahl | 0 bis 1 | ja | so viel leiser ist Schneesturm drinnen |
| `windBase` | Kommazahl | 0 bis 1 | ja | Windanteil, der immer zu hören ist |
| `windPerWind` | Kommazahl | 0 bis 1 | ja | Windanteil je Windstärke |
| `windPerSnow` | Kommazahl | 0 bis 1 | ja | Windanteil je Schneestärke |
| `emitterPower` | Kommazahl | 0,5 bis 4 | ja | Steilheit, mit der Feuer und Neon leiser werden |
| `emitterSumMax` | Kommazahl | 0,5 bis 3 | ja | viele Quellen zusammen höchstens so laut |
| `emitterPanPx` | Kommazahl | 1 bis 2000 | ja | seitlicher Abstand für volles Panorama von Feuer und Neon in Pixeln |
| `farFirstMinSeconds` | Kommazahl | 0 bis 120 | ja | frühester erster Fernklang in Sekunden |
| `farFirstMaxSeconds` | Kommazahl | 0 bis 120 | ja | spätester erster Fernklang in Sekunden |
| `farMinSeconds` | Kommazahl | 1 bis 300 | ja | kürzester Abstand zweier Fernklänge in Sekunden |
| `farMaxSeconds` | Kommazahl | 1 bis 300 | ja | längster Abstand zweier Fernklänge in Sekunden |
| `farSounds` | Objekt-Liste | 1 bis 10 Objekte | ja | Fernklänge je Viertel |
| `farSounds[].district` | Auswahl | undercity, neonBazaar, frostHarbor, corporate, northTower | ja | Viertel |
| `farSounds[].dark` | Objekt-Liste | 2 bis 12 Objekte | ja | Klänge, solange der Aufzug keinen Strom hat |
| `farSounds[].dark[].sound` | Verweis | Kennung aus sounds | ja | Klang aus der Ferne |
| `farSounds[].dark[].weight` | ganze Zahl | 1 bis 20 | ja | Gewicht bei der Auswahl |
| `farSounds[].dark[].gain` | Kommazahl | 0 bis 1 | ja | Pegel, nicht mit der Lautstärke des Klangs malgenommen |
| `farSounds[].hope` | Objekt-Liste | 2 bis 12 Objekte | ja | Klänge, sobald der Strom wieder da ist |
| `farSounds[].hope[].sound` | Verweis | Kennung aus sounds | ja | Klang aus der Ferne |
| `farSounds[].hope[].weight` | ganze Zahl | 1 bis 20 | ja | Gewicht bei der Auswahl |
| `farSounds[].hope[].gain` | Kommazahl | 0 bis 1 | ja | Pegel, nicht mit der Lautstärke des Klangs malgenommen |
| `events` | Objekt | ein Objekt { ... } | ja | Klänge einzelner Ereignisse |
| `events.rollFactor` | Kommazahl | 0 bis 2 | ja | Faktor auf ability_dash bei jeder Rolle |
| `events.chillFactor` | Kommazahl | 0 bis 2 | ja | Faktor auf freeze, wenn Eis jemanden neu verlangsamt |
| `events.takedownFactor` | Kommazahl | 0 bis 2 | ja | Faktor auf melee_hit beim stillen Niederschlag |
| `events.secretRoomFactor` | Kommazahl | 0 bis 2 | ja | Faktor auf jingle beim Fund des Geheimraums |
| `events.wantedSirenFactor` | Kommazahl | 0 bis 2 | ja | Faktor auf siren_far bei einem neuen Fahndungsstern |
| `events.propBreakSound` | Verweis | Kennung aus sounds | ja | Klang für Props ohne eigenen breakSound |
| `events.propBreakFactor` | Kommazahl | 0 bis 2 | ja | Faktor auf dessen Lautstärke |
| `events.hitGapSeconds` | Kommazahl | 0 bis 1 | ja | Mindestabstand der Treffertöne eines Bruders in Sekunden |
| `events.hitRapidFactor` | Kommazahl | 0 bis 2 | ja | Faktor auf den Trefferton bei Dauerfeuer |
| `events.hitRapidGapSeconds` | Kommazahl | 0 bis 1 | ja | Mindestabstand der Treffertöne bei Dauerfeuer in Sekunden |
| `events.hitNpcFactor` | Kommazahl | 0 bis 2 | ja | Faktor auf den Trefferton, wenn andere Figuren einander treffen |
| `events.hitNpcGapSeconds` | Kommazahl | 0 bis 1 | ja | Mindestabstand dieser Treffertöne in Sekunden |
| `events.holdTickSeconds` | Kommazahl | 0,1 bis 5 | ja | Abstand der Ticks, solange ein Bruder an einem Ding arbeitet in Sekunden |
| `events.gustDistancePx` | Kommazahl | 0 bis 2000 | ja | so weit neben einem Bruder setzt eine Böe ein in Pixeln |
| `events.combatLingerSeconds` | Kommazahl | 0 bis 30 | ja | so lange klingt die Kampfstimmung nach in Sekunden |
| `ambience` | Objekt | ein Objekt { ... } | ja | Umgebung: Wetter, Ferne, Hoffnungsmoment |
| `ambience.stormRainShare` | Kommazahl | 0 bis 1 | ja | so viel zählt Sturm als Niederschlag |
| `ambience.bedRainLoss` | Kommazahl | 0 bis 1 | ja | so viel leiser macht Niederschlag das Bett des Viertels |
| `ambience.bedStormLoss` | Kommazahl | 0 bis 1 | ja | so viel leiser macht Sturm das Bett |
| `ambience.bedWindLoss` | Kommazahl | 0 bis 1 | ja | so viel leiser macht Wind das Bett |
| `ambience.bedSnowLoss` | Kommazahl | 0 bis 1 | ja | so viel leiser macht Schnee das Bett |
| `ambience.bedFogLoss` | Kommazahl | 0 bis 1 | ja | so viel leiser macht Nebel das Bett |
| `ambience.bedWeatherMin` | Kommazahl | 0 bis 1 | ja | leiser macht Wetter das Bett nie |
| `ambience.bedHopeFactor` | Kommazahl | 0 bis 1 | ja | Pegelfaktor des Betts, sobald der Strom wieder da ist |
| `ambience.indoorRainGain` | Kommazahl | 0 bis 1 | ja | so viel lauter macht Niederschlag den Innenraumton |
| `ambience.indoorFightFactor` | Kommazahl | 0 bis 1 | ja | Pegelfaktor des Innenraumtons im Kampf |
| `ambience.emitterRainLoss` | Kommazahl | 0 bis 1 | ja | so viel leiser macht Niederschlag Feuer, Neon und Maschinen |
| `ambience.fireZoneReach` | Kommazahl | 0 bis 1 | ja | Anteil des Radius, ab dem eine Feuerfläche ganz nah klingt |
| `ambience.glidePerSecond` | Kommazahl | 0,1 bis 60 | ja | so schnell wandern Panorama und Dumpfheit der Schleifen je Sekunde |
| `ambience.campfireLevel` | Kommazahl | 0 bis 1 | ja | Pegel des Feuers in der Rast |
| `ambience.farGainMin` | Kommazahl | 0 bis 1 | ja | leisester Zufallsfaktor eines Fernklangs; der lauteste ist 1 |
| `ambience.farInsideLoss` | Kommazahl | 0 bis 1 | ja | so viel leiser sind Fernklänge drinnen |
| `ambience.farPan` | Kommazahl | 0 bis 1 | ja | so weit links oder rechts kommen Fernklänge höchstens |
| `ambience.farPanInsideLoss` | Kommazahl | 0 bis 1 | ja | so viel davon nimmt ein Dach |
| `ambience.farInsideMuffle` | Kommazahl | 0 bis 1 | ja | Dumpfheit der Fernklänge drinnen |
| `ambience.farAfterFightSeconds` | Kommazahl | 0 bis 120 | ja | so lange bleibt die Ferne nach einem Kampf mindestens still in Sekunden |
| `ambience.hopeCalmSeconds` | Kommazahl | 0 bis 120 | ja | so lange kommt nach der Rückkehr des Stroms kein Fernklang in Sekunden |
| `ambience.hopeSounds` | Objekt-Liste | 0 bis 10 Objekte | ja | Klänge nach der Rückkehr des Stroms, einmal je Ebene |
| `ambience.hopeSounds[].sound` | Verweis | Kennung aus sounds | ja | Klang des Hoffnungsmoments |
| `ambience.hopeSounds[].delaySeconds` | Kommazahl | 0 bis 30 | ja | Verzögerung ab der Rückkehr des Stroms in Sekunden |
| `ambience.hopeSounds[].gain` | Kommazahl | 0 bis 1 | ja | Pegel, nicht mit der Lautstärke des Klangs malgenommen |
| `ambience.hopeSounds[].pan` | Kommazahl | 0 bis 1 | ja | so weit links oder rechts höchstens |

## tuning/behavior

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `violenceRangePx` | Kommazahl | 0 bis 2000 | ja | Unbeteiligte fliehen vor Gewalt in dieser Nähe in Pixeln |
| `violenceFleeSeconds` | Kommazahl | 0 bis 60 | ja | so lange fliehen Zeugen von Gewalt in Sekunden |
| `hurtFleeSeconds` | Kommazahl | 0 bis 60 | ja | so lange fliehen Unbeteiligte, die selbst getroffen wurden in Sekunden |
| `surpriseReactionSeconds` | Kommazahl | 0 bis 5 | ja | wer aus dem Nichts getroffen wird, reagiert frühestens danach in Sekunden |
| `surprisePauseSeconds` | Kommazahl | 0 bis 5 | ja | und greift frühestens danach an in Sekunden |
| `joinFightRangePx` | Kommazahl | 0 bis 2000 | ja | ferner mischt sich niemand in einen fremden Kampf ein in Pixeln |
| `psychoFightRangePx` | Kommazahl | 0 bis 2000 | ja | dasselbe für Cyberpsychos in Pixeln |
| `stareTurnRadiansPerSecond` | Kommazahl | 0,1 bis 20 | ja | schneller dreht sich niemand zu einem Verdächtigen um |
| `brakeFactor` | Kommazahl | 1 bis 10 | ja | Bremsen geht so viel schneller als Anlaufen |
| `stuckMaxSeconds` | Kommazahl | 0,1 bis 10 | ja | mehr Zeit im Feststecken wird nicht gezählt in Sekunden |
| `sidestepAfterSeconds` | Kommazahl | 0 bis 10 | ja | wer so lange feststeckt, weicht zur Seite aus in Sekunden |
| `sidestepFactor` | Kommazahl | 0 bis 2 | ja | Anteil des Seitschritts am gewollten Tempo |
| `allyFollowFromPx` | Kommazahl | 0 bis 1000 | ja | näher läuft ein Verbündeter nicht auf in Pixeln |
| `allyHurryFromPx` | Kommazahl | 0 bis 2000 | ja | weiter hinten beeilt er sich in Pixeln |
| `bossRightMaxSeconds` | Kommazahl | 1 bis 120 | ja | so lange gilt das Angriffsrecht eines Bosses höchstens in Sekunden |
| `bossRethinkSeconds` | Kommazahl | 0,05 bis 5 | ja | passt gerade kein Angriff, sieht der Boss danach wieder nach in Sekunden |
| `bossSummonPauseSeconds` | Kommazahl | 0 bis 10 | ja | so lange wartet ein Boss nach dem Ruf nach Helfern in Sekunden |
| `bossHelperWakeStepSeconds` | Kommazahl | 0 bis 5 | ja | jeder weitere Helfer erwacht so viel später als der vorige in Sekunden |
| `returnAfterSeconds` | Kommazahl | 0 bis 30 | ja | wer weggestoßen wurde, sammelt sich erst so lange in Sekunden |
| `guardLookRadians` | Kommazahl | 0 bis 3,14 | ja | Blickschwenk einer Wache nach jeder Seite |
| `wanderMinPx` | Kommazahl | 0 bis 1000 | ja | kürzester Spaziergang Unbeteiligter in Pixeln |
| `wanderMaxPx` | Kommazahl | 1 bis 2000 | ja | weitester Spaziergang Unbeteiligter in Pixeln |
| `wanderMinSeconds` | Kommazahl | 0,1 bis 60 | ja | kürzeste Dauer eines Spaziergangs in Sekunden |
| `wanderMaxSeconds` | Kommazahl | 0,1 bis 120 | ja | längste Dauer eines Spaziergangs in Sekunden |
| `waypointMaxSeconds` | Kommazahl | 1 bis 120 | ja | ein Punkt der Runde, der so lange nicht erreicht ist, wird übersprungen in Sekunden |
| `repathMinSeconds` | Kommazahl | 0,1 bis 10 | ja | frühestens dann sucht eine Figur einen neuen Weg in Sekunden |
| `repathMaxSeconds` | Kommazahl | 0,1 bis 10 | ja | spätestens dann sucht sie einen neuen Weg in Sekunden |
| `unreachableSeconds` | Kommazahl | 0,1 bis 20 | ja | nach einem unerreichbaren Ziel wartet sie so lange in Sekunden |
| `turnAroundAfterStuckSeconds` | Kommazahl | 0 bis 10 | ja | wer beim Kreisen so lange feststeckt, wechselt die Seite in Sekunden |
| `fleeRethinkSeconds` | Kommazahl | 0,05 bis 5 | ja | Abstand der Entscheidungen auf der Flucht in Sekunden |
| `psychoReactionSeconds` | Kommazahl | 0,1 bis 5 | ja | Schreckmoment eines Cyberpsychos in Sekunden |
| `psychoRetrySeconds` | Kommazahl | 0,05 bis 5 | ja | ohne Angriffsrecht fragt er danach wieder in Sekunden |
| `psychoLeapStopPx` | Kommazahl | 0 bis 500 | ja | so weit vor dem Ziel endet sein Sprung in Pixeln |
| `searchLookRadians` | Kommazahl | 0 bis 3,14 | ja | Ausschlag beim Umsehen nach jeder Seite |
| `searchTravelMaxSeconds` | Kommazahl | 1 bis 120 | ja | so lange darf der Weg zum Suchort dauern in Sekunden |
| `shootRetryMinSeconds` | Kommazahl | 0 bis 10 | ja | ein Schütze ohne Angriffsrecht fragt frühestens danach wieder in Sekunden |
| `shootRetryMaxSeconds` | Kommazahl | 0 bis 10 | ja | und spätestens danach in Sekunden |
| `shootApproachSpeedFactor` | Kommazahl | 0 bis 2 | ja | Tempo, mit dem ein Schütze nachrückt |
| `flankUntilReachFactor` | Kommazahl | 1 bis 10 | ja | ein Flankierer kommt von der Seite, bis er auf dieses Vielfache seiner Reichweite heran ist |
| `strikeCircleSpeedFactor` | Kommazahl | 0 bis 2 | ja | Tempo beim Kreisen auf dem Wartering |
| `strikeApproachSpeedFactor` | Kommazahl | 0 bis 2 | ja | Tempo hinter einem Kameraden, der gerade ausholt |
| `holdBackNearPx` | Kommazahl | 0 bis 2000 | ja | wer auf einen Platz im Kampf wartet, weicht bis auf diesen Abstand zurück in Pixeln |
| `holdBackFarPx` | Kommazahl | 0 bis 2000 | ja | wer wartet und weiter weg ist, schließt auf in Pixeln |
| `stepForwardPx` | Kommazahl | 0 bis 2000 | ja | so nah vor einem Wartenden darf kein Bruder stehen, ohne dass er kämpft in Pixeln |
| `strikeQueueSeconds` | Kommazahl | 0 bis 5 | ja | holt schon ein anderer aus, fragt er danach wieder in Sekunden |
| `barkSeconds` | Kommazahl | 0,5 bis 20 | ja | so lange steht ein Zuruf über dem Kopf in Sekunden |
| `speechSeconds` | Kommazahl | 0,5 bis 20 | ja | so lange steht eine Zeile im Gespräch in Sekunden |
| `hintSeconds` | Kommazahl | 0,5 bis 30 | ja | so lange steht ein Hinweis in Sekunden |

## tuning/calm

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `maxProjectileSpeedPxPerSecond` | Kommazahl | 50 bis 1000 | ja | höchstes Tempo gegnerischer Kugeln, Bosse und Geschütze eingeschlossen in Pixeln je Sekunde |
| `maxProjectileRangePx` | Kommazahl | 50 bis 2000 | ja | größte Flugweite gegnerischer Kugeln, Bosse und Geschütze eingeschlossen in Pixeln |
| `maxProjectilesPerShot` | ganze Zahl | 1 bis 12 | ja | höchstens so viele Kugeln je Schuss eines Gegners |
| `minRangedWindupSeconds` | Kommazahl | 0,1 bis 3 | ja | kürzeste Ansage eines Schützen in Sekunden |
| `eliteRangedWindupSeconds` | Kommazahl | 0,1 bis 3 | ja | kürzeste Ansage eines Schützen mit Elite-Implantat in Sekunden |
| `minMeleeWindupSeconds` | Kommazahl | 0,1 bis 3 | ja | kürzeste Ansage eines Nahkämpfers in Sekunden |
| `minSpecialWindupSeconds` | Kommazahl | 0,1 bis 3 | ja | kürzeste Ansage eines Spezialangriffs von Cyberpsychos in Sekunden |
| `minTurretWindupSeconds` | Kommazahl | 0,1 bis 3 | ja | kürzestes sichtbares Anvisieren eines Geschützes in Sekunden |
| `minBossAnnounceSeconds` | Kommazahl | 0,1 bis 5 | ja | kürzeste Zeit von der ersten Ansage eines Bossangriffs bis zum ersten möglichen Treffer in Sekunden |
| `minBossRecoverySeconds` | Kommazahl | 0 bis 10 | ja | kürzeste Erholung eines Bosses nach jedem Angriff in Sekunden |
| `minAttackPauseSeconds` | Kommazahl | 0,1 bis 10 | ja | kürzeste Pause eines Gegners zwischen zwei Angriffen in Sekunden |
| `maxSpeedPxPerSecond` | Kommazahl | 50 bis 400 | ja | höchstes Grundtempo eines Gegners oder Bosses in Pixeln je Sekunde |
| `shootersPerBrotherByFloor` | Zahlen-Liste | 1 bis 99 Zahlen, je 1 bis 6 | ja | so viele Schützen dürfen einen Bruder zugleich angreifen, je Ebene |
| `shootersTotalByFloor` | Zahlen-Liste | 1 bis 99 Zahlen, je 1 bis 8 | ja | so viele Schützen dürfen insgesamt zugleich angreifen, je Ebene |
| `brawlersPerBrotherByFloor` | Zahlen-Liste | 1 bis 99 Zahlen, je 1 bis 6 | ja | so viele Nahkämpfer dürfen einen Bruder zugleich bedrängen, je Ebene |
| `maxFighters` | ganze Zahl | 1 bis 40 | ja | so viele Gegner kämpfen zugleich gegen die Brüder; die übrigen halten Abstand und rücken nach |
| `rightPauseSeconds` | Kommazahl | 0 bis 10 | ja | Atempause, bevor ein frei gewordenes Angriffsrecht wieder vergeben wird in Sekunden |
| `brawlerTimeoutSeconds` | Kommazahl | 0,5 bis 20 | ja | ein Nahkämpfer ohne Nähe verliert sein Recht nach dieser Zeit in Sekunden |
| `maxBossHelpers` | ganze Zahl | 1 bis 10 | ja | höchstens so viele lebende Helfer eines Bosses |
| `minBossThresholdGap` | Kommazahl | 0 bis 0,5 | ja | kleinster Abstand zweier Boss-Schwellen (Phase oder Helfer) als Lebensanteil |

## tuning/camera

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `fitWidth` | Kommazahl | 0,1 bis 1 | ja | beide Brüder passen in diesen Anteil der Bildbreite |
| `fitHeight` | Kommazahl | 0,1 bis 1 | ja | beide Brüder passen in diesen Anteil der Bildhöhe |
| `zoomRate` | Kommazahl | 0,1 bis 40 | ja | Annäherung an den Wunschzoom je Sekunde |
| `zoomOpenRate` | Kommazahl | 0,1 bis 40 | ja | Annäherung je Sekunde, wenn die gemeinsame Kamera aufzieht |
| `zoomRateAfterKey` | Kommazahl | 0,1 bis 40 | ja | Annäherung je Sekunde nach einem Tastendruck |
| `zoomKeySeconds` | Kommazahl | 0 bis 5 | ja | so lange gilt das schnelle Zoomen nach einem Tastendruck in Sekunden |
| `liftPx` | Kommazahl | 0 bis 200 | ja | Bildmitte liegt so weit über den Füßen in Pixeln |
| `leadSecondsX` | Kommazahl | 0 bis 1 | ja | waagerechte Vorausschau als Laufzeit |
| `leadSecondsY` | Kommazahl | 0 bis 1 | ja | senkrechte Vorausschau als Laufzeit |
| `leadMaxXPx` | Kommazahl | 0 bis 300 | ja | größte waagerechte Vorausschau in Pixeln |
| `leadMaxYPx` | Kommazahl | 0 bis 300 | ja | größte senkrechte Vorausschau in Pixeln |
| `aimLeadPx` | Kommazahl | 0 bis 300 | ja | Vorausschau in Zielrichtung in Pixeln |
| `sharedKeep` | Kommazahl | 0 bis 1 | ja | Restabstand der gemeinsamen Kamera je Schritt von einem Sechzigstel |
| `ownKeepFast` | Kommazahl | 0 bis 1 | ja | Restabstand der eigenen Kamera bei schnellem Übergang |
| `ownKeepNormal` | Kommazahl | 0 bis 1 | ja | Restabstand der eigenen Kamera bei normalem Übergang |
| `ownKeepSlow` | Kommazahl | 0 bis 1 | ja | Restabstand der eigenen Kamera bei sanftem Übergang |
| `calmDistancePx` | Kommazahl | 1 bis 500 | ja | unter diesem Restabstand bremst die Kamera weich in Pixeln |
| `calmMinFactor` | Kommazahl | 0 bis 1 | ja | kleinster Tempofaktor dabei |
| `marginSidePx` | Kommazahl | 0 bis 300 | ja | Rand links und rechts der Karte in Pixeln |
| `marginTopPx` | Kommazahl | 0 bis 300 | ja | Rand über der Karte in Pixeln |
| `marginBottomPx` | Kommazahl | 0 bis 300 | ja | Rand unter der Karte in Pixeln |
| `maxFrameSeconds` | Kommazahl | 0,02 bis 1 | ja | längere Bilder rechnet die Kamera nur mit dieser Dauer in Sekunden |

## tuning/campfire

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `quarrelSeconds` | Kommazahl | 1 bis 60 | ja | so lange dürfen sich uneinige Brüder noch umentscheiden in Sekunden |
| `brotherTrustStart` | ganze Zahl | 0 bis 100 | ja | Vertrauen der Brüder zu Beginn eines Laufs |
| `agreeTrust` | ganze Zahl | 0 bis 100 | ja | so viel Vertrauen bringt eine einige Antwort |
| `quarrelTrust` | ganze Zahl | 0 bis 100 | ja | so viel Vertrauen kostet ein Streit |
| `effects` | Objekt | ein Objekt { ... } | ja | ab wann die Werte der Stadt auf einer Ebene wirken |
| `effects.lowestValue` | ganze Zahl | -100 bis 0 | ja | tiefster Stand eines Wertes |
| `effects.highestValue` | ganze Zahl | 1 bis 100 | ja | höchster Stand eines Wertes |
| `effects.dearFromFear` | ganze Zahl | 1 bis 100 | ja | ab so viel Angst wird alles teurer |
| `effects.dearFromGang` | ganze Zahl | 1 bis 100 | ja | ab so viel Macht der Gangs wird alles teurer |
| `effects.dearFactor` | Kommazahl | 1 bis 3 | ja | Faktor auf die Preise bei Angst, mächtigen Gangs oder dunklen Läden |
| `effects.cheapFromTrust` | ganze Zahl | 1 bis 100 | ja | ab so viel Vertrauen wird alles billiger |
| `effects.cheapFromFestival` | ganze Zahl | 1 bis 100 | ja | ab so viel Fest wird alles billiger |
| `effects.cheapFactor` | Kommazahl | 0,2 bis 1 | ja | Faktor auf die Preise bei Vertrauen oder Fest |
| `effects.healFromResistance` | ganze Zahl | 1 bis 100 | ja | ab so viel Widerstand versorgen Bewohner die Brüder |
| `effects.healFraction` | Kommazahl | 0 bis 1 | ja | Lebensanteil dafür zu Beginn jeder Ebene |
| `effects.strongFromGang` | ganze Zahl | 1 bis 100 | ja | ab so viel Macht haben die Gangs mehr Leben |
| `effects.gangHealthFactor` | Kommazahl | 1 bis 3 | ja | Faktor auf ihr Leben |
| `effects.watchedFromPolice` | ganze Zahl | 1 bis 100 | ja | ab so viel Wissen der Polizei zählen Taten mehr |
| `effects.watchedHeatFactor` | Kommazahl | 1 bis 3 | ja | Faktor auf die Hitze jeder Tat dann |
| `effects.unknownToPolice` | ganze Zahl | -100 bis 0 | ja | bis zu diesem Stand hat sie die Spur verloren |
| `effects.unknownHeatFactor` | Kommazahl | 0 bis 1 | ja | Faktor auf die Hitze jeder Tat dann |
| `effects.newsSeconds` | Kommazahl | 0 bis 60 | ja | so lange nach der Ankunft kommt die Nachricht zur letzten Antwort in Sekunden |
| `effects.facePx` | Kommazahl | 50 bis 2000 | ja | so nah spricht ein Bewohner die Brüder auf ihre letzte Antwort an in Pixeln |
| `questions` | Objekt-Liste | 1 bis 20 Objekte | ja | Fragen der Reihe nach, eine je Rast |
| `questions[].id` | Text | Text, nicht leer | ja | Kennung; danach heißen auch ihre Texte in texts/campfire.json |
| `questions[].first` | Objekt | ein Objekt { ... } | ja | erste Antwort; sie gilt auch, wenn sich die Brüder nicht einigen |
| `questions[].first.credits` | ganze Zahl | -1000 bis 1000 | nein, sonst 0 | Credits sofort; negativ kostet, aber nie mehr, als da ist |
| `questions[].first.healthFraction` | Kommazahl | 0 bis 1 | nein, sonst 0 | Lebensanteil, den jeder zu Beginn der nächsten Ebene dazubekommt |
| `questions[].first.gangTruce` | Ja/Nein | true oder false | nein, sonst false | Gangs mit Revier geben auf der nächsten Ebene freies Geleit |
| `questions[].first.closesShops` | Ja/Nein | true oder false | nein, sonst false | Läden sind auf der nächsten Ebene dunkel und darum teurer |
| `questions[].first.trust` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Vertrauen der Bewohner |
| `questions[].first.resistance` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Widerstand gegen den Tower |
| `questions[].first.festival` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Fest auf den Straßen |
| `questions[].first.fear` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Angst |
| `questions[].first.ruin` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Zerstörung |
| `questions[].first.gang` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Macht der Gangs |
| `questions[].first.police` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Wissen der Polizei |
| `questions[].second` | Objekt | ein Objekt { ... } | ja | zweite Antwort |
| `questions[].second.credits` | ganze Zahl | -1000 bis 1000 | nein, sonst 0 | Credits sofort; negativ kostet, aber nie mehr, als da ist |
| `questions[].second.healthFraction` | Kommazahl | 0 bis 1 | nein, sonst 0 | Lebensanteil, den jeder zu Beginn der nächsten Ebene dazubekommt |
| `questions[].second.gangTruce` | Ja/Nein | true oder false | nein, sonst false | Gangs mit Revier geben auf der nächsten Ebene freies Geleit |
| `questions[].second.closesShops` | Ja/Nein | true oder false | nein, sonst false | Läden sind auf der nächsten Ebene dunkel und darum teurer |
| `questions[].second.trust` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Vertrauen der Bewohner |
| `questions[].second.resistance` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Widerstand gegen den Tower |
| `questions[].second.festival` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Fest auf den Straßen |
| `questions[].second.fear` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Angst |
| `questions[].second.ruin` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Zerstörung |
| `questions[].second.gang` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Macht der Gangs |
| `questions[].second.police` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Wissen der Polizei |

## tuning/city

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `mercenaryHealthPerFloor` | Kommazahl | 0 bis 500 | ja | Leben, das die Söldnerin beim Anheuern je Ebene dazubekommt |
| `santa` | Objekt | ein Objekt { ... } | ja | betrunkener Weihnachtsmann |
| `santa.kind` | Verweis | Kennung aus enemies | ja | Figur |
| `santa.items` | Verweis-Liste | 1 bis 20 Kennungen aus items | ja | eines davon gibt er sicher |
| `santa.credits` | ganze Zahl | 0 bis 1000 | ja | Credits dazu |
| `santa.creditsPerFloor` | ganze Zahl | 0 bis 200 | ja | weitere Credits je Ebene |
| `santa.distanceMinPx` | Kommazahl | 0 bis 3000 | ja | mindestens so weit weg von jedem Bruder in Pixeln |
| `santa.distanceMaxPx` | Kommazahl | 100 bis 4000 | ja | höchstens so weit weg von einem Bruder in Pixeln |
| `carol` | Objekt | ein Objekt { ... } | ja | Sternsinger am Weihnachtsbaum |
| `carol.singer` | Verweis | Kennung aus enemies | ja | Figur |
| `carol.singers` | ganze Zahl | 1 bis 6 | ja | so viele singen |
| `carol.seconds` | Kommazahl | 5 bis 300 | ja | so lange singen sie, wenn ein Bruder in der Nähe ist |
| `carol.songSeconds` | Kommazahl | 1 bis 60 | ja | Abstand zwischen zwei Liedzeilen in Sekunden |
| `carol.health` | Kommazahl | 1 bis 500 | ja | Leben je Spende für jeden, der steht |
| `carol.priceCredits` | ganze Zahl | 1 bis 500 | ja | Spende in Credits |
| `carol.distanceMinPx` | Kommazahl | 0 bis 3000 | ja | so weit weg vom Baum müssen beide Brüder sein, wenn sie auftauchen in Pixeln |
| `carol.distanceMaxPx` | Kommazahl | 100 bis 6000 | ja | weiter weg vom Baum lohnt es nicht in Pixeln |
| `carol.hearRangePx` | Kommazahl | 50 bis 3000 | ja | so nah läuft ihre Zeit, und so nah singen sie in Pixeln |
| `fire` | Objekt | ein Objekt { ... } | ja | Brand auf der Straße samt Feuerwehr zu Fuß |
| `fire.props` | Verweis-Liste | 1 bis 20 Kennungen aus props | ja | was im Freien brennen kann |
| `fire.distanceMinPx` | Kommazahl | 0 bis 3000 | ja | mindestens so weit weg von jedem Bruder in Pixeln |
| `fire.distanceMaxPx` | Kommazahl | 100 bis 4000 | ja | höchstens so weit weg vom nächsten Bruder in Pixeln |
| `fire.radiusPx` | Kommazahl | 20 bis 400 | ja | Radius zu Beginn in Pixeln |
| `fire.smallestRadiusPx` | Kommazahl | 5 bis 200 | ja | kleiner wird es erst, wenn es aus ist in Pixeln |
| `fire.clearancePx` | Kommazahl | 0 bis 500 | ja | so weit um das Feuer darf niemand stehen, wenn es ausbricht in Pixeln |
| `fire.seconds` | Kommazahl | 5 bis 300 | ja | längste Dauer |
| `fire.lonelySeconds` | Kommazahl | 5 bis 300 | ja | längste Dauer, wenn keine Feuerwehr durchkommt in Sekunden |
| `fire.fireman` | Verweis | Kennung aus enemies | ja | Figur |
| `fire.crew` | ganze Zahl | 1 bis 6 | ja | so viele kommen |
| `fire.alarmSeconds` | Kommazahl | 0 bis 100 | ja | so lange nach dem Ausbruch kommen sie in Sekunden |
| `fire.retrySeconds` | Kommazahl | 0,5 bis 60 | ja | neuer Versuch, wenn sie gerade nicht durchkommen in Sekunden |
| `fire.standPx` | Kommazahl | 30 bis 500 | ja | so weit vom Feuer stellen sie sich auf in Pixeln |
| `fire.sprayRangePx` | Kommazahl | 50 bis 600 | ja | so weit reicht ihr Strahl in Pixeln |
| `fire.spraySeconds` | Kommazahl | 0,5 bis 60 | ja | so lange löschen alle zusammen, bis es aus ist in Sekunden |
| `fire.shrinkPxPerSecond` | Kommazahl | 0 bis 200 | ja | so viel Radius nimmt es beim Löschen ab in Pixeln je Sekunde |
| `medics` | Objekt | ein Objekt { ... } | ja | Sanitäter zu Fuß |
| `medics.medic` | Verweis | Kennung aus enemies | ja | Figur |
| `medics.crew` | ganze Zahl | 1 bis 6 | ja | so viele kommen |
| `medics.distanceMaxPx` | Kommazahl | 100 bis 6000 | ja | so weit weg darf der Gefallene von den Brüdern liegen in Pixeln |
| `medics.standPx` | Kommazahl | 10 bis 300 | ja | so nah stellen sie sich zu ihm in Pixeln |
| `medics.seconds` | Kommazahl | 5 bis 300 | ja | längste Dauer des Einsatzes |
| `medics.treatSeconds` | Kommazahl | 0,1 bis 60 | ja | so lange arbeiten sie dort in Sekunden |
| `medics.reviveRangePx` | Kommazahl | 10 bis 1000 | ja | so nah muss ein liegender Bruder sein, damit sie ihm aufhelfen in Pixeln |
| `medics.reviveHealthFraction` | Kommazahl | 0,01 bis 1 | ja | Anteil seines Lebens danach |
| `medics.reviveInvulnerableSeconds` | Kommazahl | 0 bis 10 | ja | Schutzzeit danach in Sekunden |
| `medics.healRangePx` | Kommazahl | 10 bis 1000 | ja | so weit um sich heilen sie Passanten in Pixeln |
| `crew` | Objekt | ein Objekt { ... } | ja | Anmarsch von Feuerwehr und Sanitätern |
| `crew.entryMinPx` | Kommazahl | 0 bis 3000 | ja | mindestens so weit vom Ziel tauchen sie auf in Pixeln |
| `crew.entryMaxPx` | Kommazahl | 100 bis 4000 | ja | höchstens so weit vom Ziel tauchen sie auf in Pixeln |
| `crew.brotherMinPx` | Kommazahl | 0 bis 3000 | ja | mindestens so weit von jedem Bruder tauchen sie auf in Pixeln |
| `crew.arrivedPx` | Kommazahl | 30 bis 200 | ja | so nah an seinem Platz gilt ein Helfer als angekommen in Pixeln |
| `blessing` | Objekt | ein Objekt { ... } | ja | Weihnachtssegen an der Spendenbox |
| `blessing.priceCredits` | ganze Zahl | 1 bis 2000 | ja | Spende in Credits |
| `blessing.pricePerFloor` | ganze Zahl | 0 bis 500 | ja | weitere Credits je Ebene |
| `blessing.holdSeconds` | Kommazahl | 0,2 bis 5 | ja | Haltezeit, damit ihn niemand beim Beschenken aus Versehen kauft in Sekunden |
| `blessing.healthFraction` | Kommazahl | 0,01 bis 1 | ja | Anteil des Lebens, mit dem der Gefallene aufsteht |
| `blessing.invulnerableSeconds` | Kommazahl | 0 bis 10 | ja | Schutzzeit danach in Sekunden |
| `slot` | Objekt | ein Objekt { ... } | ja | Glücksautomat |
| `slot.prop` | Verweis | Kennung aus props | ja | Ding, das in Clubs und Bars dazukommt |
| `slot.priceCredits` | ganze Zahl | 1 bis 500 | ja | Einsatz in Credits |
| `slot.plays` | ganze Zahl | 1 bis 100 | ja | so viele Spiele je Ebene |
| `slot.backChance` | Kommazahl | 0 bis 1 | ja | Anteil der Spiele mit dem Einsatz zurück |
| `slot.doubleChance` | Kommazahl | 0 bis 1 | ja | Anteil der Spiele mit dem kleinen Gewinn |
| `slot.quadChance` | Kommazahl | 0 bis 1 | ja | Anteil der Spiele mit dem großen Gewinn |
| `slot.jackpotChance` | Kommazahl | 0 bis 1 | ja | Anteil der Spiele mit dem Jackpot |
| `slot.doubleFactor` | ganze Zahl | 1 bis 100 | ja | kleiner Gewinn als Vielfaches des Einsatzes |
| `slot.quadFactor` | ganze Zahl | 1 bis 100 | ja | großer Gewinn als Vielfaches des Einsatzes |
| `slot.jackpotFactor` | ganze Zahl | 1 bis 1000 | ja | Jackpot als Vielfaches des Einsatzes |
| `rooms` | Objekt | ein Objekt { ... } | ja | Kommentare der Brüder zu Räumen |
| `rooms.firstSeconds` | Kommazahl | 0 bis 300 | ja | früher sagt auf einer Ebene keiner etwas in Sekunden |
| `rooms.quietSeconds` | Kommazahl | 0 bis 300 | ja | so lange muss es vorher ruhig gewesen sein in Sekunden |
| `rooms.answerSeconds` | Kommazahl | 0,5 bis 30 | ja | so lange nach der ersten Zeile kommt die Antwort in Sekunden |
| `rooms.lineSeconds` | Kommazahl | 0,5 bis 30 | ja | so lange steht eine Zeile in Sekunden |
| `rooms.pauseSeconds` | Kommazahl | 0 bis 600 | ja | Pause bis zum nächsten Kommentar in Sekunden |
| `quiet` | Objekt | ein Objekt { ... } | ja | stiller Moment an einem warmen Ort |
| `quiet.prop` | Verweis | Kennung aus props | ja | Ding, an dem man sich wärmt |
| `quiet.rangePx` | Kommazahl | 20 bis 1000 | ja | so nah müssen alle Brüder daran stehen in Pixeln |
| `quiet.seconds` | Kommazahl | 0,5 bis 60 | ja | so lange müssen sie dort bleiben |
| `quiet.healthFraction` | Kommazahl | 0,01 bis 1 | ja | Anteil des höchsten Lebens, den jeder zurückbekommt |

## tuning/combat

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `maxDamageFactor` | Kommazahl | 1 bis 5 | ja | höchster Faktor aller Angriffsboni zusammen |
| `maxDamageReduction` | Kommazahl | 0 bis 0,9 | ja | höchste Schadensminderung aller Panzerungen zusammen, als Anteil |
| `brotherDamageFactor` | Kommazahl | 0 bis 1 | ja | Schadensfaktor, wenn ein Bruder den anderen trifft |
| `playerExplosionDamageFactor` | Kommazahl | 0 bis 1 | ja | Schadensfaktor jeder Explosion an einem Bruder |
| `unawareDamageFactor` | Kommazahl | 1 bis 5 | ja | Überraschungsfaktor gegen Ahnungslose |
| `sleepingDamageFactor` | Kommazahl | 1 bis 5 | ja | Überraschungsfaktor gegen Schlafende |
| `frozenMeleeDamageFactor` | Kommazahl | 1 bis 5 | ja | Überraschungsfaktor im Nahkampf gegen Eingefrorene |
| `damageByBody` | Objekt | ein Objekt { ... } | ja | Schadensfaktor je Schadensart gegen Fleisch, Panzerung und Roboter [flesh, armor, robot] |
| `damageByBody.kinetic` | Zahlen-Liste | 3 Zahlen, je 0 bis 5 | ja | Faktor gegen Fleisch, Panzerung, Roboter |
| `damageByBody.energy` | Zahlen-Liste | 3 Zahlen, je 0 bis 5 | ja | Faktor gegen Fleisch, Panzerung, Roboter |
| `damageByBody.shock` | Zahlen-Liste | 3 Zahlen, je 0 bis 5 | ja | Faktor gegen Fleisch, Panzerung, Roboter |
| `damageByBody.fire` | Zahlen-Liste | 3 Zahlen, je 0 bis 5 | ja | Faktor gegen Fleisch, Panzerung, Roboter |
| `damageByBody.cryo` | Zahlen-Liste | 3 Zahlen, je 0 bis 5 | ja | Faktor gegen Fleisch, Panzerung, Roboter |
| `damageByBody.explosive` | Zahlen-Liste | 3 Zahlen, je 0 bis 5 | ja | Faktor gegen Fleisch, Panzerung, Roboter |
| `damageByBody.blade` | Zahlen-Liste | 3 Zahlen, je 0 bis 5 | ja | Faktor gegen Fleisch, Panzerung, Roboter |
| `damageByBody.blunt` | Zahlen-Liste | 3 Zahlen, je 0 bis 5 | ja | Faktor gegen Fleisch, Panzerung, Roboter |
| `damageByBody.tranq` | Zahlen-Liste | 3 Zahlen, je 0 bis 5 | ja | Faktor gegen Fleisch, Panzerung, Roboter |
| `burnTickDamage` | Kommazahl | 0 bis 50 | ja | Schaden je Brandtakt |
| `burnTickSeconds` | Kommazahl | 0,05 bis 2 | ja | Abstand der Brandtakte in Sekunden |
| `burnSeconds` | Kommazahl | 0 bis 20 | ja | Branddauer nach einem Feuertreffer in Sekunden |
| `playerBurnSeconds` | Kommazahl | 0 bis 20 | ja | Branddauer eines Bruders nach einem Feuertreffer in Sekunden |
| `fireZoneTickDamage` | Kommazahl | 0 bis 50 | ja | Schaden je Takt im Feuerteppich |
| `fireZoneTickSeconds` | Kommazahl | 0,05 bis 2 | ja | Abstand der Takte im Feuerteppich in Sekunden |
| `fireZoneBurnSeconds` | Kommazahl | 0 bis 20 | ja | Branddauer nach dem Verlassen des Feuerteppichs in Sekunden |
| `chillSpeedFactor` | Kommazahl | 0,1 bis 1 | ja | Tempofaktor unterkühlter Gegner |
| `shockStunRobotSeconds` | Kommazahl | 0 bis 5 | ja | Betäubung von Robotern durch Schock in Sekunden |
| `shockStunPersonSeconds` | Kommazahl | 0 bis 5 | ja | Betäubung von Menschen durch Schock in Sekunden |
| `bossStunFactor` | Kommazahl | 0 bis 1 | ja | Faktor auf Betäubung bei Bossen |
| `bossStunMaxSeconds` | Kommazahl | 0 bis 5 | ja | längste Betäubung eines Bosses in Sekunden |
| `bossStunCooldownSeconds` | Kommazahl | 0 bis 60 | ja | Schutz eines Bosses vor der nächsten Betäubung in Sekunden |
| `explosionNoiseRadiusPx` | Kommazahl | 0 bis 3000 | ja | Hörweite einer Explosion in Pixeln |
| `explosionEdgeDamageFactor` | Kommazahl | 0 bis 1 | ja | Schadensfaktor am Rand einer Explosion |
| `explosionKnockbackPxPerSecond` | Kommazahl | 0 bis 2000 | ja | Rückstoß einer Explosion in Pixeln je Sekunde |
| `explosionTileDamage` | Kommazahl | 0 bis 500 | ja | fester Schaden einer Explosion an Kacheln |
| `explosionTileCenterDamage` | Kommazahl | 0 bis 500 | ja | zusätzlicher Schaden an Kacheln in der Mitte der Explosion |
| `explosionPropDamageFactor` | Kommazahl | 0 bis 5 | ja | Schadensfaktor einer Explosion an Props |
| `barrelFuseMinSeconds` | Kommazahl | 0 bis 2 | ja | kürzeste Verzögerung einer Kettenreaktion in Sekunden |
| `barrelFuseMaxSeconds` | Kommazahl | 0 bis 2 | ja | längste Verzögerung einer Kettenreaktion in Sekunden |
| `knockbackMaxPxPerSecond` | Kommazahl | 100 bis 2000 | ja | höchstes Tempo durch Rückstoß in Pixeln je Sekunde |
| `knockbackDecayPerSecond` | Kommazahl | 1 bis 40 | ja | Abklingen des Rückstoßes je Sekunde |
| `knockbackStopPxPerSecond` | Kommazahl | 0 bis 100 | ja | darunter endet der Rückstoß in Pixeln je Sekunde |
| `wallHitPxPerSecond` | Kommazahl | 50 bis 2000 | ja | ab diesem Rückstoß ist ein Aufprall an der Wand zu hören in Pixeln je Sekunde |
| `knockbackPersonFactor` | Kommazahl | 0 bis 5 | ja | Rückstoßfaktor bei Menschen |
| `knockbackArmorFactor` | Kommazahl | 0 bis 5 | ja | Rückstoßfaktor bei Gepanzerten |
| `knockbackRobotFactor` | Kommazahl | 0 bis 5 | ja | Rückstoßfaktor bei Robotern |
| `playerKnockbackFactor` | Kommazahl | 0 bis 5 | ja | Rückstoßfaktor bei den Brüdern |
| `bulletTileDamage` | Kommazahl | 0 bis 100 | ja | Schaden kinetischer Kugeln an Kacheln |
| `otherTileDamage` | Kommazahl | 0 bis 100 | ja | Schaden anderer Geschosse an Kacheln |
| `meleeTileDamageFactor` | Kommazahl | 0 bis 5 | ja | Anteil des Waffenschadens, der im Nahkampf an Kacheln ankommt |
| `deflectedSpeedFactor` | Kommazahl | 0,5 bis 3 | ja | Tempofaktor zurückgeworfener Kugeln |
| `deflectedSeconds` | Kommazahl | 0,1 bis 5 | ja | Flugzeit zurückgeworfener Kugeln in Sekunden |
| `maxProjectiles` | ganze Zahl | 50 bis 2000 | ja | höchstens gleichzeitig fliegende Geschosse |
| `brotherBulletMinDamage` | Kommazahl | 0 bis 100 | ja | schwächere Kugeln eines Bruders fliegen durch den anderen hindurch |
| `rapidAttacksPerSecond` | Kommazahl | 1 bis 40 | ja | ab dieser Rate gilt eine Waffe als Dauerfeuer: kein Trefferstopp, leiseres Echo, kleinerer Rückstoß im Bild |
| `grenadeDragPerSecond` | Kommazahl | 0 bis 20 | ja | Abbremsen geworfener Granaten je Sekunde |
| `grenadeContactSeconds` | Kommazahl | 0 bis 2 | ja | erst so kurz vor der Zündung bleibt eine Granate an Figuren hängen in Sekunden |
| `flameFullRangeFraction` | Kommazahl | 0 bis 1 | ja | Anteil der Flammenreichweite, auf dem Flammen noch voll wirken |
| `flamePropDamageFactor` | Kommazahl | 0 bis 10 | ja | Schadensfaktor von Flammen an brennbaren Props |
| `meleeLockedDoorDamageFactor` | Kommazahl | 0 bis 5 | ja | Anteil des Waffenschadens, der im Nahkampf ohne Werkzeug an verriegelten Türen ankommt |
| `meleeLockedDoorMinDamage` | Kommazahl | 0 bis 100 | ja | Mindestschaden dabei |
| `doorBashNoiseRadiusPx` | Kommazahl | 0 bis 2000 | ja | Hörweite eines Schlags gegen eine Tür in Pixeln |
| `lockedDoorBashNoiseRadiusPx` | Kommazahl | 0 bis 2000 | ja | Hörweite eines Schlags ohne Werkzeug gegen eine verriegelte Tür in Pixeln |
| `deflectedUnawareDamageFactor` | Kommazahl | 1 bis 5 | ja | Überraschungsfaktor zurückgeworfener Kugeln gegen Ahnungslose |
| `propsHitByEnemies` | Verweis-Liste | 1 bis 40 Kennungen aus props | ja | Props, die Kugeln der Gegner beschädigen; alle anderen halten stand |
| `flammableProps` | Verweis-Liste | 1 bis 40 Kennungen aus props | ja | Props, die Flammen beschädigen; alle anderen halten stand |
| `sustainedDamageByTier` | Zahlen-Zeilen | 4 Zeilen aus je 2 Zahlen, je 0 bis 500 | ja | erlaubter Schaden je Sekunde samt Nachladen je Waffenstufe ab 0, als [kleinster, größter] |
| `knockbackReferenceDamage` | Kommazahl | 1 bis 500 | ja | bei diesem Schaden wirkt der Rückstoß einer Waffe genau einfach |
| `knockbackMinFactor` | Kommazahl | 0 bis 1 | ja | kleinster Rückstoßfaktor schwacher Treffer |
| `knockbackMaxFactor` | Kommazahl | 1 bis 5 | ja | größter Rückstoßfaktor starker Treffer |
| `knockbackMeleeFactor` | Kommazahl | 0 bis 5 | ja | Rückstoßfaktor im Nahkampf |
| `flinchSeconds` | Kommazahl | 0 bis 1 | ja | Zucken eines getroffenen Gegners, Grunddauer in Sekunden |
| `flinchPerHealthFraction` | Kommazahl | 0 bis 3 | ja | zusätzliches Zucken in Sekunden, wenn der Treffer das ganze Leben kostete; sonst anteilig |
| `flinchMeleeSeconds` | Kommazahl | 0 bis 1 | ja | zusätzliches Zucken im Nahkampf in Sekunden |
| `flinchArmorFactor` | Kommazahl | 0 bis 2 | ja | Zeitfaktor auf das Zucken bei Gepanzerten |
| `flinchRobotFactor` | Kommazahl | 0 bis 2 | ja | Zeitfaktor auf das Zucken bei Robotern |
| `flinchPsychoFactor` | Kommazahl | 0 bis 2 | ja | Zeitfaktor auf das Zucken bei Cyberpsychos |
| `flinchKnockbackSeconds` | Kommazahl | 0 bis 1 | ja | zusätzliches Zucken bei vollem Rückstoß; sonst anteilig in Sekunden |
| `flinchFullKnockbackPxPerSecond` | Kommazahl | 1 bis 2000 | ja | ab diesem Rückstoß der Waffe gilt der volle Zuschlag in Pixeln je Sekunde |
| `explosionPropReachPx` | Kommazahl | 0 bis 100 | ja | so weit über den Radius hinaus trifft eine Explosion Props in Pixeln |
| `explosionPropFalloffPx` | Kommazahl | 0 bis 200 | ja | so weit über dem Radius sinkt der Schaden an Props auf null in Pixeln |
| `explosionTileReachPx` | Kommazahl | 0 bis 100 | ja | so weit über den Radius hinaus trifft eine Explosion Wände und Türen in Pixeln |
| `bodyHitExtraWidthPx` | Kommazahl | 0 bis 40 | ja | so viel breiter als ihr Radius ist eine Figur für Geschosse, je Seite in Pixeln |
| `bodyHitExtraHeightPx` | Kommazahl | 0 bis 40 | ja | so viel höher als ihr Radius ist eine Figur für Geschosse, nach oben und unten in Pixeln |
| `fireBodyFactor` | Kommazahl | 0 bis 2 | ja | Anteil des Körpers, der im Feuer zählt; wer es nur streift, brennt nicht |
| `coneSpeedMinFactor` | Kommazahl | 0,1 bis 2 | ja | langsamste Kugel eines Schrotschusses |
| `coneSpeedMaxFactor` | Kommazahl | 0,1 bis 2 | ja | schnellste Kugel eines Schrotschusses |

## tuning/doors

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `autoOpenDistancePx` | Kommazahl | 10 bis 200 | ja | Stehende öffnen eine Tür von selbst, wenn sie so nah sind in Pixeln |
| `keepOpenDistancePx` | Kommazahl | 10 bis 200 | ja | solange jemand so nah ist, bleibt sie offen in Pixeln |
| `openSeconds` | Kommazahl | 0,5 bis 60 | ja | so lange bleibt sie nach einem Bruder offen in Sekunden |
| `npcOpenSeconds` | Kommazahl | 0,1 bis 60 | ja | so lange bleibt sie nach anderen Figuren offen in Sekunden |
| `minOpenSeconds` | Kommazahl | 0 bis 60 | ja | so lange bleibt sie offen, nachdem niemand mehr nah ist in Sekunden |
| `sneakOpenSeconds` | Kommazahl | 0 bis 10 | ja | Haltezeit, um geduckt leise zu öffnen in Sekunden |
| `sneakCloseSeconds` | Kommazahl | 0 bis 10 | ja | Haltezeit, um geduckt leise zu schließen in Sekunden |
| `openNoiseRadiusPx` | Kommazahl | 0 bis 2000 | ja | Hörweite beim normalen Öffnen in Pixeln |
| `sneakNoiseRadiusPx` | Kommazahl | 0 bis 2000 | ja | Hörweite beim leisen Öffnen in Pixeln |
| `slamNoiseRadiusPx` | Kommazahl | 0 bis 2000 | ja | Hörweite, wenn sie im Lauf auffliegt in Pixeln |
| `closeNoiseRadiusPx` | Kommazahl | 0 bis 2000 | ja | Hörweite beim Zufallen in Pixeln |
| `lockpickSeconds` | Kommazahl | 0,5 bis 60 | ja | Haltezeit, um ein Schloss zu knacken in Sekunden |
| `lockpickNoiseRadiusPx` | Kommazahl | 0 bis 2000 | ja | Hörweite eines Klicks beim Knacken in Pixeln |
| `lockpickClickSeconds` | Kommazahl | 0,1 bis 20 | ja | Abstand der Klicks in Sekunden |
| `lockedMinHitDamage` | Kommazahl | 0 bis 500 | ja | schwächere Treffer prallen an verriegelten Türen ab |
| `unlockedForFactions` | Text-Liste | 1 bis 5 Texte | ja | diese Seiten gehen durch verriegelte Türen (civil, gang, corp, law, psycho) |
| `heldGapSeconds` | Kommazahl | 0 bis 20 | ja | Abstand, in dem eine verriegelte Tür einen Treffer wieder abweist und es meldet in Sekunden |

## tuning/economy

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `startCredits` | ganze Zahl | 0 bis 5000 | ja | Credits zu Beginn eines Laufs |
| `priceStepCredits` | ganze Zahl | 1 bis 100 | ja | Preise sind Vielfache davon |
| `shopDistrictFactors` | Zahlen-Liste | 5 Zahlen, je 0,1 bis 5 | ja | Ladenfaktor je Viertel, von der Unterstadt bis zum Nordturm |
| `shopPriceMin` | ganze Zahl | 0 bis 1000 | ja | billigste Ware im Laden in Credits |
| `shopPriceMax` | ganze Zahl | 1 bis 5000 | ja | teuerste Ware im Laden in Credits |
| `shopAmmoPrice` | ganze Zahl | 1 bis 1000 | ja | Munition im Laden, Grundpreis in Credits |
| `sellHoldSeconds` | Kommazahl | 0 bis 10 | ja | so lange muss Interagieren gehalten werden, um eine Waffe zu verkaufen in Sekunden |
| `sellFraction` | Kommazahl | 0 bis 1 | ja | Anteil des Ladenpreises, den der Laden für eine Waffe zahlt |
| `winePrice` | ganze Zahl | 0 bis 5000 | ja | Glühwein an der Bar, Grundpreis in Credits |
| `winePricePerFloor` | ganze Zahl | 0 bis 1000 | ja | Glühwein an der Bar, je Ebene |
| `healPrice` | ganze Zahl | 0 bis 5000 | ja | Heilung beim Doc, Grundpreis in Credits |
| `healPricePerFloor` | ganze Zahl | 0 bis 1000 | ja | Heilung beim Doc, je Ebene |
| `ammoPrice` | ganze Zahl | 0 bis 5000 | ja | Munition, Grundpreis in Credits |
| `ammoPricePerFloor` | ganze Zahl | 0 bis 1000 | ja | Munition, je Ebene |
| `platesPrice` | ganze Zahl | 0 bis 5000 | ja | Panzerplatten, Grundpreis in Credits |
| `platesPricePerFloor` | ganze Zahl | 0 bis 1000 | ja | Panzerplatten, je Ebene |
| `tierTwoGunPrice` | ganze Zahl | 0 bis 5000 | ja | Waffe der Stufe 2 beim Waffenhändler, Grundpreis in Credits |
| `tierTwoGunPricePerFloor` | ganze Zahl | 0 bis 1000 | ja | Waffe der Stufe 2 beim Waffenhändler, je Ebene |
| `tierThreeGunPrice` | ganze Zahl | 0 bis 5000 | ja | Waffe der Stufe 3 beim Waffenhändler, Grundpreis in Credits |
| `tierThreeGunPricePerFloor` | ganze Zahl | 0 bis 1000 | ja | Waffe der Stufe 3 beim Waffenhändler, je Ebene |
| `modPrice` | ganze Zahl | 0 bis 5000 | ja | Implantat beim Doc, Grundpreis in Credits |
| `modPricePerFloor` | ganze Zahl | 0 bis 1000 | ja | Implantat beim Doc, je Ebene |
| `mercenaryPrice` | ganze Zahl | 0 bis 5000 | ja | Söldnerin, Grundpreis in Credits |
| `mercenaryPricePerFloor` | ganze Zahl | 0 bis 1000 | ja | Söldnerin, je Ebene |
| `infoPrice` | ganze Zahl | 0 bis 5000 | ja | Auskunft, Grundpreis in Credits |
| `infoPricePerFloor` | ganze Zahl | 0 bis 1000 | ja | Auskunft, je Ebene |
| `keycardPrice` | ganze Zahl | 0 bis 5000 | ja | Schlüsselkarte bei der Fixerin, Grundpreis in Credits |
| `keycardPricePerFloor` | ganze Zahl | 0 bis 1000 | ja | Schlüsselkarte bei der Fixerin, je Ebene |
| `bribePrice` | ganze Zahl | 0 bis 5000 | ja | Bestechung eines Polizisten, Grundpreis in Credits |
| `bribePricePerFloor` | ganze Zahl | 0 bis 1000 | ja | Bestechung eines Polizisten, je Ebene |
| `bribeMaxStars` | ganze Zahl | 1 bis 6 | ja | bis zu so vielen Sternen nimmt ein Polizist Geld |
| `guardBribePrice` | ganze Zahl | 0 bis 5000 | ja | Bestechung einer Wache, Grundpreis in Credits |
| `guardBribePricePerFloor` | ganze Zahl | 0 bis 1000 | ja | Bestechung einer Wache, je Ebene |
| `guardBribeRadiusPx` | Kommazahl | 0 bis 2000 | ja | so weit schließt eine bestochene Wache Türen auf in Pixeln |
| `chipPrice` | ganze Zahl | 0 bis 5000 | ja | Klon-Chip, Grundpreis in Credits |
| `chipPricePerFloor` | ganze Zahl | 0 bis 1000 | ja | Klon-Chip, je Ebene |
| `barWineHealth` | Kommazahl | 0 bis 200 | ja | Leben durch Glühwein an der Bar |
| `barWineSeconds` | Kommazahl | 0 bis 300 | ja | Dauer der Stärkung durch Glühwein an der Bar in Sekunden |
| `barWineDamageFactor` | Kommazahl | 1 bis 3 | ja | Schadensfaktor durch Glühwein an der Bar |
| `ammoMagazineFraction` | Kommazahl | 0 bis 5 | ja | Munition je Kauf oder Fund als Anteil von maxAmmo der Waffe |
| `platesShield` | Kommazahl | 0 bis 500 | ja | Schild durch Panzerplatten |
| `platesMaxShield` | Kommazahl | 0 bis 500 | ja | höchster Schild durch Panzerplatten |
| `savedShopFactor` | Kommazahl | 0,1 bis 2 | ja | Ladenfaktor, nachdem die Brüder den Händler gerettet haben |
| `lostShopFactor` | Kommazahl | 0,1 bis 5 | ja | Ladenfaktor, nachdem Schutzgeld bezahlt wurde |
| `dealerTierThreeFromFloor` | ganze Zahl | 1 bis 20 | ja | ab dieser Ebene hat der Waffenhändler Stufe 3 |
| `terminalRadiusPx` | Kommazahl | 0 bis 5000 | ja | so weit schaltet ein Terminal Kameras und Geschütze aus in Pixeln |
| `terminalOffSeconds` | Kommazahl | 0 bis 600 | ja | so lange bleiben sie aus in Sekunden |
| `incidents` | Objekt | ein Objekt { ... } | ja | Vorfälle auf der Straße |
| `incidents.firstMinSeconds` | Kommazahl | 1 bis 1000 | ja | frühester erster Vorfall einer Ebene in Sekunden |
| `incidents.firstMaxSeconds` | Kommazahl | 1 bis 1000 | ja | spätester erster Vorfall einer Ebene, wenn es ruhig ist in Sekunden |
| `incidents.gapMinSeconds` | Kommazahl | 1 bis 1000 | ja | kürzester Abstand zwischen zwei Vorfällen in Sekunden |
| `incidents.gapMaxSeconds` | Kommazahl | 1 bis 1000 | ja | längster Abstand zwischen zwei Vorfällen in Sekunden |
| `incidents.calmSeconds` | Kommazahl | 0 bis 300 | ja | so lange muss es vorher ruhig gewesen sein in Sekunden |
| `incidents.retrySeconds` | Kommazahl | 1 bis 100 | ja | neuer Versuch, wenn es noch nicht ruhig ist in Sekunden |
| `incidents.rememberedKinds` | ganze Zahl | 0 bis 5 | ja | so viele letzte Arten kommen nicht gleich wieder |
| `incidents.gangster` | Verweis | Kennung aus enemies | ja | Gangster bei Schutzgeld und Streit |
| `incidents.officer` | Verweis | Kennung aus enemies | ja | Gegenseite beim Streit |
| `incidents.deliveryItems` | Verweis-Liste | 1 bis 20 Kennungen aus pickups | ja | mögliche Fehllieferungen |
| `incidents.fightersPerSide` | ganze Zahl | 1 bis 6 | ja | Figuren je Seite bei Schutzgeld und Streit |
| `incidents.shakedownSeconds` | Kommazahl | 5 bis 300 | ja | so lange haben die Brüder Zeit, den Händler zu retten in Sekunden |
| `incidents.shakedownRangePx` | Kommazahl | 100 bis 2000 | ja | nur so nah läuft die Zeit der Erpressung in Pixeln |
| `incidents.withdrawSeconds` | Kommazahl | 5 bis 1000 | ja | nach dieser Zeit endet jeder Vorfall von selbst in Sekunden |
| `incidents.quarrelSeconds` | Kommazahl | 5 bis 300 | ja | längste Dauer eines Streits in Sekunden |
| `incidents.distanceMinPx` | Kommazahl | 0 bis 3000 | ja | Vorfälle mit Figuren beginnen mindestens so weit weg in Pixeln |
| `incidents.distanceMaxPx` | Kommazahl | 100 bis 4000 | ja | Vorfälle mit Figuren beginnen höchstens so weit weg in Pixeln |
| `incidents.deliveryMinPx` | Kommazahl | 0 bis 1000 | ja | Fehllieferung mindestens so weit weg in Pixeln |
| `incidents.deliveryMaxPx` | Kommazahl | 50 bis 1000 | ja | Fehllieferung höchstens so weit weg in Pixeln |
| `incidents.deliveryWeaponChance` | Kommazahl | 0 bis 1 | ja | Anteil der Fehllieferungen mit einer Waffe dazu |
| `incidents.leaveDistancePx` | Kommazahl | 100 bis 3000 | ja | erst so weit weg verschwinden übrige Beteiligte in Pixeln |
| `incidents.maxActiveNpcs` | ganze Zahl | 1 bis 200 | ja | sind mehr Figuren in der Nähe der Brüder, beginnt nichts Neues |
| `incidents.noPlaceSeconds` | Kommazahl | 1 bis 300 | ja | neuer Versuch, wenn es ruhig war, aber kein Vorfall Platz fand in Sekunden |

## tuning/endings

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `pathFrom` | ganze Zahl | 1 bis 100 | ja | ab diesem Wert zählen Retten, Verdammen und Übernehmen als Weg der Stadt |
| `summit` | Objekt | ein Objekt { ... } | ja | die Abstimmung nach dem letzten Boss; Texte in texts/campfire.json |
| `summit.id` | Text | Text, nicht leer | ja | Kennung; danach heißen auch ihre Texte in texts/campfire.json |
| `summit.first` | Objekt | ein Objekt { ... } | ja | erste Antwort; sie gilt auch, wenn sich die Brüder nicht einigen |
| `summit.first.credits` | ganze Zahl | -1000 bis 1000 | nein, sonst 0 | Credits sofort; negativ kostet, aber nie mehr, als da ist |
| `summit.first.healthFraction` | Kommazahl | 0 bis 1 | nein, sonst 0 | Lebensanteil, den jeder zu Beginn der nächsten Ebene dazubekommt |
| `summit.first.gangTruce` | Ja/Nein | true oder false | nein, sonst false | Gangs mit Revier geben auf der nächsten Ebene freies Geleit |
| `summit.first.closesShops` | Ja/Nein | true oder false | nein, sonst false | Läden sind auf der nächsten Ebene dunkel und darum teurer |
| `summit.first.trust` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Vertrauen der Bewohner |
| `summit.first.resistance` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Widerstand gegen den Tower |
| `summit.first.festival` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Fest auf den Straßen |
| `summit.first.fear` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Angst |
| `summit.first.ruin` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Zerstörung |
| `summit.first.gang` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Macht der Gangs |
| `summit.first.police` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Wissen der Polizei |
| `summit.second` | Objekt | ein Objekt { ... } | ja | zweite Antwort |
| `summit.second.credits` | ganze Zahl | -1000 bis 1000 | nein, sonst 0 | Credits sofort; negativ kostet, aber nie mehr, als da ist |
| `summit.second.healthFraction` | Kommazahl | 0 bis 1 | nein, sonst 0 | Lebensanteil, den jeder zu Beginn der nächsten Ebene dazubekommt |
| `summit.second.gangTruce` | Ja/Nein | true oder false | nein, sonst false | Gangs mit Revier geben auf der nächsten Ebene freies Geleit |
| `summit.second.closesShops` | Ja/Nein | true oder false | nein, sonst false | Läden sind auf der nächsten Ebene dunkel und darum teurer |
| `summit.second.trust` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Vertrauen der Bewohner |
| `summit.second.resistance` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Widerstand gegen den Tower |
| `summit.second.festival` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Fest auf den Straßen |
| `summit.second.fear` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Angst |
| `summit.second.ruin` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Zerstörung |
| `summit.second.gang` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Macht der Gangs |
| `summit.second.police` | ganze Zahl | -10 bis 10 | nein, sonst 0 | Spur: Wissen der Polizei |
| `endings` | Objekt-Liste | 1 bis 20 Objekte | ja | Enden nach Vorrang: Das erste, dessen Bedingungen stimmen, gilt; das letzte hat keine |
| `endings[].id` | Text | Text, nicht leer | ja | Kennung; danach heißen seine Texte, seine Musik (ending_<Kennung>) und seine Zeile in der Statistik |
| `endings[].path` | Auswahl | open, rescue, doom, takeover | nein, sonst open | Bedingung: Weg der Stadt |
| `endings[].minBrotherTrust` | ganze Zahl | 0 bis 100 | nein, sonst 0 | Bedingung: mindestens so viel Vertrauen der Brüder |
| `endings[].minQuarrels` | ganze Zahl | 0 bis 99 | nein, sonst 0 | Bedingung: mindestens so oft waren sie uneinig |
| `endings[].maxQuarrels` | ganze Zahl | 0 bis 99 | nein, sonst 99 | Bedingung: höchstens so oft waren sie uneinig |
| `endings[].minSecretRooms` | ganze Zahl | 0 bis 99 | nein, sonst 0 | Bedingung: so viele Geheimräume haben sie im Lauf betreten |
| `endings[].sunShare` | Kommazahl | 0 bis 1 | ja | wie weit die Sonne aufgeht, 1 heißt ganz |
| `endings[].snowWindFactor` | Kommazahl | -2 bis 2 | ja | Wind im Bild: seitliches Tempo als Anteil des Falltempos |
| `endings[].lightColor` | Text | Text, nicht leer | ja | Farbe der Lichtpunkte und des Titels als #rrggbb |
| `endings[].lightMotion` | Auswahl | drift, rise, fall, swing | ja | Bewegung der Lichtpunkte |

## tuning/enemies

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `healthBase` | Kommazahl | 0,1 bis 10 | ja | Lebensfaktor auf Ebene 1 |
| `healthPerFloor` | Kommazahl | 0 bis 2 | ja | zusätzlicher Lebensfaktor je weiterer Ebene |
| `damageBase` | Kommazahl | 0,1 bis 10 | ja | Schadensfaktor auf Ebene 1 |
| `damagePerFloor` | Kommazahl | 0 bis 2 | ja | zusätzlicher Schadensfaktor je weiterer Ebene |
| `soloHealthFactor` | Kommazahl | 0,1 bis 2 | ja | Lebensfaktor, wenn nur ein Bruder spielt |
| `healthPerMod` | Kommazahl | 0 bis 1 | ja | zusätzlicher Lebensfaktor je Implantat eines Bruders im Schnitt |
| `damagePerMod` | Kommazahl | 0 bis 1 | ja | zusätzlicher Schadensfaktor je Implantat eines Bruders im Schnitt |
| `maxCountedMods` | ganze Zahl | 0 bis 100 | ja | höchstens so viele Implantate zählen |
| `bossHealthPerFloor` | Kommazahl | 0 bis 2 | ja | zusätzlicher Lebensfaktor eines Bosses je weiterer Ebene |
| `bossHealthPerMod` | Kommazahl | 0 bis 1 | ja | zusätzlicher Lebensfaktor eines Bosses je Implantat eines Bruders im Schnitt |
| `bossDamageFactor` | Kommazahl | 0,1 bis 5 | ja | Schadensfaktor aller Bosse |
| `bossDamagePerMod` | Kommazahl | 0 bis 1 | ja | zusätzlicher Schadensfaktor eines Bosses je Implantat eines Bruders im Schnitt |
| `armorPlatesHealthFactor` | Kommazahl | 1 bis 5 | ja | Lebensfaktor durch Platten |
| `eliteLateFloor` | ganze Zahl | 1 bis 20 | ja | ab dieser Ebene werden mehr Gegner Elite, je mehr Implantate die Brüder haben |
| `eliteChancePerMod` | Kommazahl | 0 bis 1 | ja | Anteil je Implantat eines Bruders im Schnitt |
| `brawlerSpeedFactor` | Kommazahl | 0,1 bis 2 | ja | Tempofaktor von Nahkämpfern auf ihr Grundtempo |
| `shooterSpeedFactor` | Kommazahl | 0,1 bis 2 | ja | Tempofaktor von Schützen auf ihr Grundtempo |
| `closeDistancePx` | Kommazahl | 50 bis 800 | ja | Wunschabstand der Stellung close in Pixeln |
| `flankerDistancePx` | Kommazahl | 50 bis 800 | ja | Wunschabstand der Stellung flanker in Pixeln |
| `anchorDistancePx` | Kommazahl | 50 bis 800 | ja | Wunschabstand der Stellung anchor in Pixeln |
| `approachDistanceFactor` | Kommazahl | 1 bis 3 | ja | rückt nach, wenn der Abstand den Wunschabstand um diesen Faktor übersteigt |
| `retreatDistanceFactor` | Kommazahl | 0 bis 1 | ja | weicht zurück, wenn der Abstand unter diesen Anteil des Wunschabstands fällt |
| `retreatSpeedFactor` | Kommazahl | 0 bis 1 | ja | Tempofaktor beim Zurückweichen |
| `flankerStrafeFactor` | Kommazahl | 0 bis 1 | ja | seitlicher Tempofaktor der Stellung flanker |
| `anchorStrafeFactor` | Kommazahl | 0 bis 1 | ja | seitlicher Tempofaktor der Stellung anchor |
| `flankOffsetPx` | Kommazahl | 0 bis 500 | ja | seitlicher Versatz beim Heranlaufen von der Flanke in Pixeln |
| `waitRingOuterPx` | Kommazahl | 50 bis 800 | ja | Nahkämpfer ohne Angriffsrecht warten innerhalb dieses Abstands in Pixeln |
| `waitRingInnerPx` | Kommazahl | 20 bis 800 | ja | und außerhalb dieses Abstands in Pixeln |
| `meleeReachFactor` | Kommazahl | 0,1 bis 1 | ja | sagt den Schlag an, sobald das Ziel in diesem Anteil der Reichweite ist |
| `aimLockSeconds` | Kommazahl | 0 bis 2 | ja | so lange vor dem Angriff steht die Richtung fest in Sekunden |
| `reactionMinSeconds` | Kommazahl | 0 bis 5 | ja | kürzeste Zeit vom Erkennen bis zum ersten Angriff in Sekunden |
| `reactionMaxSeconds` | Kommazahl | 0 bis 5 | ja | längste Zeit vom Erkennen bis zum ersten Angriff in Sekunden |
| `chaseWithoutSightSeconds` | Kommazahl | 0 bis 60 | ja | so lange läuft ein Gegner zum letzten bekannten Ort weiter in Sekunden |
| `combatSmoothingPerSecond` | Kommazahl | 1 bis 60 | ja | Annäherung an das Wunschtempo je Sekunde im Kampf |
| `calmSmoothingPerSecond` | Kommazahl | 1 bis 60 | ja | Annäherung an das Wunschtempo je Sekunde in Ruhe |
| `wanderSpeedFactor` | Kommazahl | 0 bis 1 | ja | Tempofaktor beim Schlendern |
| `collisionRadiusFactor` | Kommazahl | 0,3 bis 1 | ja | Körperradius an Wänden als Anteil des Trefferradius |
| `activeHalfWidthPx` | Kommazahl | 300 bis 3000 | ja | Gegner denken nur in diesem Abstand links und rechts eines Bruders in Pixeln |
| `activeHalfHeightPx` | Kommazahl | 300 bis 3000 | ja | Gegner denken nur in diesem Abstand über und unter einem Bruder in Pixeln |
| `bodyDistancePx` | Kommazahl | 0 bis 60 | ja | Mindestabstand zweier Figuren in Pixeln |
| `barkMaxCount` | ganze Zahl | 0 bis 20 | ja | höchstens so viele Sprüche |
| `barkWindowSeconds` | Kommazahl | 0 bis 20 | ja | innerhalb dieser Zeit in Sekunden |
| `allyDamageFactor` | Kommazahl | 0 bis 5 | ja | Schadensfaktor verbündeter Figuren |
| `allyStunSeconds` | Kommazahl | 0 bis 5 | ja | so lange betäuben Nahkampftreffer verbündeter Figuren in Sekunden |
| `allyHurryFactor` | Kommazahl | 1 bis 3 | ja | Tempofaktor verbündeter Figuren, die zurückgefallen sind |
| `fleeSpeedFactor` | Kommazahl | 0,5 bis 3 | ja | Tempofaktor auf der Flucht |
| `strafeMinSeconds` | Kommazahl | 0,2 bis 30 | ja | früheste Zeit, nach der ein Gegner die Seite wechselt in Sekunden |
| `strafeMaxSeconds` | Kommazahl | 0,2 bis 30 | ja | späteste Zeit, nach der ein Gegner die Seite wechselt in Sekunden |
| `summonMinPx` | Kommazahl | 0 bis 1000 | ja | Helfer eines Bosses erscheinen mindestens so weit von ihm in Pixeln |
| `summonMaxPx` | Kommazahl | 50 bis 2000 | ja | und höchstens so weit in Pixeln |
| `summonBrotherMinPx` | Kommazahl | 0 bis 1000 | ja | Abstand der Helfer zu den Brüdern in Pixeln |
| `summonBrotherCloseMinPx` | Kommazahl | 0 bis 1000 | ja | Abstand zu den Brüdern, wenn weiter weg kein Platz ist in Pixeln |
| `targetHealthFactor` | Kommazahl | 0,5 bis 10 | ja | Lebensfaktor einer Zielperson |
| `eliteLateAffixes` | Verweis-Liste | 1 bis 20 Kennungen aus affixes | ja | eines davon bekommen diese Gegner |
| `chatterRangePx` | Kommazahl | 0 bis 1000 | ja | Leute sprechen von selbst, wenn ein Bruder so nah ist in Pixeln |
| `chatterChance` | Kommazahl | 0 bis 1 | ja | Wahrscheinlichkeit, dass sie es dann tun |
| `chatterFirstMaxSeconds` | Kommazahl | 0 bis 120 | ja | spätester erster Gedanke einer Figur in Sekunden |
| `chatterMinSeconds` | Kommazahl | 1 bis 300 | ja | früheste Zeit bis zum nächsten Gedanken in Sekunden |
| `chatterMaxSeconds` | Kommazahl | 1 bis 300 | ja | späteste Zeit bis zum nächsten Gedanken in Sekunden |
| `watchRangePx` | Kommazahl | 0 bis 2000 | ja | so nah an einem Vorfall reden Leute über ihn in Pixeln |
| `soloStreet` | Objekt | ein Objekt { ... } | ja | Straßenfeinde, wenn nur ein Bruder spielt |
| `soloStreet.foes` | Kommazahl | 0 bis 100 | ja | Kampfgegner ohne Gangs, aber mit Zielpersonen und Cyberpsychos, fester Teil |
| `soloStreet.foesPerFloor` | Kommazahl | 0 bis 10 | ja | dazu je Ebene; abgerundet |
| `soloStreet.keep` | Objekt-Liste | 0 bis 20 Objekte | ja | Arten, von denen immer einige bleiben |
| `soloStreet.keep[].kind` | Verweis | Kennung aus enemies | ja | Art |
| `soloStreet.keep[].count` | ganze Zahl | 1 bis 50 | ja | so viele bleiben mindestens |
| `soloStreet.keep[].fromFloor` | ganze Zahl | 1 bis 100 | ja | erst ab dieser Ebene |

## tuning/entrances

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `rangePx` | Kommazahl | 100 bis 2000 | ja | so nah an einem Bruder und in Sicht beginnt ein Auftritt; ein Boss immer in Pixeln |
| `bossSeconds` | Kommazahl | 0,2 bis 5 | ja | Dauer bei einem Boss; so lange steht er höchstens still in Sekunden |
| `psychoSeconds` | Kommazahl | 0,2 bis 5 | ja | Dauer bei einem Cyberpsycho in Sekunden |
| `eliteSeconds` | Kommazahl | 0,2 bis 5 | ja | Dauer bei einer Elitetruppe in Sekunden |
| `pauseSeconds` | Kommazahl | 0 bis 20 | ja | Ruhe bis zum nächsten Auftritt in Sekunden |
| `eliteKinds` | Verweis-Liste | 1 bis 10 Kennungen aus enemies | ja | diese Arten treten auf, wenn sie Implantate tragen |
| `bossRingPx` | Kommazahl | 10 bis 300 | ja | Radius des Rings um einen Boss in Pixeln |
| `ringPx` | Kommazahl | 10 bis 300 | ja | Radius des Rings um alle anderen in Pixeln |

## tuning/feedback

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `hitStopTimeFactor` | Kommazahl | 0 bis 1 | ja | Tempo der Welt während eines Trefferstopps; 0 hält sie ganz an |
| `hitStopMaxSeconds` | Kommazahl | 0 bis 0,5 | ja | längster Trefferstopp in Sekunden |
| `hitStopGapSeconds` | Kommazahl | 0 bis 5 | ja | Mindestabstand zweier Trefferstopps in Sekunden |
| `hitStopCritSeconds` | Kommazahl | 0 bis 0,5 | ja | Trefferstopp bei einem kritischen Treffer in Sekunden |
| `hitStopMeleeSeconds` | Kommazahl | 0 bis 0,5 | ja | Trefferstopp bei einem Nahkampftreffer in Sekunden |
| `hitStopStrongMeleeSeconds` | Kommazahl | 0 bis 0,5 | ja | Trefferstopp bei einem starken Nahkampftreffer in Sekunden |
| `strongMeleeDamage` | Kommazahl | 0 bis 500 | ja | ab diesem Schaden gilt ein Nahkampftreffer als stark |
| `hitStopKillSeconds` | Kommazahl | 0 bis 0,5 | ja | Trefferstopp bei einer Tötung in Sekunden |
| `hitStopHeavyKillSeconds` | Kommazahl | 0 bis 0,5 | ja | Trefferstopp bei der Tötung eines Schweren in Sekunden |
| `shakeMaxPx` | Kommazahl | 0 bis 40 | ja | stärkstes Wackeln in Pixeln |
| `shakeFactor` | Kommazahl | 0 bis 5 | ja | Faktor von Stärke auf Pixel |
| `shakeDecayPerSecond` | Kommazahl | 0 bis 100 | ja | Abklingen des Wackelns je Sekunde |
| `kickMaxPx` | Kommazahl | 0 bis 40 | ja | stärkster Kamerastoß in eine Richtung in Pixeln |
| `kickDecayPerSecond` | Kommazahl | 0 bis 100 | ja | Abklingen des Kamerastoßes je Sekunde |
| `flashDecayPerSecond` | Kommazahl | 0 bis 100 | ja | Abklingen eines Bildschirmblitzes je Sekunde |
| `numberMergeSeconds` | Kommazahl | 0 bis 5 | ja | Treffer in dieser Zeit ergeben eine Zahl in Sekunden |
| `numberGrowMaxSeconds` | Kommazahl | 0 bis 10 | ja | so lange wächst eine Zahl höchstens, dann beginnt eine neue in Sekunden |
| `numberStrongFactor` | Kommazahl | 1 bis 5 | ja | über diesem Wirkfaktor (Körper, Überraschung, Boss-Schutz) steht die Zahl als wirksam da |
| `numberWeakFactor` | Kommazahl | 0 bis 1 | ja | unter diesem Wirkfaktor steht die Zahl als schwach da |
| `numberSeconds` | Kommazahl | 0,1 bis 5 | ja | Anzeigedauer eines schwebenden Textes in Sekunden |
| `numberRisePxPerSecond` | Kommazahl | 0 bis 200 | ja | Aufstieg eines schwebenden Textes in Pixeln je Sekunde |
| `numberSmallMax` | ganze Zahl | 1 bis 12 | ja | so viele gewöhnliche Schadenszahlen stehen höchstens zugleich im Bild |
| `numberLargeMax` | ganze Zahl | 1 bis 14 | ja | so viele starke und kritische dazu |
| `signSearchersMax` | ganze Zahl | 0 bis 20 | ja | bei so vielen Suchenden läuft die Uhr über dem Kopf, den nächsten zuerst |
| `signSuspiciousMax` | ganze Zahl | 1 bis 20 | ja | über so vielen Arglosen steht das Zeichen für Verdacht, der stärkste zuerst |
| `signNamesMax` | ganze Zahl | 1 bis 20 | ja | über so vielen Gegnern stehen höchstens Namen, den nächsten zuerst |
| `signNamesLateMax` | ganze Zahl | 1 bis 20 | ja | dasselbe auf späten Ebenen |
| `signNamesLateFloor` | ganze Zahl | 1 bis 20 | ja | ab dieser Ebene gilt signNamesLateMax |
| `numberStackMax` | ganze Zahl | 1 bis 10 | ja | höchstens gestapelte Texte |
| `flinchGapSeconds` | Kommazahl | 0 bis 5 | ja | Mindestabstand, in dem ein Gegner taumelt in Sekunden |
| `flinchMaxSeconds` | Kommazahl | 0 bis 2 | ja | längster Anteil des Taumelns durch verlorenes Leben; Schlag und Rückstoß kommen dazu in Sekunden |
| `corpseThrowMaxPx` | Kommazahl | 0 bis 300 | ja | so weit fliegt ein Besiegter höchstens in Pixeln |
| `rumbleHeavyShot` | Kommazahl | 0 bis 1 | ja | Vibration beim Schuss einer schweren Waffe |
| `rumbleHeavyShotSeconds` | Kommazahl | 0 bis 2 | ja | Dauer dieser Vibration in Sekunden |
| `noticeShortSeconds` | Kommazahl | 0,5 bis 20 | ja | Anzeigedauer unwichtiger Meldungen in Sekunden |
| `noticeSeconds` | Kommazahl | 0,5 bis 20 | ja | Anzeigedauer normaler Meldungen in Sekunden |
| `noticeImportantSeconds` | Kommazahl | 0,5 bis 20 | ja | Anzeigedauer wichtiger Meldungen in Sekunden |
| `secondsPerLetter` | Kommazahl | 0 bis 0,2 | ja | Lesezeit je Buchstabe: Lange Meldungen und Zeilen stehen mindestens so lange |
| `gainNumberMin` | Kommazahl | 1 bis 100 | ja | weniger Leben oder Schild auf einmal zeigt keine schwebende Zahl |
| `noticeUrgentSeconds` | Kommazahl | 0,5 bis 20 | ja | Anzeigedauer dringender Meldungen, die andere verdrängen in Sekunden |
| `kickFactor` | Kommazahl | 0 bis 5 | ja | Faktor von Stärke auf Pixel des Kamerastoßes |
| `throwExplosiveColor` | Text | Text, nicht leer | ja | Farbe geworfener Sprengsätze als #rrggbb |
| `throwElectricColor` | Text | Text, nicht leer | ja | Farbe geworfener Schockladungen als #rrggbb |
| `throwFireColor` | Text | Text, nicht leer | ja | Farbe geworfener Brandflaschen als #rrggbb |
| `bottleColor` | Text | Text, nicht leer | ja | Farbe einer leeren Flasche als #rrggbb |
| `droneBulletColor` | Text | Text, nicht leer | ja | Geschossfarbe der Begleitdrohne als #rrggbb |
| `bossBulletColor` | Text | Text, nicht leer | ja | Geschossfarbe der Bosse als #rrggbb |
| `turretBulletColor` | Text | Text, nicht leer | ja | Geschossfarbe feindlicher Geschütze als #rrggbb |
| `turretAllyBulletColor` | Text | Text, nicht leer | ja | Geschossfarbe übernommener Geschütze als #rrggbb |
| `strongHitDamage` | Kommazahl | 1 bis 500 | ja | ab diesem Schaden wackelt das Bild beim eigenen Treffer |
| `shakeStrongHit` | Kommazahl | 0 bis 20 | ja | Stärke bei einem solchen Treffer |
| `shakeKill` | Kommazahl | 0 bis 20 | ja | Stärke, wenn ein Bruder jemanden besiegt |
| `shakeRobotKill` | Kommazahl | 0 bis 20 | ja | Stärke, wenn ein Roboter zerplatzt |
| `shakeHeavyShot` | Kommazahl | 0 bis 20 | ja | Stärke beim Schuss einer schweren Waffe |
| `shakeOwnHitMin` | Kommazahl | 0 bis 20 | ja | kleinste Stärke, wenn ein Bruder getroffen wird |
| `shakeOwnHitPerDamage` | Kommazahl | 0 bis 1 | ja | Zuschlag je Schadenspunkt |
| `shakeOwnHitMax` | Kommazahl | 0 bis 20 | ja | größte Stärke dabei |
| `shakeExplosionPerRadius` | Kommazahl | 0 bis 1 | ja | Stärke je Pixel Explosionsradius |
| `shakeExplosionMax` | Kommazahl | 0 bis 40 | ja | größte Stärke einer Explosion |
| `shakeFarFactor` | Kommazahl | 0 bis 1 | ja | Rest der Stärke, wenn die Explosion weit weg ist |
| `shakeNearPx` | Kommazahl | 10 bis 3000 | ja | bis zu diesem Abstand zum nächsten Bruder gilt die volle Stärke in Pixeln |
| `shakeEventMax` | Kommazahl | 0 bis 20 | ja | Stärke eines vom Kern verlangten Wackelns bei Stärke 1 |
| `explosionFlash` | Kommazahl | 0 bis 1 | ja | Bildschirmblitz einer großen Explosion |
| `explosionFlashFromPx` | Kommazahl | 0 bis 1000 | ja | ab diesem Radius blitzt es in Pixeln |
| `hurtVignette` | Kommazahl | 0 bis 1 | ja | rote Randfärbung direkt nach einem Treffer |
| `hurtVignetteSeconds` | Kommazahl | 0,05 bis 5 | ja | Abklingen dieser Färbung in Sekunden |
| `lowHealthVignette` | Kommazahl | 0 bis 1 | ja | dauerhafte Färbung bei wenig Leben |
| `lowHealthFraction` | Kommazahl | 0 bis 1 | ja | Lebensanteil, unter dem sie erscheint |
| `downSaturation` | Kommazahl | 0 bis 1 | ja | Farbigkeit des Bildes, wenn beide am Boden liegen |
| `rumbleOwnHit` | Kommazahl | 0 bis 1 | ja | Vibration, wenn der Bruder getroffen wird |
| `rumbleOwnHitSeconds` | Kommazahl | 0 bis 2 | ja | Dauer dieser Vibration in Sekunden |
| `rumbleLowShare` | Kommazahl | 0 bis 1 | ja | Anteil des schweren Motors |
| `hitStopRapidKillSeconds` | Kommazahl | 0 bis 0,5 | ja | Trefferstopp, wenn Dauerfeuer eine Elite, einen Cyberpsycho oder einen Boss tötet in Sekunden |
| `hitStopShotByDamage` | Zahlen-Zeilen | 0 bis 8 Zeilen aus je 2 Zahlen, je 0 bis 500 | ja | Trefferstopp starker Einzelschüsse als [ab Schaden, Sekunden] |
| `corpseThrowPerKnockback` | Kommazahl | 0 bis 1 | ja | Wurfweite je px/s Rückstoß des letzten Treffers |
| `corpseThrowFromPxPerSecond` | Kommazahl | 0 bis 1000 | ja | erst ab diesem Rückstoß fliegt ein Besiegter in Pixeln je Sekunde |
| `shakeShot` | Kommazahl | 0 bis 20 | ja | Stärke je Schuss einer gewöhnlichen Waffe |
| `shakeRapidShot` | Kommazahl | 0 bis 20 | ja | Stärke je Schuss einer schnellen Waffe |
| `shakeRapidKill` | Kommazahl | 0 bis 20 | ja | Stärke, wenn eine schnelle Waffe Elite, Cyberpsycho oder Boss besiegt; bei allen anderen 0 |
| `recoilMinPx` | Kommazahl | 0 bis 30 | ja | kleinster Rückstoß der Waffe in der Hand in Pixeln |
| `recoilMaxPx` | Kommazahl | 0 bis 30 | ja | größter Rückstoß der Waffe in der Hand in Pixeln |
| `recoilPerKnockback` | Kommazahl | 0 bis 1 | ja | Rückstoß in der Hand je px/s Rückstoß am Ziel |
| `recoilPerDamage` | Kommazahl | 0 bis 1 | ja | Rückstoß in der Hand je Schadenspunkt |
| `recoilRapidSeconds` | Kommazahl | 0,01 bis 1 | ja | Dauer des Rückstoßes schneller Waffen in Sekunden |
| `recoilSeconds` | Kommazahl | 0,01 bis 1 | ja | Dauer des Rückstoßes gewöhnlicher Waffen in Sekunden |
| `recoilHeavySeconds` | Kommazahl | 0,01 bis 1 | ja | Dauer des Rückstoßes schwerer Waffen in Sekunden |
| `hurtPulseDepth` | Kommazahl | 0 bis 0,5 | ja | so stark atmet die rote Randfärbung |
| `hurtPulsePerSecond` | Kommazahl | 0 bis 20 | ja | Tempo dieses Atmens im Bogenmaß je Sekunde |
| `directionSeconds` | Kommazahl | 0,1 bis 5 | ja | Anzeigedauer des Bogens, der zeigt, woher ein Treffer kam in Sekunden |
| `directionMergeRadians` | Kommazahl | 0 bis 3 | ja | Treffer aus fast derselben Richtung ergeben einen Bogen |
| `directionFullHealthShare` | Kommazahl | 0,01 bis 1 | ja | ab diesem Anteil des vollen Lebens ist der Bogen am stärksten |
| `wordGapSeconds` | Kommazahl | 0,1 bis 10 | ja | so lange kommt dasselbe Wort über derselben Figur nicht noch einmal in Sekunden |
| `signNamesWithinPx` | Kommazahl | 0 bis 2000 | ja | bis zu diesem Abstand zu einem Bruder stehen Namen über Elite-Gegnern in Pixeln |
| `skyFlash` | Kommazahl | 0 bis 1 | ja | Bildschirmblitz beim Wetterleuchten |
| `powerFlash` | Kommazahl | 0 bis 1 | ja | warmer Bildschirmblitz, wenn der Strom zurückkommt |
| `skyFlashColor` | Text | Text, nicht leer | ja | Farbe des Wetterleuchtens als #rrggbb |
| `powerFlashColor` | Text | Text, nicht leer | ja | Farbe des Blitzes, wenn der Strom zurückkommt als #rrggbb |
| `hitLook` | Objekt | ein Objekt { ... } | ja | wie eine getroffene Figur aufleuchtet und sich staucht |
| `hitLook.flashMax` | Kommazahl | 0 bis 0,7 | ja | so weiß wird die Silhouette höchstens |
| `hitLook.bigHitDamage` | Kommazahl | 0 bis 500 | ja | ab diesem Schaden leuchtet ein Gegner die lange Zeit auf |
| `hitLook.bigFlashSeconds` | Kommazahl | 0,01 bis 1 | ja | Aufleuchten eines Gegners bei einem großen Treffer in Sekunden |
| `hitLook.smallFlashSeconds` | Kommazahl | 0,01 bis 1 | ja | Aufleuchten eines Gegners bei einem kleinen Treffer in Sekunden |
| `hitLook.playerFlashSeconds` | Kommazahl | 0,01 bis 1 | ja | Aufleuchten eines Bruders in Sekunden |
| `hitLook.squashPerSecond` | Kommazahl | 0 bis 10 | ja | Stauchung je Sekunde, die das Aufleuchten noch dauert |
| `hitLook.squashMax` | Kommazahl | 0 bis 0,5 | ja | stärkste Stauchung |
| `directionArc` | Objekt | ein Objekt { ... } | ja | Bogen um einen Bruder: woher der Treffer kam |
| `directionArc.centerAboveFootPx` | Kommazahl | 0 bis 200 | ja | Mitte des Bogens über den Füßen in Pixeln |
| `directionArc.innerPx` | Kommazahl | 5 bis 300 | ja | innerer Rand in Pixeln |
| `directionArc.outerPx` | Kommazahl | 5 bis 300 | ja | äußerer Rand bei einem leichten Treffer in Pixeln |
| `directionArc.outerStrongPx` | Kommazahl | 0 bis 200 | ja | so viel weiter außen liegt er beim stärksten Treffer in Pixeln |
| `directionArc.halfAngleRadians` | Kommazahl | 0,05 bis 3 | ja | halbe Breite bei einem leichten Treffer |
| `directionArc.halfAngleStrongRadians` | Kommazahl | 0 bis 2 | ja | so viel breiter ist er beim stärksten Treffer |
| `directionArc.minStrength` | Kommazahl | 0 bis 1 | ja | Stärke des leichtesten Treffers |
| `directionArc.tipPx` | Kommazahl | 0 bis 100 | ja | Länge der hellen Spitze in Pixeln |

## tuning/gangs

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `territoryRadiusPx` | Kommazahl | 50 bis 1000 | ja | Radius eines Reviers in Pixeln |
| `warningSeconds` | Kommazahl | 0 bis 30 | ja | Zeit zum Verschwinden nach der Warnung in Sekunden |
| `warningPauseSeconds` | Kommazahl | 0 bis 60 | ja | Schonzeit nach dem Verlassen in Sekunden |
| `tollCredits` | ganze Zahl | 0 bis 5000 | ja | Wegezoll, fester Teil |
| `tollCreditsPerFloor` | ganze Zahl | 0 bis 1000 | ja | Wegezoll je Ebene |
| `warChance` | Kommazahl | 0 bis 1 | ja | Anteil der Ebenen, auf denen der Krieg von selbst beginnt |
| `warMaxSeconds` | Kommazahl | 5 bis 600 | ja | längste Dauer eines Bandenkriegs in Sekunden |
| `warDamageFactor` | Kommazahl | 0 bis 5 | ja | Schadensfaktor zwischen den Gangs |
| `warHealthFactor` | Kommazahl | 0,1 bis 5 | ja | Lebensfaktor der Kämpfer |
| `warRewardCredits` | ganze Zahl | 0 bis 5000 | ja | Lohn für den Sieg der eigenen Seite, fester Teil |
| `warRewardCreditsPerFloor` | ganze Zahl | 0 bis 1000 | ja | Lohn je Ebene |
| `fightersPerSide` | ganze Zahl | 1 bis 20 | ja | Kämpfer je Seite auf den ersten Ebenen |
| `warningLeaveExtraPx` | Kommazahl | 0 bis 500 | ja | so viel weiter muss man nach der Warnung weggehen in Pixeln |
| `talkPauseSeconds` | Kommazahl | 0 bis 120 | ja | Schonzeit, nachdem jemand mit ihnen geredet hat in Sekunden |
| `hintDistancePx` | Kommazahl | 0 bis 3000 | ja | ab dieser Nähe erklärt ein Hinweis das Revier in Pixeln |
| `attackNoticePx` | Kommazahl | 0 bis 3000 | ja | so nah muss ein Bruder sein, damit ihr Angriff gemeldet wird in Pixeln |
| `treasuryCredits` | ganze Zahl | 0 bis 5000 | ja | Kasse einer ausgelöschten Gang, fester Teil |
| `treasuryCreditsPerFloor` | ganze Zahl | 0 bis 1000 | ja | Kasse je Ebene |
| `secondFighterFromFloor` | ganze Zahl | 1 bis 20 | ja | ab dieser Ebene kämpft je Seite einer mehr |
| `thirdFighterFromFloor` | ganze Zahl | 1 bis 20 | ja | ab dieser Ebene noch einer |
| `corpRivalFromFloor` | ganze Zahl | 1 bis 20 | ja | ab dieser Ebene kämpft der Konzern statt der zweiten Gang |
| `corpHeavyFromFloor` | ganze Zahl | 1 bis 20 | ja | ab dieser Ebene führt ein Schwerer die Leute des Konzerns an |
| `orderedWarSeconds` | Kommazahl | 0 bis 120 | ja | so bald beginnt ein Krieg, für den die Brüder angeheuert wurden in Sekunden |
| `warDistanceMinPx` | Kommazahl | 0 bis 3000 | ja | kleinster Abstand des Kriegs zum nächsten Bruder in Pixeln |
| `warDistanceMaxPx` | Kommazahl | 0 bis 5000 | ja | größter Abstand in Pixeln |
| `warDecidedSeconds` | Kommazahl | 0 bis 60 | ja | so lange läuft er weiter, wenn eine Seite am Ende ist in Sekunden |
| `warBarkSeconds` | Kommazahl | 0,5 bis 60 | ja | Abstand der Schlachtrufe in Sekunden |
| `warUnseenPx` | Kommazahl | 0 bis 5000 | ja | weiter weg sieht kein Bruder zu in Pixeln |
| `warUnseenDelaySeconds` | Kommazahl | 0 bis 120 | ja | so lange dauert ein unbeobachteter Krieg mindestens in Sekunden |
| `warUnseenFallSeconds` | Kommazahl | 0,5 bis 60 | ja | danach fällt unbeobachtet alle so viele Sekunden einer in Sekunden |
| `warChestCredits` | ganze Zahl | 0 bis 5000 | ja | Kriegskasse am Ort des Kriegs, fester Teil |
| `warChestCreditsPerFloor` | ganze Zahl | 0 bis 1000 | ja | Kriegskasse je Ebene |
| `policeCount` | ganze Zahl | 0 bis 6 | ja | so viele Polizisten kommen nach dem Krieg |
| `policeStaySeconds` | Kommazahl | 0 bis 120 | ja | so lange sehen sie sich um in Sekunden |
| `policeLeaveSeconds` | Kommazahl | 0 bis 120 | ja | danach höchstens so lange, bis sie wieder in den Wagen sitzen in Sekunden |
| `policeStreetPx` | Kommazahl | 0 bis 3000 | ja | so nah muss eine Straße liegen, damit sie im Wagen kommen in Pixeln |
| `policeOnFootMax` | ganze Zahl | 0 bis 6 | ja | höchstens so viele kommen, wenn es keine Straße gibt |
| `policeArrivalMaxSeconds` | Kommazahl | 0 bis 120 | ja | kommt der Wagen nicht durch, warten sie höchstens so lange in Sekunden |
| `warFallenCreditsMin` | ganze Zahl | 0 bis 500 | ja | Credits eines unbeobachtet Gefallenen, mindestens |
| `warFallenCreditsMax` | ganze Zahl | 4 bis 500 | ja | höchstens |
| `warFleeBarkChance` | Kommazahl | 0 bis 1 | ja | Anteil der Kämpfer, die auf der Flucht vor der Polizei rufen |
| `warShooterEvery` | ganze Zahl | 2 bis 20 | ja | jeder wievielte Kämpfer schießt; die anderen schlagen zu |
| `warJoinRangePx` | Kommazahl | 0 bis 2000 | ja | wer keinen Gegner sieht, nimmt den nächsten in dieser Nähe in Pixeln |
| `policeRetrySeconds` | Kommazahl | 0,1 bis 30 | ja | ohne freien Weg wird die Polizei danach neu gesucht in Sekunden |
| `policeChoosySeconds` | Kommazahl | 0 bis 60 | ja | so lange nur außer Sicht, danach auch im Blickfeld in Sekunden |

## tuning/hideout

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `rangePx` | Kommazahl | 10 bis 200 | ja | Reichweite bis zur Kante des Verstecks in Pixeln |
| `enterNoiseRadiusPx` | Kommazahl | 0 bis 1000 | ja | Hörweite beim Einsteigen in Pixeln |
| `leaveNoiseRadiusPx` | Kommazahl | 0 bis 1000 | ja | Hörweite beim Aussteigen in Pixeln |
| `pulledNoiseRadiusPx` | Kommazahl | 0 bis 1000 | ja | Hörweite, wenn jemand herausgezogen wird in Pixeln |
| `sneakNoiseFactor` | Kommazahl | 0 bis 1 | ja | Faktor auf die Hörweite, wer dabei schleicht |
| `seenRangePx` | Kommazahl | 0 bis 2000 | ja | so weit fällt das Einsteigen auf, mit Sichtlinie in Pixeln |
| `knownSeconds` | Kommazahl | 0 bis 120 | ja | so lange bleibt ein bekanntes Versteck bekannt in Sekunden |
| `reportRangePx` | Kommazahl | 0 bis 3000 | ja | so weit kommen Gegner zu einem gemeldeten Versteck in Pixeln |
| `openReachPx` | Kommazahl | 10 bis 200 | ja | so nah an der Kante beginnt das Herausholen in Pixeln |
| `openSeconds` | Kommazahl | 0,1 bis 20 | ja | so lange dauert es, einen Bruder herauszuholen in Sekunden |
| `pulledStunSeconds` | Kommazahl | 0 bis 10 | ja | Betäubung des Herausgezogenen in Sekunden |
| `safeSeconds` | Kommazahl | 0 bis 10 | ja | Schutzzeit nach jedem Verlassen in Sekunden |
| `discoverRangePx` | Kommazahl | 0 bis 1000 | ja | so nah bemerkt ein Suchender das Versteck in Pixeln |
| `discoverSeconds` | Kommazahl | 0,1 bis 60 | ja | so lange braucht er dafür in Sekunden |
| `calmRangePx` | Kommazahl | 0 bis 1000 | ja | so nah bemerkt es, wer gar nicht sucht in Pixeln |
| `calmDiscoverFactor` | Kommazahl | 0 bis 1 | ja | Tempofaktor dessen, der gar nicht sucht |
| `discoverNearFactor` | Kommazahl | 0,1 bis 5 | ja | Tempofaktor direkt davor |
| `discoverFarFactor` | Kommazahl | 0,1 bis 5 | ja | Tempofaktor am Rand der Reichweite |
| `discoverDecaySeconds` | Kommazahl | 0,1 bis 60 | ja | Zeit, bis ein voller Verdacht vergeht in Sekunden |
| `suspicionDecayFactor` | Kommazahl | 1 bis 20 | ja | so viel schneller vergisst ein Gegner den Versteckten |

## tuning/hud

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `gaugeWidthPx` | Kommazahl | 8 bis 100 | ja | Breite der Balken über einem Bruder in Pixeln |
| `gaugeHeightPx` | Kommazahl | 2 bis 20 | ja | Höhe dieser Balken in Pixeln |
| `reloadGaugeRisePx` | Kommazahl | 42 bis 200 | ja | so hoch über den Füßen steht der Nachladebalken in Pixeln |
| `chargeGaugeRisePx` | Kommazahl | 42 bis 200 | ja | so hoch steht der Balken für Ladung und Hitze in Pixeln |
| `heatGaugeFrom` | Kommazahl | 0 bis 1 | ja | ab diesem Anteil ist Hitze zu sehen |
| `stationTipRangePx` | Kommazahl | 0 bis 2000 | ja | so nah an Bar, Doc oder Händler kommt einmal je Lauf ein Tipp in Pixeln |
| `suspicionPauseSeconds` | Kommazahl | 0 bis 600 | ja | Mindestabstand zweier Meldungen über einen bloßen Verdacht in Sekunden |
| `attackReasonPauseSeconds` | Kommazahl | 0 bis 600 | ja | Mindestabstand zweier Meldungen, warum dieselbe Seite angreift in Sekunden |
| `heldBackSeconds` | Kommazahl | 0 bis 5 | ja | so lange zeigt ein Pfeil zum Bruder, wenn die Leine bremst in Sekunden |
| `witnessSeconds` | Kommazahl | 0 bis 10 | ja | so lange steht über dem Zeugen, dass er die Tat meldet in Sekunden |
| `nearbyPx` | Kommazahl | 0 bis 1000 | ja | so nah heißt es ganz in der Nähe statt einer Himmelsrichtung in Pixeln |
| `bannerSeconds` | Kommazahl | 0,5 bis 20 | ja | so lange steht das Schild zu Beginn einer Ebene in Sekunden |
| `lineSeconds` | Kommazahl | 0,2 bis 20 | ja | so lange steht die Zeile über dem Kasten eines Bruders in Sekunden |
| `splitNameSeconds` | Kommazahl | 0 bis 20 | ja | so lange stehen nach dem Teilen die Namen über den Hälften in Sekunden |
| `zoomLabelSeconds` | Kommazahl | 0 bis 20 | ja | so lange steht die Zoomstufe nach dem Ändern in Sekunden |
| `lowHealthPulseSeconds` | Kommazahl | 0,2 bis 20 | ja | Dauer eines Pulses der Lebensfarbe bei wenig Leben in Sekunden |

## tuning/input

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `outerMargin` | Kommazahl | 0 bis 0,3 | ja | so weit vor dem Anschlag gilt der Stick als voll ausgeschlagen |
| `aimExtra` | Kommazahl | 0 bis 0,5 | ja | der rechte Stick zielt erst ab Totzone plus diesem Wert |
| `triggerThreshold` | Kommazahl | 0,05 bis 0,95 | ja | ab hier gilt ein Trigger als gedrückt |
| `menuStick` | Kommazahl | 0,2 bis 0,95 | ja | ab hier gilt der linke Stick im Menü als Richtung |
| `sneakBelow` | Kommazahl | 0,1 bis 1 | ja | bis zu diesem Ausschlag beginnt Schleichen am Gamepad |
| `sneakUntil` | Kommazahl | 0,1 bis 1 | ja | erst über diesem Ausschlag endet es wieder |
| `repeatDelaySeconds` | Kommazahl | 0,1 bis 2 | ja | Zeit bis zur ersten Wiederholung im Menü in Sekunden |
| `repeatIntervalSeconds` | Kommazahl | 0,03 bis 1 | ja | Zeit zwischen weiteren Wiederholungen in Sekunden |

## tuning/interaction

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `pickupRangePx` | Kommazahl | 10 bis 200 | ja | Reichweite zu Funden und Waren in Pixeln |
| `propRangePx` | Kommazahl | 10 bis 200 | ja | Reichweite bis zur Kante eines Props in Pixeln |
| `objectiveRangePx` | Kommazahl | 10 bis 200 | ja | Reichweite bis zur Kante eines Dings, das ein Auftrag verlangt in Pixeln |
| `personRangePx` | Kommazahl | 10 bis 200 | ja | Reichweite zu Personen in Pixeln |
| `doorRangePx` | Kommazahl | 10 bis 200 | ja | Reichweite zu Türen in Pixeln |
| `touchRangePx` | Kommazahl | 0 bis 60 | ja | so nah an Gerät, Person oder Schloss gilt die Aktionstaste ihnen und nicht einer Waffe am Boden in Pixeln |
| `hoboPriceCredits` | ganze Zahl | 0 bis 500 | ja | Spende an einen Obdachlosen |
| `hoboHealth` | Kommazahl | 0 bis 200 | ja | Leben, das er dafür teilt |
| `elevatorHintPauseSeconds` | Kommazahl | 0 bis 60 | ja | Pause zwischen zwei Hinweisen auf den liegenden Bruder in Sekunden |

## tuning/lamps

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `rangePx` | Kommazahl | 10 bis 200 | ja | Reichweite bis zur Kante der Lampe in Pixeln |
| `switchNoiseRadiusPx` | Kommazahl | 0 bis 1000 | ja | Hörweite des Schalters; Gegner drehen nur den Kopf in Pixeln |
| `breakNoiseRadiusPx` | Kommazahl | 0 bis 2000 | ja | Hörweite einer zerschossenen Lampe; Gegner sehen nach in Pixeln |
| `ambientLight` | Kommazahl | 0 bis 1 | ja | Resthelligkeit ohne jede Lampe |
| `darkLight` | Kommazahl | 0 bis 1 | ja | bis zu dieser Helligkeit gilt es als ganz dunkel |
| `neutralLight` | Kommazahl | 0 bis 1 | ja | ab dieser Helligkeit hilft die Dunkelheit nicht mehr |
| `darkSightFactor` | Kommazahl | 0,1 bis 1 | ja | Sichtweitenfaktor gegen einen Bruder im Dunkeln |
| `darkDetectFactor` | Kommazahl | 1 bis 10 | ja | Zeitfaktor bis zur Erkennung im Dunkeln |
| `fireLightPx` | Kommazahl | 0 bis 1000 | ja | so weit über seinen Rand hinaus leuchtet ein Feuer in Pixeln |
| `fireLight` | Kommazahl | 0 bis 1 | ja | Helligkeit mitten im Feuer |
| `traceSeconds` | Kommazahl | 0 bis 600 | ja | so lange fällt eine gelöschte Lampe auf in Sekunden |
| `traceSightPx` | Kommazahl | 0 bis 2000 | ja | aus dieser Entfernung in Pixeln |
| `traceDetectSeconds` | Kommazahl | 0,1 bis 60 | ja | so lange muss ein Gegner hinsehen in Sekunden |
| `traceDecaySeconds` | Kommazahl | 0,1 bis 60 | ja | Zeit, bis er es wieder vergisst in Sekunden |
| `traceSearchSeconds` | Kommazahl | 0 bis 120 | ja | so lange sucht er dort in Sekunden |
| `relightRangePx` | Kommazahl | 0 bis 500 | ja | so nah schaltet er sie wieder ein in Pixeln |

## tuning/loot

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `creditsFactor` | Kommazahl | 0 bis 10 | ja | Faktor auf die Credits besiegter Gegner |
| `psychoCredits` | ganze Zahl | 0 bis 5000 | ja | Credits eines Cyberpsychos |
| `psychoModChance` | Kommazahl | 0 bis 1 | ja | Anteil der Cyberpsychos, die ein Implantat fallen lassen |
| `bossCredits` | ganze Zahl | 0 bis 5000 | ja | zusätzliche Credits eines Bosses |
| `ammoChance` | Kommazahl | 0 bis 1 | ja | Anteil der Gegner mit Munition |
| `itemChance` | Kommazahl | 0 bis 1 | ja | Anteil der Gegner mit einem Item |
| `weaponChanceEarly` | Kommazahl | 0 bis 1 | ja | Anteil der Gegner mit einer Waffe auf den ersten Ebenen |
| `weaponChance` | Kommazahl | 0 bis 1 | ja | Anteil der Gegner mit einer Waffe danach |
| `earlyFloors` | ganze Zahl | 0 bis 20 | ja | so viele Ebenen gelten als erste Ebenen |
| `healingKeepChance` | Kommazahl | 0 bis 1 | ja | Anteil ausgewürfelter Heilung, der wirklich fällt |
| `tierRollPerFloor` | Kommazahl | 0 bis 1 | ja | Zuschlag auf den Stufenwurf einer Waffe je Ebene |
| `tierRollElite` | Kommazahl | 0 bis 1 | ja | Zuschlag auf den Stufenwurf bei Elite-Gegnern |
| `tierTwoRoll` | Kommazahl | 0 bis 5 | ja | ab diesem Wurf ist die Waffe Stufe 2 |
| `tierThreeRoll` | Kommazahl | 0 bis 5 | ja | ab diesem Wurf ist die Waffe Stufe 3 |
| `modFallbackCredits` | ganze Zahl | 0 bis 5000 | ja | Credits statt eines Implantats, fester Teil |
| `modFallbackCreditsPerFloor` | ganze Zahl | 0 bis 1000 | ja | Credits statt eines Implantats, je Ebene |
| `silentBonusCredits` | ganze Zahl | 0 bis 1000 | ja | Bonus für einen Auftrag ohne Alarm, fester Teil |
| `silentBonusCreditsPerFloor` | ganze Zahl | 0 bis 1000 | ja | Bonus für einen Auftrag ohne Alarm, je Ebene |
| `floorCredits` | ganze Zahl | 0 bis 1000 | ja | Credits eines Funds auf der Ebene, fester Teil |
| `floorCreditsPerFloor` | ganze Zahl | 0 bis 1000 | ja | Credits eines Funds auf der Ebene, je Ebene |
| `pickupRangePx` | Kommazahl | 5 bis 200 | ja | so nah wird ein Fund aufgehoben in Pixeln |
| `creditMagnetRangePx` | Kommazahl | 0 bis 1000 | ja | so weit fliegen Credits heran in Pixeln |
| `magnetDelaySeconds` | Kommazahl | 0 bis 5 | ja | Zeit nach dem Fallen, bevor etwas heranfliegt in Sekunden |
| `magnetSpeedPxPerSecond` | Kommazahl | 20 bis 2000 | ja | Tempo heranfliegender Funde in Pixeln je Sekunde |
| `treeHealth` | Kommazahl | 0 bis 200 | ja | Leben je Bruder am Weihnachtsbaum, einmal je Ebene |
| `treeItem` | Verweis | Kennung aus items | ja | liegt immer unter dem Weihnachtsbaum |
| `treeSecondItems` | Verweis-Liste | 1 bis 20 Kennungen aus items | ja | Auswahl für das Geschenk des zweiten Bruders unter dem Weihnachtsbaum |
| `eliteWeaponRoll` | Kommazahl | 0 bis 1 | ja | Elite-Gegner: Wurf bis zu dieser Grenze bringt eine Waffe, wenn sonst nichts fiel |
| `eliteModRoll` | Kommazahl | 0 bis 1 | ja | Elite-Gegner: Wurf ab dieser Grenze bringt ein Implantat |
| `psychoCreditsPerFloor` | ganze Zahl | 0 bis 1000 | ja | zusätzliche Credits eines Cyberpsychos ohne Implantat, je Ebene |
| `psychoWeaponBonus` | ganze Zahl | 0 bis 20 | ja | Waffe eines Cyberpsychos: so oft zählt tierRollElite |
| `bossWeaponBonus` | ganze Zahl | 0 bis 20 | ja | Waffe eines Bosses: so oft zählt tierRollElite |
| `noHealingCredits` | ganze Zahl | 0 bis 1000 | ja | Credits statt nicht behaltener Heilung, fester Teil |
| `noHealingCreditsPerFloor` | ganze Zahl | 0 bis 1000 | ja | Credits statt nicht behaltener Heilung, je Ebene |
| `ammoChanceEarly` | Kommazahl | 0 bis 1 | ja | Anteil der Gegner mit Munition auf den ersten Ebenen |
| `earlyGunsFirstFloor` | Verweis-Liste | 1 bis 20 Kennungen aus weapons | ja | Auswahl für die Waffe nahe dem Start auf Ebene 1 |
| `earlyGuns` | Verweis-Liste | 1 bis 20 Kennungen aus weapons | ja | Auswahl für die Waffe nahe dem Start danach |

## tuning/menu

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `lettersPerSecond` | Kommazahl | 5 bis 500 | ja | Buchstaben je Sekunde in Gesprächen am Feuer und am Ende |
| `lineHoldSeconds` | Kommazahl | 0 bis 30 | ja | so lange steht eine fertige Zeile, bis ohne Eingabe die nächste kommt in Sekunden |
| `noteSeconds` | Kommazahl | 1 bis 60 | ja | so lange steht ein Hinweis unten im Titel in Sekunden |
| `secretSeconds` | Kommazahl | 1 bis 60 | ja | so lange steht die Meldung über die freigeschaltete Klasse in Sekunden |
| `startHoldSeconds` | Kommazahl | 0,1 bis 10 | ja | so lange müssen beide bereit sein, bis der Lauf beginnt in Sekunden |
| `restLeaveSeconds` | Kommazahl | 0,1 bis 10 | ja | so lange müssen beide bereit sein, bis es vom Feuer weitergeht in Sekunden |
| `captureMaxSeconds` | Kommazahl | 1 bis 60 | ja | so lange wartet das Umbelegen auf eine Taste in Sekunden |
| `dawnLightSeconds` | Kommazahl | 1 bis 120 | ja | nach dem Sieg: bis alle Fenster wieder leuchten in Sekunden |
| `dawnSunSeconds` | Kommazahl | 1 bis 120 | ja | nach dem Sieg: bis es Morgen ist in Sekunden |
| `cityDriftSeconds` | Kommazahl | 5 bis 600 | ja | die Stadt hinter den Menüs wandert in dieser Zeit einmal hin und her in Sekunden |
| `towerBlinkSeconds` | Kommazahl | 0,5 bis 30 | ja | so lange dauert ein Blinken des roten Lichts auf dem Polaris-Turm in Sekunden |
| `searchLightSeconds` | Kommazahl | 5 bis 300 | ja | so lange schwenkt ein Suchscheinwerfer im Titel einmal hin und her in Sekunden |
| `snowFlakes` | ganze Zahl | 0 bis 300 | ja | Schneeflocken in Titel, Heldenwahl, Statistik und Siegbild |
| `campSnowFlakes` | ganze Zahl | 0 bis 300 | ja | Schneeflocken am Lagerfeuer |
| `snowMinPxPerSecond` | Kommazahl | 1 bis 300 | ja | Tempo der langsamsten Flocke in den Menüs in Pixeln je Sekunde |
| `snowMaxPxPerSecond` | Kommazahl | 1 bis 300 | ja | Tempo der schnellsten Flocke in den Menüs in Pixeln je Sekunde |
| `snowWindFactor` | Kommazahl | -2 bis 2 | ja | Wind in den Menüs: seitliches Tempo als Anteil des Falltempos, negativ weht nach links |
| `campLitStart` | Kommazahl | 0 bis 1 | ja | Lagerfeuer: Anteil heller Fenster in der Stadt, bevor eine Ebene geschafft ist |
| `campLitPerFloor` | Kommazahl | 0 bis 1 | ja | Lagerfeuer: so viel heller wird die Stadt mit jeder geschafften Ebene |
| `treeBlinkSeconds` | Kommazahl | 0,5 bis 30 | ja | so lange dauert ein Blinken des langsamsten Lichts am Weihnachtsbaum in Sekunden |
| `sparkRiseSeconds` | Kommazahl | 0,2 bis 30 | ja | so lange steigt ein Funke aus der Feuertonne in Sekunden |
| `endingLights` | ganze Zahl | 0 bis 100 | ja | Lichtpunkte im Bild eines Endes |
| `endingLightPxPerSecond` | Kommazahl | 0 bis 200 | ja | mittleres Tempo der Lichtpunkte im Bild eines Endes in Pixeln je Sekunde |
| `rideSeconds` | Kommazahl | 1 bis 60 | ja | so lange fährt der Aufzug im End Tower von einer Etage zur nächsten in Sekunden |
| `rideLockSeconds` | Kommazahl | 0 bis 10 | ja | Aufzug: so lange nach der Abfahrt gilt noch kein Überspringen in Sekunden |
| `rideLiftStart` | Kommazahl | 0 bis 260 | ja | Aufzug: so viele Pixel liegt die Stadt in der untersten Etage höher als im Titel |
| `rideLiftEnd` | Kommazahl | 0 bis 260 | ja | Aufzug: dasselbe in der obersten Etage; weniger heißt, die Stadt sinkt |
| `rideFireStart` | Kommazahl | 0 bis 1 | ja | Aufzug: wie stark die Stadt unten brennt, 0 bis 1 |
| `rideFireEnd` | Kommazahl | 0 bis 1 | ja | Aufzug: wie stark die Stadt oben brennt, 0 bis 1 |

## tuning/outbreak

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `tank` | Verweis | Kennung aus props | ja | Ding, in dem ein Klon schwimmt |
| `clone` | Verweis | Kennung aus enemies | ja | Figur, die aus einem Tank steigt und Gefallene ansteckt |
| `maxClones` | ganze Zahl | 1 bis 20 | ja | höchstens so viele Klone leben oder steigen zugleich aus |
| `hatchSeconds` | Kommazahl | 1 bis 30 | ja | Ansage vom Bruch bis zum Aussteigen in Sekunden |
| `hatchBelowPx` | Kommazahl | 0 bis 100 | ja | so weit vor dem Tank steigt der Klon aus in Pixeln |
| `hatchStunSeconds` | Kommazahl | 0 bis 10 | ja | so lange ist ein ausgestiegener Klon benommen in Sekunden |
| `chainRadiusPx` | Kommazahl | 0 bis 2000 | ja | nur so nah reißt der erste Bruch den nächsten Tank mit in Pixeln |
| `chainSeconds` | Kommazahl | 0,5 bis 60 | ja | nach dieser Zeit bricht der Nachbartank in Sekunden |
| `infectionRadiusPx` | Kommazahl | 0 bis 500 | ja | wer so nah an einem Klon stirbt, steht als Klon wieder auf in Pixeln |
| `infectionStunSeconds` | Kommazahl | 0 bis 10 | ja | so lange ist ein Angesteckter benommen in Sekunden |
| `maxInfections` | ganze Zahl | 0 bis 50 | ja | höchstens so viele Ansteckungen je Ebene |
| `warningSeconds` | Kommazahl | 0 bis 30 | ja | so lange pulst das rote Warnlicht am ersten Tank in Sekunden |
| `crackLoudness` | Kommazahl | 0 bis 2 | ja | Faktor auf die Lautstärke der Sirene beim ersten Bruch |
| `crackShake` | Kommazahl | 0 bis 1 | ja | Stärke des Bildwackelns beim ersten Bruch |
| `moanSeconds` | Kommazahl | 0,5 bis 60 | ja | alle so viele Sekunden stöhnt ein Klon in der Nähe in Sekunden |

## tuning/player

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `collisionRadiusFactor` | Kommazahl | 0,3 bis 1 | ja | Körperradius an Wänden als Anteil des Trefferradius |
| `radiusPx` | Kommazahl | 6 bis 30 | ja | Trefferradius eines Bruders in Pixeln |
| `accelerationPerSecond` | Kommazahl | 1 bis 60 | ja | Annäherung an das Wunschtempo je Sekunde beim Anlaufen |
| `brakingPerSecond` | Kommazahl | 1 bis 60 | ja | Annäherung an den Stillstand je Sekunde beim Loslassen |
| `iceAccelerationPerSecond` | Kommazahl | 0,5 bis 60 | ja | wie accelerationPerSecond, auf Eis |
| `iceBrakingPerSecond` | Kommazahl | 0,5 bis 60 | ja | wie brakingPerSecond, auf Eis |
| `rollStartPxPerSecond` | Kommazahl | 100 bis 1200 | ja | Tempo zu Beginn der Rolle in Pixeln je Sekunde |
| `rollEndPxPerSecond` | Kommazahl | 100 bis 1200 | ja | Tempo am Ende der Rolle in Pixeln je Sekunde |
| `rollSeconds` | Kommazahl | 0,1 bis 1 | ja | Dauer der Rolle in Sekunden |
| `rollInvulnerableSeconds` | Kommazahl | 0 bis 1 | ja | Unverwundbarkeit ab Beginn der Rolle in Sekunden |
| `rollCooldownSeconds` | Kommazahl | 0,1 bis 5 | ja | Wartezeit zwischen zwei Rollen in Sekunden |
| `rollExitSpeedFactor` | Kommazahl | 0 bis 1 | ja | Anteil des Tempos, der nach der Rolle bleibt |
| `leapWindowSeconds` | Kommazahl | 0 bis 2 | ja | so lange nach der Rolle wird Nahkampf zum Sprunghieb in Sekunden |
| `leapDamageFactor` | Kommazahl | 1 bis 3 | ja | Schadensfaktor des Sprunghiebs, zählt unter den Schadensdeckel |
| `leapReachFactor` | Kommazahl | 1 bis 3 | ja | Reichweitenfaktor des Sprunghiebs |
| `leapSpeedPxPerSecond` | Kommazahl | 0 bis 1500 | ja | Satz nach vorn beim Sprunghieb in Pixeln je Sekunde |
| `leapInvulnerableSeconds` | Kommazahl | 0 bis 1 | ja | Unverwundbarkeit beim Sprunghieb in Sekunden |
| `leapKnockbackFactor` | Kommazahl | 1 bis 5 | ja | Faktor auf den Rückstoß beim Sprunghieb |
| `leapKnockbackBonusPxPerSecond` | Kommazahl | 0 bis 1000 | ja | zusätzlicher Rückstoß beim Sprunghieb in Pixeln je Sekunde |
| `swingSeconds` | Kommazahl | 0,05 bis 1 | ja | sichtbare Dauer eines Schwungs, so lange werden Kugeln abgewehrt in Sekunden |
| `partialReloadFactor` | Kommazahl | 0,1 bis 1 | ja | Faktor auf die Nachladezeit, wenn das Magazin nicht leer ist |
| `sneakSpeedFactor` | Kommazahl | 0,1 bis 1 | ja | Tempofaktor beim Schleichen |
| `stepNoiseRadiusPx` | Kommazahl | 0 bis 500 | ja | Hörweite der Schritte in Pixeln |
| `stepDistancePx` | Kommazahl | 20 bis 200 | ja | Strecke zwischen zwei Schritten in Pixeln |
| `aimAssistRangePx` | Kommazahl | 0 bis 1500 | ja | Reichweite der Zielhilfe in Pixeln |
| `aimAssistStickDegrees` | Kommazahl | 0 bis 90 | ja | Kegel der Zielhilfe nach jeder Seite beim Zielen mit dem Stick in Grad |
| `aimAssistMoveDegrees` | Kommazahl | 0 bis 90 | ja | Kegel der Zielhilfe nach jeder Seite, wenn nur gelaufen wird in Grad |
| `aimAssistPxPerDegree` | Kommazahl | 1 bis 500 | ja | so viele Pixel Entfernung wiegen einen Grad Abweichung auf |
| `muzzleOffsetPx` | Kommazahl | 0 bis 60 | ja | Abstand der Mündung vom Körper in Pixeln |
| `autoReloadDelaySeconds` | Kommazahl | 0 bis 20 | ja | Zeit ohne Schuss, bis ein angebrochenes Magazin von selbst nachlädt in Sekunden |
| `bufferSeconds` | Kommazahl | 0 bis 1 | ja | so lange wartet eine zu früh gedrückte Taste in Sekunden |
| `interactBufferSeconds` | Kommazahl | 0 bis 1 | ja | so lange wartet Interagieren in Sekunden |
| `fireBufferMaxSeconds` | Kommazahl | 0 bis 5 | ja | längste Wartezeit eines zu früh gedrückten Schusses in Sekunden |
| `fireBufferMinSeconds` | Kommazahl | 0 bis 5 | ja | kürzeste Wartezeit eines zu früh gedrückten Schusses in Sekunden |
| `floorStartHealthFraction` | Kommazahl | 0 bis 1 | ja | mindestens dieser Lebensanteil beim Betreten einer Ebene |
| `floorStartInvulnerableSeconds` | Kommazahl | 0 bis 10 | ja | Unverwundbarkeit beim Betreten einer Ebene in Sekunden |
| `keepTogetherWidthPx` | Kommazahl | 400 bis 3000 | ja | Bildmodus Nie geteilt: größter Abstand der Brüder nach links und rechts in Pixeln |
| `keepTogetherHeightPx` | Kommazahl | 200 bis 2000 | ja | Bildmodus Nie geteilt: größter Abstand der Brüder nach oben und unten in Pixeln |
| `keepTogetherSoftPx` | Kommazahl | 1 bis 500 | ja | Bildmodus Nie geteilt: auf dieser letzten Strecke wird man sanft langsamer in Pixeln |
| `aimAssistIdleDegrees` | Kommazahl | 0 bis 90 | ja | Kegel der Zielhilfe nach jeder Seite im Stand ohne Eingabe in Grad |
| `aimAssistHoldDegrees` | Kommazahl | 0 bis 45 | ja | so viele Grad hält die Zielhilfe ihr Ziel länger fest, damit sie nicht springt in Grad |
| `rollBufferMinSeconds` | Kommazahl | 0 bis 1 | ja | kürzeste Wartezeit einer zu früh gedrückten Rolle in Sekunden |
| `abilityBufferMaxSeconds` | Kommazahl | 0 bis 2 | ja | längste Wartezeit einer zu früh gedrückten Fähigkeit in Sekunden |
| `chargeSlowAfterSeconds` | Kommazahl | 0 bis 2 | ja | ab dieser Ladung macht eine Ladewaffe langsam in Sekunden |
| `chargeLossFactor` | Kommazahl | 0 bis 20 | ja | so viel schneller sinkt die Ladung beim Loslassen, als sie steigt |
| `emptyClickGapSeconds` | Kommazahl | 0 bis 5 | ja | Mindestabstand zweier Klicks an einer leeren Waffe in Sekunden |
| `quietMeleeNoisePx` | Kommazahl | 0 bis 1000 | ja | bis zu dieser Hörweite macht ein Schlag gar kein Geräusch in Pixeln |
| `unarmedWeapon` | Verweis | Kennung aus weapons | ja | Schlag, solange die eigene Nahkampfwaffe überhitzt ist |
| `distractRangePx` | Kommazahl | 50 bis 1000 | ja | Wurfweite der Ablenkung in Pixeln |
| `distractSpeedPxPerSecond` | Kommazahl | 50 bis 2000 | ja | Wurftempo der Ablenkung in Pixeln je Sekunde |
| `distractCooldownSeconds` | Kommazahl | 0 bis 60 | ja | Wartezeit bis zur nächsten Ablenkung in Sekunden |
| `distractNoiseRadiusPx` | Kommazahl | 0 bis 2000 | ja | Hörweite des Aufpralls der Ablenkung in Pixeln |
| `distractSprite` | Verweis | Kennung aus sprites | ja | Bild der geworfenen Flasche |
| `fireBufferExtraSeconds` | Kommazahl | 0 bis 1 | ja | so viel länger als die Restpause bleibt ein Schuss vorgemerkt in Sekunden |
| `bufferExtraSeconds` | Kommazahl | 0 bis 1 | ja | dasselbe für Schlag, Rolle und Fähigkeit in Sekunden |
| `wineSwayRadiansPerSecond` | Kommazahl | 0 bis 30 | ja | Tempo des Schwankens durch Glühwein |
| `standStillPxPerSecond` | Kommazahl | 0 bis 100 | ja | darunter gilt ein Bruder ohne Eingabe als stehend in Pixeln je Sekunde |

## tuning/psycho

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `health` | Kommazahl | 1 bis 5000 | ja | Leben, fester Teil |
| `healthPerFloor` | Kommazahl | 0 bis 1000 | ja | Leben je Ebene |
| `soloHealthFactor` | Kommazahl | 0,1 bis 2 | ja | Lebensfaktor, wenn nur ein Bruder spielt |
| `speedFactor` | Kommazahl | 0,1 bis 3 | ja | Tempofaktor auf die Figur, aus der er wurde |
| `damageFactor` | Kommazahl | 0,1 bis 5 | ja | Schadensfaktor |
| `civilianDamageFactor` | Kommazahl | 0,1 bis 5 | ja | Schadensfaktor gegen Bewohner |
| `sightPx` | Kommazahl | 50 bis 2000 | ja | Sichtweite in Pixeln |
| `rageBelowHealthFraction` | Kommazahl | 0 bis 1 | ja | unter diesem Lebensanteil rast er |
| `rageShield` | Kommazahl | 0 bis 500 | ja | Schild beim Beginn der Raserei |
| `rageDamageFactor` | Kommazahl | 1 bis 3 | ja | Schadensfaktor in der Raserei |
| `interruptPauseSeconds` | Kommazahl | 0 bis 30 | ja | Pause, wenn ein Treffer die Ansage bricht in Sekunden |
| `civilianFleeRangePx` | Kommazahl | 0 bis 2000 | ja | so weit fliehen Bewohner vor ihm in Pixeln |
| `civilianFleeSeconds` | Kommazahl | 0 bis 60 | ja | so lange fliehen sie in Sekunden |
| `firstAbilityMinSeconds` | Kommazahl | 0 bis 30 | ja | frühester erster Spezialangriff in Sekunden |
| `firstAbilityMaxSeconds` | Kommazahl | 0 bis 30 | ja | spätester erster Spezialangriff in Sekunden |
| `detectFactor` | Kommazahl | 0,1 bis 2 | ja | Zeitfaktor, bis er einen Bruder erkennt |
| `abilities` | Objekt-Tabelle | ein Objekt mit einem Eintrag je Kennung | ja | Spezialangriffe |
| `abilities.<kennung>.name` | Text | Text, nicht leer | ja | Name in der Ansage |
| `abilities.<kennung>.windupSeconds` | Kommazahl | 0,1 bis 5 | ja | sichtbare Ansage in Sekunden |
| `abilities.<kennung>.cooldownSeconds` | Kommazahl | 0,5 bis 60 | ja | Pause bis zum nächsten Spezialangriff in Sekunden |
| `abilities.<kennung>.minDistancePx` | Kommazahl | 0 bis 1000 | nein, sonst 0 | kleinste Entfernung zum Ziel in Pixeln |
| `abilities.<kennung>.maxDistancePx` | Kommazahl | 10 bis 1000 | ja | größte Entfernung zum Ziel in Pixeln |
| `abilities.<kennung>.speedPxPerSecond` | Kommazahl | 0 bis 1500 | nein, sonst 0 | Tempo des Sprungs in Pixeln je Sekunde |
| `abilities.<kennung>.sprintSeconds` | Kommazahl | 0 bis 10 | nein, sonst 0 | Dauer des schnellen Laufs in Sekunden |
| `abilities.<kennung>.damageTakenFactor` | Kommazahl | 0 bis 1 | nein, sonst 1 | Schadensfaktor gegen ihn: im Ausweichsprint außer im Nahkampf, sonst immer außer bei Explosion und Strom |
| `abilities.<kennung>.radiusPx` | Kommazahl | 0 bis 600 | nein, sonst 0 | Radius der Druckwelle in Pixeln |
| `abilities.<kennung>.damage` | Kommazahl | 0 bis 200 | nein, sonst 0 | Schaden vor den Zuschlägen des Cyberpsychos |
| `abilities.<kennung>.knockbackPxPerSecond` | Kommazahl | 0 bis 2000 | nein, sonst 0 | Rückstoß in Pixeln je Sekunde |
| `abilities.<kennung>.abilityJamSeconds` | Kommazahl | 0 bis 20 | nein, sonst 0 | so lange ist die Fähigkeit des Bruders gesperrt in Sekunden |
| `abilities.<kennung>.fireJamSeconds` | Kommazahl | 0 bis 5 | nein, sonst 0 | so lange kann der Bruder nicht schießen in Sekunden |

## tuning/revive

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `reviveSeconds` | Kommazahl | 0,2 bis 10 | ja | so lange dauert Aufhelfen in Sekunden |
| `reviveRangePx` | Kommazahl | 20 bis 300 | ja | größter Abstand beim Aufhelfen in Pixeln |
| `reviveHealthFraction` | Kommazahl | 0,05 bis 1 | ja | Lebensanteil nach dem Aufhelfen |
| `reviveInvulnerableSeconds` | Kommazahl | 0 bis 10 | ja | Unverwundbarkeit nach dem Aufhelfen in Sekunden |
| `chipDelaySeconds` | Kommazahl | 0 bis 10 | ja | Zeit vom Niedergang beider bis zum Klon-Chip in Sekunden |
| `chipHealthFraction` | Kommazahl | 0,05 bis 1 | ja | Lebensanteil nach einem Klon-Chip |
| `chipInvulnerableSeconds` | Kommazahl | 0 bis 10 | ja | Unverwundbarkeit nach einem Klon-Chip in Sekunden |
| `chipPushRadiusPx` | Kommazahl | 0 bis 600 | ja | so weit stößt ein Klon-Chip Gegner weg in Pixeln |
| `chipPushPxPerSecond` | Kommazahl | 0 bis 2000 | ja | Stoß eines Klon-Chips in Pixeln je Sekunde |
| `chipStunSeconds` | Kommazahl | 0 bis 10 | ja | Betäubung der weggestoßenen Gegner in Sekunden |
| `setbackHealthFraction` | Kommazahl | 0,05 bis 1 | ja | Lebensanteil nach einem Rückfall |
| `setbackCreditsFraction` | Kommazahl | 0 bis 1 | ja | Anteil der Credits, der nach einem Rückfall bleibt |
| `setbackInvulnerableSeconds` | Kommazahl | 0 bis 10 | ja | Unverwundbarkeit nach einem Rückfall in Sekunden |

## tuning/run

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `floorCount` | ganze Zahl | 1 bis 99 | ja | Zahl der Ebenen |
| `chipsCoop` | ganze Zahl | 0 bis 20 | ja | Klon-Chips zu zweit |
| `chipsSolo` | ganze Zahl | 0 bis 20 | ja | Klon-Chips allein |
| `maxSetbacks` | ganze Zahl | 0 bis 20 | ja | Rückfälle, bevor der Lauf endet |
| `storyYear` | ganze Zahl | 2000 bis 3000 | ja | Jahr der Geschichte, für den Vorspann |
| `holidayMax` | ganze Zahl | 0 bis 20 | ja | höchste Stufe des Heiligabend-Modus; jeder Sieg schaltet eine frei |
| `holidayHealthPerLevel` | Kommazahl | 0 bis 2 | ja | Anteil Leben, den Gegner und Bosse je Stufe dazubekommen |

## tuning/scene

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `power` | Objekt | ein Objekt { ... } | ja | Licht vor und nach der Rückkehr des Stroms |
| `power.darkFactor` | Kommazahl | 0 bis 2 | ja | Faktor auf das Umgebungslicht, solange der Strom fehlt |
| `power.litFactor` | Kommazahl | 0 bis 2 | ja | Faktor, sobald der Aufzug Strom hat |
| `power.blendSeconds` | Kommazahl | 0,05 bis 20 | ja | Dauer des Übergangs in Sekunden |
| `power.lampFactor` | Kommazahl | 0 bis 2 | ja | Faktor auf Straßenlampen ohne Strom |
| `power.treeFactor` | Kommazahl | 0 bis 2 | ja | Faktor auf den Weihnachtsbaum ohne Strom, solange ihn niemand benutzt hat |
| `power.lampFlicker` | Kommazahl | 0 bis 1 | ja | so weit springt jede fünfte Lampe ohne Strom kurz an |
| `flicker` | Objekt | ein Objekt { ... } | ja | Flackern fester Lichter |
| `flicker.fireBarrel` | Kommazahl | 0 bis 1 | ja | Ausschlag der Feuertonne |
| `flicker.neonSign` | Kommazahl | 0 bis 1 | ja | Rest eines Neonschilds, wenn es kurz aussetzt |
| `flicker.flashLightFactor` | Kommazahl | 0 bis 5 | ja | Faktor auf kurze Lichtblitze |
| `flicker.flashLightMax` | Kommazahl | 0 bis 5 | ja | heller wird kein kurzer Lichtblitz |
| `wetFloor` | Objekt | ein Objekt { ... } | ja | Lichtfleck und Spiegelung unter Lampen |
| `wetFloor.poolStrength` | Kommazahl | 0 bis 1 | ja | Deckkraft des Lichtflecks |
| `wetFloor.poolFogGain` | Kommazahl | 0 bis 2 | ja | Zuschlag im Nebel |
| `wetFloor.poolSunLoss` | Kommazahl | 0 bis 1 | ja | Abzug bei Sonne |
| `wetFloor.streakStrength` | Kommazahl | 0 bis 1 | ja | Deckkraft der Spiegelung |
| `wetFloor.streakDry` | Kommazahl | 0 bis 2 | ja | Anteil auf trockenem Boden |
| `wetFloor.streakWetGain` | Kommazahl | 0 bis 2 | ja | Zuschlag auf nassem Boden |
| `wetFloor.streakSunLoss` | Kommazahl | 0 bis 1 | ja | Abzug bei Sonne |
| `wetFloor.fogWetness` | Kommazahl | 0 bis 1 | ja | so nass macht Nebel den Boden im Vergleich zu Regen |
| `wetFloor.rainDarkening` | Kommazahl | 0 bis 1 | ja | so viel dunkler wird die Welt im Regen |
| `wetFloor.rainGrayness` | Kommazahl | 0 bis 1 | ja | so viel Farbe verliert ihr Licht im Regen |
| `sky` | Objekt | ein Objekt { ... } | ja | Nebel, Wolkenschatten und Böen im Bild |
| `sky.gustDarkening` | Kommazahl | 0 bis 1 | ja | so viel dunkler macht eine Böe |
| `sky.gustFog` | Kommazahl | 0 bis 1 | ja | so dicht wird der Nebel in einer vollen Böe |
| `sky.blizzardFromStorm` | Kommazahl | 0 bis 1 | ja | ab dieser Sturmstärke wird Schneefall als Schneesturm gezeichnet |
| `sky.fogMin` | Kommazahl | 0 bis 1 | ja | Dichte der dünnsten Schwade |
| `sky.fogSpread` | Kommazahl | 0 bis 1 | ja | so viel dichter ist die dichteste |
| `sky.fogMax` | Kommazahl | 0 bis 1 | ja | dichter wird keine Schwade |
| `sky.fogNearShare` | Kommazahl | 0 bis 1 | ja | so viel vom Nebel bleibt direkt an den Brüdern |
| `sky.fogClearPx` | Kommazahl | 0 bis 2000 | ja | ab diesem Abstand zu den Brüdern ist der Nebel ganz dicht in Pixeln |
| `sky.stormVeil` | Kommazahl | 0 bis 1 | ja | so viel Sicht nehmen die Schleier eines vollen Sturms |
| `sky.stormDrift` | Kommazahl | 0 bis 1 | ja | Stärke der Schneeverwehungen, die über den Boden jagen |
| `sky.rainVeil` | Kommazahl | 0 bis 1 | ja | so viel Dunst legt starker Regen über alles |
| `sky.rainSplash` | Kommazahl | 0 bis 2 | ja | Helligkeit der Ringe, wo Tropfen aufschlagen |
| `sky.wetShine` | Kommazahl | 0 bis 1 | ja | so stark spiegelt nasser Boden das Licht der Lampen |
| `sky.cloudCellPx` | Kommazahl | 50 bis 2000 | ja | Abstand der Wolkenschatten in Pixeln |
| `sky.cloudDarkness` | Kommazahl | 0 bis 1 | ja | so dunkel ist der tiefste Wolkenschatten |
| `sky.driftPxPerSecond` | Kommazahl | 0 bis 500 | ja | so schnell ziehen sie bei vollem Wind in Pixeln je Sekunde |
| `sky.cloudWidthPerCell` | Kommazahl | 0,1 bis 5 | ja | Breite eines Wolkenschattens je Abstand |
| `sky.cloudHeightPerCell` | Kommazahl | 0,1 bis 5 | ja | Höhe eines Wolkenschattens je Abstand |
| `sky.jitterShare` | Kommazahl | 0 bis 0,5 | ja | so weit rückt jeder Fleck höchstens aus seinem Raster, als Anteil des Abstands |
| `windows` | Objekt | ein Objekt { ... } | ja | leuchtende Fenster |
| `windows.litPercentDark` | Kommazahl | 0 bis 100 | ja | so viele von hundert Fensterpaaren leuchten ohne Strom |
| `windows.litPercentPowered` | Kommazahl | 0 bis 100 | ja | und so viele mit Strom |
| `windows.paneDark` | Kommazahl | 0 bis 1 | ja | Leuchten der Scheibe ohne Strom |
| `windows.panePowered` | Kommazahl | 0 bis 1 | ja | und mit Strom |
| `windows.patchDark` | Kommazahl | 0 bis 1 | ja | Lichtfleck davor ohne Strom |
| `windows.patchPowered` | Kommazahl | 0 bis 1 | ja | und mit Strom |
| `doors` | Objekt | ein Objekt { ... } | ja | Türlichter |
| `doors.openColor` | Text | Text, nicht leer | ja | offene Tür als #rrggbb |
| `doors.closedColor` | Text | Text, nicht leer | ja | geschlossene Tür als #rrggbb |
| `doors.lockedColor` | Text | Text, nicht leer | ja | verriegelte Tür als #rrggbb |
| `doors.patchStrength` | Kommazahl | 0 bis 1 | ja | Lichtfleck vor der Tür |
| `strings` | Objekt | ein Objekt { ... } | ja | Lichterketten |
| `strings.chanceByDistrict` | Zahlen-Liste | 5 Zahlen, je 0 bis 1 | ja | Anteil der Lampen mit Kette je Viertel, in der Reihenfolge der Viertel |
| `strings.maxCount` | ganze Zahl | 0 bis 200 | ja | höchstens so viele Ketten je Ebene |
| `strings.minTiles` | Kommazahl | 0 bis 50 | ja | kürzester Abstand zweier Lampen nach rechts in Kacheln |
| `strings.maxTiles` | Kommazahl | 0 bis 50 | ja | längster Abstand nach rechts in Kacheln |
| `strings.maxTilesUpDown` | Kommazahl | 0 bis 50 | ja | größter Versatz nach oben oder unten in Kacheln |
| `strings.bulbGapPx` | Kommazahl | 4 bis 200 | ja | Abstand zweier Lämpchen in Pixeln |
| `smoke` | Objekt | ein Objekt { ... } | ja | Glut und Dampf |
| `smoke.emberProps` | Verweis-Liste | 0 bis 20 Kennungen aus props | ja | darüber steigt Glut auf |
| `smoke.emberCount` | ganze Zahl | 0 bis 40 | ja | Glutpunkte je Ding |
| `smoke.steamCount` | ganze Zahl | 0 bis 20 | ja | Dampfwolken je Ding |
| `smoke.steamProps` | Objekt | ein Objekt { ... } | ja | daraus dampft es, je Viertel |
| `smoke.steamProps.undercity` | Verweis-Liste | 0 bis 20 Kennungen aus props | ja | Dinge mit Dampf in diesem Viertel |
| `smoke.steamProps.neon_bazaar` | Verweis-Liste | 0 bis 20 Kennungen aus props | ja | Dinge mit Dampf in diesem Viertel |
| `smoke.steamProps.frost_harbor` | Verweis-Liste | 0 bis 20 Kennungen aus props | ja | Dinge mit Dampf in diesem Viertel |
| `smoke.steamProps.corporate` | Verweis-Liste | 0 bis 20 Kennungen aus props | ja | Dinge mit Dampf in diesem Viertel |
| `smoke.steamProps.north_tower` | Verweis-Liste | 0 bis 20 Kennungen aus props | ja | Dinge mit Dampf in diesem Viertel |
| `ground` | Objekt | ein Objekt { ... } | ja | Neonbahnen, Hauptweg, Türvorplätze, Tanzfläche und Spuren am Boden |
| `ground.snowTone` | Kommazahl | 0,2 bis 1 | ja | Helligkeit liegender Schneefelder; 1 blendet unter Laternen |
| `ground.laneAlpha` | Kommazahl | 0 bis 1 | ja | Deckkraft der Neonbahnen um die Häuser |
| `ground.laneGlow` | Kommazahl | 0 bis 1 | ja | so stark leuchten sie auch im Dunkeln |
| `ground.wayAlpha` | Kommazahl | 0 bis 1 | ja | Deckkraft des Hauptwegs vom Start über das Wahrzeichen zum Aufzug |
| `ground.wayDashAlpha` | Kommazahl | 0 bis 1 | ja | Deckkraft der hellen Striche auf dem Hauptweg |
| `ground.porchAlpha` | Kommazahl | 0 bis 1 | ja | Deckkraft der Vorplätze vor Außentüren |
| `ground.porchGlow` | Kommazahl | 0 bis 1 | ja | so stark leuchten sie auch im Dunkeln |
| `ground.landmarkPx` | Kommazahl | 0 bis 1000 | ja | Durchmesser des Bodenbilds am Wahrzeichen in Pixeln |
| `ground.landmarkAlpha` | Kommazahl | 0 bis 1 | ja | Deckkraft dieses Bodenbilds |
| `ground.islandCellPx` | Kommazahl | 200 bis 4000 | ja | Abstand der großen Lichtinseln auf den Straßen in Pixeln |
| `ground.islandStrength` | Kommazahl | 0 bis 1 | ja | Helligkeit einer Lichtinsel auf trockenem Boden |
| `ground.islandWetGain` | Kommazahl | 0 bis 1 | ja | Zuschlag auf nassem Boden |
| `ground.danceStrength` | Kommazahl | 0 bis 1 | ja | Helligkeit der Felder einer Tanzfläche |
| `ground.danceBeatsPerSecond` | Kommazahl | 0 bis 5 | ja | so oft wechseln die Felder ihre Farbe |
| `ground.danceRingStrength` | Kommazahl | 0 bis 1 | ja | Helligkeit der Lichtringe darauf |
| `ground.trackSeconds` | Kommazahl | 1 bis 300 | ja | so lange bleiben Fußspuren im Schnee zu sehen in Sekunden |
| `ground.trackAlpha` | Kommazahl | 0 bis 1 | ja | Deckkraft einer Spur in tiefem Schnee |
| `ground.trackAlphaStreet` | Kommazahl | 0 bis 1 | ja | Deckkraft auf Straße und Gehweg im Freien |
| `ground.forecourtDistrict` | ganze Zahl | 1 bis 5 | ja | Viertel, dessen Kacheln unter freiem Himmel liegen, wenn eine Karte sonst überdacht ist; gezählt ab 1 |
| `lamps` | Objekt | ein Objekt { ... } | ja | Stärke der Lichter in der Welt |
| `lamps.ambientFactor` | Kommazahl | 0 bis 3 | ja | Faktor auf das Umgebungslicht aller Ebenen |
| `lamps.lampFactor` | Kommazahl | 0 bis 5 | ja | Faktor auf die Helligkeit fester Lampen |
| `lamps.reachFactor` | Kommazahl | 0,1 bis 3 | ja | Faktor auf ihre Reichweite |
| `lamps.brotherLightPx` | Kommazahl | 0 bis 1000 | ja | Reichweite des Lichts um jeden Bruder in Pixeln |
| `lamps.brotherLight` | Kommazahl | 0 bis 5 | ja | seine Helligkeit |
| `roofs` | Objekt | ein Objekt { ... } | ja | geschlossene Dächer |
| `roofs.fadeSeconds` | Kommazahl | 0,01 bis 5 | ja | so lange blendet ein Dach aus oder ein in Sekunden |
| `roofs.alarmAlpha` | Kommazahl | 0 bis 1 | ja | Deckkraft, solange darunter ein Gegner kämpft; so sieht man, woher er schießt |
| `roofs.alarmHoldSeconds` | Kommazahl | 0 bis 20 | ja | so lange bleibt es nach dem Kampf noch durchscheinend in Sekunden |
| `roofs.toneSpread` | Kommazahl | 0 bis 0,5 | ja | so viel dunkler darf ein Haus höchstens sein als seine Art; jedes hat seinen festen Ton |
| `roofs.colors` | Objekt | ein Objekt { ... } | ja | Farben je Hausart: Deckung und Vordach |
| `roofs.colors.home` | Text-Liste | 2 Texte | ja | Deckung und Vordach als #rrggbb |
| `roofs.colors.bar` | Text-Liste | 2 Texte | ja | Deckung und Vordach als #rrggbb |
| `roofs.colors.shop` | Text-Liste | 2 Texte | ja | Deckung und Vordach als #rrggbb |
| `roofs.colors.office` | Text-Liste | 2 Texte | ja | Deckung und Vordach als #rrggbb |
| `roofs.colors.factory` | Text-Liste | 2 Texte | ja | Deckung und Vordach als #rrggbb |
| `roofs.colors.hideout` | Text-Liste | 2 Texte | ja | Deckung und Vordach als #rrggbb |
| `roofs.colors.police` | Text-Liste | 2 Texte | ja | Deckung und Vordach als #rrggbb |
| `roofs.colors.bank` | Text-Liste | 2 Texte | ja | Deckung und Vordach als #rrggbb |
| `towerView` | Objekt | ein Objekt { ... } | ja | Aussicht vom Balkon des Turms |
| `towerView.tone` | Kommazahl | 0 bis 1 | ja | Helligkeit der Stadt; dunkler tritt sie hinter das Spielfeld zurück |
| `towerView.backFollow` | Kommazahl | 0 bis 1 | ja | so weit wandern ferne Häuser mit der Kamera, 1 heißt ganz |
| `towerView.frontFollow` | Kommazahl | 0 bis 1 | ja | so weit wandern nahe Häuser mit der Kamera |
| `towerView.glowPerStage` | Kommazahl | 0 bis 1 | ja | Stärke des Feuerscheins, je Etage so viel mehr |
| `towerView.glowSeconds` | Kommazahl | 0,5 bis 60 | ja | so lange dauert ein Auf und Ab des Feuerscheins in Sekunden |
| `seasons` | Objekt | ein Objekt { ... } | ja | Aussehen der Jahreszeiten |
| `seasons.leafCellPx` | Kommazahl | 60 bis 1000 | ja | Abstand der Blüten und Blätter in der Luft; kleiner heißt mehr Bilder je Ansicht in Pixeln |
| `seasons.leafPxPerSecond` | Kommazahl | 0 bis 300 | ja | so schnell treiben sie bei vollem Wind in Pixeln je Sekunde |
| `seasons.leafSwayPx` | Kommazahl | 0 bis 100 | ja | so weit schaukeln sie dabei auf und ab in Pixeln |
| `seasons.winter` | Objekt | ein Objekt { ... } | ja | Winter |
| `seasons.winter.tint` | Zahlen-Liste | 3 Zahlen, je 0 bis 2 | ja | Faktor auf das Umgebungslicht als Rot, Grün, Blau |
| `seasons.winter.warmth` | Kommazahl | 0 bis 1 | ja | so viel vom kühlen Ton des fertigen Bilds fällt weg |
| `seasons.winter.stringFactor` | Kommazahl | 0 bis 1 | ja | Faktor auf die Häufigkeit der Lichterketten |
| `seasons.winter.campGround` | Text | Text, nicht leer | ja | Ton des verschneiten Bodens am Lagerfeuer als #rrggbb |
| `seasons.winter.campFlakes` | Text | Text, nicht leer | ja | Farbe dessen, was am Lagerfeuer durch die Luft fällt als #rrggbb |
| `seasons.spring` | Objekt | ein Objekt { ... } | ja | Frühling |
| `seasons.spring.tint` | Zahlen-Liste | 3 Zahlen, je 0 bis 2 | ja | Faktor auf das Umgebungslicht als Rot, Grün, Blau |
| `seasons.spring.warmth` | Kommazahl | 0 bis 1 | ja | so viel vom kühlen Ton des fertigen Bilds fällt weg |
| `seasons.spring.stringFactor` | Kommazahl | 0 bis 1 | ja | Faktor auf die Häufigkeit der Lichterketten |
| `seasons.spring.campGround` | Text | Text, nicht leer | ja | Ton des verschneiten Bodens am Lagerfeuer als #rrggbb |
| `seasons.spring.campFlakes` | Text | Text, nicht leer | ja | Farbe dessen, was am Lagerfeuer durch die Luft fällt als #rrggbb |
| `seasons.summer` | Objekt | ein Objekt { ... } | ja | Sommer |
| `seasons.summer.tint` | Zahlen-Liste | 3 Zahlen, je 0 bis 2 | ja | Faktor auf das Umgebungslicht als Rot, Grün, Blau |
| `seasons.summer.warmth` | Kommazahl | 0 bis 1 | ja | so viel vom kühlen Ton des fertigen Bilds fällt weg |
| `seasons.summer.stringFactor` | Kommazahl | 0 bis 1 | ja | Faktor auf die Häufigkeit der Lichterketten |
| `seasons.summer.campGround` | Text | Text, nicht leer | ja | Ton des verschneiten Bodens am Lagerfeuer als #rrggbb |
| `seasons.summer.campFlakes` | Text | Text, nicht leer | ja | Farbe dessen, was am Lagerfeuer durch die Luft fällt als #rrggbb |
| `seasons.autumn` | Objekt | ein Objekt { ... } | ja | Herbst |
| `seasons.autumn.tint` | Zahlen-Liste | 3 Zahlen, je 0 bis 2 | ja | Faktor auf das Umgebungslicht als Rot, Grün, Blau |
| `seasons.autumn.warmth` | Kommazahl | 0 bis 1 | ja | so viel vom kühlen Ton des fertigen Bilds fällt weg |
| `seasons.autumn.stringFactor` | Kommazahl | 0 bis 1 | ja | Faktor auf die Häufigkeit der Lichterketten |
| `seasons.autumn.campGround` | Text | Text, nicht leer | ja | Ton des verschneiten Bodens am Lagerfeuer als #rrggbb |
| `seasons.autumn.campFlakes` | Text | Text, nicht leer | ja | Farbe dessen, was am Lagerfeuer durch die Luft fällt als #rrggbb |
| `signs` | Objekt | ein Objekt { ... } | ja | Leuchtschilder an Hauswänden |
| `signs.maxCount` | ganze Zahl | 0 bis 50 | ja | höchstens so viele Schilder je Ebene |
| `signs.minWallTiles` | ganze Zahl | 1 bis 50 | ja | so viele Kacheln glatte Wand nebeneinander braucht ein Schild |
| `signs.glow` | Kommazahl | 0 bis 1 | ja | Leuchtkraft der Schrift |
| `signs.poolStrength` | Kommazahl | 0 bis 1 | ja | Helligkeit des Lichtflecks vor dem Schild |

## tuning/split

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `splitWidth` | Kommazahl | 0,1 bis 1 | ja | teilt ab diesem Abstand der Brüder als Anteil der Bildbreite |
| `splitHeight` | Kommazahl | 0,1 bis 1 | ja | teilt ab diesem Abstand als Anteil der Bildhöhe |
| `instantWidth` | Kommazahl | 0,1 bis 1 | ja | teilt ohne Wartezeit ab diesem Anteil der Bildbreite |
| `instantHeight` | Kommazahl | 0,1 bis 1 | ja | teilt ohne Wartezeit ab diesem Anteil der Bildhöhe |
| `mergeWidth` | Kommazahl | 0,05 bis 1 | ja | vereint unter diesem Anteil der Bildbreite |
| `mergeHeight` | Kommazahl | 0,05 bis 1 | ja | vereint unter diesem Anteil der Bildhöhe |
| `minSeconds` | Kommazahl | 0 bis 20 | ja | frühester Wechsel nach dem letzten Wechsel in Sekunden |
| `bossMergeSeconds` | Kommazahl | 0 bis 60 | ja | frühestes Vereinen im Bosskampf in Sekunden |
| `sideMinShare` | Kommazahl | 0 bis 1 | ja | Seitenwechsel erst ab diesem waagerechten Abstand als Anteil der Bildbreite |
| `sideMinRatio` | Kommazahl | 0 bis 5 | ja | Seitenwechsel erst ab diesem Verhältnis von waagerechtem zu senkrechtem Abstand |

## tuning/stealth

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `sightHalfAngleDegrees` | Kommazahl | 10 bis 180 | ja | Sichtkegel nach jeder Seite in Ruhe in Grad |
| `alertSightHalfAngleDegrees` | Kommazahl | 10 bis 180 | ja | Sichtkegel nach jeder Seite im Alarm in Grad |
| `closeSightPx` | Kommazahl | 0 bis 300 | ja | so nah wird man in jede Richtung bemerkt in Pixeln |
| `cloakedSightPx` | Kommazahl | 0 bis 300 | ja | so nah wird auch ein Getarnter bemerkt in Pixeln |
| `detectNearSeconds` | Kommazahl | 0,05 bis 10 | ja | Zeit bis zur Erkennung ganz nah in Sekunden |
| `detectFarSeconds` | Kommazahl | 0,05 bis 20 | ja | Zeit bis zur Erkennung am Ende der Sicht in Sekunden |
| `detectEdgeFactor` | Kommazahl | 1 bis 5 | ja | Zeitfaktor am Rand des Sichtkegels |
| `detectAlertFactor` | Kommazahl | 0,1 bis 1 | ja | Zeitfaktor bei alarmierten Gegnern |
| `suspicionDecaySeconds` | Kommazahl | 0,1 bis 20 | ja | Zeit, bis voller Verdacht vergessen ist in Sekunden |
| `stareAtSuspicion` | Kommazahl | 0 bis 1 | ja | ab diesem Verdacht bleibt ein Gegner stehen und schaut her |
| `sneakSightFactor` | Kommazahl | 0,1 bis 1 | ja | Sichtweitenfaktor gegen Schleichende |
| `sneakDetectFactor` | Kommazahl | 1 bis 5 | ja | Zeitfaktor bis zur Erkennung gegen Schleichende |
| `sneakStepNoiseFactor` | Kommazahl | 0 bis 1 | ja | Faktor auf die Hörweite der Schritte beim Schleichen |
| `wallNoiseFactor` | Kommazahl | 0 bis 1 | ja | Faktor auf die Hörweite je Wand |
| `noiseSearchSeconds` | Kommazahl | 0 bis 60 | ja | so lange sucht, wer etwas gehört hat in Sekunden |
| `searchPoints` | ganze Zahl | 1 bis 20 | ja | Stellen, die bei einer Suche geprüft werden |
| `searchRadiusNearPx` | Kommazahl | 0 bis 1000 | ja | Radius der ersten Suchrunde in Pixeln |
| `searchRadiusFarPx` | Kommazahl | 0 bis 1000 | ja | Radius der zweiten Suchrunde in Pixeln |
| `searchLookSeconds` | Kommazahl | 0 bis 20 | ja | Umschauen je Suchpunkt in Sekunden |
| `patrolSpeedFactor` | Kommazahl | 0,1 bis 1 | ja | Tempofaktor auf Wache |
| `patrolPauseSeconds` | Kommazahl | 0 bis 20 | ja | Halt am Wegpunkt in Sekunden |
| `guardLookPeriodSeconds` | Kommazahl | 0,5 bis 60 | ja | Dauer eines Blickschwenks auf Posten in Sekunden |
| `takedownSeconds` | Kommazahl | 0,1 bis 10 | ja | Haltezeit für einen Niederschlag von hinten in Sekunden |
| `takedownRangePx` | Kommazahl | 10 bis 200 | ja | größter Abstand beim Niederschlag in Pixeln |
| `takedownSleepSeconds` | Kommazahl | 1 bis 300 | ja | Schlaf nach einem Niederschlag in Sekunden |
| `takedownRobotStunSeconds` | Kommazahl | 1 bis 300 | ja | Ausfall eines Roboters nach einem Niederschlag in Sekunden |
| `takedownNoiseRadiusPx` | Kommazahl | 0 bis 1000 | ja | Hörweite eines Niederschlags in Pixeln |
| `takedownMaxSuspicion` | Kommazahl | 0 bis 1 | ja | geht nur, solange der Verdacht darunter liegt |
| `takedownMeleePauseSeconds` | Kommazahl | 0 bis 5 | ja | Pause bis zum nächsten Schlag nach einem Niederschlag in Sekunden |
| `sneakCloseSightFactor` | Kommazahl | 0,1 bis 1 | ja | Faktor auf closeSightPx gegen Schleichende |
| `coverNearPx` | Kommazahl | 0 bis 300 | ja | höchstens so weit hinter einem Ding gilt es als Deckung in Pixeln |
| `coverClosePx` | Kommazahl | 0 bis 500 | ja | näher als das schützt Deckung nicht vor Blicken in Pixeln |
| `coverStandDetectFactor` | Kommazahl | 1 bis 10 | ja | Zeitfaktor bis zur Erkennung, wer hinter niedriger Deckung steht |
| `coverRevealSeconds` | Kommazahl | 0 bis 10 | ja | so lange verrät ein Schuss oder Schlag trotz Deckung in Sekunden |
| `patrolLookDegrees` | Kommazahl | 0 bis 180 | ja | Blickschwenk nach jeder Seite am Wegpunkt in Grad |
| `returnSpeedFactor` | Kommazahl | 0,1 bis 1 | ja | Tempofaktor auf dem Rückweg zum Posten |
| `takedownBehindCosine` | Kommazahl | -1 bis 1 | ja | das Opfer schaut weg, wenn der Kosinus zwischen Blick und Bruder darunter liegt |
| `takedownFacingCosine` | Kommazahl | -1 bis 1 | ja | der Bruder schaut hin, wenn der Kosinus darüber liegt |
| `takedownGripRangeFactor` | Kommazahl | 1 bis 5 | ja | Vielfaches von takedownRangePx, um das sich das Opfer im Griff entfernen darf |
| `suspicionInGrip` | Kommazahl | 0 bis 0,99 | ja | höchster Verdacht im Griff; unter 1 entdeckt das Opfer niemanden mehr |
| `restrictedWarnAtSuspicion` | Kommazahl | 0 bis 1 | ja | ab diesem Verdacht ruft eine Wache im Sperrbereich erst eine Warnung |
| `restrictedWarnPauseSeconds` | Kommazahl | 0 bis 60 | ja | Mindestabstand zweier solcher Warnungen in Sekunden |
| `suspicionAfterGrip` | Kommazahl | 0 bis 1 | ja | Verdacht nach einem abgebrochenen Griff |

## tuning/terminal

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `doorRadiusPx` | Kommazahl | 0 bis 5000 | ja | so weit öffnet das Terminal verriegelte Türen in Pixeln |
| `turretRadiusPx` | Kommazahl | 0 bis 5000 | ja | so weit übernimmt das Terminal Geschütze in Pixeln |
| `turretSeconds` | Kommazahl | 0 bis 300 | ja | so lange schießen übernommene Geschütze für die Brüder in Sekunden |
| `turretRestSeconds` | Kommazahl | 0 bis 60 | ja | so lange ruhen sie danach in Sekunden |
| `decoySeconds` | Kommazahl | 0 bis 300 | ja | so lange sucht die Polizei eng um das falsche Signal, danach breiter in Sekunden |

## tuning/tiles

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `kinds` | Objekt-Tabelle | ein Objekt mit einem Eintrag je Kennung | ja | Kachelarten |
| `kinds.<kennung>.solid` | Ja/Nein | true oder false | ja | hält Figuren und Kugeln auf |
| `kinds.<kennung>.blocksSight` | Ja/Nein | true oder false | ja | versperrt die Sicht |
| `kinds.<kennung>.outdoor` | Ja/Nein | true oder false | ja | liegt im Freien; hier wirkt Wetter |
| `kinds.<kennung>.tall` | Ja/Nein | true oder false | ja | ragt als Wand auf |
| `kinds.<kennung>.slippery` | Ja/Nein | true oder false | ja | rutschig |
| `kinds.<kennung>.health` | Kommazahl | 1 bis 5000 | nein, sonst 0 | Haltbarkeit; fehlt, wenn die Kachel unzerstörbar ist |
| `kinds.<kennung>.becomes` | Verweis | Kennung aus tiles | nein, sonst leer | Kachelart nach der Zerstörung |
| `kinds.<kennung>.minimapColor` | Text | Text, nicht leer | ja | Farbe auf der Karte als #rrggbb |
| `kinds.<kennung>.minimapColorMild` | Text | Text, nicht leer | nein, sonst leer | dieselbe Farbe außerhalb des Winters als #rrggbb |
| `kinds.<kennung>.breakSound` | Verweis | Kennung aus sounds | nein, sonst leer | Klang beim Zerbrechen; fehlt er, bleibt es still |

## tuning/wanted

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `starHeat` | Zahlen-Liste | 1 bis 6 Zahlen, je 0 bis 100 | ja | Punkte, ab denen es den ersten, zweiten und dritten Stern gibt |
| `killHeat` | Kommazahl | 0 bis 20 | ja | Punkte für einen getöteten Unbeteiligten oder Polizisten |
| `hitHeat` | Kommazahl | 0 bis 20 | ja | Punkte für einen Treffer |
| `theftHeat` | Kommazahl | 0 bis 20 | ja | Punkte für Diebstahl |
| `policeKillExtraHeat` | Kommazahl | 0 bis 20 | ja | zusätzliche Punkte für einen getöteten Polizisten |
| `policeHitExtraHeat` | Kommazahl | 0 bis 20 | ja | zusätzliche Punkte für einen getroffenen Polizisten |
| `sameVictimSeconds` | Kommazahl | 0 bis 60 | ja | so lange zählen weitere Treffer am selben Opfer nicht in Sekunden |
| `witnessRangePx` | Kommazahl | 0 bis 3000 | ja | so weit sehen Zeugen eine Tat, mit Sichtlinie in Pixeln |
| `unseenFactor` | Kommazahl | 0 bis 1 | ja | Faktor auf die Punkte ohne Zeugen |
| `manyWitnesses` | ganze Zahl | 1 bis 50 | ja | ab so vielen Zeugen gelten mehr Punkte |
| `manyWitnessesFactor` | Kommazahl | 1 bis 5 | ja | Faktor bei vielen Zeugen |
| `chaseSeconds` | Kommazahl | 0 bis 600 | ja | fester Teil der Fahndungsdauer nach einer Tat in Sekunden |
| `chaseSecondsPerStar` | Kommazahl | 0 bis 600 | ja | zusätzliche Fahndungsdauer je Stern |
| `nextStarSeconds` | Kommazahl | 0 bis 600 | ja | fester Teil der Zeit, bis der nächste Stern fällt in Sekunden |
| `nextStarSecondsPerStar` | Kommazahl | 0 bis 600 | ja | zusätzliche Zeit je verbliebenem Stern |
| `heatDecayDelaySeconds` | Kommazahl | 0 bis 600 | ja | ohne Stern: Zeit ohne Tat, bis Punkte verfallen in Sekunden |
| `heatDecayPerSecond` | Kommazahl | 0 bis 5 | ja | ohne Stern: verfallende Punkte je Sekunde |
| `knownSeconds` | Kommazahl | 0 bis 120 | ja | so lange kennt die Polizei einen gesehenen Ort in Sekunden |
| `knownSecondsPerStar` | Kommazahl | 0 bis 120 | ja | zusätzlich je Stern |
| `crimeSceneSeconds` | Kommazahl | 0 bis 120 | ja | so lange kennt sie einen Tatort, den Zeugen melden in Sekunden |
| `maxActivePolice` | ganze Zahl | 1 bis 20 | ja | höchstens so viele Polizisten der Fahndung zugleich |
| `firstPatrolMinSeconds` | Kommazahl | 0 bis 120 | ja | früheste Meldung der ersten Streife nach dem ersten Stern in Sekunden |
| `firstPatrolMaxSeconds` | Kommazahl | 0 bis 120 | ja | späteste Meldung der ersten Streife in Sekunden |
| `patrolGapMinSeconds` | Kommazahl | 0 bis 600 | ja | kürzester Abstand zweier Streifen in Sekunden |
| `patrolGapMaxSeconds` | Kommazahl | 0 bis 600 | ja | längster Abstand zweier Streifen in Sekunden |
| `patrolWarningSeconds` | Kommazahl | 0 bis 60 | ja | Vorwarnung vor jeder Streife in Sekunden |
| `patrolEntryMinPx` | Kommazahl | 100 bis 3000 | ja | Streifen erscheinen mindestens so weit vom gesuchten Bruder in Pixeln |
| `patrolEntryMaxPx` | Kommazahl | 100 bis 3000 | ja | und höchstens so weit in Pixeln |
| `patrolBrotherMinPx` | Kommazahl | 100 bis 3000 | ja | Abstand der Streifen zu beiden Brüdern in Pixeln |
| `patrolSearchSeconds` | Kommazahl | 0 bis 120 | ja | so lange sucht eine Streife am gemeldeten Ort in Sekunden |
| `vehicleSpeedPxPerSecond` | Kommazahl | 20 bis 400 | ja | Tempo der Streifenwagen in Pixeln je Sekunde |
| `vehicleAccelerationPxPerSecond` | Kommazahl | 20 bis 1000 | ja | Tempozuwachs der Streifenwagen je Sekunde in Pixeln je Sekunde |
| `vehicleBrakePxPerSecond` | Kommazahl | 20 bis 2000 | ja | Tempoabbau der Streifenwagen je Sekunde in Pixeln je Sekunde |
| `heatAboveTop` | Kommazahl | 0 bis 50 | ja | so viele Punkte über dem letzten Stern werden höchstens gezählt |
| `contactSeconds` | Kommazahl | 0 bis 600 | ja | so lange dauert die Fahndung mindestens noch, solange ein Polizist die Brüder sieht in Sekunden |
| `contactSecondsPerStar` | Kommazahl | 0 bis 600 | ja | zusätzlich je Stern |
| `swatFromFloor` | ganze Zahl | 1 bis 20 | ja | ab dieser Ebene kommt die Spezialeinheit bei weniger Sternen und zahlreicher |
| `swatFromStars` | ganze Zahl | 1 bis 6 | ja | ab swatFromFloor: bei so vielen Sternen ist einer der Spezialeinheit dabei |
| `swatSquadFromStars` | ganze Zahl | 1 bis 6 | ja | ab so vielen Sternen besteht die Streife vor allem aus der Spezialeinheit |
| `seenScatterPx` | Kommazahl | 0 bis 1000 | ja | Umkreis der Suche, solange ein Polizist die Brüder sieht in Pixeln |
| `patrolScatterPx` | Kommazahl | 0 bis 1000 | ja | Umkreis der Suche an einem frisch gemeldeten Ort in Pixeln |
| `searchScatterPx` | Kommazahl | 0 bis 1000 | ja | Umkreis der Suche, wenn die Meldung alt ist in Pixeln |
| `vehicleLeaveSpeedPxPerSecond` | Kommazahl | 20 bis 400 | ja | Tempo beim Wegfahren in Pixeln je Sekunde |
| `vehicleMaxCount` | ganze Zahl | 0 bis 10 | ja | höchstens so viele Streifenwagen zugleich |
| `vehicleWaitSeconds` | Kommazahl | 0 bis 60 | ja | so lange halten sie am Ziel in Sekunden |
| `vehicleBlockedSeconds` | Kommazahl | 0 bis 30 | ja | so lange blockiert, steigen die Leute früher aus in Sekunden |
| `vehicleBrakeAheadPx` | Kommazahl | 50 bis 600 | ja | so weit vor einem Bruder bremsen sie in Pixeln |
| `patrolRetrySeconds` | Kommazahl | 0,1 bis 60 | ja | ohne freien Platz außer Sicht wird eine Streife danach neu gesucht in Sekunden |
| `vehicleNearerEndChance` | Kommazahl | 0 bis 1 | ja | so oft kommt ein Wagen vom näheren Ende der Straße |
| `vehicleColumnRunSeconds` | Kommazahl | 0,5 bis 30 | ja | eine Kolonne beginnt höchstens so viele Sekunden Fahrt entfernt in Sekunden |
| `vehicleForgottenSeconds` | Kommazahl | 10 bis 600 | ja | ein festsitzender Wagen verschwindet danach, wenn niemand in der Nähe ist in Sekunden |
| `vehicleLongestSeconds` | Kommazahl | 10 bis 900 | ja | spätestens danach verschwindet er in Sekunden |
| `raidFromStars` | ganze Zahl | 1 bis 6 | ja | ab so vielen Sternen wird ab und zu aus einer Streife eine Razzia |
| `raidGapMinSeconds` | Kommazahl | 0 bis 900 | ja | kürzester Abstand zweier Razzien in Sekunden |
| `raidGapMaxSeconds` | Kommazahl | 0 bis 900 | ja | längster Abstand zweier Razzien in Sekunden |
| `raidRangePx` | Kommazahl | 0 bis 2000 | ja | so weit um den gemeldeten Ort sieht sie in Verstecken nach in Pixeln |

## tuning/weather

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `startState` | Text | Text, nicht leer | ja | Wetter beim Betreten einer Ebene im Winter |
| `seasonStarts` | Objekt | ein Objekt { ... } | ja | Wetter beim Betreten einer Ebene in den übrigen Jahreszeiten |
| `seasonStarts.spring` | Text | Text, nicht leer | ja | im Frühling |
| `seasonStarts.summer` | Text | Text, nicht leer | ja | im Sommer |
| `seasonStarts.autumn` | Text | Text, nicht leer | ja | im Herbst |
| `blendSeconds` | Kommazahl | 0,1 bis 60 | ja | Dauer der Überblendung zwischen zwei Wetterzuständen in Sekunden |
| `snowSlowdown` | Kommazahl | 0 bis 1 | ja | so viel Tempo nimmt voller Schneesturm, als Anteil |
| `stormSightLoss` | Kommazahl | 0 bis 1 | ja | so viel Sicht nimmt voller Sturm den Gegnern, als Anteil |
| `rainSightLoss` | Kommazahl | 0 bis 1 | ja | so viel Sicht nimmt voller Regen den Gegnern, als Anteil |
| `fogSightLoss` | Kommazahl | 0 bis 1 | ja | so viel Sicht nimmt voller Nebel den Gegnern, als Anteil |
| `rainNoiseLoss` | Kommazahl | 0 bis 0,5 | ja | so viel Hörweite nimmt voller Regen, als Anteil |
| `stormNoiseLoss` | Kommazahl | 0 bis 0,5 | ja | so viel Hörweite nimmt voller Sturm, als Anteil |
| `gustNoiseFactor` | Kommazahl | 0 bis 1 | ja | Faktor auf Hörweiten während einer Böe |
| `sunShopFactor` | Kommazahl | 0,1 bis 2 | ja | Ladenfaktor bei Sonne |
| `gustStrength` | Kommazahl | 0 bis 1 | ja | Stärke aller Böen: 1 nimmt die Sicht wie in der Vorlage, 0 schaltet sie aus |
| `gustSeconds` | Kommazahl | 0,5 bis 60 | ja | Dauer einer Böe im Schneesturm in Sekunden |
| `gustFadeSeconds` | Kommazahl | 0 bis 10 | ja | Auf- und Abschwellen einer Böe in Sekunden |
| `gustPauseMinSeconds` | Kommazahl | 0 bis 120 | ja | kürzeste Pause zwischen zwei Böen in Sekunden |
| `gustPauseMaxSeconds` | Kommazahl | 0 bis 120 | ja | längste Pause zwischen zwei Böen in Sekunden |
| `gustSightFactor` | Kommazahl | 0 bis 1 | ja | Sichtweitenfaktor aller Gegner während einer Böe |
| `lightningRadiusPx` | Kommazahl | 10 bis 500 | ja | Radius eines Blitzeinschlags in Pixeln |
| `lightningWarningSeconds` | Kommazahl | 0,5 bis 10 | ja | Warnring vor dem Einschlag in Sekunden |
| `lightningDamage` | Kommazahl | 0 bis 200 | ja | Schaden, fester Teil |
| `lightningDamagePerFloor` | Kommazahl | 0 bis 50 | ja | Schaden je Ebene |
| `lightningGapMinSeconds` | Kommazahl | 1 bis 300 | ja | kürzester Abstand zweier Blitze in Sekunden |
| `lightningGapMaxSeconds` | Kommazahl | 1 bis 300 | ja | längster Abstand zweier Blitze in Sekunden |
| `lightningPlayerStunSeconds` | Kommazahl | 0 bis 5 | ja | Betäubung eines Bruders in Sekunden |
| `lightningMinDistancePx` | Kommazahl | 0 bis 1000 | ja | kleinster Abstand eines Blitzes zu einem Bruder in Pixeln |
| `lightningMaxDistancePx` | Kommazahl | 0 bis 1000 | ja | größter Abstand eines Blitzes zu einem Bruder in Pixeln |
| `intenseStormFrom` | Kommazahl | 0,1 bis 1 | ja | ab dieser Sturmstärke gilt ein Wetter als heftig |
| `calmChangesBetween` | ganze Zahl | 0 bis 10 | ja | so viele ruhige Wetter liegen zwischen zwei heftigen |
| `lightningStunSeconds` | Kommazahl | 0 bis 10 | ja | Betäubung anderer Figuren in Sekunden |
| `lightningFightMinDistancePx` | Kommazahl | 0 bis 1000 | ja | kleinster Abstand eines Blitzes zu einem Bruder, solange gekämpft wird in Pixeln |
| `lightningFightMaxDistancePx` | Kommazahl | 0 bis 1000 | ja | größter Abstand eines Blitzes zu einem Bruder, solange gekämpft wird in Pixeln |
| `lightningLeadSeconds` | Kommazahl | 0 bis 3 | ja | so weit läuft der Blitz einem Bruder in Laufrichtung voraus in Sekunden |
| `roofBlendSeconds` | Kommazahl | 0,1 bis 10 | ja | so schnell klingt das Wetter aus, wenn alle unter dem Dach sind in Sekunden |
| `skyFlashFromStorm` | Kommazahl | 0 bis 1 | ja | ab dieser Sturmstärke leuchtet im Gewitter der ganze Himmel auf |
| `skyFlashGapMinSeconds` | Kommazahl | 1 bis 300 | ja | kürzester Abstand dieses Wetterleuchtens in Sekunden |
| `skyFlashGapMaxSeconds` | Kommazahl | 1 bis 300 | ja | längster Abstand dieses Wetterleuchtens in Sekunden |
| `thunderDelayMinSeconds` | Kommazahl | 0,01 bis 10 | ja | der Donner folgt frühestens nach so vielen Sekunden in Sekunden |
| `thunderDelayMaxSeconds` | Kommazahl | 0,01 bis 10 | ja | und spätestens nach so vielen in Sekunden |
| `states` | Objekt-Tabelle | ein Objekt mit einem Eintrag je Kennung | ja | Wetterzustände |
| `states.<kennung>.name` | Text | Text, nicht leer | ja | Name in der Meldung |
| `states.<kennung>.hint` | Text | Text, nicht leer | nein, sonst leer | Hinweis auf die Wirkung |
| `states.<kennung>.snow` | Kommazahl | 0 bis 1 | ja | Stärke des Schneefalls |
| `states.<kennung>.rain` | Kommazahl | 0 bis 1 | ja | Stärke des Regens |
| `states.<kennung>.storm` | Kommazahl | 0 bis 1 | ja | Stärke des Sturms |
| `states.<kennung>.fog` | Kommazahl | 0 bis 1 | ja | Dichte des Nebels |
| `states.<kennung>.clouds` | Kommazahl | 0 bis 1 | ja | Dichte der Wolken |
| `states.<kennung>.sun` | Kommazahl | 0 bis 1 | ja | Stärke der Sonne |
| `states.<kennung>.wind` | Kommazahl | 0 bis 1 | ja | Stärke des Windes |
| `states.<kennung>.lightFactor` | Kommazahl | 0,1 bis 3 | ja | Faktor auf das Umgebungslicht |
| `states.<kennung>.minSeconds` | Kommazahl | 1 bis 1000 | ja | kürzeste Dauer in Sekunden |
| `states.<kennung>.maxSeconds` | Kommazahl | 1 bis 1000 | ja | längste Dauer in Sekunden |
| `states.<kennung>.leaves` | Kommazahl | 0 bis 1 | nein, sonst 0 | Blüten oder Blätter in der Luft; nur Bild |
| `states.<kennung>.sightGain` | Kommazahl | -0,5 bis 1 | nein, sonst 0 | so viel weiter sehen Gegner im Freien, als Anteil; negativ heißt kürzer |
| `states.<kennung>.next` | Text-Liste | 1 bis 10 Texte | ja | mögliche Folgen; doppelte Nennung heißt doppelt so wahrscheinlich |

## weapons

| Feld | Art | Erlaubt | Pflicht | Bedeutung |
|---|---|---|---|---|
| `name` | Text | Text, nicht leer | ja | Name im Spiel |
| `description` | Text | Text, nicht leer | ja | Beschreibung mit Platzhaltern |
| `kind` | Auswahl | gun, melee | ja | Schuss- oder Nahkampfwaffe |
| `tier` | ganze Zahl | 0 bis 3 | ja | Stufe der Beute; 0 hat man immer |
| `damageType` | Auswahl | kinetic, energy, shock, fire, cryo, explosive, blade, blunt, tranq | ja | Schadensart |
| `damage` | Kommazahl | 0 bis 200 | ja | Schaden je Geschoss oder Schlag; 0 nur bei der Betäubungspistole |
| `attacksPerSecond` | Kommazahl | 0,3 bis 40 | ja | wirkliche Schüsse oder Schläge je Sekunde |
| `knockbackPxPerSecond` | Kommazahl | 0 bis 1000 | ja | Rückstoß am Ziel in Pixeln je Sekunde |
| `recoilPxPerSecond` | Kommazahl | 0 bis 500 | nein, sonst 0 | Rückstoß am Schützen beim Schuss in Pixeln je Sekunde |
| `noiseRadiusPx` | Kommazahl | 0 bis 1000 | ja | Hörweite in Pixeln |
| `feelsHeavy` | Ja/Nein | true oder false | nein, sonst false | schwere Waffe: spürbarer Rückschlag und Wackeln |
| `color` | Text | Text, nicht leer | ja | Farbe von Geschoss und Leuchten als #rrggbb |
| `icon` | Verweis | Kennung aus sprites | ja | Bild im HUD |
| `handSprite` | Verweis | Kennung aus sprites | nein, sonst leer | Bild in der Hand |
| `sound` | Verweis | Kennung aus sounds | ja | Klang beim Angriff |
| `shopPriceCredits` | ganze Zahl | 0 bis 1000 | nein, sonst 0 | Grundpreis im Laden in Credits; 0 heißt unverkäuflich |
| `behavior` | Objekt | ein Objekt { ... } | ja | wie die Waffe trifft |
| `behavior.type` | Text | Text, nicht leer | ja | Art des Bausteins (Waffenverhalten) |
| `onHit` | Objekt-Liste | 0 bis 4 Objekte | nein, sonst leer | zusätzliche Wirkung an getroffenen Figuren |
| `onHit[].type` | Text | Text, nicht leer | ja | Art des Bausteins (Trefferwirkung) |
| `onImpact` | Objekt-Liste | 0 bis 4 Objekte | nein, sonst leer | Wirkung am Einschlagsort |
| `unawareDamageFactor` | Kommazahl | 1 bis 5 | nein, sonst 1 | Überraschungsfaktor dieser Waffe gegen Ahnungslose, wenn er höher ist als der allgemeine |
| `magazineSize` | ganze Zahl | 1 bis 300 | ja | Schuss je Magazin |
| `reloadSeconds` | Kommazahl | 0,1 bis 6 | ja | Nachladezeit in Sekunden |
| `endlessAmmo` | Ja/Nein | true oder false | nein, sonst false | die Reserve geht nie aus |
| `maxAmmo` | ganze Zahl | 1 bis 1000 | ja | Schuss einer neuen Waffe samt Magazin |
| `ejectsCasings` | Ja/Nein | true oder false | nein, sonst false | wirft Hülsen aus |
| `shotShake` | Kommazahl | 0 bis 20 | nein, sonst 0 | eigene Stärke des Kamerastoßes je Schuss; 0 heißt: die Stufe aus feedback.json |
| `onImpact[].type` | Text | Text, nicht leer | ja | Art des Bausteins (Trefferwirkung) |
