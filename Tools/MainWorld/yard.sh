#!/bin/bash
# builds the check copy and photographs the homestead
cd /d/CONCLUSION; cp Tools/MainWorld/YardTemp.cs SliceCheck/Assets/TourTemp/; bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | grep -E "error|exit|Exception"
rm -rf Checks/SaveRun-tours
timeout 100 Checks/PlayerCheck/Conclusion.exe -saves D:/CONCLUSION/Checks/SaveRun-tours -yard -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile D:/CONCLUSION/Checks/yard.log
grep -E "TOUR|Exception|Error" Checks/yard.log | sort | uniq -c | head
