#!/bin/bash
# a dedicated server and two players: one from each country, land, trade with the toll, a councillor, a market day and an oath (127.0.0.1)
cd /d/CONCLUSION; cp Tools/MainWorld/SideNetTemp.cs SliceCheck/Assets/TourTemp/; [ -n "$BUILT" ] || bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | grep -E "error CS|^exit"; grep -q "error CS" Checks/tourbuild.log && exit 1
S=Checks/SaveRun-sidenet; rm -rf $S; mkdir -p $S; rm -f Checks/Shots/sn-*.png Checks/snet-*.log
G=Checks/PlayerCheck/Conclusion.exe; W="-screen-fullscreen 0 -screen-width 1280 -screen-height 720"
timeout 900 $G -batchmode -nographics -server -sidecheck 1 -name Хутір -saves D:/CONCLUSION/$S/server -logFile D:/CONCLUSION/Checks/snet-server.log >/dev/null 2>&1 & SRV=$!
for i in $(seq 40); do grep -q "SERVER ready" Checks/snet-server.log 2>/dev/null && break; sleep .5; done
P=(); for i in 1 2; do timeout 800 $G -saves D:/CONCLUSION/$S/p$i -sideguest $i -side $([ $i = 1 ] && echo crown || echo host) -join 127.0.0.1 -player h$i -name Гравець$i $W -logFile D:/CONCLUSION/Checks/snet-p$i.log >/dev/null 2>&1 & P+=($!); done; wait "${P[@]}"
touch $S/server/stop; for i in $(seq 30); do [ -e $S/server/stop ] || break; sleep .5; done; wait $SRV; echo "server exit $?"
for f in Checks/snet-*.log; do echo "== $f"; grep -E "^(TOUR|SERVER|[A-Za-z.]*Exception)|error|Error" $f | grep -v -i "Crash\|shader\|d3d" | cut -c1-300 | head -60; done
