#!/bin/bash
# builds the check copy, runs a dedicated server without a picture and players who join it, stops it, starts it again (127.0.0.1)
cd /d/CONCLUSION; N=${1:-4}
if [ "$2" != "-again" ]; then
cp Tools/MainWorld/ServerTemp.cs SliceCheck/Assets/TourTemp/; bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | grep -E "error CS|^exit|^ART"; grep -q "error CS" Checks/tourbuild.log && exit 1
fi
[ $N -gt 4 ] && SMALL=1
S=Checks/SaveRun-server; rm -rf $S; mkdir -p $S; rm -f Checks/Shots/s-*.png
G=Checks/PlayerCheck/Conclusion.exe; W="-screen-fullscreen 0 -screen-width 1280 -screen-height 720"; [ -n "$SMALL" ] && W="-screen-fullscreen 0 -screen-width 960 -screen-height 540"
serve() { timeout 900 $G -batchmode -nographics -server -name Хутір -saves D:/CONCLUSION/$S/server -logFile D:/CONCLUSION/Checks/srv-$1.log >/dev/null 2>&1 & SRV=$!; for i in $(seq 40); do grep -q "SERVER ready" Checks/srv-$1.log 2>/dev/null && break; sleep .5; done; }
players() { P=(); for i in $(seq $N); do timeout 560 $G -saves D:/CONCLUSION/$S/p$i -srvguest $i -all $N -join 127.0.0.1 -player s$i -name Гравець$i $W $1 -logFile D:/CONCLUSION/Checks/srv-$2-p$i.log >/dev/null 2>&1 & P+=($!); done; wait "${P[@]}"; }
stop() { touch $S/server/stop; for i in $(seq 30); do [ -e $S/server/stop ] || break; sleep .5; done; wait $SRV; echo "server exit $?"; }
rm -f Checks/srv-*.log
serve first
powershell -Command "Start-Sleep 2; Get-Process Conclusion | % { 'empty server: ' + [int](\$_.WorkingSet64/1MB) + ' MB, cpu s ' + [math]::Round(\$_.CPU,1) }; Start-Sleep 5; Get-Process Conclusion | % { 'after 5 s: cpu s ' + [math]::Round(\$_.CPU,1) }"
players "" first
powershell -Command "Get-Process Conclusion | % { 'server after the players: ' + [int](\$_.WorkingSet64/1MB) + ' MB, cpu s ' + [math]::Round(\$_.CPU,1) }"
stop; ls -la $S/server
serve second; players "-back 1" second; stop
for f in Checks/srv-*.log; do echo "== $f"; grep -E "^(TOUR|SERVER|Dropped|[0-9]{2}:[0-9]{2}:[0-9]{2}  |[A-Za-z.]*Exception)|error|Error" $f | grep -v -i "Crash\|shader\|d3d" | cut -c1-330 | head -45; done
