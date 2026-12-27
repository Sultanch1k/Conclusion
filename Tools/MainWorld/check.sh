#!/bin/bash
# usage: check.sh EditMode|PlayMode name [filter]   (runs in SliceCheck, or in PROJECT=conclusion)
U="/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Unity.exe"
cd /d/CONCLUSION
timeout ${LIMIT:-580} "$U" -batchmode -projectPath D:/CONCLUSION/${PROJECT:-SliceCheck} -runTests -testPlatform $1 ${3:+-testFilter "$3"} -testResults D:/CONCLUSION/Checks/$2.xml -logFile D:/CONCLUSION/Checks/$2.log
echo "exit $?"; grep -E 'error CS' Checks/$2.log | sort -u | head
python - "$2" <<'P'
import sys,xml.etree.ElementTree as E
sys.stdout.reconfigure(encoding='utf-8')
r=E.parse(f'D:/CONCLUSION/Checks/{sys.argv[1]}.xml').getroot()
print({k:r.get(k) for k in('total','passed','failed','duration')})
for t in r.iter('test-case'):
    if t.get('result')!='Passed': print('FAIL',t.get('name'),(t.findtext('.//message') or '')[:700],(t.findtext('.//stack-trace') or '')[:300])
P
