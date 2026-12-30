#!/bin/bash
# 47U, one step of the load: trial.sh <build in Checks/47U> <players> <spread|market|gate> <seconds> [more words for the players]
# A dedicated server and players of the real protocol on this computer (127.0.0.1), at most 50 in one process. Stops only what it has started.
cd /d/CONCLUSION; B=$1; N=$2; P=$3; T=$4; shift 4; G=Checks/47U/$B/Conclusion.exe; K=$B-$N-$P${TAG:+-$TAG}; O=Checks/47U/runs/$K; rm -rf "$O"; mkdir -p $O/save
[ -n "$SAVE" ] && cp "$SAVE" $O/save/world.json
$G -batchmode -nographics -server -trial -gauge -seats ${SEATS:-$N} $SERVER -name Trial -port 7799 -saves D:/CONCLUSION/$O/save -logFile D:/CONCLUSION/$O/server.log >/dev/null 2>&1 & S=$!
for i in $(seq 60); do grep -q "SERVER ready" $O/server.log 2>/dev/null && break; sleep 1; done
C=(); for((a=0;a<N;a+=50)); do n=$((N-a<50?N-a:50)); $G -batchmode -nographics -crowd $n -first $a -play $P -port 7799 -saves D:/CONCLUSION/$O/p$a -logFile D:/CONCLUSION/$O/crowd$a.log "$@" >/dev/null 2>&1 & C+=($!); done
sleep $T
kill "${C[@]}" 2>/dev/null; sleep 2; touch $O/save/stop; for i in $(seq 30); do [ -e $O/save/stop ] || break; sleep .5; done; wait $S; echo "== $K server exit $?"
grep -hE "GAUGE|PARTS" $O/server.log | tail -${TAIL:-4} | cut -c1-430
for f in $O/crowd*.log; do grep "CROWD t" $f | tail -2 | cut -c1-330; done
grep -hE "Exception|SERVER stops" $O/server.log | sort | uniq -c | cut -c1-200 | head -5; grep -h "Exception\|come back" $O/crowd*.log | sort | uniq -c | head -4 | cut -c1-200
