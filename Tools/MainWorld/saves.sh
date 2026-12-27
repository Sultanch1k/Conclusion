#!/bin/bash
# builds the check copy, plays, quits and starts again with its own save folder
cd /d/CONCLUSION; cp Tools/MainWorld/SaveTemp.cs SliceCheck/Assets/TourTemp/; bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | grep -E "error CS|exit|build S"
D=D:/CONCLUSION/Checks/SaveRun; rm -rf "$D"
for i in 1 2; do timeout 100 Checks/PlayerCheck/Conclusion.exe -saveshots -saves $D -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile D:/CONCLUSION/Checks/save$i.log; grep -E "TOUR|Exception" Checks/save$i.log; done
ls -la $D
