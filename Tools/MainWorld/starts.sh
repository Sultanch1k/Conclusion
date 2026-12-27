#!/bin/bash
# launches the check build N times; the probe quits once the HUD is up
cd /d/CONCLUSION; bad=0; ok=0; L=Checks/start.log
for i in $(seq 1 ${1:-20}); do
 rm -f $L
rm -rf Checks/SaveRun-tours
 timeout 20 Checks/PlayerCheck/Conclusion.exe -saves D:/CONCLUSION/Checks/SaveRun-tours -probe -screen-fullscreen 0 -screen-width 640 -screen-height 360 -logFile D:/CONCLUSION/$L >/dev/null 2>&1
 if grep -q "PROBE ok" $L && ! grep -q "Exception" $L; then ok=$((ok+1)); else bad=$((bad+1)); cp $L Checks/start-bad-$2-$i.log; fi
done
echo "$2: ok $ok bad $bad"
