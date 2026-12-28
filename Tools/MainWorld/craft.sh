#!/bin/bash
# builds the check copy and photographs everything of block 33
cd /d/CONCLUSION; cp Tools/MainWorld/CraftTemp.cs SliceCheck/Assets/TourTemp/; [ -n "$BUILT" ] || bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | grep -E "error CS|^exit|BuildFailed"; grep -q "error CS" Checks/tourbuild.log && exit 1
rm -rf Checks/SaveRun-tours
timeout 330 Checks/PlayerCheck/Conclusion.exe -saves D:/CONCLUSION/Checks/SaveRun-tours -name Остап -craft-tour "$@" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile D:/CONCLUSION/Checks/craft-run.log
grep -E "TOUR|[a-z]Exception:|^  at (Conclusion|CraftTemp)" Checks/craft-run.log | cut -c1-600 | head -70
