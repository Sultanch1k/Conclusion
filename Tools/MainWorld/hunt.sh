#!/bin/bash
# builds the check copy and photographs the hunt
cd /d/CONCLUSION; cp Tools/MainWorld/HuntTemp.cs SliceCheck/Assets/TourTemp/; bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | grep -E "error|exit|Exception"
rm -rf Checks/SaveRun-tours
timeout 280 Checks/PlayerCheck/Conclusion.exe -saves D:/CONCLUSION/Checks/SaveRun-tours -hunt -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile D:/CONCLUSION/Checks/hunt.log
grep -E "TOUR|Exception|Error" Checks/hunt.log | sort | uniq -c | head
