#!/bin/bash
# builds the check copy and photographs everything of block 34
cd /d/CONCLUSION; cp Tools/MainWorld/VenueTemp.cs SliceCheck/Assets/TourTemp/; [ -n "$BUILT" ] || bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | grep -E "error CS|^exit|BuildFailed"; grep -q "error CS" Checks/tourbuild.log && exit 1
rm -rf Checks/SaveRun-tours
timeout 560 Checks/PlayerCheck/Conclusion.exe -saves D:/CONCLUSION/Checks/SaveRun-tours -name Остап -venue-tour -ask "$@" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile D:/CONCLUSION/Checks/venue-run.log
grep -E "TOUR|[a-z]Exception:|^  at (Conclusion|VenueTemp)" Checks/venue-run.log | cut -c1-600 | head -70
