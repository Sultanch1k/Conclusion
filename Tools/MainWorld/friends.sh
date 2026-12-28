#!/bin/bash
# Builds the clean game for the owner and friends from the check copy, or from PROJECT=conclusion: Builds/<block>/Conclusion and a zip beside it. usage: friends.sh 25
# Older builds stay, somebody may be playing them.
cd /d/CONCLUSION; B=Builds/$1/Conclusion; [ -n "$1" ] || exit 1; [ -e $B ] && { echo "$B exists"; exit 1; }; S=${PROJECT:-SliceCheck}; H=Checks/Backup/TourTemp-hold; mkdir -p $H; P=$S/ProjectSettings/ProjectSettings.asset

cp $P Checks/Backup/ProjectSettings-copy-friends.asset; mkdir -p $S/Assets/Editor; mv $S/Assets/TourTemp $S/Assets/TourTemp.meta $H/ 2>/dev/null
sed "s#Builds/Conclusion/#Builds/$1/Conclusion/#" Tools/MainWorld/BuildFriends.cs > $S/Assets/Editor/BuildFriends.cs
bash Tools/MainWorld/run.sh BuildFriends.Build friends | grep "^exit\|^ART\|error CS"
[ $S = SliceCheck ] && mv $H/TourTemp $H/TourTemp.meta $S/Assets/ 2>/dev/null; rm -f $S/Assets/Editor/BuildFriends.cs*; cp Checks/Backup/ProjectSettings-copy-friends.asset $P
rm -rf Checks/Backup/friends-symbols; mv $B/*_BackUpThisFolder* Checks/Backup/friends-symbols 2>/dev/null
cp Tools/MainWorld/friends-server.cmd $B/server.cmd; cp "${HOWTO:-Docs/HowToPlay.txt}" "$B/Як грати.txt"
Z=Builds/Conclusion-friends-$1.zip; [ -e $Z ] && { echo "$Z exists"; exit 1; }
powershell -Command "Compress-Archive -Path 'D:\CONCLUSION\\$B' -DestinationPath 'D:\CONCLUSION\\$Z'"; ls -la $Z
