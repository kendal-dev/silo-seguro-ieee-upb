@echo off
rem Graba la pantalla sin Game Bar ni NVIDIA (ffmpeg). Doble clic: pregunta el clip y los segundos,
rem cuenta 3-2-1 y graba. Sale en _crudos\ (fuera de Git), recortado a 16:9 y en 1920x1080, listo para el pitch.
rem Uso por consola: grabar-pantalla.bat C1 12
setlocal
cd /d "%~dp0"
set CLIP=%1
set SEG=%2
if "%CLIP%"=="" set /p CLIP=Clip (C1 o C2):
if "%SEG%"=="" set /p SEG=Segundos (12):
if "%SEG%"=="" set SEG=12
if not exist _crudos mkdir _crudos
for /f %%t in ('powershell -NoProfile -Command "Get-Date -Format HHmmss"') do set HORA=%%t
set SALIDA=_crudos\%CLIP%-pantalla-%HORA%.mp4
echo.
echo Pone la ventana que vas a grabar adelante (F11 = pantalla completa).
echo Arranca en 3...
timeout /t 1 /nobreak >nul
echo 2...
timeout /t 1 /nobreak >nul
echo 1...
timeout /t 1 /nobreak >nul
echo GRABANDO %SEG% s  ^(minimiza esta ventana si molesta^)
ffmpeg -hide_banner -loglevel error -y -f gdigrab -framerate 30 -t %SEG% -i desktop -vf "crop=iw:iw*9/16,scale=1920:1080" -c:v libx264 -preset veryfast -crf 20 -pix_fmt yuv420p "%SALIDA%"
echo.
echo Listo: %SALIDA%
echo Avisale a Claude: lo copia con el nombre exacto.
pause
