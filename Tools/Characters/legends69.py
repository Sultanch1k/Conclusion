"""Block 69: the mace of Muromets with its anvil, the yard of the horse that fears its shadow, the stone of the alchemist.
blender -b --factory-startup -P legends69.py -- view|export   (writes out/Legends69.fbx, legends69.json). Front looks to -Y, which is Unity +Z. The mace stands along Z, its origin is the grip."""
import sys,os; VIEW='view' in sys.argv
sys.argv=['x','--','none']; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from villager import *
import parts as P, json, math
src=open('raw68.py',encoding='utf8').read(); i=src.index('class Kit:'); exec(src[i:src.index('def post(k')])
COLORS=dict(MaceIron='3A3F48',MaceEdge='5C6470',Copper='B5652F',WoodDark='5A3D28',Wood='8A5F3A',WoodLight='B98A58',Leather='6B3A22',Stone='8E8A82',StoneDark='6F6B64',AnvilIron='4A4E56',AnvilTop='8C929B',Bronze='A67C3A',SunGold='DDAA44',SunRed='7A1830',Rope='C8AC7C',StoneRed='C4122E',Glass='9FC2B8',Velvet='4A1F3A')
for m,c in COLORS.items(): material(m,hexc(c),RAMP)
for x in [x for x in bpy.data.objects]: bpy.data.objects.remove(x)
circ=lambda c,r,z,n,a0=0:[V(c[0]+r*math.cos(a0+2*math.pi*i/n),c[1]+r*math.sin(a0+2*math.pi*i/n),z) for i in range(n)]
def rings(k,c,prof,m,n=10,a0=0,caps=True):
    R=[circ(c,r,z,n,a0) for r,z in prof]
    for i,(u,v) in enumerate(zip(R,R[1:])):
        for j in range(n): k.face([u[j],u[(j+1)%n],v[(j+1)%n],v[j]],m if isinstance(m,str) else m[i%len(m)])
    if caps: k.face(R[0][::-1],m if isinstance(m,str) else m[0]); k.face(R[-1],m if isinstance(m,str) else m[-1])
def mace():
    k=Kit(); o=(0,0)
    k.pipe([(0,0,-.36),(0,0,-.30),(0,0,.10),(0,0,.62)],[.026,.030,.027,.033],'WoodDark',8)
    rings(k,o,[(.012,-.430),(.040,-.412),(.046,-.385),(.034,-.355),(.031,-.340)],'Copper',8)
    for z in np.arange(-.30,.10,.034): k.pipe([(0,0,z),(0,0,z+.014),(0,0,z+.028)],[.032,.0365,.032],'Leather',8)
    for z in(.13,.30,.47): rings(k,o,[(.031,z-.016),(.041,z-.010),(.041,z+.010),(.031,z+.016)],'Copper',10)
    # Eight heavy faces, turned between the two hoops.
    rings(k,o,[(.045,.560),(.092,.600),(.112,.625)],'Copper',8,math.pi/8)
    n=8; a=[math.pi/8+i*math.pi/4 for i in range(n)]; lo=[V(.108*math.cos(x),.108*math.sin(x),.625) for x in a]; hi=[V(.108*math.cos(x),.108*math.sin(x),.905) for x in a]; mid=[V(.196*math.cos(x+math.pi/8),.196*math.sin(x+math.pi/8),.765) for x in a]
    for i in range(n):
        j=(i+1)%n; k.face([lo[i],lo[j],mid[i]],'MaceIron'); k.face([hi[j],hi[i],mid[i]],'MaceEdge'); k.face([lo[j],hi[j],mid[i]],'MaceIron'); k.face([hi[i],lo[i],mid[i]],'MaceEdge')
    for c in mid: d=V(c[0],c[1],0)/np.linalg.norm(c[:2]); k.pipe([c-d*.014,c+d*.016,c+d*.032],[.024,.021,.004],'Copper',6)
    rings(k,o,[(.112,.905),(.118,.918),(.100,.945),(.060,.965)],'Copper',8,math.pi/8); rings(k,o,[(.062,.960),(.056,.990),(.022,1.030),(.004,1.075)],'MaceEdge',6)
    return k.done('Mace')
def anvil():
    k=Kit(); g=np.random.RandomState(4); rings(k,(0,0),[(.50,0),(.47,.06),(.435,.20),(.43,.40),(.425,.42)],['WoodDark','Wood','Wood','WoodLight'],14)
    for z in(.10,.33): rings(k,(0,0),[(.452-.03*(z>.2),z-.022),(.468-.03*(z>.2),z-.018),(.464-.03*(z>.2),z+.018),(.446-.03*(z>.2),z+.022)],'Copper',14)
    # feet, waist, face and horn
    def block(z0,z1,a,b,m): q0=[(-a[0],-a[1],z0),(a[0],-a[1],z0),(a[0],a[1],z0),(-a[0],a[1],z0)]; q1=[(-b[0],-b[1],z1),(b[0],-b[1],z1),(b[0],b[1],z1),(-b[0],b[1],z1)]; k.face(q0[::-1],m); k.face(q1,m); [k.face([q0[i],q0[(i+1)%4],q1[(i+1)%4],q1[i]],m) for i in range(4)]
    block(.42,.50,(.27,.155),(.25,.135),'AnvilIron'); block(.50,.62,(.20,.11),(.135,.085),'AnvilIron'); block(.62,.72,(.135,.085),(.27,.125),'AnvilIron'); block(.72,.80,(.30,.130),(.30,.130),'AnvilIron'); block(.80,.815,(.295,.125),(.290,.120),'AnvilTop')
    k.pipe([(.29,0,.755),(.42,0,.765),(.52,0,.785),(.60,0,.805)],[.075,.058,.035,.008],'AnvilIron',8); k.box((-.34,0,.77),(.06,.09,.028),'AnvilIron')
    for s in(-1,1): k.pipe([(s*.235,-.10,.49),(s*.235,-.10,.53)],[.022,.016],'Copper',6)
    # paving round it, a little worn
    for ring,(r0,r1,n) in enumerate(((.62,1.02,14),(1.06,1.46,20),(1.50,1.86,26))):
        for i in range(n):
            a0=2*math.pi*(i+.04+.5*(ring%2))/n; a1=2*math.pi*(i+.96+.5*(ring%2))/n; z=.030+g.uniform(0,.018)-.006*ring; u=g.uniform(0,.03); pts=[(r0,a0),(r1-u,a0),(r1-u,a1),(r0,a1)]; q=[V(r*math.cos(a),r*math.sin(a),z) for r,a in pts]; b=[V(p[0],p[1],-.10) for p in q]
            m='Stone' if g.rand()<.7 else 'StoneDark'; k.face(q,m); [k.face([b[t],b[(t+1)%4],q[(t+1)%4],q[t]],m) for t in range(4)]
    # the fork on which the mace rests, behind the anvil
    for s in(-1,1): k.pipe([(s*.30,1.02,0),(s*.16,1.02,.95),(s*.20,1.02,1.16)],[.050,.042,.030],'WoodDark',7)
    k.pipe([(-.27,1.02,.34),(.27,1.02,.34)],.034,'Wood',7); k.box((0,1.02,.90),(.20,.05,.035),'Wood'); k.box((0,.93,.40),(.15,.13,.03),'WoodLight')
    for s in(-1,1): k.pipe([(s*.155,1.02,.93),(s*.155,1.02,.99)],[.052,.050],'Copper',8)
    return k.done('MaceAnvil')
def yard():
    k=Kit(); R=7.0; g=np.random.RandomState(7)
    # a sun of bronze in the paving: sixteen rays, the shadow of the pin runs over them
    for ring,(r0,r1,n) in enumerate(((.95,1.55,16),(1.60,2.15,24),(2.20,2.70,32))):
        for i in range(n):
            a0=2*math.pi*(i+.03)/n; a1=2*math.pi*(i+.97)/n; z=.022+g.uniform(0,.010); q=[V(r*math.cos(a),r*math.sin(a),z) for r,a in((r0,a0),(r1,a0),(r1,a1),(r0,a1))]; b=[V(p[0],p[1],-.15) for p in q]; m='Stone' if g.rand()<.75 else 'StoneDark'; k.face(q,m); [k.face([b[t],b[(t+1)%4],q[(t+1)%4],q[t]],m) for t in range(4)]
    k.face([V(.94*math.cos(a),.94*math.sin(a),.026) for a in np.linspace(0,2*math.pi,32,False)],'StoneDark')
    for i in range(16):
        a=i*math.pi/8; l=2.45 if i%2==0 else 1.9; w=.085; d=V(math.cos(a),math.sin(a),0); s=V(-d[1],d[0],0); z=V(0,0,.040); k.face([d*.48-s*w+z,d*l+z,d*.48+s*w+z],'SunGold')
    k.face([V(.44*math.cos(a),.44*math.sin(a),.044) for a in np.linspace(0,2*math.pi,24,False)],'SunGold')
    # posts with a rope, open to the south
    N=14; P0=[(R*math.cos(-math.pi/2+.20+i*(2*math.pi-.40)/(N-1)),R*math.sin(-math.pi/2+.20+i*(2*math.pi-.40)/(N-1))) for i in range(N)]
    for i,(x,y) in enumerate(P0):
        e=i in(0,N-1); h=1.9 if e else 1.05; rings(k,(x,y),[(.085,-.2),(.080,.0),(.066,.1),(.062,h-.08),(.080,h-.06),(.076,h),(.02,h+.07)],['WoodDark','WoodDark','Wood','WoodDark','Bronze','Bronze'],8)
        if e: k.pipe([(x,y,h+.05),(x,y,h+.10)],.03,'Bronze',6); k.pipe([(x,y-.03,h+.30),(x,y+.03,h+.30)],.11,'SunGold',16); [k.pipe([(x+.12*math.cos(a),y,h+.30+.12*math.sin(a)),(x+.24*math.cos(a),y,h+.30+.24*math.sin(a))],[.026,.004],'SunGold',4) for a in np.arange(16)*math.pi/8]
        if i+1<N:
            u=P0[i+1]
            for z0,sag in((.90,.16),(.52,.14)): k.pipe([(x+(u[0]-x)*t,y+(u[1]-y)*t,z0-sag*4*t*(1-t)) for t in np.linspace(0,1,8)],.021,'Rope',6)
    return k.done('SunYard')
def stone():
    k=Kit(); k.box((0,0,.74),(.62,.36,.03),'Wood'); [k.box((sx*.52,sy*.28,.36),(.04,.04,.36),'WoodDark') for sx in(-1,1) for sy in(-1,1)]; k.box((0,0,.20),(.50,.26,.02),'WoodDark')
    k.box((0,0,.775),(.66,.40,.008),'Velvet'); [k.box((0,s*.402,.58),(.66,.008,.20),'Velvet') for s in(-1,1)]; [k.box((0,s*.412,.40),(.66,.006,.022),'SunGold') for s in(-1,1)]
    c=(0,0); rings(k,c,[(.17,.783),(.175,.80),(.12,.82),(.06,.835),(.03,.87),(.05,.885)],'Bronze',12); z=1.13
    for ax,r in(('y',.235),('z',.222)): k.ring((0,0,z),r,.012,'Bronze',ax,24)
    k.pipe([(0,0,z-.235),(0,0,z-.17)],.012,'Bronze',6); k.pipe([(0,0,z+.17),(0,0,z+.235),(0,0,z+.28)],[.012,.018,.006],'Bronze',6)
    g=np.random.RandomState(3); prof=[(.045,z-.165),(.115,z-.06),(.125,z+.045),(.050,z+.160)]; R=[[p+V(*(g.uniform(-.012,.012,3))) for p in circ(c,r,h,6,.5*i)] for i,(r,h) in enumerate(prof)]
    for u,v in zip(R,R[1:]):
        for j in range(6): k.face([u[j],u[(j+1)%6],v[j]],'StoneRed'); k.face([u[(j+1)%6],v[(j+1)%6],v[j]],'StoneRed')
    k.face(R[0][::-1],'StoneRed'); k.face(R[-1],'StoneRed')
    rings(k,(.44,.08),[(.075,.783),(.085,.82),(.060,.88),(.022,.92),(.022,1.00),(.030,1.01)],'Glass',10); rings(k,(-.44,-.05),[(.05,.783),(.055,.87),(.05,.90)],'Leather',10); k.box((-.40,.16,.80),(.14,.10,.016),'WoodLight',rz=.3)
    return k.done('StoneTable')
obs={b.name:b for b in(mace(),anvil(),yard(),stone())}
print('PART TRIS',{n:sum(len(p.vertices)-2 for p in b.data.polygons) for n,b in obs.items()})
if VIEW:
    for n,cam in dict(Mace=((.9,-2.1,.75),(0,0,.32),50),MaceAnvil=((1.7,-3.2,2.0),(0,.3,.5),50),SunYard=((6,-15,9),(0,0,.3),45),StoneTable=((1.0,-2.6,1.7),(0,0,.78),50)).items():
        for k,b in obs.items(): b.hide_render=k!=n
        stage([obs[n]],{'a':cam},'v-Leg-'+n+'-')
    sys.exit()
bpy.ops.export_scene.fbx(filepath=TEX+'Legends69.fbx',object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP',bake_space_transform=True)
json.dump(dict(colors=COLORS),open(TEX+'legends69.json','w'),indent=1); print('PART done')
