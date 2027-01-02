"""Block 68: the things of the map that were put together from boxes: the camel, the rack of furs, the barber's chair, the boat of the Host.
blender -b --factory-startup -P raw68.py -- view|export   (writes out/Raw68.fbx, raw68.json). Front looks to -Y, which is Unity +Z."""
import sys,os; VIEW='view' in sys.argv
sys.argv=['x','--','none']; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from villager import *
import parts as P, json, math
PR=P.PARTS; PR.clear()
def prop(n,*subs): P.part(n,['Hips'],*[(f,m,V(*lo),V(*hi),v,t,None,None) for f,m,lo,hi,v,t in subs],slot='Prop')
# The camel lies with its legs under it, as it waits for the load.
body=un(ell((0,-.05,.60),(.41,.84,.42)),ell((0,-.62,.60),(.31,.36,.38)),ell((0,.62,.58),(.34,.36,.37)),cone((0,-.44,1.00),(0,-.47,1.28),.20,.115),cone((0,.40,1.00),(0,.43,1.27),.21,.115),k=.17)
neck=tube([(0,-.78,.62),(0,-1.10,.56),(0,-1.34,.74),(0,-1.44,1.06),(0,-1.44,1.42),(0,-1.47,1.66)],[.25,.185,.145,.118,.100,.095])
head=un(ell((0,-1.55,1.74),(.105,.165,.118)),cone((0,-1.64,1.71),(0,-1.86,1.64),.080,.062),ell((0,-1.875,1.63),(.066,.060,.058)),k=.06)
ears=mir(cone((.07,-1.43,1.82),(.12,-1.40,1.90),.030,.014))
legs=mir(un(cone((.27,-.62,.48),(.27,-.98,.15),.125,.080),cone((.27,-.98,.13),(.27,-.50,.09),.075,.055),ell((.27,-.44,.07),(.075,.11,.06)),ell((.33,.55,.42),(.155,.34,.31)),cone((.38,.34,.30),(.39,.10,.15),.13,.080),cone((.38,.10,.12),(.37,.62,.09),.070,.055),k=.06))
tail=tube([(0,.94,.70),(0,1.03,.50),(.02,1.05,.30)],[.035,.028,.024])
all_=un(body,neck,k=.14); all_=un(all_,head,k=.05); whole=un(all_,ears,legs,tail,k=.045)
wool=lambda a,g,s: bump(a,lambda p:g*(np.sin(p[:,2]*46+np.sin(p[:,1]*17)*2.2+p[:,0]*9)*.5+.5)*s(p))
tuft=un(ell((0,-.47,1.31),(.125,.145,.105)),ell((0,.43,1.30),(.126,.148,.105)),ell((0,-1.47,1.87),(.062,.085,.050)),tube([(0,-1.52,1.52),(0,-1.55,1.25),(0,-1.50,.92),(0,-1.36,.60)],[.035,.062,.070,.040]),ell((.02,1.05,.25),(.042,.045,.10)),k=.01)
B=lambda x,y0,y1,z0,z1:((-x,y0,z0),(x,y1,z1))
slab=lambda y0,y1,z0: both(half((0,1,0),y1),both(half((0,-1,0),-y0),half((0,0,-1),-z0)))
rug=both(grow(body,.030),slab(-.235,.215,.34),.012); rim=both(grow(body,.040),un(slab(-.235,-.190,.34),slab(.170,.215,.34),both(slab(-.235,.215,.34),half((0,0,1),.385)),k=0),.008)
pack=mir(un(ell((.56,-.02,.56),(.165,.31,.235)),cone((.56,-.28,.63),(.56,-.37,.66),.065,.085),k=.05)); band=mir(un(both(grow(ell((.56,-.02,.56),(.165,.31,.235)),.010),slab(-.14,-.10,.0)),both(grow(ell((.56,-.02,.56),(.165,.31,.235)),.010),slab(.08,.12,.0)),k=0))
eye_=mir(ell((.088,-1.62,1.775),(.014,.024,.020))); dark=un(mir(ell((.030,-1.925,1.650),(.010,.012,.016))),both(grow(head,.003),both(half((0,1,0),-1.80),both(half((0,0,1),1.606),half((0,0,-1),-1.594)))),k=0)
halter=un(both(grow(head,.010),slab(-1.79,-1.765,0)),both(grow(all_,.010),slab(-1.475,-1.450,1.55)),tube([(.076,-1.78,1.66),(.118,-1.62,1.68),(.108,-1.47,1.72)],[.009]*3),tube([(-.076,-1.78,1.66),(-.118,-1.62,1.68),(-.108,-1.47,1.72)],[.009]*3),tube([(.05,-1.78,1.60),(.16,-1.66,1.20),(.26,-1.30,.86),(.30,-.72,.82),(.20,-.26,.98)],[.010]*5),k=.004)
prop('Camel',(wool(whole,.008,lambda p:np.clip(1.25-np.abs(p[:,2]-.7),0,1)),'Camel',*B(.66,-2.0,1.16,-.01,1.96),.022,5200),(wool(tuft,.016,lambda p:1),'CamelDark',*B(.2,-1.66,1.14,.1,1.96),.017,1300),(rug,'RugRed',*B(.56,-.27,.25,.30,1.15),.014,900),(rim,'RugGold',*B(.57,-.27,.25,.30,1.16),.011,1100),(pack,'Sack',*B(.76,-.48,.32,.28,.82),.018,900),(band,'RugRed',*B(.76,-.18,.16,.28,.84),.012,500),(eye_,'Dark',*B(.12,-1.66,-1.58,1.74,1.81),.007,120),(dark,'Dark',*B(.10,-1.96,-1.76,1.57,1.69),.007,200),(halter,'RugRed',*B(.34,-1.84,-.22,.78,1.90),.011,900))
# Five furs on a pole, every one of its own beast.
def pelt(x,w,h,top,leg,tl,tw,seed):
    f=un(ell((x,0,top-h*.52),(w,.020,h*.50)),ell((x,0,top-h*.16),(w*.62,.022,h*.17)),*[cone((x+s*w*.55,0,top-h*.24),(x+s*(w+leg*.55),0,top-h*.24-leg*.9),.050,.026) for s in(-1,1) if leg>0],*[cone((x+s*w*.60,0,top-h*.80),(x+s*(w+leg*.45),0,top-h*.84-leg),.055,.028) for s in(-1,1) if leg>0],k=.07)
    t=un(cone((x,0,top-h*.97),(x+.01,0,top-h-tl*.55),tw*.55,tw),cone((x+.01,0,top-h-tl*.55),(x,0,top-h-tl),tw,tw*.25),k=.03)
    def shape(g): return lambda p:np.maximum(g(np.column_stack([p[:,0],(p[:,1]-.030*np.sin(p[:,0]*19+seed+p[:,2]*3))*.9,p[:,2]])),np.abs(p[:,1]-.030*np.sin(p[:,0]*19+seed+p[:,2]*3))-.030)-.004*np.sin(p[:,2]*70+np.sin(p[:,0]*40+seed)*2)
    return shape(un(f,t,k=.03)),shape(t)
def furs():
    out=[]; set_=[(-1.13,.19,.86,.17,.42,.062,'FurBrown',None),(-.56,.21,.95,.20,.40,.066,'FurGrey','FurPale'),(.0,.165,.80,.15,.50,.080,'FurFox','FurPale'),(.55,.115,.66,.10,.34,.048,'FurDark',None),(1.10,.17,.72,.15,.16,.045,'FurPale','FurDark')]
    for i,(x,w,h,leg,tl,tw,m,tip) in enumerate(set_):
        a,t=pelt(x,w,h,1.875,leg,tl,tw,i*1.7); end=1.875-h-tl*.62; lo,hi=(x-.36,-.09,.35),(x+.36,.09,1.94)
        out.append((both(a,half((0,0,-1),-end)) if tip else a,m,lo,hi,.013,700))
        if tip: out.append((both(a,half((0,0,1),end)),tip,lo,hi,.011,160))
    return out
rack=un(*[cone((s*1.48,q*.34,0),(s*1.48,0,1.98),.046,.038) for s in(-1,1) for q in(-1,1)],cone((-1.68,0,1.90),(1.68,0,1.90),.038,.034),*[cone((s*1.48,-.20,.84),(s*1.48,.20,.84),.030,.030) for s in(-1,1)],k=.006)
cord=un(*[tube([(s*1.48+.045*math.cos(a),.055*math.sin(a),1.90+.008*i) for i,a in enumerate(np.linspace(0,6.283,9))],[.012]*9) for s in(-1,1)],k=0)
prop('FurRack',(rack,'WoodDark',(-1.75,-.42,-.01),(1.75,.42,2.05),.018,1200),(cord,'Sack',(-1.6,-.1,1.84),(1.6,.1,2.02),.010,400),*furs())
# The chair of the barber: turned legs, red leather, a headrest and a step for the feet.
leg=lambda x,y,z:un(cone((x,y,0),(x,y,z),.030,.030),ell((x,y,.10),(.046,.046,.035)),ell((x,y,.27),(.044,.044,.05)),k=.012)
frame=un(*[leg(s*.33,-.30,.66) for s in(-1,1)],*[un(leg(s*.33,.30,.42),cone((s*.33,.30,.40),(s*.31,.43,1.36),.030,.026),k=.01) for s in(-1,1)],box((0,0,.42),(.35,.33,.035),.012),*[box((s*.34,-.02,.70),(.042,.36,.022),.018) for s in(-1,1)],cone((-.31,.43,1.33),(.31,.43,1.33),.032,.032),*[ell((s*.31,.435,1.40),(.040,.040,.046)) for s in(-1,1)],box((0,-.62,.10),(.26,.13,.022),.010),*[box((s*.20,-.62,.045),(.022,.11,.05),.008) for s in(-1,1)],k=.006)
seat=un(box((0,-.01,.50),(.30,.31,.055),.045),box((0,.325,.93),(.27,.050,.33),.045,np.array([[1,0,0],[0,.991,-.134],[0,.134,.991]])),box((0,.395,1.42),(.17,.055,.085),.045),k=.012)
nails=un(*[ell((x,-.325,.455),(.010,.008,.010)) for x in np.linspace(-.27,.27,10)],*[ell((s*.238,.272+.134*(z-.93),z),(.010,.012,.010)) for s in(-1,1) for z in np.linspace(.66,1.22,8)],k=0)
cloth=box((.335,-.16,.60),(.052,.13,.145),.012)
prop('Chair',(frame,'WoodDark',(-.46,-.80,-.01),(.46,.52,1.50),.013,2600),(seat,'RugRed',(-.36,-.38,.40),(.36,.50,1.56),.014,1100),(nails,'RugGold',(-.32,-.36,.43),(.32,.42,1.26),.007,500),(cloth,'Linen',(.27,-.32,.44),(.41,.0,.76),.012,200))
COLORS=dict(Camel='BE9460',CamelDark='8A6238',RugRed='8E2230',RugGold='CF9F3C',Sack='C8AC7C',Dark='241A14',FurBrown='6E4A30',FurGrey='958F86',FurPale='DCD3C2',FurFox='B5622A',FurDark='38291F',WoodDark='5A3D28',Linen='EFE7D6',Wood='8A5F3A',Reed='BFA65E',WoodLight='A57B4C',Sail='E2D6BA',Iron='4A4E55',Cloth='8E2230',Gold='D2A03A',Paper='EFE4C8',Shingle='7C6A55',Water='6C97A3',Steel='8A9096')
for m,c in COLORS.items(): material(m,hexc(c),RAMP)
for x in [x for x in bpy.data.objects]: bpy.data.objects.remove(x)
obs={n:build(n) for n in PR}
for b in obs.values(): b.vertex_groups.clear()
# The chaika, strake by strake: a hull without a keel deck, bundles of reed along the sides, a rudder at both ends.
def boat():
    vs,fs,ms=[],[],[]; mats=['Wood','WoodLight','WoodDark','Reed','Sail','Iron']
    def face(pts,m): i=len(vs); vs.extend([tuple(p) for p in pts]); fs.append(list(range(i,i+len(pts)))); ms.append(mats.index(m))
    def pipe(pts,rad,m,n=8):
        pts=[V(*p) for p in pts]; rings=[]
        for i,p in enumerate(pts):
            d=pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]; d/=np.linalg.norm(d); a=np.cross(d,V(0,0,1)) if abs(d[2])<.9 else np.cross(d,V(1,0,0)); a/=np.linalg.norm(a); b=np.cross(d,a); r=rad[i] if hasattr(rad,'__len__') else rad
            i0=len(vs); vs.extend([tuple(p+(a*math.cos(t)+b*math.sin(t))*r) for t in np.linspace(0,2*math.pi,n,False)]); rings.append(i0)
        for r0,r1 in zip(rings,rings[1:]):
            for j in range(n): fs.append([r0+j,r0+(j+1)%n,r1+(j+1)%n,r1+j]); ms.append(mats.index(m))
        fs.append(list(range(rings[0],rings[0]+n))[::-1]); ms.append(mats.index(m)); fs.append(list(range(rings[-1],rings[-1]+n))); ms.append(mats.index(m))
    def slab(c,h,m,turn=0):
        co,si=math.cos(turn),math.sin(turn); q=[V(c[0]+x*h[0]*co-y*h[1]*si,c[1]+x*h[0]*si+y*h[1]*co,c[2]+z*h[2]) for z in(-1,1) for x,y in((-1,-1),(1,-1),(1,1),(-1,1))]
        for f in((0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)): face([q[i] for i in f],m)
    L=4.7; wide=lambda t:1.20*max(0,1-abs(t)**2.6)**.72; rise=lambda t:.95*abs(t)**2.7
    def at(t,g,out=0.):  # g 0 keel .. 1 gunwale
        a=g*math.pi*.47; w=wide(t)*math.sin(a)**.8+out if g>0 else 0; return V(w,t*L,.52+rise(t)+(1.05+.12*abs(t))*(1-math.cos(a))*.98)
    S=28; K=8
    for s in(-1,1):
        for k in range(K):
            g0,g1=k/K,(k+1)/K+.02
            for i in range(S):
                t0,t1=-1+2*i/S,-1+2*(i+1)/S; o=.030; q=[at(t0,g0,.028 if k else 0),at(t1,g0,.028 if k else 0),at(t1,min(g1,1.),0),at(t0,min(g1,1.),0)]; w=[at(t0,g0,-.02),at(t1,g0,-.02),at(t1,min(g1,1.),-.025),at(t0,min(g1,1.),-.025)]
                flip=lambda u:[V(p[0]*s,p[1],p[2]) for p in u]; m='Wood' if k%2 else 'WoodLight'; a,b=flip(q),flip(w); face(a if s<0 else a[::-1],m); face(b[::-1] if s<0 else b,'WoodDark'); lip=[a[0],a[1],b[1],b[0]]; face(lip if s>0 else lip[::-1],m)
        pipe([at(t,1.,.01)*V(s,1,1)+V(0,0,.02) for t in np.linspace(-.985,.985,27)],.055,'WoodDark')
        for h,r in((.80,.125),(.95,.125),(.875,.12)):
            ts=np.linspace(-.80,.80,19); off=.15 if h!=.875 else .30; pipe([at(t,h,off*min(1,(1-abs(t))*5))*V(s,1,1) for t in ts],[r*min(1,.45+(.8-abs(t))*4) for t in ts],'Reed',9)
        for t in np.linspace(-.66,.66,8): c=at(t,.875,.20); pipe([(s*(c[0]-.20),c[1],c[2]-.30),(s*(c[0]+.05),c[1],c[2]-.25),(s*(c[0]+.26),c[1],c[2]),(s*(c[0]+.05),c[1],c[2]+.25),(s*(c[0]-.20),c[1],c[2]+.28)],.018,'WoodDark',5)
        for i,t in enumerate(np.linspace(-.5,.5,6)):
            g=at(t,1.); pipe([(s*(g[0]-.55),g[1]+.05,g[2]+.16),(s*(g[0]+.06),g[1],g[2]+.07),(s*(g[0]+1.35),g[1]-.35,g[2]-.72)],.026,'WoodLight',6); e=V(s*(g[0]+1.35),g[1]-.35,g[2]-.72); d=V(s*1.29,-.35,-.79); d/=np.linalg.norm(d); u=V(0,1,0); q=[e-u*.03,e+d*.20-u*.085,e+d*.62-u*.085,e+d*.66,e+d*.62+u*.085,e+d*.20+u*.085,e+u*.03]; face(q,'WoodLight'); face(q[::-1],'WoodLight')
    for t in np.linspace(-.88,.88,15):
        r=[at(t,g,-.035) for g in np.linspace(.02,.97,7)]; pipe([p*V(-1,1,1) for p in r[::-1]]+r,.030,'WoodDark',5)
    for e in(-1,1): pipe([at(e*t,.0)+V(0,0,-.03) for t in(0,.4,.7,.9,1.)]+[V(0,e*(L+.14),2.15+.30),V(0,e*(L+.10),2.75)],[.07,.07,.07,.07,.075,.065,.05],'WoodDark',7)
    for t in(-.62,-.38,-.14,.14,.38,.62): w=wide(t)*.93; slab((0,t*L,1.18+rise(t)),(w,.13,.030),'WoodLight')
    slab((0,0,.66),(.34,L*.70,.022),'WoodLight')
    pipe([(0,-.25,.62),(0,-.25,5.2)],[.085,.050],'WoodDark',9); pipe([(-1.9,-.32,4.35),(1.9,-.32,4.35)],[.045,.045],'WoodLight',7); ts=np.linspace(-1.75,1.75,15); pipe([(x,-.34+.02*math.sin(i*2.1),4.20-.03*math.cos(x*1.7)) for i,x in enumerate(ts)],[.05+.085*(1 if i%2 else .78)*min(1,(1.95-abs(x))*1.5) for i,x in enumerate(ts)],'Sail',9)
    for x in(-1.3,-.65,0,.65,1.3): pipe([(x+.02*math.cos(a),-.33+.15*math.cos(a),4.25+.18*math.sin(a)) for a in np.linspace(0,6.283,9)],.014,'WoodDark',5)
    for a,b in(((0,-.25,5.0),(1.12,.9,1.62)),((0,-.25,5.0),(-1.12,.9,1.62)),((0,-.25,5.0),(0,-4.5,2.45)),((0,-.25,5.0),(0,4.5,2.45))): pipe([a,b],.012,'Sack' if 0 else 'WoodDark',4)
    for e in(-1,1): pipe([(.30*e,e*(L-.35),2.35),(.42*e,e*(L+.50),.95)],.035,'WoodLight',6); slab((.445*e,e*(L+.62),.62),(.022,.16,.42),'WoodLight',0)
    for y in(-2.6,0,2.6):   # the stocks
        base=.50+rise(y/L); slab((0,y,base-.13),(1.15,.13,.11),'WoodDark'); slab((0,y,(base-.24)/2),(.95,.17,(base-.24)/2),'Wood')
        for s in(-1,1): g=at(y/L,.55); pipe([(s*1.55,y,0),(s*(g[0]+.05),y,g[2])],.055,'WoodDark',6)
    me=bpy.data.meshes.new('Chaika'); me.from_pydata(vs,[],fs); 
    for m in mats: me.materials.append(bpy.data.materials[m])
    me.polygons.foreach_set('material_index',ms); me.update(); ob=bpy.data.objects.new('Chaika',me); bpy.context.scene.collection.objects.link(ob)
    import bmesh; bm=bmesh.new(); bm.from_mesh(me); uv=bm.loops.layers.uv.new('UVMap')
    for f in bm.faces:
        for l in f.loops: l[uv].uv=(.04,.93)
    bm.to_mesh(me); bm.free(); me.shade_flat(); return ob
obs['Chaika']=boat()
# Plain carpentry: boards, pipes and shingles straight into a mesh.
class Kit:
    def __init__(k): k.v,k.f,k.m,k.mats=[],[],[],[]
    def face(k,pts,m):
        if m not in k.mats: k.mats.append(m)
        i=len(k.v); k.v+=[tuple(p) for p in pts]; k.f.append(list(range(i,i+len(pts)))); k.m.append(k.mats.index(m))
    def box(k,c,h,m,rx=0,ry=0,rz=0,cham=.0):
        from mathutils import Euler; R=np.array(Euler((rx,ry,rz)).to_matrix()); c=V(*c)
        q=[c+R@V(x*h[0],y*h[1],z*h[2]) for z in(-1,1) for x,y in((-1,-1),(1,-1),(1,1),(-1,1))]
        for f in((0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)): k.face([q[i] for i in f],m)
    def pipe(k,pts,rad,m,n=8):
        pts=[V(*p) for p in pts]; rings=[]
        for i,p in enumerate(pts):
            d=pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]; d/=np.linalg.norm(d); a=np.cross(d,V(0,0,1)) if abs(d[2])<.9 else np.cross(d,V(1,0,0)); a/=np.linalg.norm(a); b=np.cross(d,a); r=rad[i] if hasattr(rad,'__len__') else rad; rings.append([p+(a*math.cos(t)+b*math.sin(t))*r for t in np.linspace(0,2*math.pi,n,False)])
        for r0,r1 in zip(rings,rings[1:]):
            for j in range(n): k.face([r0[j],r0[(j+1)%n],r1[(j+1)%n],r1[j]],m)
        k.face(rings[0][::-1],m); k.face(rings[-1],m)
    def ring(k,c,r,t,m,ax='y',n=14,a0=0,a1=2*math.pi): k.pipe([V(*c)+(V(math.cos(a),0,math.sin(a)) if ax=='y' else V(math.cos(a),math.sin(a),0))*r for a in np.linspace(a0,a1,n+1)],t,m,6)
    def roof(k,x0,x1,top,low,m,rows=6,seed=1):
        """Shingles from the ridge (y,z) down to the eaves (y,z)."""
        g=np.random.RandomState(seed); top,low=V(0,*top),V(0,*low); d=low-top; l=np.linalg.norm(d); a=math.atan2(d[2],d[1]); step=l/rows
        for r in range(rows):
            x=x0-(r%2)*.07
            while x<x1:
                w=g.uniform(.13,.19); a0,a1=max(x,x0),min(x+w,x1); x+=w
                if a1-a0<.04: continue
                c=top+d*((r+.62)/rows)+V((a0+a1)/2,0,0); up=V(0,-d[2],d[1]); up/=np.linalg.norm(up); up*=np.sign(up[2]); k.box(c+up*(.030+g.uniform(0,.010)),((a1-a0)/2-.006,step*.66+g.uniform(-.015,.02),.011),m if g.rand()<.8 else 'WoodDark',rx=a+(.07 if d[1]>0 else -.07)*1.)
    def done(k,n):
        me=bpy.data.meshes.new(n); me.from_pydata(k.v,[],k.f)
        for m in k.mats: me.materials.append(bpy.data.materials[m])
        me.polygons.foreach_set('material_index',k.m); import bmesh; bm=bmesh.new(); bm.from_mesh(me); uv=bm.loops.layers.uv.new('UVMap')
        for f in bm.faces:
            for l in f.loops: l[uv].uv=(.04,.93)
        bm.to_mesh(me); bm.free(); me.shade_flat(); ob=bpy.data.objects.new(n,me); bpy.context.scene.collection.objects.link(ob); return ob
def post(k,x,y,h,r=.055):
    k.box((x,y,.08),(r*1.7,r*1.7,.08),'WoodDark'); k.pipe([(x,y,.1),(x,y,.55),(x,y,.60),(x,y,.66),(x,y,.72),(x,y,1.35),(x,y,1.40),(x,y,1.46),(x,y,1.52),(x,y,h)],[r,r,r*1.45,r*1.45,r*.85,r*.85,r*1.35,r*1.35,r,r],'WoodDark',8)
# The table of the tax collector: a shingled roof on turned posts, a cloth of the country, a chest, a book, scales and a golden coin for a sign.
def desk():
    k=Kit(); W=1.08; F,Bk=-.44,1.14; R=(.35,2.98); E0,E1=(-.80,2.36),(1.50,2.36)
    for x in(-W,W):
        for y in(F,Bk): post(k,x,y,2.38); k.pipe([(x,y,1.95),(x*.72,y,2.34)],.030,'Wood',6)
        k.box((x,.35,2.40),(.05,.98,.055),'Wood'); k.pipe([(x,.35,2.42),(x,.35,2.90)],.040,'WoodDark',6)
        for s,e in((-1,E0),(1,E1)):   # boards of the gable
            a=V(x+.02*np.sign(x),.35,2.93); b=V(x+.02*np.sign(x),e[0]*.90+.035,e[1]+.05); mid=V(a[0],.35,2.42); o=V(.018*np.sign(x),0,0); q=[a,b,mid]; k.face([p+o for p in q],'WoodLight'); k.face([p+o for p in q[::-1]],'WoodLight')
            c=(V(0,*R)+V(0,*e))/2; d=V(0,*e)-V(0,*R); k.box((x+.11*np.sign(x),c[1],c[2]+.015),(.020,np.linalg.norm(d)/2+.05,.060),'WoodLight',rx=math.atan2(d[2],d[1]))
    for y in(F,Bk): k.box((0,y,2.37),(W+.10,.05,.055),'Wood')
    k.roof(-W-.13,W+.13,R,E0,'Shingle',7,3); k.roof(-W-.13,W+.13,R,E1,'Shingle',7,4); k.pipe([(-W-.16,.35,3.045),(W+.16,.35,3.045)],.050,'WoodDark',7)
    for s in(-1,1): k.box((s*(W+.14),.35,3.10),(.022,.030,.13),'WoodDark',ry=s*.35)
    # the table and the cloth over it
    for i in range(3): k.box((0,-.25+i*.25,.905),(.88,.121,.022),'Wood')
    for x in(-.76,.76):
        for y in(-.28,.28): k.pipe([(x,y,0),(x,y,.25),(x,y,.33),(x,y,.44),(x,y,.89)],[.040,.040,.060,.036,.044],'WoodDark',8)
        k.box((x,0,.20),(.030,.28,.030),'WoodDark')
    n=24; top=.934
    for i in range(n):
        x0,x1=-.80+1.6*i/n,-.80+1.6*(i+1)/n; fold=lambda x:.020*math.sin(x*21); y=lambda x,z:-.400-(fold(x)+.02)*(top-z)/.6; lo=lambda x:.34+.012*math.sin(x*21)
        k.face([(x0,-.385,top),(x1,-.385,top),(x1,.34,top),(x0,.34,top)],'Cloth'); k.face([(x0,y(x0,lo(x0)),lo(x0)),(x1,y(x1,lo(x1)),lo(x1)),(x1,-.400,top-.012),(x0,-.400,top-.012)],'Cloth'); k.face([(x0,-.400,top-.012),(x1,-.400,top-.012),(x1,-.385,top),(x0,-.385,top)],'Cloth'); k.face([(x1,y(x1,lo(x1))+.01,lo(x1)),(x0,y(x0,lo(x0))+.01,lo(x0)),(x0,-.390,top-.012),(x1,-.390,top-.012)],'Cloth')
        for a,b in((.045,.075),(.0,.022)): q=[(x0,y(x0,lo(x0)+a)-.006,lo(x0)+a),(x1,y(x1,lo(x1)+a)-.006,lo(x1)+a),(x1,y(x1,lo(x1)+b)-.006,lo(x1)+b),(x0,y(x0,lo(x0)+b)-.006,lo(x0)+b)]; k.face(q,'Gold')
        xm=(x0+x1)/2; k.box((xm,y(xm,lo(xm))-.002,lo(xm)-.022),(.010,.006,.026),'Gold')
    # the chest with a round lid
    cx,cy,z=.52,.02,top; k.box((cx,cy,z+.10),(.215,.145,.10),'Wood'); N=9
    for i in range(N):
        a0,a1=math.pi*i/N,math.pi*(i+1)/N; P=lambda a,x,r=1.:(x,cy-.145*math.cos(a)*r,z+.20+.095*math.sin(a)*r); k.face([P(a0,cx-.215),P(a0,cx+.215),P(a1,cx+.215),P(a1,cx-.215)],'WoodLight' if i%2 else 'Wood')
        for b in(-.15,0,.15): k.face([P(a0,cx+b-.018,1.05),P(a0,cx+b+.018,1.05),P(a1,cx+b+.018,1.05),P(a1,cx+b-.018,1.05)],'Iron')
    for s in(-1,1): q=[(cx+s*.215,cy-.145*math.cos(a),z+.20+.095*math.sin(a)) for a in np.linspace(0,math.pi,N+1)]; k.face(q if s>0 else q[::-1],'Wood')
    for b in(-.15,0,.15): k.box((cx+b,cy,z+.10),(.018,.150,.101),'Iron')
    k.box((cx,cy-.155,z+.19),(.036,.010,.040),'Gold'); k.box((cx,cy-.166,z+.18),(.006,.003,.014),'Iron')
    # the open book, the quill, the ink and a candle
    k.box((-.10,.04,top+.008),(.25,.175,.008),'Cloth')
    for s in(-1,1):
        for i in range(5): u0,u1=i/5,(i+1)/5; h=lambda u:top+.016+.040*math.sin(math.pi*(.25+u*.75))*(1-u*.35); xa,xb=-.10+s*.235*u0,-.10+s*.235*u1; q=[(xa,-.12,h(u0)),(xb,-.12,h(u1)),(xb,.20,h(u1)),(xa,.20,h(u0))]; k.face(q if s>0 else q[::-1],'Paper'); q=[(xa,-.12,top+.016),(xb,-.12,top+.016),(xb,-.12,h(u1)),(xa,-.12,h(u0))]; k.face(q if s>0 else q[::-1],'Paper')
        for i in range(7): k.box((-.10+s*.13,-.07+i*.038,top+.056-.010),(.075-.02*(i%3==2),.0035,.0100),'Dark',ry=s*.10)
    k.pipe([(-.44,-.10,top),(-.44,-.10,top+.05),(-.44,-.10,top+.07)],[.038,.040,.022],'Dark',9); a,b=V(-.44,-.10,top+.05),V(-.56,-.02,top+.32); k.pipe([a,b],.004,'Paper',4)
    for s in(-1,1): w=V(.55,-.83,0)*.030*s; q=[a+(b-a)*.35,a+(b-a)*.6+w,b+w*.6,b+(b-a)*.08]; k.face(q,'Paper'); k.face(q[::-1],'Paper')
    k.pipe([(-.70,.18,top),(-.70,.18,top+.015),(-.70,.18,top+.02),(-.70,.18,top+.05)],[.060,.062,.022,.026],'Gold',10); k.pipe([(-.70,.18,top+.05),(-.70,.18,top+.19)],.018,'Paper',8); k.pipe([(-.70,.18,top+.19),(-.70,.18,top+.215),(-.70,.18,top+.25)],[.006,.012,.002],'Gold',6)
    for i,(x,y,c) in enumerate(((.20,-.24,6),(.265,-.20,4),(.225,-.155,2),(.30,-.27,1),(-.28,-.26,1),(-.22,-.30,1))):
        for j in range(c): k.pipe([(x+.003*(j%2),y,top+.009*j),(x+.003*(j%2),y,top+.009*j+.008)],.028,'Gold',10)
    sx,sy=-.66,-.18; k.pipe([(sx,sy,top),(sx,sy,top+.02),(sx,sy,top+.03),(sx,sy,top+.36)],[.055,.050,.012,.010],'Gold',9); k.pipe([(sx-.16,sy,top+.345),(sx,sy,top+.36),(sx+.16,sy,top+.335)],.007,'Gold',6)
    for s,h in((-1,.345),(1,.335)):
        x=sx+s*.16
        for a in(0,2.1,4.2): k.pipe([(x,sy,top+h),(x+.05*math.cos(a),sy+.05*math.sin(a),top+h-.17)],.0025,'Iron',3)
        k.pipe([(x,sy,top+h-.195),(x,sy,top+h-.17)],[.030,.058],'Gold',10)
    # the sign: a coin on two chains under the front beam
    c=(0,F-.02,2.06); k.pipe([V(*c)-V(0,.022,0),V(*c)+V(0,.022,0)],.185,'Gold',18); k.ring((c[0],c[1]-.024,c[2]),.155,.011,'Gold'); k.pipe([V(*c)-V(0,.034,0),V(*c)+V(0,.034,0)],.115,'WoodDark',16)
    for s in(-1,1): k.box((0,c[1]-s*.036,c[2]),(.050,.004,.050),'Gold',ry=math.pi/4); [k.box((.082*math.cos(t),c[1]-s*.036,c[2]+.082*math.sin(t)),(.010,.004,.010),'Gold',ry=math.pi/4) for t in np.linspace(math.pi/4,math.pi*1.75,4)]; k.pipe([(s*.10,c[1],c[2]+.15),(s*.14,c[1]+.02,2.33)],.008,'Iron',5)
    # behind the collector: a bench and a sack of coins under the table
    k.pipe([(.35,.30,.0),(.35,.30,.05),(.35,.30,.20),(.35,.30,.32),(.35,.30,.35),(.35,.30,.42)],[.10,.16,.17,.08,.045,.085],'Sack',9); k.pipe([(.35,.30,.335),(.35,.30,.355)],.055,'Cloth',9)
    return k.done('TaxDesk')
# Where a horse is lent: a rail between turned posts, a hollow trough, oats and a horseshoe.
def rail():
    k=Kit(); y=.75
    for x in(-1.22,1.22): post(k,x,y,1.30,.062); k.pipe([(x,y,1.30),(x,y,1.34),(x,y,1.43)],[.085,.090,.015],'Wood',8); k.pipe([(x,y,.80),(x*.78,y,1.10)],.030,'Wood',6)
    k.pipe([(-1.36,y,1.10),(1.36,y,1.10)],[.052,.046],'Wood',8)
    for x in(-.62,.10,.74): k.ring((x,y,1.10),.064,.014,'Sack','y',8) if 0 else k.pipe([(x-.012+.03*i/8,y+.060*math.cos(a),1.10+.060*math.sin(a)) for i,a in enumerate(np.linspace(0,4*math.pi,17))],.011,'Sack',5); k.pipe([(x,y-.06,1.09),(x+.015,y-.075,.95),(x,y-.07,.84)],.010,'Sack',5)
    for s in(-1,1): k.box((0,y+s*.19,.34),(.80,.024,.15),'Wood',rx=s*-.16); k.box((s*.78,y,.34),(.026,.19,.15),'WoodLight'); k.box((s*.55,y,.10),(.05,.25,.10),'WoodDark'); k.box((s*.55,y,.36),(.018,.235,.155),'Iron')
    k.box((0,y,.205),(.78,.17,.018),'WoodDark'); k.face([(-.75,y-.18,.44),(.75,y-.18,.44),(.75,y+.18,.44),(-.75,y+.18,.44)],'Water')
    g=(1.22,y-.075,1.0); k.pipe([(g[0]+.060*math.cos(a),g[1],g[2]+.072*math.sin(a)) for a in np.linspace(-.9,math.pi+.9,13)],.011,'Steel',5)
    k.pipe([(-1.52,y-.05,.0),(-1.52,y-.05,.06),(-1.52,y-.05,.24),(-1.52,y-.05,.40),(-1.50,y-.05,.46)],[.14,.19,.20,.17,.19],'Sack',10); k.pipe([(-1.50,y-.05,.40),(-1.50,y-.05,.44),(-1.50,y-.05,.49)],[.17,.15,.02],'Reed',10)
    return k.done('NagRail')
obs['TaxDesk']=desk(); obs['NagRail']=rail()
print('PART TRIS',{n:sum(len(p.vertices)-2 for p in b.data.polygons) for n,b in obs.items()})
if VIEW:
    for n,cam in dict(Camel=((3.0,-3.2,1.7),(0,-.35,.85),50),FurRack=((1.6,-4.2,1.7),(0,0,1.05),50),Chair=((1.5,-2.2,1.5),(0,0,.75),50),Chaika=((7.5,-9,4.6),(0,0,1.5),45),TaxDesk=((2.6,-5.2,2.3),(0,.1,1.45),50),NagRail=((1.9,-3.4,1.9),(0,.7,.65),50)).items():
        for k,b in obs.items(): b.hide_render=k!=n
        stage([obs[n]],{'a':cam},'v-Raw-'+n+'-')
    sys.exit()
bpy.ops.export_scene.fbx(filepath=TEX+'Raw68.fbx',object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP',bake_space_transform=True)
json.dump(dict(colors=COLORS),open(TEX+'raw68.json','w'),indent=1); print('PART done')
