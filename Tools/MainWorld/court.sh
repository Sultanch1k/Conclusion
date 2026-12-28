#!/bin/bash
# builds the check copy and photographs blocks 40 (court) or 41 (wide), on a desktop of its own: court.sh [court|wide]
W=${1:-court}; cd /d/CONCLUSION; mkdir -p SliceCheck/Assets/TourTemp; cp Tools/MainWorld/CourtTemp.cs SliceCheck/Assets/TourTemp/; [ -n "$BUILT" ] || bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | grep -E "error CS|^exit|BuildFailed"; grep -q "error CS" Checks/tourbuild.log && exit 1
rm -rf Checks/SaveRun-tours
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/MainWorld/quiet.ps1 -exe 'D:\CONCLUSION\Checks\PlayerCheck\Conclusion.exe' -line "-saves D:/CONCLUSION/Checks/SaveRun-tours -name Ostap -$W-tour -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile D:/CONCLUSION/Checks/$W-run.log" -seconds ${LIMIT:-560} < /dev/null
grep -E "TOUR|[a-z]Exception:|^  at (Conclusion|CourtTemp)" Checks/$W-run.log | cut -c1-600 | head -70
