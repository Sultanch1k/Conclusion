# Writes the word list of a language for the game: source<TAB>translation, one phrase a line.
# python -X utf8 Tools/Words/pack.py <english.json> <Assets folder> en
import json,sys
d=json.load(open(sys.argv[1],encoding='utf8'))
with open(f'{sys.argv[2]}/Resources/Words/{sys.argv[3]}.txt','w',encoding='utf8',newline='\n') as f:
    for k,v in d.items(): f.write(k.replace('\n','\\n')+'\t'+v.replace('\n','\\n')+'\n')
print(len(d))
