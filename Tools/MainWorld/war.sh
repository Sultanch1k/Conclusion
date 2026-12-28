#!/bin/bash
# builds the check copy and photographs everything of block 35
cd /d/CONCLUSION; cp Tools/MainWorld/WarTemp.cs SliceCheck/Assets/TourTemp/; [ -n "$BUILT" ] || bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | grep -E "error CS|^exit|BuildFailed"; grep -q "error CS" Checks/tourbuild.log && exit 1
rm -rf Checks/SaveRun-tours
timeout 560 Checks/PlayerCheck/Conclusion.exe -saves D:/CONCLUSION/Checks/SaveRun-tours -name Остап -war-tour -ask "$@" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile D:/CONCLUSION/Checks/war-run.log
grep -E "TOUR|[a-z]Exception:|^  at (Conclusion|WarTemp)" Checks/war-run.log | cut -c1-600 | head -70
