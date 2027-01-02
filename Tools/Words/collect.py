# Collects every Ukrainian phrase of the game: words in code, phrases with holes "{0}", names in the configs and the scene.
# python -X utf8 Tools/Words/collect.py <Assets folder> <out.json>
import re,glob,json,sys
root,out=sys.argv[1],sys.argv[2]
skip=('Career50','Throng','Tongue','Gauge')
UA=re.compile('[а-яіїєґА-ЯІЇЄҐ]'); EDGE=' •·:,.()!?\n'
words={};
def add(s,where):
    s=s.replace('\\"','"').replace('\\n','\n')
    for part in re.split(r'  •  |\n',s):
        k=part.strip(' •·:,.()\n')
        if k.count('(')<k.count(')') : k=part.strip(' •·:,.\n')
        if k.count('(')>k.count(')') : k=part.strip(' •·:,.\n')
        if UA.search(re.sub(r'\{\d+\}','',k)): words.setdefault(k,where)
def text(src,i,where,found):
    # i stands after the opening quote of a plain string
    j=i
    while src[j]!='"':
        j+=2 if src[j]=='\\' else 1
    found.append((src[i:j],False)); return j+1
def hole(src,i,where,found):
    depth=0
    while True:
        c=src[i]
        if c in '([{': depth+=1
        elif c in ')]': depth-=1
        elif c=='}':
            if depth==0: return i+1
            depth-=1
        elif c=='"': i=text(src,i+1,where,found); continue
        elif c=='$' and src[i+1]=='"': i=phrase(src,i+2,where,found); continue
        elif c=="'" : i+=3 if src[i+1]!='\\' else 4; continue
        i+=1
def phrase(src,i,where,found):
    b='';n=0
    while src[i]!='"':
        c=src[i]
        if c=='\\': b+=src[i:i+2]; i+=2; continue
        if c=='{' and src[i+1]=='{': b+='{'; i+=2; continue
        if c=='}' and src[i+1]=='}': b+='}'; i+=2; continue
        if c=='{': b+='{%d}'%n; n+=1; i=hole(src,i+1,where,found); continue
        b+=c; i+=1
    found.append((b,True)); return i+1
for p in sorted(glob.glob(root+'/Scripts/**/*.cs',recursive=True)):
    if any(x in p for x in skip): continue
    src=open(p,encoding='utf8').read(); i=0; found=[]
    where=p.replace('\\','/').split('/')[-1]
    src=re.sub(r'\[(Tooltip|Header)\("(?:[^"\\]|\\.)*"\)','[',src)
    while i<len(src):
        two=src[i:i+2]
        if two=='//': i=src.find('\n',i); i=len(src) if i<0 else i; continue
        if two=='/*': i=src.index('*/',i)+2; continue
        if two=='@"': i=src.index('"',i+2)+1; continue
        if two=='$"':
            i=phrase(src,i+2,where,found); continue
        if src[i]=="'" : i+=3 if src[i+1]!='\\' else (4 if src[i+2]!='u' else 8); continue
        if src[i]=='"':
            log=src[max(0,i-60):i]; j=text(src,i+1,where,found)
            if 'Debug.Log' in log.split(';')[-1]: found.pop()
            i=j; continue
        i+=1
    for s,_ in found: add(s,where)
for p in ('Stage48/ServiceK.asset','Stage48/Hunt48.asset','Stage48/CourtFarmK.asset','Stage48/World48K.unity'):
    s=open(root+'/'+p,encoding='utf8').read()
    for m in re.finditer(r'(?:^|\s)(\w+): "((?:[^"\\]|\\.)*)"',s,re.S):
        if m.group(1)=='m_Name' or '\\u04' not in m.group(2): continue
        v=re.sub(r'\\?\n\s*',' ',m.group(2))
        v=re.sub(r'\\x([0-9A-F]{2})',r'\\u00\1',v)
        try: add(json.loads('"'+v.replace("\\'","'")+'"'),p)
        except Exception as e: print('bad',v[:60])
json.dump(words,open(out,'w',encoding='utf8'),ensure_ascii=False,indent=0)
print(len(words),sum(map(len,words)),'with holes',sum('{' in w for w in words))
