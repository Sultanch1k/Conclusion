#!/bin/bash
# builds the check copy and runs a host and a guest who hunt and fight (127.0.0.1 only)
cd /d/CONCLUSION; cp Tools/MainWorld/FightNetTemp.cs SliceCheck/Assets/TourTemp/; bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | grep -E "error CS|^exit|^ART"; grep -q "error CS" Checks/tourbuild.log && exit 1
rm -rf Checks/SaveRun-net
G=Checks/PlayerCheck/Conclusion.exe; W="-screen-fullscreen 0 -screen-width 1280 -screen-height 720"
timeout 260 $G -saves D:/CONCLUSION/Checks/SaveRun-net/host -fnhost -player h0 -name Кость $W -logFile D:/CONCLUSION/Checks/fn-host.log >/dev/null 2>&1 &
timeout 260 $G -saves D:/CONCLUSION/Checks/SaveRun-net/g1 -fnguest -player g1 -name Марічка $W -logFile D:/CONCLUSION/Checks/fn-guest.log >/dev/null 2>&1 &
wait
for f in host guest; do echo "== $f"; grep -E "^(TOUR|Dropped|[A-Za-z]+Exception)" Checks/fn-$f.log | cut -c1-200; done
