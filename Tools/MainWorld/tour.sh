#!/bin/bash
# builds the check copy and runs the screenshot tour
cd /d/CONCLUSION; bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | tail -6
rm -rf Checks/SaveRun-tours
timeout 150 Checks/PlayerCheck/Conclusion.exe -saves D:/CONCLUSION/Checks/SaveRun-tours -tour -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile D:/CONCLUSION/Checks/tour.log
grep -E "TOUR|Exception|Error|rror:|  at " Checks/tour.log | sort | uniq -c | head -30
