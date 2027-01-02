"""Moves the new world (Checks/Lead48) into a project, and back.
  python -X utf8 move48.py <new project> <main project> <backup folder>      moves, after a full copy of the main project
  python -X utf8 move48.py --undo <main project> <backup folder>             puts everything back as it was
MainWorld.unity and every other file of the main project stay. Old versions of the new world are left behind."""
import json,os,re,shutil,sys
from pathlib import Path

GUID=re.compile(rb'guid: ([0-9a-f]{32})')
TEXT={'.unity','.asset','.prefab','.mat','.controller','.overrideController','.anim','.playable','.mask','.physicMaterial','.physicsMaterial','.shadergraph','.shadersubgraph','.terrainlayer','.uxml','.uss','.tss','.meta','.lighting','.renderTexture'}

def files(root):
    for d in ('Assets','Packages','ProjectSettings'):
        for p in (root/d).rglob('*'):
            if p.is_file(): yield p.relative_to(root)

def undo(main,store):
    made=json.loads((store/'made.json').read_text(encoding='utf8'))
    for f in made: (main/f).unlink(missing_ok=True)
    for d in sorted({q for f in made for q in (main/f).parents if (main/'Assets') in q.parents},key=lambda q:-len(q.parts)):
        if d.is_dir() and not any(d.iterdir()): d.rmdir()
    n=0
    for f in files(store):
        if not (main/f).exists() or (main/f).read_bytes()!=(store/f).read_bytes(): (main/f).parent.mkdir(parents=True,exist_ok=True); shutil.copy2(store/f,main/f); n+=1
    print('undone: removed',len(made),'restored',n)

def move(new,main,store):
    if store.exists(): sys.exit('the backup folder already exists')
    if (main/'Temp/UnityLockfile').exists(): sys.exit('the main project is open in Unity')
    have=set(files(main)); all_=set(files(new)); stage=Path('Assets/Stage48')
    whose={}
    for f in all_:
        if f.suffix=='.meta' and f.parts[0]=='Assets':
            m=GUID.search((new/f).read_bytes())
            if m: whose[m.group(1)]=f.with_suffix('')
    # Of the folder of the new world only what its last scene, the scripts and the settings lead to.
    want=set(); todo=[f for f in all_ if f.parts[0]=='Assets' and stage not in f.parents]+[stage/'World48K.unity']+[f for f in all_ if stage in f.parents and (f.suffix in ('.cs','.asmdef') or 'Resources' in f.parts or 'Editor' in f.parts)]
    while todo:
        f=todo.pop()
        if f in want or not (new/f).is_file(): continue
        want.add(f); meta=f.with_name(f.name+'.meta')
        if (new/meta).is_file(): want.add(meta)
        if f.suffix in TEXT or meta in all_:
            data=((new/f).read_bytes() if f.suffix in TEXT else b'')+((new/meta).read_bytes() if (new/meta).is_file() else b'')
            todo+=[whose[g] for g in set(GUID.findall(data)) if g in whose and whose[g] not in want]
    for f in list(want):
        for d in f.parents:
            m=d.with_name(d.name+'.meta') if d.name else None
            if m and m in all_: want.add(m)
    left=sorted(f for f in all_ if f.parts[0]=='Assets' and f not in want and f.suffix!='.meta')
    shutil.copytree(main/'Assets',store/'Assets'); shutil.copytree(main/'Packages',store/'Packages'); shutil.copytree(main/'ProjectSettings',store/'ProjectSettings')
    made=[]; changed=0
    for f in sorted(want):
        a=(new/f).read_bytes()
        if f in have and (main/f).read_bytes()==a: continue
        if f in have: changed+=1
        else: made.append(str(f).replace('\\','/'))
        (main/f).parent.mkdir(parents=True,exist_ok=True); shutil.copy2(new/f,main/f)
    (store/'made.json').write_text(json.dumps(made,indent=0),encoding='utf8')
    # The settings of the main project stay, without anybody's account; only the new scene comes first in the build.
    p=main/'ProjectSettings/EditorBuildSettings.asset'; s=p.read_text(encoding='utf8')
    if 'World48K' not in s:
        g=GUID.search((new/stage/'World48K.unity.meta').read_bytes()).group(1).decode()
        s=s.replace('  m_Scenes:\n','  m_Scenes:\n  - enabled: 1\n    path: Assets/Stage48/World48K.unity\n    guid: '+g+'\n',1); p.write_text(s,encoding='utf8',newline='\n')
    p=main/'ProjectSettings/ProjectSettings.asset'; s=p.read_text(encoding='utf8'); p.write_text(s.replace('  runInBackground: 0','  runInBackground: 1'),encoding='utf8',newline='\n')
    print('new files',len(made),'changed',changed,'left behind',len(left),'of',round(sum((new/f).stat().st_size for f in left)/1e6),'MB')
    for f in left: print('  left',f)

a=sys.argv[1:]
if a[0]=='--undo': undo(Path(a[1]),Path(a[2]))
else: move(Path(a[0]),Path(a[1]),Path(a[2]))
