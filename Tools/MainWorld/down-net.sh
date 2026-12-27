#!/bin/bash
# builds the check copy and runs a host and a guest who lift each other (127.0.0.1 only)
cd /d/CONCLUSION; cp Tools/MainWorld/DownNetTemp.cs SliceCheck/Assets/TourTemp/; bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | grep -E "error CS|^exit|^ART"; grep -q "error CS" Checks/tourbuild.log && exit 1
rm -rf Checks/SaveRun-net
G=Checks/PlayerCheck/Conclusion.exe; W="-screen-fullscreen 0 -screen-width 1280 -screen-height 720"
timeout 150 $G -saves D:/CONCLUSION/Checks/SaveRun-net/host -dnhost -player h0 -name Кость $W -logFile D:/CONCLUSION/Checks/dn-host.log >/dev/null 2>&1 &
timeout 150 $G -saves D:/CONCLUSION/Checks/SaveRun-net/g1 -dnguest -player g1 -name Марічка $W -logFile D:/CONCLUSION/Checks/dn-guest.log >/dev/null 2>&1 &
wait
for f in host guest; do echo "== $f"; grep -E "^(TOUR|Dropped|[A-Za-z]+Exception)" Checks/dn-$f.log | cut -c1-200; done
