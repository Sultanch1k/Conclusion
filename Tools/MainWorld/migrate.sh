#!/bin/bash
# usage: migrate.sh <block>   Copies what differs from SliceCheck to the working project, with a backup, one import and hash checks.
# Never touches Settings, Editor, TourTemp, SOURCES.txt, ProjectSettings, Packages. Refuses when Unity has the project open.
cd /d/CONCLUSION; B=Checks/Backup/before-claude-$1-$(date +%Y%m%d); L=Checks/Block$1-Import.log
[ -e conclusion/Temp/UnityLockfile ] && { echo "LOCKED: the owner has the project open"; exit 1; }
# The co-op code needs a package that this script does not carry over.
if [ -d SliceCheck/Assets/Scripts/World/Net ] && ! grep -q com.unity.netcode.gameobjects conclusion/Packages/manifest.json; then echo "STOP: the copy has co-op code, the working project has no Netcode package"; exit 1; fi
[ -e "$B" ] && { echo "backup $B exists"; exit 1; }
h() { find conclusion/ProjectSettings conclusion/Packages -type f -exec sha1sum {} + | sort; }
h > Checks/hash-before.txt; mkdir -p $B; cp -p Docs/CHANGELOG.md Docs/MainWorld.md Docs/ART_DIRECTION.md Docs/historyai.txt $B/
cd SliceCheck/Assets; find . -type f ! -path './Settings/*' ! -path './Editor/*' ! -path './TourTemp/*' ! -path './NetcodeConfig*' ! -path './DefaultNetworkPrefabs*' ! -name 'InitTestScene*' ! -name 'SOURCES.txt*' ! -name 'Editor.meta' ! -name 'TourTemp.meta' | while read -r f; do
  t=/d/CONCLUSION/conclusion/Assets/$f; cmp -s "$f" "$t" && continue
  if [ -e "$t" ]; then mkdir -p "/d/CONCLUSION/$B/$(dirname "$f")"; cp -p "$t" "/d/CONCLUSION/$B/$f"; echo "changed $f"; else echo "new $f"; fi
  mkdir -p "$(dirname "$t")"; cp "$f" "$t"
done; cd /d/CONCLUSION
"/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Unity.exe" -batchmode -quit -projectPath D:/CONCLUSION/conclusion -logFile D:/CONCLUSION/$L >/dev/null 2>&1; echo "exit $? errors $(grep -c 'error CS' $L)"
h | diff - Checks/hash-before.txt >/dev/null && echo "settings and packages unchanged" || echo "SETTINGS CHANGED"
diff -rq conclusion/Assets SliceCheck/Assets | grep -v "Settings/\|TourTemp\|Editor\|SOURCES.txt.meta"
