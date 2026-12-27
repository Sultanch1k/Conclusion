#!/bin/bash
# builds the check copy and photographs the own house
cd /d/CONCLUSION; cp Tools/MainWorld/HouseTemp.cs SliceCheck/Assets/TourTemp/; bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | grep -E "error|exit|Exception"; grep -q "error CS" Checks/tourbuild.log && exit 1
rm -rf Checks/SaveRun-tours
timeout 200 Checks/PlayerCheck/Conclusion.exe -saves D:/CONCLUSION/Checks/SaveRun-tours -house -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile D:/CONCLUSION/Checks/house-run.log
grep -E "TOUR|Exception|^  at Conclusion" Checks/house-run.log | head -50
