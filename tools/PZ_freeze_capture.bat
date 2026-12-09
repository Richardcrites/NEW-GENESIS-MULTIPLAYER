@echo off
title Project Zomboid freeze capture - press Ctrl+Break HERE when the game freezes
set "GAME=E:\SteamLibrary\steamapps\common\ProjectZomboid"
set "OUT=%USERPROFILE%\Desktop\pz_console.txt"

if not exist "%GAME%\ProjectZomboid64.exe" (
    echo Could not find the game in %GAME%
    echo Edit this file and change the GAME line to your Project Zomboid folder.
    pause
    exit /b
)
cd /d "%GAME%"

echo.
echo  Project Zomboid is starting. Keep Steam running.
echo.
echo  1. Play as normal and click Sleep.
echo  2. When the game stops responding, click THIS window
echo     and press Ctrl+Break (Ctrl+Pause; on laptops try Ctrl+Fn+B or Ctrl+Fn+P).
echo  3. Wait 5 seconds, then close the game in Task Manager.
echo     If asked "Terminate batch job (Y/N)?", press N then Enter.
echo  4. Send pz_console.txt from your Desktop.
echo.

if exist "ProjectZomboid64ShowConsole.bat" (
    call "ProjectZomboid64ShowConsole.bat" > "%OUT%" 2>&1
) else (
    "ProjectZomboid64.exe" > "%OUT%" 2>&1
)

echo.
echo  Finished. The capture is on your Desktop: pz_console.txt
pause
