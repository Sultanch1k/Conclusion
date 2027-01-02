"""Real roofs for the inns (block 63): thatch, old thatch, shakes, shingle and clay tiles over the flat ones of block 48.
blender -b --factory-startup -P inn_roofs.py   (writes out/InnRoofs.fbx, innroofs.json).   Nought is the nought of the inn, Z is up."""
import os
_H=os.path.dirname(os.path.abspath(__file__))
_V=open(os.path.join(_H,'village.py'),encoding='utf8').read(); _T=open(os.path.join(_H,'folk.py'),encoding='utf8').read()
exec(_T.split('\nsc=bpy.context.scene; RES=')[0])
exec(_V[_V.index('def roof('):_V.index('def walls(')])
PR.clear(); LOD.clear()
for m,c in dict(Roof63Thatch='D2A550',Roof63Old='8F8055',Roof63Shake='7D6A55',Roof63Shingle='8C4A35',Roof63Tile='B5583A',Roof63Ridge='5A4230').items():
    COLORS[m]=c
    if m not in bpy.data.materials: material(m,hexc(c),RAMP)
EX,EY,Z0,Z1,RX=7.14,4.70,2.98,7.42,4.02
shift=lambda f:(lambda p:f(p-np.array([.06,.09,0])))
hips=un(*[cone((s*RX,0,Z1-.02),(s*(EX-.12),t*(EY-.12),Z0+.24),.105,.13) for s in(-1,1) for t in(-1,1)],cone((-RX,0,Z1+.02),(RX,0,Z1+.02),.12),k=.03)
def one(n,kind,m):
    s=[(shift(roof(EX,EY,Z0,Z1,RX,'thatch' if kind=='thatch' else 'shake' if kind=='shake' else 'tile',.17)),m,(-7.6,-5.1,2.2),(7.6,5.2,7.8),.085 if kind=='thatch' else .070,7000 if kind=='thatch' else 9000)]
    if kind=='thatch': s.append((shift(un(cone((-RX-.1,0,Z1-.03),(RX+.1,0,Z1-.03),.20),*[cone((x,-.55,Z1-.42),(x,.55,Z1-.42),.0001) for x in(0,)],k=0)),m,(-5,-.5,7.0),(5,.6,7.8),.05,500))
    else: s.append((shift(hips),'Roof63Ridge' if kind=='shake' else m,(-7.6,-5.1,2.6),(7.6,5.2,7.8),.055,1500))
    prop(n,*s,lod=.16)
one('InnRoof_Host','thatch','Roof63Thatch'); one('InnRoof_Free','thatch','Roof63Old'); one('InnRoof_Tsar','shake','Roof63Shake'); one('InnRoof_Crown','tile','Roof63Shingle'); one('InnRoof_Khan','tile','Roof63Tile')
exec('sc=bpy.context.scene; RES='+_T.split('\nsc=bpy.context.scene; RES=')[1].replace('Folk.fbx','InnRoofs.fbx').replace('folk.json','innroofs.json'))
