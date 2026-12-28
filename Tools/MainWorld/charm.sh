#!/bin/bash
# builds the check copy and photographs the new looks of the women
cd /d/CONCLUSION; cp Tools/MainWorld/CharmTemp.cs SliceCheck/Assets/TourTemp/; [ -n "$BUILT" ] || bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | grep -E "error CS|^exit|BuildFailed"; grep -q "error CS" Checks/tourbuild.log && exit 1
rm -rf Checks/SaveRun-tours
timeout 560 Checks/PlayerCheck/Conclusion.exe -saves D:/CONCLUSION/Checks/SaveRun-tours -name Остап -charm-tour -ask "$@" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile D:/CONCLUSION/Checks/charm-run.log
grep -E "TOUR|[a-z]Exception:|^  at (Conclusion|CharmTemp)" Checks/charm-run.log | cut -c1-600 | head -70
