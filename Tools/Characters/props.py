"""Market stall and forest-steppe trees. blender -b --factory-startup -P props.py"""
import sys,os; sys.argv=[a for a in sys.argv if a!='--']+['--','none']
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from villager import *
import parts as P
rng=np.random.default_rng(1648); PR=P.PARTS; PR.clear()
def prop(n,*subs): P.part(n,['Hips'],*subs,slot='Prop')
R=lambda ax,a:np.array(Matrix.Rotation(math.radians(a),3,ax))
# ---- stall: 3.3 x 1.9 m, counter toward -Y
wood=[]
for x in(-1.55,1.55):
    wood+=[tube([(x,-.80,0),(x*.995,-.80,1.3),(x,-.81,2.16)],[.060,.054,.050]),tube([(x,.80,0),(x,.80,1.3),(x*.99,.80,2.50)],[.060,.055,.050]),cone((x,-.92,2.10),(x,.95,2.50),.036)]
    wood+=[cone((x,-.80,1.72),(x*.76,-.80,2.13),.030),cone((x,-.8,.42),(x,.8,.42),.034)]
wood+=[cone((-1.72,-.82,2.17),(1.72,-.82,2.17),.042),cone((-1.72,.82,2.50),(1.72,.82,2.50),.042)]
planks=[box((-1.32+.44*i,-.84+.004*(i%2),.47+.006*(i%3)),(.212,.028,.40),.012,R('X',1-(i%3))) for i in range(7)]
top=[box((0,-.80+.185*i,.93+.004*(i%2)),(1.72-.02*(i%2),.088,.026),.011) for i in range(4)]
back=[box((-.9+1.8*i,.62,.62),(.62,.20,.022),.01) for i in range(2)]
def cloth(p):
    u=(p[:,1]+1.06)/2.12; sag=.050*np.sin(np.clip(u,0,1)*np.pi)+.045*np.sin(np.clip((p[:,0]+1.72)/3.44,0,1)*np.pi)
    z=2.215+.44*u-sag; d=np.abs(p[:,2]-z)*.95-.013
    return np.maximum(d,np.maximum(np.abs(p[:,0])-1.84,np.abs(p[:,1])-1.06))
def val(p): # hanging valance with a soft scalloped edge
    d=np.abs(p[:,1]+1.055+.010*np.sin(p[:,0]*17))-.013; low=2.02+.055*np.abs(np.sin(p[:,0]*np.pi/.46)); return np.maximum(d,np.maximum(np.abs(p[:,0])-1.84,np.maximum(low-p[:,2],p[:,2]-2.215+.045*np.sin(np.clip((p[:,0]+1.72)/3.44,0,1)*np.pi))))
def basket(c,r,hh):
    c=V(*c); f=loft([(c[2],c[0],c[1],r*.78,r*.78),(c[2]+hh*.5,c[0],c[1],r*.98,r*.98),(c[2]+hh,c[0],c[1],r*1.06,r*1.06)])
    g=bump(f,lambda p:.0055*np.sin((p[:,2]-c[2])*150))
    return lambda p:np.maximum(g(p),-np.maximum(f(p)+.022,c[2]+.03-p[:,2]))
bk=[basket((-1.22,-.66,.955),.20,.16),basket((-.72,-.62,.955),.17,.14),basket((1.05,-1.25,.0),.25,.30)]
def pot(c,s): x,y,z=c; f=loft([(z,x,y,.06*s,.06*s),(z+.09*s,x,y,.115*s,.115*s),(z+.17*s,x,y,.105*s,.105*s),(z+.225*s,x,y,.062*s,.062*s),(z+.262*s,x,y,.082*s,.082*s)]); return cut(f,cone((x,y,z+.2*s),(x,y,z+.34*s),.050*s,.066*s),k=.006)
pots=un(pot((.95,-.60,.955),1.0),pot((1.26,-.70,.955),.82),pot((1.36,-.42,.955),1.15),pot((-1.15,.62,.64),1.25),pot((-.72,.60,.64),1.0),k=0)
app=un(*[ell((c[0]+a*np.cos(t),c[1]+a*np.sin(t),c[2]+q),(.047,.047,.044)) for c,n in(((-1.22,-.66,1.075),12),) for i in range(n) for a,t,q in[((0,0,.045) if i==0 else (.095,i*2.4,.02) if i<6 else(.145,i*2.4,-.012))]],k=0)
loaf=un(*[bump(ell((-.72+.105*np.cos(t),-.62+.09*np.sin(t),1.085),(.092,.066,.050)),lambda p:-.006*(np.abs(np.sin(p[:,0]*62))<.22)) for t in(0,2.1,4.2)],k=0)
rolls=[tube([(.10,-.70+.125*i,1.012),(.62,-.70+.125*i,1.012)],[.058,.058]) for i in range(2)]+[tube([(.12,-.64,1.112),(.60,-.64,1.112)],[.055,.055])]
sackf=lambda x,y,s:bump(un(ell((x,y,.25*s),(.25*s,.21*s,.27*s)),ell((x,y,.47*s),(.13*s,.11*s,.10*s)),ell((x,y,.60*s),(.12*s,.10*s,.045*s)),k=.10*s),wrinkle:=lambda p:.008*np.sin(np.arctan2(p[:,0]-x,p[:,1]-y)*9)*np.clip((p[:,2]-.25*s)/(.3*s),0,1))
sacks=un(both(sackf(-1.32,-1.30,1.05),lambda p:-p[:,2],k=.01),both(sackf(-.86,-1.34,.82),lambda p:-p[:,2],k=.01),k=0)
B=lambda a,b:(tuple(a),tuple(b))
prop('MarketStall',(un(*wood,k=.006),'Wood',(-1.82,-1.0,-.07),(1.82,1.0,2.70),.022,1900,None,None),(un(*planks,k=0),'Wood',(-1.6,-.93,.03),(1.6,-.76,.92),.016,900,None,None),
 (un(*top,*back,k=0),'Wood',(-1.78,-.95,.55),(1.78,.86,1.0),.014,1000,None,None),(cloth,'Linen',(-1.9,-1.1,2.05),(1.9,1.1,2.72),.018,1500,None,None),(val,'Accent',(-1.9,-1.10,1.98),(1.9,-1.0,2.25),.012,900,None,None),
 (un(*bk,k=0),'Basket',(-1.5,-1.55,-.02),(1.4,-.40,1.14),.0125,2000,None,None),(pots,'Clay',(-1.35,-.88,.60),(1.55,.82,1.30),.012,1500,None,None),(app,'Apple',(-1.45,-.90,1.0),(-1.0,-.43,1.18),.011,800,None,None),
 (loaf,'Bread',(-.95,-.82,1.02),(-.5,-.42,1.15),.010,500,None,None),(rolls[0],'ClothA',(0,-.80,.93),(.72,-.60,1.1),.012,160,None,None),(rolls[1],'ClothB',(0,-.66,.93),(.72,-.48,1.1),.012,160,None,None),(rolls[2],'Trim',(0,-.72,1.03),(.72,-.55,1.2),.012,160,None,None),
 (sacks,'Sack',(-1.65,-1.6,-.02),(-.58,-1.02,.74),.016,900,None,None))
# ---- trees
def leafy(c,n,spread,r0,flat=.78,seed=0):
    g=np.random.default_rng(seed); o=[]
    for i in range(n):
        a=i*2.399; q=np.sqrt((i+.5)/n); z=(1-q*q)*spread[2]*(1 if i%3 else -.55); rr=r0*(1.08-.35*q)*g.uniform(.88,1.12); o.append(ell((c[0]+spread[0]*q*np.cos(a),c[1]+spread[1]*q*np.sin(a),c[2]+z),(rr,rr,rr*flat)))
    f=un(*o,k=.22); ph=g.uniform(0,6,6)
    return bump(f,lambda p:.085*np.sin(p[:,0]*6.1+ph[0]+1.3*np.sin(p[:,2]*3+ph[4]))*np.sin(p[:,1]*5.7+ph[1])*np.sin(p[:,2]*6.7+ph[2])+.045*np.sin(p[:,0]*13+ph[3])*np.sin(p[:,1]*12+ph[4])*np.sin(p[:,2]*13+ph[5]))
def tree(name,trunk,crowns,bark,leaf,H):
    prop(name,(trunk,bark,(-1.6,-1.6,-.05),(1.6,1.6,H*.72),.055,520,None,None),(crowns,leaf,(-2.6,-2.6,.9),(2.6,2.6,H+.9),.095,1500,None,None))
t1=un(tube([(0,0,-.05),(.04,.02,.35),(-.03,.03,1.4),(.05,0,2.6)],[.34,.215,.175,.12]),*[cone((.20*np.cos(a),.20*np.sin(a),.0),(0,0,.42),.10,.12) for a in(0,1.4,2.7,4.1,5.2)],tube([(-.02,.03,1.5),(.62,.22,2.35),(.95,.3,2.9)],[.11,.08,.05]),tube([(0,.02,1.75),(-.6,-.2,2.5),(-.85,-.3,3.0)],[.10,.07,.045]),k=.10)
tree('Tree_Linden',t1,leafy((0,0,3.35),13,(1.18,1.12,.95),.86,.82,3),'Bark','Leaf',5.0)
t2=un(tube([(0,0,-.05),(-.05,.02,.3),(.10,.05,1.3),(-.02,0,2.3)],[.40,.27,.22,.13]),tube([(.08,.05,1.25),(.75,-.3,1.95),(1.15,-.35,2.5)],[.15,.10,.06]),tube([(.06,.04,1.3),(-.7,.35,2.05),(-1.1,.45,2.5)],[.14,.10,.06]),k=.12)
tree('Tree_Oak',t2,un(leafy((0,0,2.95),12,(1.45,1.35,.70),.80,.72,8),ell((.2,0,3.6),(.9,.9,.6)),k=.3),'Bark','LeafDark',4.4)
t3=tube([(0,0,-.05),(.03,0,.4),(-.05,.03,2.0),(.05,0,3.6),(.02,0,4.7)],[.17,.120,.100,.070,.035])
tree('Tree_Birch',t3,un(*[ell((.55*np.cos(i*2.4)*(1-i/11),.55*np.sin(i*2.4)*(1-i/11),2.35+.29*i),(.60-.026*i,.60-.026*i,.52)) for i in range(10)],k=.18),'BirchBark','LeafLight',5.4)
_c=PR['Tree_Birch']['subs'][1]; PR['Tree_Birch']['subs']=(PR['Tree_Birch']['subs'][0],(bump(_c[0],lambda p:.10*np.sin(p[:,0]*9)*np.sin(p[:,1]*8.5+1)*np.sin(p[:,2]*7)),)+_c[1:])
COL=dict(Wood='8A5F3A',Linen='E8DABA',Accent='A8392C',Basket='C0935A',Clay='B0643F',Apple='B9382E',Bread='C98B4B',ClothA='2F6470',ClothB='7E3340',Trim='D2A24E',Sack='CDB58A',Bark='6A4A36',BirchBark='D9D4C6',Leaf='7FA045',LeafDark='5F8440',LeafLight='9DB552')
for m,c in COL.items(): material(m,hexc(c),RAMP)
rig_=rig(); obs=[]
for n in list(PR):
    for l in((1.,.22) if n.startswith('Tree') else (1.,.3)): 
        b=build(n,l); b.vertex_groups.clear(); obs.append(b)
bpy.data.objects.remove(rig_)
bpy.ops.export_scene.fbx(filepath=TEX+'Props.fbx',object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='OFF',bake_anim=False,path_mode='STRIP',bake_space_transform=True)
import json; json.dump(COL,open(TEX+'props.json','w'),indent=1)
for b in obs:
    b.hide_render=b.name.endswith('LOD1'); 
for n,x in(('Tree_Linden',5),('Tree_Oak',10),('Tree_Birch',14.2)): bpy.data.objects[n].location.x=x
stage(obs,{'':((-2.6,-7.2,2.7),(0,0,1.15),50)},'q-stall'); 
for l in [x for x in bpy.data.objects if x.type in('LIGHT','CAMERA')]: bpy.data.objects.remove(l)
stage(obs,{'':((9.5,-19,3.2),(9.5,0,2.6),42)},'q-trees')
