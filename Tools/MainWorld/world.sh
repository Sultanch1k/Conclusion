#!/bin/bash
# builds the check copy and walks through the big world with a camera
cd /d/CONCLUSION; cp Tools/MainWorld/WorldTemp.cs SliceCheck/Assets/TourTemp/; [ "$1" = skip ] || bash Tools/MainWorld/run.sh BuildTour.Build worldbuild 2>&1 | tail -6
rm -rf Checks/SaveRun-world Checks/Shots/w18-*
timeout 240 Checks/PlayerCheck/Conclusion.exe -saves D:/CONCLUSION/Checks/SaveRun-world -world -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile D:/CONCLUSION/Checks/world-tour.log
grep -E "TOUR|Exception|Error|rror:|  at " Checks/world-tour.log | sort | uniq -c | head -50
