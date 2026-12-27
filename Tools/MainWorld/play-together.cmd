@echo off
chcp 65001 >nul
rem Two games on this computer, each with its own player and its own saves. The address of the first one is 127.0.0.1
set G=D:\CONCLUSION\Checks\PlayerCheck\Conclusion.exe
set S=D:\CONCLUSION\Checks\SaveRun-together
set W=-screen-fullscreen 0 -screen-width 1280 -screen-height 720
start "" "%G%" -saves %S%\first -player first -name Перший %W% -logFile %S%-first.log
start "" "%G%" -saves %S%\second -player second -name Другий %W% -logFile %S%-second.log
