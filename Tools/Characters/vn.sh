#!/bin/bash
# usage: vn.sh [preview args]   e.g. vn.sh shop ; vn.sh icons ; vn.sh all  (full build, the parts side by side)
cd /d/CONCLUSION
go() { "/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P Tools/Characters/venues.py -- "$@" < /dev/null 2>&1 | grep -E "PART|Error|error|File|line" | head -60; }
if [ "$1" != all ]; then go "$@"; exit; fi
T=D:/CONCLUSION/Checks/venue-parts; rm -rf $T; mkdir -p $T; i=0; files=()
for g in "Shop1 Shop2 Hive" "Shop3" "Tavern1 Tavern2" "Tavern3" "School1 School2" "School3" "Brew Ware1 Ware2 Ware3 Ware4 Ware5 Ware6"; do i=$((i+1)); files+=("$T/$i.blend"); go part "$T/$i.blend" $g & done
wait; go join "${files[@]}"
