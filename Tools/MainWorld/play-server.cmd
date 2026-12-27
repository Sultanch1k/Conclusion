@echo off
chcp 65001 >nul
rem A dedicated server on this computer and two games that go straight to it. "play-server.cmd alone" starts only the server.
set G=D:\CONCLUSION\Checks\PlayerCheck\Conclusion.exe
set S=D:\CONCLUSION\Checks\SaveRun-myserver
set W=-screen-fullscreen 0 -screen-width 1280 -screen-height 720
if not exist "%S%\world" mkdir "%S%\world"
if exist "%S%\world\stop" del "%S%\world\stop"
start "" "%G%" -batchmode -nographics -server -name Хутір -saves "%S%\world" -logFile "%S%\server.log"
if "%1"=="alone" goto wait
start "" "%G%" -saves "%S%\first" -player first -name Перший -join 127.0.0.1 %W% -logFile "%S%\first.log"
start "" "%G%" -saves "%S%\second" -player second -name Другий -join 127.0.0.1 %W% -logFile "%S%\second.log"
:wait
echo.
echo Сервер «Хутір» працює без вікна. Друзі у вашій мережі заходять за адресою цього комп'ютера, порт 7777 (UDP).
echo Щоб зберегти світ і зупинити сервер, натисніть будь-яку клавішу тут.
pause >nul
echo.>"%S%\world\stop"
echo Зберігаю...
for /l %%i in (1,1,20) do if exist "%S%\world\stop" ping -n 2 127.0.0.1 >nul
if exist "%S%\world\stop" (echo Сервер не відповів. Журнал: %S%\server.log) else echo Світ збережено, сервер зупинено.
ping -n 4 127.0.0.1 >nul
