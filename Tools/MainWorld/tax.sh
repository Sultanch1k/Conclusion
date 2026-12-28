#!/bin/bash
# builds the check copy and photographs everything of block 39, on a desktop of its own
cd /d/CONCLUSION; cp Tools/MainWorld/TaxTemp.cs SliceCheck/Assets/TourTemp/; [ -n "$BUILT" ] || bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | grep -E "error CS|^exit|BuildFailed"; grep -q "error CS" Checks/tourbuild.log && exit 1
rm -rf Checks/SaveRun-tours
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/MainWorld/quiet.ps1 -exe 'D:\CONCLUSION\Checks\PlayerCheck\Conclusion.exe' -line "-saves D:/CONCLUSION/Checks/SaveRun-tours -name Ostap -tax-tour -ask -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile D:/CONCLUSION/Checks/tax-run.log" -seconds ${LIMIT:-560} < /dev/null
grep -E "TOUR|[a-z]Exception:|^  at (Conclusion|TaxTemp)" Checks/tax-run.log | cut -c1-600 | head -70
