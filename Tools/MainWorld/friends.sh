#!/bin/bash
# Builds the clean game for the owner and friends from the check copy: Builds/Conclusion and a zip beside it. usage: friends.sh 24
cd /d/CONCLUSION; H=Checks/Backup/TourTemp-hold; mkdir -p $H; P=SliceCheck/ProjectSettings/ProjectSettings.asset

cp $P Checks/Backup/ProjectSettings-copy-friends.asset; mv SliceCheck/Assets/TourTemp SliceCheck/Assets/TourTemp.meta $H/ 2>/dev/null
cp Tools/MainWorld/BuildFriends.cs SliceCheck/Assets/Editor/
bash Tools/MainWorld/run.sh BuildFriends.Build friends | grep "^exit\|^ART\|error CS"
mv $H/TourTemp $H/TourTemp.meta SliceCheck/Assets/ 2>/dev/null; rm -f SliceCheck/Assets/Editor/BuildFriends.cs*; cp Checks/Backup/ProjectSettings-copy-friends.asset $P
rm -rf Checks/Backup/friends-symbols; mv Builds/Conclusion/*_BackUpThisFolder* Checks/Backup/friends-symbols 2>/dev/null
cp Tools/MainWorld/friends-server.cmd Builds/Conclusion/server.cmd; cp Docs/HowToPlay.txt "Builds/Conclusion/Як грати.txt"
Z=Builds/Conclusion-friends-$1.zip; [ -e $Z ] && { echo "$Z exists"; exit 1; }
powershell -Command "Compress-Archive -Path (Get-ChildItem 'D:\CONCLUSION\Builds\Conclusion' -Exclude World) -DestinationPath 'D:\CONCLUSION\\$Z'"; ls -la $Z
