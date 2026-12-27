#!/bin/bash
# a dedicated server and two players: one builds and furnishes his own house, the other comes to see (127.0.0.1)
cd /d/CONCLUSION; cp Tools/MainWorld/HouseNetTemp.cs SliceCheck/Assets/TourTemp/; bash Tools/MainWorld/run.sh BuildTour.Build tourbuild 2>&1 | grep -E "error CS|^exit"; grep -q "error CS" Checks/tourbuild.log && exit 1
S=Checks/SaveRun-housenet; rm -rf $S; mkdir -p $S; rm -f Checks/Shots/hn-*.png Checks/hnet-*.log
G=Checks/PlayerCheck/Conclusion.exe; W="-screen-fullscreen 0 -screen-width 1280 -screen-height 720"
timeout 500 $G -batchmode -nographics -server -housecheck 1 -name Хутір -saves D:/CONCLUSION/$S/server -logFile D:/CONCLUSION/Checks/hnet-server.log >/dev/null 2>&1 & SRV=$!
for i in $(seq 40); do grep -q "SERVER ready" Checks/hnet-server.log 2>/dev/null && break; sleep .5; done
P=(); for i in 1 2; do timeout 400 $G -saves D:/CONCLUSION/$S/p$i -houseguest $i -join 127.0.0.1 -player h$i -name Гравець$i $W -logFile D:/CONCLUSION/Checks/hnet-p$i.log >/dev/null 2>&1 & P+=($!); done; wait "${P[@]}"
touch $S/server/stop; for i in $(seq 30); do [ -e $S/server/stop ] || break; sleep .5; done; wait $SRV; echo "server exit $?"
for f in Checks/hnet-*.log; do echo "== $f"; grep -E "^(TOUR|SERVER|[A-Za-z.]*Exception)|error|Error" $f | grep -v -i "Crash\|shader\|d3d" | cut -c1-300 | head -60; done
