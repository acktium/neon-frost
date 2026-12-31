@echo off
rem Baut das Spiel mit Unity, prueft es und legt es nur bei Erfolg nach Builds\spielen. Dauert einige Minuten.
rem Ohne Rueckfrage am Ende: BAUEN.bat ohnepause
rem Diese Datei bleibt ohne Umlaute: cmd.exe verliert sonst Zeichen am Zeilenanfang.
setlocal
chcp 65001 >nul
set "PROJEKT=%~dp0."
set "PROTOKOLL=%~dp0Builds\bauprotokoll.txt"
set "EDITORLOG=%~dp0Builds\unity.log"
rem Unity suchen: zuerst NF_UNITY (Unity.exe oder ihr Ordner), dann den Ordner des Unity Hub, dann
rem Programme\Unity 6000.7..., dann die Installationen, die Windows kennt. PRUEFEN sucht genauso.
set "UNITY_EXE="
if defined NF_UNITY (
  if exist "%NF_UNITY%\Unity.exe" (set "UNITY_EXE=%NF_UNITY%\Unity.exe") else if exist "%NF_UNITY%" set "UNITY_EXE=%NF_UNITY%"
) else (
  for /d %%D in ("%ProgramFiles%\Unity\Hub\Editor\6000.7.*") do if exist "%%D\Editor\Unity.exe" set "UNITY_EXE=%%D\Editor\Unity.exe"
  if not defined UNITY_EXE for /d %%D in ("%ProgramFiles%\Unity 6000.7*") do if exist "%%D\Editor\Unity.exe" set "UNITY_EXE=%%D\Editor\Unity.exe"
  if not defined UNITY_EXE call :installiert
)
if not defined UNITY_EXE (
  echo Unity 6000.7 wurde nicht gefunden. Installiere es im Unity Hub.
  echo Liegt es woanders: set NF_UNITY=Pfad zu Unity.exe
  goto fehler
)

rem Unity haelt diese Datei offen, solange das Projekt im Editor geoeffnet ist. Umbenennen geht dann nicht.
if exist "%~dp0Temp\UnityLockfile" (
  ren "%~dp0Temp\UnityLockfile" UnityLockfile 2>nul || (
    echo Das Projekt ist gerade im Unity-Editor offen. Schliesse den Editor und starte BAUEN.bat noch einmal.
    echo Oder baue im Editor: Menue NEON FROST, Bauen und pruefen.
    goto fehler
  )
)

if not exist "%~dp0Builds" mkdir "%~dp0Builds"
if exist "%PROTOKOLL%" del "%PROTOKOLL%"

echo Unity: %UNITY_EXE%
echo Projekt einrichten ... beim ersten Mal dauert das bis zu 15 Minuten.
start "" /wait "%UNITY_EXE%" -batchmode -quit -projectPath "%PROJEKT%" -executeMethod NeonFrost.EditorTools.Setup.Run -logFile "%EDITORLOG%"
if not "%errorlevel%"=="0" (
  echo Das Einrichten ist gescheitert. Haeufige Gruende: keine Unity-Lizenz auf diesem Rechner ^(einmal im Hub anmelden^)
  echo oder Fehler im Code. Gib deinem Agenten die Datei Builds\unity.log
  goto fehler
)

echo Bauen und pruefen ...
start "" /wait "%UNITY_EXE%" -batchmode -projectPath "%PROJEKT%" -executeMethod NeonFrost.EditorTools.Build.Run -logFile "%EDITORLOG%"
set "ERGEBNIS=%errorlevel%"
if not exist "%PROTOKOLL%" (
  echo Unity hat den Bau nicht begonnen. Gib deinem Agenten die Datei Builds\unity.log
  goto fehler
)
type "%PROTOKOLL%"
if not "%ERGEBNIS%"=="0" goto fehler
echo Fertig. Spielen mit SPIELEN.bat
if /i not "%~1"=="ohnepause" pause
exit /b 0

:fehler
echo NICHT GEBAUT. Der letzte gute Stand in Builds\spielen ist unveraendert.
if /i not "%~1"=="ohnepause" pause
exit /b 1

:installiert
set "LISTE=HKLM\SOFTWARE\Unity Technologies\Installer"
for /f "delims=" %%K in ('reg query "%LISTE%" 2^>nul ^| findstr /c:"6000.7."') do (
  for /f "tokens=3,*" %%A in ('reg query "%%K" /v "Location x64" 2^>nul ^| findstr REG_SZ') do (
    if exist "%%B\Editor\Unity.exe" set "UNITY_EXE=%%B\Editor\Unity.exe"
  )
)
exit /b 0
