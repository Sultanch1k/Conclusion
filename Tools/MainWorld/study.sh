#!/bin/bash
# builds the check copy and photographs the lessons, the exam and the reading
cd /d/CONCLUSION; cp Tools/MainWorld/StudyTemp.cs SliceCheck/Assets/TourTemp/; bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | grep -E "error CS|^exit|BuildFailed"; grep -q "error CS" Checks/tourbuild.log && exit 1
rm -rf Checks/SaveRun-tours
timeout 260 Checks/PlayerCheck/Conclusion.exe -saves D:/CONCLUSION/Checks/SaveRun-tours -study -name Марко -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile D:/CONCLUSION/Checks/study-run.log
grep -E "TOUR|[a-z]Exception:|^  at (Conclusion|StudyTemp)" Checks/study-run.log | cut -c1-700 | head -50
