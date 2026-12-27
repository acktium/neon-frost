# NEON FROST — Unity-Port (Branch unity-port)

Neue Version in Unity, Python-Version bleibt auf kombiniert/web-kombiniert.
Ziel: echtes Premium-Gefuehl, 3D-Neon-Stadt, Windows-EXE, spaeter Web/Android.

## Starten
1. Unity Hub installieren, Unity 2022.3 LTS (oder neuer) installieren,
   Windows Build Support (IL2CPP) mitwaehlen.
2. In Unity Hub: Open -> diesen Ordner `UnityProject` waehlen.
3. Szene `Assets/Scenes/Main.unity` oeffnen, Play druecken.
   Die Welt wird aus Code gebaut (`Assets/Scripts/NeonFrostBootstrap.cs`),
   keine Prefabs noetig.

## Windows-EXE bauen
Menue `NEON FROST -> Windows EXE bauen`.
Ergebnis: `Build/Windows/NEON FROST.exe` (kein Python noetig).

## Steuerung Prototyp 1
- Enter/Klick: Start, Esc: Pause
- WASD: Lemar (gross), Pfeiltasten: Lian (klein), lokale Koop
- Shift: Dash, Maus: zielen, Linksklick: schiessen

## Drin (Prototyp 1)
Titel/HUD/Banner, prozedurale Neon-Stadt mit Vierteln, Nebel/Mondlicht/
Laternen, Brueder mit Vertrauen/Frostbund-Heilung, Gegner + Boss Vex,
Stadt-Direktor-Hitze, Ebenen-Fortschritt, Credits.

## Noch offen
Echte Modelle/Animationen, Sound/Musik, Waffen-System, Stadt-Direktor-
Routenlernen, Folgen ueber Jahre, Online-Koop, Web/Android-Builds,
Balance und Spielgefuehl am echten Geraet pruefen.

## Lizenz-Hinweis
Unity Personal ist fuer kleine Teams kostenlos, braucht aber ein
Unity-Konto und Lizenz-Aktivierung im Hub. Auf der Build-Maschine hier
ist kein Unity installiert, deshalb ist der erste Build noch ungeprueft.
