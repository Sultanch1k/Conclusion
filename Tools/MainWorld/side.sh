#!/bin/bash
# builds the check copy and photographs the start window and the town over the river
cd /d/CONCLUSION; cp Tools/MainWorld/SideTemp.cs SliceCheck/Assets/TourTemp/; [ -n "$BUILT" ] || bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | grep -E "error CS|^exit|BuildFailed"; grep -q "error CS" Checks/tourbuild.log && exit 1
rm -rf Checks/SaveRun-tours
timeout 280 Checks/PlayerCheck/Conclusion.exe -saves D:/CONCLUSION/Checks/SaveRun-tours -name Остап -side-tour "$@" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile D:/CONCLUSION/Checks/side-run.log
grep -E "TOUR|[a-z]Exception:|^  at (Conclusion|SideTemp)" Checks/side-run.log | cut -c1-900 | head -60
