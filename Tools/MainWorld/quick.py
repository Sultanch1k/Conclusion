"""python quick.py [root of Assets]  Compiles every script of the game without starting Unity, in some seconds. The answer files are those Unity left in Library/Bee.
New files are found by themselves. With another root the scripts are taken from there (a staged copy with Scripts, Tests and Editor inside)."""
import os,re,subprocess,sys,glob
P='D:/CONCLUSION/SliceCheck'; root=(sys.argv[1] if len(sys.argv)>1 else P+'/Assets').rstrip('/'); E='C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/'
if root in ('SliceCheck','conclusion'): root=f'D:/CONCLUSION/{root}/Assets'
if not glob.glob(root+'/Scripts/**/*.cs',recursive=True): sys.exit('quick: no scripts under '+root)
dag=os.path.dirname(max(glob.glob(P+'/Library/Bee/artifacts/*.dag/Conclusion.World.Tests.rsp'),key=os.path.getmtime)); out='D:/CONCLUSION/Checks/quick'; os.makedirs(out,exist_ok=True); bad=0
asm={}
for a in glob.glob(P+'/Assets/**/*.asmdef',recursive=True): asm[re.search(r'"name"\s*:\s*"([^"]+)"',open(a,encoding='utf8-sig').read())[1]]=os.path.dirname(a).replace('\\','/')
names=[n for n in asm if n.startswith('Conclusion') and os.path.exists(f'{dag}/{n}.rsp')]
refs={n:[r for r in names if r!=n and re.search(r'[\\/]'+re.escape(r)+r'\.ref\.dll',open(f'{dag}/{n}.rsp',encoding='utf8').read())] for n in names}
order=[]
def visit(n):
    for r in refs[n]:
        if r not in order: visit(r)
    if n not in order: order.append(n)
for n in names: visit(n)
if os.path.exists(f'{dag}/Assembly-CSharp-Editor.rsp') and glob.glob(root+'/Editor/*.cs'): order.append('Assembly-CSharp-Editor'); asm['Assembly-CSharp-Editor']=P+'/Assets/Editor'
for n in order:
    lines=open(f'{dag}/{n}.rsp',encoding='utf8').read().split('\n'); new=[]
    for l in lines:
        if re.match(r'^"?[^-/].*\.cs"?$',l.strip()): continue
        if re.match(r'^[-/](out|refout|analyzer|additionalfile|generatedfilesout)',l.strip()): continue
        m=re.match(r'^[-/]r:"?.*[\\/](Conclusion[\w.]*?)\.ref\.dll"?$',l.strip())
        new.append(f'-r:"{out}/{m[1]}.dll"' if m and os.path.exists(f'{out}/{m[1]}.dll') else l)
    base=asm[n].replace(P+'/Assets',root); other=[d.replace(P+'/Assets',root) for k,d in asm.items() if d!=asm[n] and d.startswith(asm[n]+'/')]
    src=[f.replace('\\','/') for f in glob.glob(base+'/**/*.cs',recursive=True)]; src=[f for f in src if not any(f.startswith(o+'/') for o in other)]
    if not src: continue
    open(f'{out}/{n}.rsp','w',encoding='utf8').write('\n'.join(new+[f'-out:"{out}/{n}.dll"']+[f'"{s}"' for s in src]))
    r=subprocess.run([E+'dotnet.exe',glob.glob(E+'sdk/*/Roslyn/bincore/csc.dll')[0],'/nologo','/noconfig',f'@{out}/{n}.rsp'],cwd=P,capture_output=True,text=True,encoding='utf8',errors='replace')
    err=[l for l in r.stdout.split('\n') if ' error ' in l or l.startswith('error')]
    if err: bad+=len(err); print(n,len(err)); print('\n'.join(e.replace(root,'')[:260] for e in err[:25]))
print('quick: ok, assemblies',len(order)) if not bad else sys.exit(1)
