B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; cd /d/CONCLUSION/Tools/Characters; "$B" -b --factory-startup -P horse.py -- "$@" 2>&1 | grep -E 'PART|TRIS|Error|rror:|line [0-9]'
