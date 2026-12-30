@echo off
chcp 65001 >nul
rem A dedicated server from this folder. The world is kept in the folder World beside the game.
set S=%~dp0World
if not exist "%S%" mkdir "%S%"
if exist "%S%\stop" del "%S%\stop"
start "" "%~dp0Conclusion.exe" -batchmode -nographics -server -seats 50 -name Хутір -saves "%S%" -logFile "%S%\server.log"
echo.
echo Сервер «Хутір» запускається, порт 7777 (UDP). Самі заходьте в гру за адресою 127.0.0.1
echo Щоб зберегти світ і зупинити сервер, натисніть будь-яку клавішу тут.
pause >nul
echo.>"%S%\stop"
echo Зберігаю...
for /l %%i in (1,1,20) do if exist "%S%\stop" ping -n 2 127.0.0.1 >nul
if exist "%S%\stop" (echo Сервер не відповів. Журнал: %S%\server.log) else echo Світ збережено, сервер зупинено.
ping -n 4 127.0.0.1 >nul
