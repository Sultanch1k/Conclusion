#!/bin/bash
# usage: run.sh Class.Method logname   (executes in the SliceCheck copy, or in PROJECT=conclusion)
U="/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Unity.exe"; cd /d/CONCLUSION
timeout 590 "$U" -batchmode -projectPath D:/CONCLUSION/${PROJECT:-SliceCheck} -executeMethod $1 -quit -logFile D:/CONCLUSION/Checks/$2.log; echo "exit $?"
grep -E "error CS|Exception|^ART|MCP_CHECK|ERROR|  at |rror while|Avatar|avatar" Checks/$2.log | sort -u | cut -c1-600 | head -40
