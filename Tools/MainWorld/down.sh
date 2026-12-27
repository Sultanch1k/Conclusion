#!/bin/bash
# builds the check copy and photographs wounds, help and defeat
cd /d/CONCLUSION; cp Tools/MainWorld/DownTemp.cs SliceCheck/Assets/TourTemp/; bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | grep -E "error|exit|Exception"; grep -q "error CS" Checks/tourbuild.log && exit 1
rm -rf Checks/SaveRun-tours
timeout 280 Checks/PlayerCheck/Conclusion.exe -saves D:/CONCLUSION/Checks/SaveRun-tours -down -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile D:/CONCLUSION/Checks/down-run.log
grep -E "TOUR|Exception" Checks/down-run.log | head -40
