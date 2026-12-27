#!/bin/bash
# builds the check copy and runs one host with three guests on this computer (127.0.0.1 only)
cd /d/CONCLUSION
if [ "$1" != "-again" ]; then
cp Tools/MainWorld/NetTemp.cs SliceCheck/Assets/TourTemp/; bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | grep -E "error CS|^exit|^ART"; grep -q "error CS" Checks/tourbuild.log && exit 1
fi
rm -rf Checks/SaveRun-net; rm -f Checks/Shots/n-*.png
G=Checks/PlayerCheck/Conclusion.exe; W="-screen-fullscreen 0 -screen-width 1280 -screen-height 720"
timeout 200 $G -saves D:/CONCLUSION/Checks/SaveRun-net/host -nethost -player h0 -name Кость $W -logFile D:/CONCLUSION/Checks/net-host.log >/dev/null 2>&1 &
i=0; for n in Марічка Іван Петро; do i=$((i+1)); timeout 200 $G -saves D:/CONCLUSION/Checks/SaveRun-net/g$i -netguest $i -player g$i -name $n $W -logFile D:/CONCLUSION/Checks/net-g$i.log >/dev/null 2>&1 & done
wait 2>/dev/null
for f in host g1 g2 g3; do echo "== $f"; grep -E "^(TOUR|Dropped|[A-Za-z]+Exception)" Checks/net-$f.log | cut -c1-200 | uniq -c | head -30; done
