#!/bin/bash
# builds the check copy and photographs the first day: boards by hand, the map, the navigator
cd /d/CONCLUSION; cp Tools/MainWorld/StartTemp.cs SliceCheck/Assets/TourTemp/; [ -n "$BUILT" ] || bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | grep -E "error CS|^exit|BuildFailed"; grep -q "error CS" Checks/tourbuild.log && exit 1
rm -rf Checks/SaveRun-tours
timeout 420 Checks/PlayerCheck/Conclusion.exe -saves D:/CONCLUSION/Checks/SaveRun-tours -name Остап -ask -start-tour "$@" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile D:/CONCLUSION/Checks/start-run.log
grep -E "TOUR|[a-z]Exception:|^  at (Conclusion|StartTemp)" Checks/start-run.log | cut -c1-600 | head -90
