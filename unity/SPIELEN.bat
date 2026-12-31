@echo off
rem Startet den letzten Stand, der alle Pruefungen bestanden hat. Fuer Spielabende immer diesen nehmen.
rem Zusaetze werden durchgereicht, zum Beispiel: SPIELEN.bat -fenster
setlocal
set "SPIEL=%~dp0Builds\spielen\NEON FROST.exe"
if not exist "%SPIEL%" (
  echo Es gibt noch keinen geprueften Stand. Starte zuerst BAUEN.bat.
  pause
  exit /b 1
)
start "" "%SPIEL%" %*
exit /b 0
