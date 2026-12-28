"""A guarded post on the road (block 35): a mast with a flag of each side, a barrier of stakes, baskets with earth, a watch tower.
blender -b --factory-startup -P war.py -- [preview names]   (writes out/War.fbx, war.json).   The front looks to -Y.
[ПРОПОЗИЦІЯ] The look is ours, no source describes such a post, see Docs/Research/campaigns-1648.md."""
import os
_C=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'camp.py'),encoding='utf8').read()
_L='# ---------------------------------------------------------------- '
exec(_C.split(_L+'the tent of the hetman')[0])
_B=_C.split(_L+'the banner')[1].split(_L+'the fire')[0].split('\n',1)[1]
exec(_B.split("prop('Banner'")[0])
PR.clear(); LOD.clear()
for m,c in dict(Cream='EFE6CE',Red='A8322E',Earth='6E5840',Banner='F2EFE6').items():
    COLORS[m]=c
    if m not in bpy.data.materials: material(m,hexc(c),RAMP)

# the mast: 6 m, a heap of stones at its foot, a block and a line
heap=un(*[bump(ell((.34*math.cos(a),.34*math.sin(a),.08),(.17+.03*math.sin(a*5),.14,.13)),lambda p:.010*np.sin(p[:,0]*21)*np.sin(p[:,1]*23)) for a in np.arange(8)*.7854],*[ell((.16*math.cos(a),.16*math.sin(a),.20),(.14,.13,.10)) for a in np.arange(5)*1.2566],k=0)
prop('Mast',(un(cone((0,0,-.05),(0,0,6.0),.062,.036),box((0,-.05,5.72),(.05,.09,.035),.01),k=.008),'WoodDark',(-.12,-.2,-.06),(.12,.12,6.05),.020,500),(heap,'Stone',*bx(.6,.6,-.05,.36),.030,1100),
 (un(cone((.05,-.11,.95),(.05,-.11,5.70),.008),cone((-.05,-.11,.95),(-.05,-.11,5.70),.008),box((0,-.075,.95),(.075,.045,.020),.008),k=0),'Withy',(-.12,-.2,.8),(.12,0,5.8),.0075,240),
 (un(ell((0,0,6.04),(.065,.065,.07)),k=0),'Brass',(-.1,-.1,5.9),(.1,.1,6.15),.012,160),lod=.3)

# the flags hang on the same line, their middle is at nought
at=lambda f:(lambda p:f(p+V(0,0,3.92)))
def low(g):
    h=lambda p:g(p+V(0,0,3.92)); h.grid=(g.grid[0]-np.array([0,0,3.92]),g.grid[1]); return h
prop('FlagHost',(low(flagG()),'Crimson',(-.02,-.2,-.87),(2.05,.2,.83),.026,2400),(at(on_flag(cross)),'Yellow',(.4,-.2,-.52),(1.15,.2,.53),.014,1100),(at(on_flag(hem)),'Yellow',(0,-.2,-.87),(2.05,.2,.83),.018,1500),lod=.3)
stripe=lambda p:np.maximum(np.abs(p[:,2]-3.92+.05*p[:,0]**2*.25)-.22,flag(p)-.012)
prop('FlagCrown',(low(flagG()),'Cream',(-.02,-.2,-.87),(2.05,.2,.83),.026,2400),(at(on_flag(stripe)),'Red',(0,-.2,-.30),(2.05,.2,.30),.016,1300),(at(on_flag(hem)),'Red',(0,-.2,-.87),(2.05,.2,.83),.018,1500),lod=.3)

# the flag of a free community: one colour of its own, put on in the game, with a sun of eight rays (block 36)
def sun(p):
    x=p[:,0]-.80; z=p[:,2]-3.94; r=np.hypot(x,z); a=np.arctan2(z,x)
    s=np.abs((a/(math.pi/4)+.5)%1-.5)*(math.pi/4)*r                      # how far from the nearest ray
    return np.minimum(r-.185,np.maximum(s-.052*np.clip((.47-r)/.22,0,1),np.maximum(r-.47,.235-r)))
prop('FlagFree',(low(flagG()),'Banner',(-.02,-.2,-.87),(2.05,.2,.83),.026,2400),(at(on_flag(sun)),'Cream',(.25,-.2,-.52),(1.35,.2,.56),.013,1700),(at(on_flag(hem)),'Cream',(0,-.2,-.87),(2.05,.2,.83),.018,1500),lod=.3)

# a barrier: a log with sharpened stakes through it, crosswise
def stakes():
    s=[]
    for i in range(9):
        x=-1.36+.34*i
        for a in(-1,1):
            q=(a*.62,.62); s+=[cone((x+.05*a,-q[0],-.02),(x-.05*a,q[0]*.86,1.16),.034,.030),cone((x-.05*a,q[0]*.86,1.15),(x-.058*a,q[0]*.99,1.32),.030,.004)]
    return un(*s,k=0)
prop('Cheval',(bump(cone((-1.62,0,.60),(1.62,0,.60),.105,.095),lambda p:.007*np.sin(np.arctan2(p[:,2]-.6,p[:,1])*9+p[:,0]*3)),'Bark',(-1.72,-.15,.45),(1.72,.15,.75),.024,520),
 (stakes(),'Wood',(-1.6,-.75,-.05),(1.6,.75,1.36),.018,2600),(un(*[lambda p,s=s:np.maximum(np.hypot(p[:,1],p[:,2]-.6)-.115,np.abs(p[:,0]-s*1.5)-.03) for s in(-1,1)],k=0),'Withy',(-1.6,-.15,.45),(1.6,.15,.75),.018,240),lod=.3)

# three baskets of wattle, full of earth
bas=[(-.92,.02,.50,1.02),(.0,-.04,.53,1.08),(.93,.03,.49,.99)]
def basket(p,x,y,r,h):
    q=p-V(x,y,0); a=np.arctan2(q[:,1],q[:,0]); R_=r*(1.0+.04*np.cos(q[:,2]*3)); weave=.022*np.sin(a*11)*np.sign(np.sin(q[:,2]*math.pi/.085))*np.abs(np.sin(q[:,2]*math.pi/.085))**.5
    return np.maximum(np.abs(np.hypot(q[:,0],q[:,1])-R_-weave)*.8-.030,np.maximum(q[:,2]-h,-.03-q[:,2]))
prop('Gabions',(un(*[lambda p,b=b:basket(p,*b) for b in bas],k=0),'Withy',(-1.55,-.65,-.05),(1.55,.65,1.16),.024,5200),
 (un(*[cone((x+(r+.0)*math.cos(a),y+(r+.0)*math.sin(a),-.02),(x+(r+.01)*math.cos(a),y+(r+.01)*math.sin(a),h+.12),.022,.016) for x,y,r,h in bas for a in np.arange(9)*.698],k=0),'WoodDark',(-1.6,-.7,-.05),(1.6,.7,1.26),.016,1300),
 (un(*[bump(ell((x,y,h-.06),(r-.02,r-.02,.16)),lambda p:.018*np.sin(p[:,0]*17)*np.sin(p[:,1]*15)) for x,y,r,h in bas],k=0),'Earth',(-1.5,-.6,.7),(1.5,.6,1.2),.030,800),lod=.25)

# the watch: a platform on four legs with a roof of boards, a ladder at the back
L=[(-1,-1),(1,-1),(-1,1),(1,1)]
legs=un(*[cone((sx*1.12,sy*1.12,-.05),(sx*.92,sy*.92,4.30),.085,.065) for sx,sy in L],*[cone((sx*1.06,-1.06,.7),(-sx*1.0,-1.0,2.2),.040) for sx in(-1,1)],*[cone((sx*1.06,-1.06,.7),(sx*1.0,1.0,2.2),.040) for sx in(-1,1)],
 *[cone((-1.15,s*.98,2.46),(1.15,s*.98,2.46),.065) for s in(-1,1)],*[cone((-1.1,s*.93,4.26),(1.1,s*.93,4.26),.05) for s in(-1,1)],k=.006)
floor=un(*[slab(-1.18,1.18,-1.15+.232*i,-1.15+.232*i+.215,2.52,2.575,.006) for i in range(10)],k=0)
rail=un(*[cone((-1.0,-.98,z),(1.0,-.98,z),.036) for z in(2.95,3.35)],*[cone((s*1.0,-.98,z),(s*1.0,.98,z),.036) for s in(-1,1) for z in(2.95,3.35)],cone((.25,.98,3.35),(1.0,.98,3.35),.036),*[slab(-.98+.247*i,-.98+.247*i+.22,-1.03,-1.0,2.60,3.32,.005) for i in range(8)],k=0)
def roofb(p):
    out=None
    for i in range(12):
        x=-1.38+.23*i
        for s in(-1,1):
            v=(p[:,2]-(4.95-.55*np.abs(p[:,1])/1.35))*.92; q=np.maximum(np.maximum(np.abs(v+.006*math.sin(i*2.1))-.022,np.abs(p[:,0]-x-.115)-.108),np.maximum(-s*p[:,1]-.02,np.abs(p[:,1])-1.42-.03*math.sin(i*1.7+s)))
            out=q if out is None else np.minimum(out,q)
    return out
gable=un(*[cone((s*.95,0,4.2),(s*.95,0,4.9),.045) for s in(-1,1)],cone((-1.3,0,4.90),(1.3,0,4.90),.045),k=0)
ladder=un(*[cone((-.55+s*.24,2.02,-.02),(-.55+s*.24,1.12,3.25),.036) for s in(-1,1)],*[cone((-.83,2.02-.9*z/3.27,z),(-.27,2.02-.9*z/3.27,z),.024) for z in np.arange(.3,2.6,.32)],k=0)
prop('Watch',(un(legs,gable,k=0),'WoodDark',(-1.4,-1.3,-.06),(1.4,1.3,5.0),.034,2600),(un(floor,rail,k=0),'Wood',(-1.25,-1.25,2.45),(1.25,1.25,3.45),.024,3000),
 (roofb,'Wood',(-1.45,-1.5,4.25),(1.45,1.5,5.05),.024,2400),(ladder,'Wood',(-.95,1.0,-.05),(-.1,2.1,3.3),.024,1100),lod=.25)

# Boards that lie on each other gather no soot.
_ao=build.__globals__['ao']; _build=build
def build(name,lod=1.):
    _build.__globals__['ao']=(lambda full,p,nn,*a:np.maximum(_ao(full,p,nn,*a),.80)) if name=='Watch' else _ao
    try: return _build(name,lod)
    finally: _build.__globals__['ao']=_ao

exec('sc=bpy.context.scene; RES='+_T.split('\nsc=bpy.context.scene; RES=')[1].replace('Folk.fbx','War.fbx').replace('folk.json','war.json'))
