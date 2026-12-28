#!/bin/bash
# builds the check copy and photographs the camp
cd /d/CONCLUSION; cp Tools/MainWorld/CampTemp.cs SliceCheck/Assets/TourTemp/; [ -n "$BUILT" ] || bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | grep -E "error CS|^exit|BuildFailed"; grep -q "error CS" Checks/tourbuild.log && exit 1
rm -rf Checks/SaveRun-tours
timeout 260 Checks/PlayerCheck/Conclusion.exe -saves D:/CONCLUSION/Checks/SaveRun-tours -camp -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile D:/CONCLUSION/Checks/camp-run.log
grep -E "TOUR|[a-z]Exception:|^  at (Conclusion|CampTemp)" Checks/camp-run.log | cut -c1-700 | head -50
