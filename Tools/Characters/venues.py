"""Establishments of one's own (block 34): a stall, a shop and a trading house; a small tavern, a korchma and an inn; a clerk's school, a brotherhood school and a college; hives, a brewery, goods for the shelves.
blender -b --factory-startup -P venues.py -- [preview names|icons b_X]   (writes out/Venues.fbx, venues.json).   The front of everything looks to -Y.
Surfaces that end with U and roofs step out of sight when somebody stands under them.
[ПРОПОЗИЦІЯ] The buildings are ours. What is known of such places is written in Docs/Research/shops-1648.md."""
import os
_V=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'works.py'),encoding='utf8').read()
exec(_V.split('\n# ---------------------------------------------------------------- the forge')[0])
_made0=_made
PR.clear(); LOD.clear()
def build(name,lod=1.): # flat plaster has few points, so the dirt of its corners must stay faint
    def room(full,p,nn,*a):
        s_=_soil(full,p,nn,*a); return np.where(np.abs(nn[:,2])<.35,.68+.32*s_,s_) if name[:-1] in('Shop','Tavern','School') else s_
    _made.__globals__['ao']=room
    try: return _made(name,lod)
    finally: _made.__globals__['ao']=_soil
for m,c in dict(Cream='EBDDBB',Slate='4A5257',Green='5F8A74',Honey='E0A030',Straw='D9B45C').items():
    COLORS[m]=c
    if m not in bpy.data.materials: material(m,hexc(c),RAMP)
for m in('White','Brick','WoodDark','Blue','Glass','Beam','Bronze','Wood','Rock','Iron','Crimson','LeafGreen','Honey'):
    COLORS[m+'U']=COLORS[m]
    if m+'U' not in bpy.data.materials: material(m+'U',hexc(COLORS[m]),RAMP)
arch=lambda w,h,y0,y1:(lambda p:np.maximum(np.where(p[:,2]>h,np.hypot(p[:,0],p[:,2]-h),np.abs(p[:,0]))-w,np.maximum(y0-p[:,1],p[:,1]-y1)))
swap=lambda f:(lambda p:f(p[:,[1,0,2]]))
B=lambda x0,x1,y0,y1,z0,z1,e=.12:((x0-e,y0-e,z0-e),(x1+e,y1+e,z1+e))
plas=lambda f:bump(f,lambda p:.010*np.sin(p[:,0]*7.1+1)*np.sin(p[:,2]*8.3)*np.sin(p[:,1]*7.7+2)+.006*np.sin((p[:,0]+p[:,1])*15)*np.sin(p[:,2]*13))
logs_=lambda f:grooves(f,.29,.045)
def counter(x0,x1,y,d=.55,h=.96): # boards in front, a thick top
    n=max(3,round((x1-x0)/.24)); return un(plank(x0,x1,y-.035,y+.035,.03,h-.05,n),slab(x0-.08,x1+.08,y-.13,y+d,h-.055,h,.015),*[slab(x,x+.07,y,y+d-.05,0,h-.05,.01) for x in(x0,x1-.07)],slab(x0,x1,y+.05,y+d-.06,.40,.44,.01),k=0)
def shelf(x0,x1,y0,y1,zs,n=2,top=None): # boards between uprights
    t=top or zs[-1]+.45; return un(*[slab(x0,x1,y0,y1,z-.02,z+.02,.008) for z in zs],*[slab(x0+(x1-x0)*i/n-.03,x0+(x1-x0)*i/n+.03,y0+.01,y1,0,t,.01) for i in range(n+1)],k=0)
def table(cx,cy,L=1.16,along=False,off=.72):
    f=un(*[box((0,-.27+.18*i,.755),(L,.085,.028),.010) for i in range(4)],*[cone((x,s*.30,0),(x,-s*.16,.74),.045) for x in(-L*.76,L*.76) for s in(-1,1)],box((0,0,.40),(L*.76,.035,.045),.01),*[box((0,s*off,.45),(L*.96,.15,.028),.012) for s in(-1,1)],*[box((x,s*off,.22),(.030,.13,.22),.012) for x in(-L*.74,L*.74) for s in(-1,1)],k=.005)
    return move(rot(f,90) if along else f,cx,cy)
def ware(cx,cy,along=False,k=0): # what stands on a table
    f=un(mug(-.72+.1*k,-.16,.783),mug(-.30,.18,.783),mug(.42,-.18,.783),mug(.76,.16,.783),pot((.05,.02,.783),1.05),bowl(-.5,-.02,.79,.13),k=0); return move(rot(f,90) if along else f,cx,cy)
def loaf(cx,cy,along=False):
    f=un(bump(ell((.62,.02,.85),(.17,.12,.075)),lambda p:0*p[:,0]),k=0); return move(rot(f,90) if along else f,cx,cy)
def tb_(lo,hi): return (tuple(lo),tuple(hi))
def tarea(cx,cy,along=False,z0=-.03,z1=.82,L=1.2,W=.92): a,b=(W,L) if along else (L,W); return ((cx-a,cy-b,z0),(cx+a,cy+b,z1))
def spread(ts): lo=np.min([t[0] for t in ts],0); hi=np.max([t[1] for t in ts],0); return tuple(lo),tuple(hi)
def rack(x,y,n=2,s=.8): # barrels lying on a trestle, heads to the front
    f=un(*[lie(staves(barrel(0,0,s),0,0),x+i*.74,y,.72) for i in range(n)],k=0); h=un(*[lie(b,x+i*.74,y,.72) for i in range(n) for b in bands(0,0,s)],k=0)
    w=un(*[box((x+(n-1)*.37,y+q,.36),((n-1)*.37+.40,.05,.05),.015) for q in(-.20,.28)],*[box((x+i,y+q,.17),(.05,.05,.17),.012) for i in(-.32,(n-1)*.74+.32) for q in(-.20,.28)],k=0)
    tap=un(*[cone((x+i*.74,y-.36,.55),(x+i*.74,y-.52,.52),.022) for i in range(n)],k=0)
    return f,h,un(w,tap,k=0)
def rackb(x,y,n=2): return ((x-.45,y-.6,-.03),(x+(n-1)*.74+.45,y+.55,1.12))
sack_=lambda x,y,r=.27,h=.62:un(ell((x,y,h*.40),(r,r*.86,h*.44)),ell((x,y,h*.86),(r*.55,r*.5,.09)),k=.12)
def win(x,y=0,z=1.56,s=1.): # frame, shutters and glass of a window in a wall that looks to -Y at y
    a,b,c=window(0,1.56,-2.30); q=lambda f:(lambda p:f((p-V(x,y,z))/s+V(0,-2.27,1.56))*s); return q(a),q(b),q(c)
def bellhouse(x,y,z,r=.62,m='WoodDarkU',tall=1.35):
    c=un(*[box((x+a*r,y+b*r,z+tall/2),(.075,.075,tall/2+.05),.02) for a in(-1,1) for b in(-1,1)],*[box((x,y+b*r,z+w),(r+.08,.06,.06),.015) for b in(-1,1) for w in(.02,.42,tall)],*[box((x+a*r,y,z+w),(.06,r+.08,.06),.015) for a in(-1,1) for w in(.02,.42,tall)],k=0)
    bell=un(loft([(z+.62,x,y,.29,.29),(z+.70,x,y,.25,.25),(z+.88,x,y,.17,.17),(z+1.03,x,y,.13,.13),(z+1.11,x,y,.04,.04)]),ell((x,y,z+.60),(.055,.055,.07)),cone((x,y,z+1.1),(x,y,z+tall),.025),k=.01)
    dome=loft([(z+tall+.05,x,y,r+.30,r+.30),(z+tall+.22,x,y,r+.24,r+.24),(z+tall+.62,x,y,r+.02,r+.02),(z+tall+1.02,x,y,.26,.26),(z+tall+1.25,x,y,.09,.09),(z+tall+1.75,x,y,.02,.02)])
    b=((x-r-.45,y-r-.45,z-.1),(x+r+.45,y+r+.45,z+tall+1.95))
    return (c,m,*b,.030,1500),(bell,'BronzeU',(x-.4,y-.4,z+.45),(x+.4,y+.4,z+tall+.08),.020,700),(dome,'GreenRoof',(x-r-.4,y-r-.4,z+tall-.02),(x+r+.4,y+r+.4,z+tall+1.85),.030,1400)
COLORS['GreenRoof']='5F8A74'; material('GreenRoof',hexc('5F8A74'),RAMP) if 'GreenRoof' not in bpy.data.materials else None
COLORS['CanvasA']='E6D9B8'; COLORS['CanvasR']='A8433A'
for m in('CanvasA','CanvasR'): material(m,hexc(COLORS[m]),RAMP) if m not in bpy.data.materials else None

# ---------------------------------------------------------------- goods for the shelves, each group .6 x .32
prop('Ware1',(cut(bump(loft([(0,-.0,0,.20,.13),(.08,0,0,.25,.155),(.15,0,0,.27,.165)]),lambda p:.007*np.sin(np.arctan2(p[:,1],p[:,0])*26)*np.sin(p[:,2]*80)),loft([(.03,0,0,.17,.10),(.2,0,0,.25,.145)]),k=.008),'Withy',(-.3,-.2,-.02),(.3,.2,.18),.010,800),(un(*[ell((x,y,z),(.095,.07,.055)) for x,y,z in((-.14,0,.14),(.0,.03,.15),(.14,-.01,.14),(.06,-.05,.20),(-.07,-.03,.20))],k=.004),'Bread',(-.28,-.16,.05),(.28,.16,.3),.012,700),lod=0)
prop('Ware2',(un(pot((-.20,.02,0),.95),pot((.03,-.02,0),1.2),pot((.23,.03,0),.8),k=0),'Clay',(-.34,-.17,-.02),(.36,.17,.36),.010,1500),(un(*[(lambda p,x=x,z=z,r=r:np.maximum(np.abs(np.hypot(p[:,0]-x,p[:,1]+.0)-r)-.004,np.abs(p[:,2]-z)-.010)) for x,z,r in((.03,.16,.140),)],k=0),'Cream',(-.2,-.2,.1),(.25,.2,.22),.008,200),lod=0)
roll=lambda x,z:(lambda p:np.maximum(np.hypot(p[:,0]-x,p[:,2]-z)-.068-.004*np.cos(np.arctan2(p[:,2]-z,p[:,0]-x)*2+np.hypot(p[:,0]-x,p[:,2]-z)*90),np.abs(p[:,1])-.15))
prop('Ware3',(un(roll(-.21,.07),roll(.07,.07),k=0),'Crimson',(-.32,-.18,-.02),(.32,.18,.16),.011,500),(un(roll(-.07,.07),roll(.0,.19),k=0),'Blue',(-.32,-.18,-.02),(.32,.18,.28),.011,500),(un(roll(.21,.07),roll(-.14,.19),roll(.14,.19),k=0),'Cream',(-.32,-.18,-.02),(.32,.18,.28),.011,600),lod=0)
prop('Ware4',(un(staves(barrel(-.16,0,.34),-.16,0),staves(barrel(.12,.02,.28),.12,.02),k=0),'Wood',(-.32,-.17,-.02),(.3,.17,.33),.010,900),(un(*bands(-.16,0,.34),*bands(.12,.02,.28),k=0),'Iron',(-.32,-.17,0),(.3,.17,.3),.008,700),lod=0)
prop('Ware5',(un(*[cone((-.24+.075*i,.05*(i%2)-.02,0),(-.24+.075*i,.05*(i%2)-.02,.24-.02*(i%3)),.017) for i in range(4)],k=0),'Cream',(-.3,-.1,-.02),(.1,.1,.27),.008,400),(un(*[pot((x,0,0),.62) for x in(.12,.26)],k=0),'Honey',(.0,-.12,-.02),(.36,.12,.2),.009,600),lod=0)
prop('Ware6',(un(sack_(-.14,0,.13,.27),sack_(.13,.01,.14,.30),k=0),'Sack',(-.32,-.17,-.02),(.32,.17,.36),.012,700),(un(tube([(-.19,0,.235),(-.09,0,.235)],[.045,.045]),tube([(.07,0,.262),(.19,0,.262)],[.045,.045]),k=0),'Leather',(-.3,-.1,.15),(.3,.1,.33),.010,200),lod=0)

# ---------------------------------------------------------------- step one of trade: a stall under a striped cloth, 4.4 x 3.2
zc=lambda y:2.62+.19*y
def awn(p):
    zf=zc(-1.55); return np.minimum(np.maximum(np.maximum(np.abs(p[:,2]-zc(p[:,1])-.05*np.cos(p[:,0]*np.pi/1.95)**2*-1-.012*np.sin(p[:,1]*5))*.95-.020,np.abs(p[:,0])-2.10),np.maximum(-1.56-p[:,1],p[:,1]-1.45)),
        np.maximum(np.maximum(np.abs(p[:,1]+1.555)-.018,np.abs(p[:,0])-2.10),np.maximum(p[:,2]-zf+.02,zf-.20-.07*np.abs(np.cos(p[:,0]*np.pi/.42))-p[:,2])))
strp=lambda s:(lambda p:(lambda m:(np.minimum(np.abs(m-.5),np.abs(m-2.5))-.5)*.42)(np.mod(p[:,0]/.42+(1 if s else 0),2)))
prop('Shop1',(un(*[post(x,-1.38,2.30,.055) for x in(-1.85,1.85)],*[post(x,1.32,2.80,.065) for x in(-1.85,1.85)],box((0,-1.40,2.30),(2.0,.045,.045),.012),box((0,1.32,2.80),(2.0,.05,.05),.012),*[cone((x,-1.42,zc(-1.4)-.10),(x,1.34,zc(1.34)-.10),.035) for x in(-1.85,1.85)],*[cone((s*1.85,1.30,1.9),(s*1.45,1.30,2.74),.035) for s in(-1,1)],k=.01),'WoodDark',*B(-2.0,2.0,-1.5,1.4,0,2.9),.022,1700),
 (both(awn,strp(0)),'CanvasA',*B(-2.15,2.15,-1.6,1.5,2.0,2.95),.026,2600),(both(awn,strp(1)),'CanvasR',*B(-2.15,2.15,-1.6,1.5,2.0,2.95),.026,2600),
 (un(counter(-1.62,.88,-.62),shelf(-1.6,1.6,.86,1.20,(.46,.98,1.50),2,1.95),k=0),'Wood',*B(-1.75,1.75,-.8,1.3,0,2.0,.06),.020,4200),(plank(-1.78,1.78,1.215,1.265,.04,2.10,15),'Beam',*B(-1.8,1.8,1.2,1.3,0,2.2,.06),.022,1100),
 # the scales on the counter, a crate and a keg beside it
 (un(cone((-1.25,-.38,.96),(-1.25,-.38,1.38),.014),disk(-1.25,-.38,.97,.09,.012),cone((-1.50,-.38,1.36),(-1.0,-.38,1.36),.011),*[cone((-1.25+s*.24,-.38,1.36),(-1.25+s*.24+a,-.38,1.12),.005) for s in(-1,1) for a in(-.07,.07)],*[lambda p,s=s:np.maximum(np.hypot(np.hypot(p[:,0]+1.25-s*.24,p[:,1]+.38)/.10,(p[:,2]-1.13)/.045)*.045-.045,p[:,2]-1.13) for s in(-1,1)],k=0),'Brass',(-1.65,-.55,.93),(-.85,-.2,1.45),.010,900),
 (staves(barrel(1.55,-1.02,.72),1.55,-1.02),'Wood',(1.2,-1.4,-.03),(1.9,-.7,.72),.020,700),(un(*bands(1.55,-1.02,.72),k=0),'Iron',(1.2,-1.4,-.03),(1.9,-.7,.72),.014,600),
 (un(sack_(-1.72,-1.05,.24,.58),k=0),'Sack',(-2.05,-1.35,-.03),(-1.4,-.75,.7),.022,400),(ell((-1.72,-1.05,.55),(.16,.15,.045)),'Straw',(-1.95,-1.25,.48),(-1.5,-.85,.62),.016,150),lod=.3)

# ---------------------------------------------------------------- step two: a shop of logs, 5.8 x 4.6
sroof=lambda ex,ey,z0,z1,rx,cy,k='shake':move(roof(ex,ey,z0,z1,rx,k,.20),0,cy)
wr,ws_,wg=win(0,-2.62) ; sideL=lambda f:rot(f,-90); sideR=lambda f:rot(f,90)
prop('Shop2',(logs_(un(slab(-2.6,2.6,1.98,2.18,-.02,2.68,.04),slab(-2.6,-2.40,-.25,2.18,-.02,2.68,.04),slab(2.40,2.6,-.25,2.18,-.02,2.68,.04),k=0)),'Beam',*B(-2.6,2.6,-.3,2.2,0,2.7),.034,3400),
 (un(*[corner(x,y,2.70) for x in(-2.52,2.52) for y in(-.25,2.1)],*[tube([(x,-1.75,0),(x,-1.75,.55),(x,-1.75,.64),(x,-1.75,1.25),(x,-1.75,1.72),(x,-1.75,1.82),(x,-1.75,2.42)],[.085,.085,.060,.092,.060,.090,.085]) for x in(-2.5,-.95,.95,2.5)],*[arc(a+.08,b-.08,-1.75,2.44,.36,0,.05) for a,b in((-2.5,-.95),(-.95,.95),(.95,2.5))],box((0,-1.75,2.47),(2.75,.09,.08),.02),box((0,-.27,2.60),(2.6,.09,.10),.02),*[box((x,-1.0,2.54),(.07,.8,.07),.02) for x in(-2.5,2.5)],k=.008),'WoodDark',*B(-2.8,2.8,-1.9,2.3,0,2.75),.024,4200),
 (stone(slab(-2.7,2.7,-1.95,2.28,-.10,.045,.03)),'Stone',*B(-2.7,2.7,-2.0,2.3,-.1,.05),.05,900),
 (sroof(3.20,2.62,2.42,4.55,1.55,.10),'Shake',*B(-3.25,3.25,-2.6,2.8,2.1,4.75),.046,7800),(un(cone((-1.6,.10,4.56),(1.6,.10,4.56),.065),*[cone((s*1.58,.10,4.5),(s*1.58,.10,4.95),.045,.015) for s in(-1,1)],k=.02),'WoodDarkU',*B(-1.75,1.75,0,.2,4.4,5.0),.024,350),
 (un(counter(-2.35,1.02,-.28),shelf(-2.36,2.36,1.60,1.97,(.50,1.02,1.54),3,2.02),k=0),'Wood',*B(-2.5,2.5,-.5,2.0,0,2.1,.05),.021,5200),
 (un(cone((-1.95,-.02,.96),(-1.95,-.02,1.42),.015),disk(-1.95,-.02,.97,.10,.012),cone((-2.22,-.02,1.40),(-1.68,-.02,1.40),.012),*[cone((-1.95+s*.26,-.02,1.40),(-1.95+s*.26+a,-.02,1.13),.005) for s in(-1,1) for a in(-.08,.08)],*[lambda p,s=s:np.maximum(np.hypot(np.hypot(p[:,0]+1.95-s*.26,p[:,1]+.02)/.11,(p[:,2]-1.14)/.05)*.05-.05,p[:,2]-1.14) for s in(-1,1)],k=0),'Brass',(-2.4,-.2,.93),(-1.5,.15,1.5),.011,900),
 # the board with the painted scales over the way in
 (un(box((0,-1.90,2.18),(.62,.030,.20),.02),*[cone((x,-1.88,2.36),(x,-1.80,2.50),.010) for x in(-.5,.5)],k=0),'WoodU',(-.75,-2.0,1.9),(.75,-1.7,2.6),.018,300),(un(cone((-.24,-1.935,2.27),(.24,-1.935,2.27),.013),cone((0,-1.935,2.08),(0,-1.935,2.32),.013),*[cone((s*.24,-1.935,2.27),(s*.24+a,-1.935,2.14),.006) for s in(-1,1) for a in(-.07,.07)],*[box((s*.24,-1.935,2.125),(.085,.010,.018),.006) for s in(-1,1)],k=0),'HoneyU',(-.4,-1.97,2.0),(.4,-1.9,2.38),.009,600),
 (un(staves(barrel(2.12,-1.18,.80),2.12,-1.18),k=0),'Wood',(1.75,-1.55,-.03),(2.5,-.8,.8),.021,700),(un(*bands(2.12,-1.18,.80),k=0),'Iron',(1.75,-1.55,-.03),(2.5,-.8,.8),.014,600),
 (un(sack_(-2.10,-1.12,.27,.64),sack_(-1.98,-.70,.22,.5),k=0),'Sack',(-2.5,-1.5,-.03),(-1.6,-.4,.8),.024,600),(un(ell((-2.10,-1.12,.61),(.17,.16,.05)),k=0),'Straw',(-2.4,-1.4,.5),(-1.8,-.9,.7),.016,150),lod=.28)

# ---------------------------------------------------------------- the parts of stone houses with a second floor
def arcade(xs,y,t,h,top,pr): # a wall on pillars; h is where the arches begin
    w=slab(xs[0]-pr,xs[-1]+pr,y-t,y+t,-.03,top,.03); return minus(w,*[move(arch((b-a)/2-pr,h,y-9,y+9),(a+b)/2,0) for a,b in zip(xs[:-1],xs[1:])])
def vous(xs,y,h,pr,s=-1,t=.03): # bricks round the arches, drawn on the face
    def one(a,b):
        c=(a+b)/2; r=(b-a)/2-pr
        def f(p):
            q=np.where(p[:,2]>h,np.hypot(p[:,0]-c,p[:,2]-h),np.abs(p[:,0]-c)); g=np.where(p[:,2]>h,np.arctan2(p[:,2]-h,p[:,0]-c)*r/.17,p[:,2]/.17)
            return np.maximum(np.maximum(np.maximum(r-.012-q,q-r-.17),np.abs(p[:,1]-y)-t),np.maximum(-p[:,2],np.where(p[:,2]>h,-1,h-9-p[:,2])))+.012*(np.abs(np.sin(g*np.pi))<.18)
        return f
    return un(*[one(a,b) for a,b in zip(xs[:-1],xs[1:])],k=0)
def upwin(xs,y,z,m='Blue'): # windows of the upper floor
    W=[win(x,y,z,.92) for x in xs]; return un(*[w[0] for w in W],k=0),un(*[w[1] for w in W],k=0),un(*[w[2] for w in W],k=0)
def upbox(x0,x1,y0,y1,z0,z1,xs,sides=(),zw=None):
    zw=zw or (z0+z1)/2+.05; f,s,g=upwin(xs,y0,zw); fs,ss,gs=[f],[s],[g]
    for sgn in(-1,1):
        for yy in sides:
            F_,S_,G_=win(0,0,zw,.92); T=lambda q,sgn=sgn,yy=yy:(lambda p:q(np.column_stack([(p[:,1]-yy)*-sgn if True else 0,(sgn*-1)*(p[:,0]-(x1 if sgn>0 else x0)),p[:,2]])))
            fs.append(T(F_)); ss.append(T(S_)); gs.append(T(G_))
    b=B(x0,x1,y0,y1,z0,z1,.30); wall=plas(slab(x0,x1,y0,y1,z0,z1,.04))
    ny=int((y1-y0)/.30); nx=int((x1-x0)/.30)
    corn=un(*[box(((x0+x1)/2,y,z1-.06),((x1-x0)/2+.12,.10,.055),.015) for y in(y0,y1)],*[box((x,(y0+y1)/2,z1-.06),(.10,(y1-y0)/2+.12,.055),.015) for x in(x0,x1)],*[box(((x0+x1)/2,y,z0+.05),((x1-x0)/2+.07,.06,.055),.012) for y in(y0,y1)],*[box((x,(y0+y1)/2,z0+.05),(.06,(y1-y0)/2+.07,.055),.012) for x in(x0,x1)],
      *[box((x0+.15+.30*i,y0-.03,z1-.18),(.07,.07,.055),.01) for i in range(nx)],*[box((x,y,z0+.18+.215*j),(.16 if j%2 else .10,.10 if j%2 else .16,.095),.015) for x in(x0+.05,x1-.05) for y in(y0+.04,y1-.04) for j in range(int((z1-z0-.35)/.215))],k=0)
    return (wall,'WhiteU',*b,.050,3000),(corn,'BrickU',*b,.027,5200),(un(*fs,k=0),'WoodDarkU',*b,.026,3600),(un(*ss,k=0),'BlueU',*b,.024,2600),(un(*gs,k=0),'GlassU',*b,.035,200)
bch=lambda x,y,z0,z1,r:bump(un(box((x,y,(z0+z1)/2),(r,r,(z1-z0)/2),.03),box((x,y,z1),(r+.07,r+.07,.07),.02),box((x,y,z1-.22),(r+.04,r+.04,.04),.015),k=.01),lambda p:-.010*(np.abs(np.sin(p[:,2]*np.pi/.11))<.18))

# ---------------------------------------------------------------- step three of trade: a trading house of stone, 6.8 x 5.2
xs3=(-3.0,-1.0,1.0,3.0); y3=-2.05
prop('Shop3',(plas(un(arcade(xs3,y3,.20,1.72,3.02,.24),swap(arcade((-1.95,-.35),-3.04,.18,1.72,3.02,.12)),swap(arcade((-1.95,-.35),3.04,.18,1.72,3.02,.12)),slab(-3.22,3.22,2.38,2.60,-.02,3.02,.03),slab(-3.22,-3.0,-.35,2.6,-.02,3.02,.03),slab(3.0,3.22,-.35,2.6,-.02,3.02,.03),k=0)),'White',*B(-3.25,3.25,-2.25,2.6,0,3.05),.036,7000),
 (un(vous(xs3,y3-.20,1.72,.24),*[box((x,y3-.02,.24),(.29,.26,.24),.03) for x in xs3],*[box((x,y3-.02,1.70),(.28,.25,.05),.015) for x in xs3],box((0,-.32,2.85),(3.0,.10,.12),.02),k=0),'Brick',*B(-3.3,3.3,-2.35,-.2,0,3.0),.022,6000),
 (stone(slab(-3.38,3.38,-2.42,2.72,-.10,.055,.03)),'Rock',*B(-3.4,3.4,-2.45,2.75,-.1,.06),.055,900),(slab(-3.1,3.1,-2.0,2.45,2.90,3.0),'WoodDarkU',*B(-3.1,3.1,-2,2.5,2.9,3.0),.08,200),
 *upbox(-3.22,3.22,-2.25,2.60,3.02,5.55,(-2.0,0,2.0),(.2,)),
 (sroof(3.85,3.05,5.35,8.0,1.55,.175),'Tile',*B(-3.9,3.9,-2.95,3.3,5.05,8.2),.052,8800),(un(bch(-2.0,1.0,6.0,8.3,.30),*[ell((s*1.55,.175,8.1),(.10,.10,.15)) for s in(-1,1)],k=0),'BrickU',*B(-2.4,1.7,0,1.4,5.9,8.4),.032,900),
 (un(counter(-2.75,1.45,-.30),shelf(-2.9,2.9,1.98,2.36,(.50,1.04,1.58,2.12),4,2.6),k=0),'WoodDark',*B(-3.0,3.0,-.5,2.4,0,2.7,.05),.022,6000),
 (un(cone((-2.35,-.02,.96),(-2.35,-.02,1.50),.017),disk(-2.35,-.02,.97,.11,.014),cone((-2.65,-.02,1.48),(-2.05,-.02,1.48),.014),*[cone((-2.35+s*.28,-.02,1.48),(-2.35+s*.28+a,-.02,1.16),.006) for s in(-1,1) for a in(-.09,.09)],*[lambda p,s=s:np.maximum(np.hypot(np.hypot(p[:,0]+2.35-s*.28,p[:,1]+.02)/.13,(p[:,2]-1.17)/.055)*.055-.055,p[:,2]-1.17) for s in(-1,1)],k=0),'Brass',(-2.85,-.25,.93),(-1.85,.2,1.6),.012,900),
 (un(box((0,y3-.42,2.62),(.60,.032,.24),.02),box((0,y3-.30,2.94),(.05,.20,.03),.01),*[cone((x,y3-.42,2.84),(x,y3-.42,2.95),.010) for x in(-.03,.03)],k=0),'WoodDarkU',(-.75,-2.75,2.3),(.75,-2.0,3.05),.018,400),(un(cone((-.24,y3-.46,2.73),(.24,y3-.46,2.73),.014),cone((0,y3-.46,2.50),(0,y3-.46,2.79),.014),*[box((s*.24,y3-.46,2.56),(.09,.010,.022),.006) for s in(-1,1)],*[cone((s*.24,y3-.46,2.73),(s*.24+a,y3-.46,2.57),.006) for s in(-1,1) for a in(-.08,.08)],k=0),'HoneyU',(-.4,-2.55,2.4),(.4,-2.48,2.85),.009,600),
 (un(staves(barrel(2.45,-1.30,.86),2.45,-1.30),staves(barrel(2.60,-.62,.66),2.60,-.62),k=0),'Wood',(2.0,-1.7,-.03),(2.95,-.3,.86),.022,900),(un(*bands(2.45,-1.30,.86),*bands(2.60,-.62,.66),k=0),'Iron',(2.0,-1.7,-.03),(2.95,-.3,.86),.015,900),
 (un(sack_(-2.55,-1.35,.30,.70),sack_(-2.62,-.80,.25,.56),k=0),'Sack',(-2.98,-1.8,-.03),(-2.1,-.4,.85),.025,700),lod=.25)

# ---------------------------------------------------------------- step one of the tavern: a bar under thatch and two tables, 6.8 x 6.2
T1=[(-1.95,-1.60),(1.95,-1.60)]
bf,bh,bw=rack(-1.45,2.38,2)
wisp=un(*[cone((2.75+.03*math.cos(a),.30+.03*math.sin(a),3.34),(2.75+.30*math.cos(a),.30+.30*math.sin(a),2.86+.05*math.sin(a*3)),.030,.045) for a in np.arange(11)*.571],k=.02)
prop('Tavern1',(un(*[post(x,y,2.36,.085) for x in(-2.15,2.15) for y in(.30,2.85)],*[box((0,y,2.38),(2.35,.075,.08),.02) for y in(.30,2.85)],*[box((x,1.575,2.38),(.075,1.45,.08),.02) for x in(-2.15,2.15)],*[cone((x-np.sign(x)*.02,.30,1.82),(x-np.sign(x)*.48,.30,2.33),.042) for x in(-2.15,2.15)],cone((2.75,.30,0),(2.75,.30,3.42),.055,.035),k=.012),'WoodDark',*B(-2.4,2.85,.15,3.0,0,3.5),.026,2200),
 (move(roof(2.75,1.98,2.28,3.85,1.25,'thatch',.26),0,1.575),'Thatch',*B(-2.9,2.9,-.5,3.7,1.95,4.05),.050,4600),(plank(-2.1,2.1,2.86,2.91,.04,1.95,17),'Beam',*B(-2.15,2.15,2.8,2.95,0,2.0,.05),.023,1100),
 (un(counter(-1.80,.86,.42),bw,shelf(.35,2.0,2.50,2.83,(.95,1.42),1,1.9),k=0),'Wood',*B(-2.0,2.1,.2,2.9,0,2.0,.05),.021,4400),(bf,'Wood',*rackb(-1.45,2.38),.022,1100),(bh,'Iron',*rackb(-1.45,2.38),.015,900),
 (un(*[table(*t) for t in T1],k=0),'Wood',*spread([tarea(*t) for t in T1]),.023,4200),(un(*[ware(*t) for t in T1],mug(-1.35,.62,.96),mug(-1.15,.72,.96),mug(.45,.60,.96),pot((.62,2.66,.97),.9),pot((.98,2.66,.97),1.05),pot((1.36,2.66,.97),.8),*[mug(.60+.24*i,2.64,1.44) for i in range(5)],k=0),'Clay',*B(-3.0,3.0,-1.95,2.85,.76,1.75,.04),.0125,7000),
 (un(*[loaf(*t) for t in T1],k=0),'Bread',*B(-1.6,2.85,-1.8,-1.4,.78,.98,.03),.016,300),(wisp,'Straw',(2.3,-.15,2.75),(3.2,.75,3.45),.022,700),lod=.28)

# ---------------------------------------------------------------- step two: a korchma of logs with a hearth, 8.8 x 7
T2=[(-2.25,-1.05),(2.25,-1.05)]
cf,ch_,cw=rack(-3.45,2.52,2)
oven=minus(bump(un(slab(2.05,3.75,1.95,2.92,0,1.02,.05),slab(2.15,3.65,2.05,2.92,1.0,2.05,.08),k=.06),lump(.012,2)),move(arch(.42,1.28,1.5,2.62),2.90,0),k=0) if False else minus(bump(un(slab(2.05,3.75,1.95,2.92,0,1.02,.05),slab(2.15,3.65,2.05,2.92,1.0,2.05,.08),k=.06),lump(.012,2)),lambda p:np.maximum(move(arch(.42,1.32,1.2,2.62),2.90,0)(p),1.04-p[:,2]))
prop('Tavern2',(logs_(un(slab(-4.2,4.2,2.95,3.15,-.02,2.72,.04),slab(-4.2,-4.0,.80,3.15,-.02,2.72,.04),slab(4.0,4.2,.80,3.15,-.02,2.72,.04),k=0)),'Beam',*B(-4.2,4.2,.75,3.2,0,2.75),.036,4000),
 (un(*[corner(x,y,2.72) for x in(-4.1,4.1) for y in(.80,3.05)],*[tube([(x,-2.75,0),(x,-2.75,.55),(x,-2.75,.65),(x,-2.75,1.25),(x,-2.75,1.75),(x,-2.75,1.86),(x,-2.75,2.42)],[.10,.10,.070,.108,.070,.10,.10]) for x in(-4.0,-1.35,1.35,4.0)],*[post(x,-.95,2.60,.09) for x in(-4.05,4.05)],box((0,.82,2.66),(4.1,.10,.11),.025),*[box((x,-.95,2.60),(.08,1.85,.08),.02) for x in(-4.05,4.05)],k=.008),'WoodDark',*B(-4.35,4.35,-2.9,3.2,0,2.85),.028,5200),
 (un(*[arc(a+.09,b-.09,-2.75,2.46,.46,0,.06) for a,b in((-4.0,-1.35),(-1.35,1.35),(1.35,4.0))],box((0,-2.75,2.50),(4.3,.10,.09),.025),k=.008),'WoodDarkU',*B(-4.35,4.35,-2.9,-2.6,1.85,2.65),.026,1500),
 (stone(slab(-4.3,4.3,-2.95,3.25,-.10,.045,.03)),'Stone',*B(-4.3,4.3,-3.0,3.3,-.1,.05),.06,1000),(sroof(4.95,3.75,2.42,5.45,2.65,.15),'Shake',*B(-5.0,5.0,-3.65,4.0,2.1,5.65),.056,9500),
 (un(cone((-2.7,.15,5.46),(2.7,.15,5.46),.08),*[tube([(s*2.62,.15+d*.36,5.12),(s*2.64,.15-d*.05,5.56),(s*2.65,.15-d*.24,5.86),(s*2.65,.15-d*.40,5.90)],[.055,.050,.052,.030]) for s in(-1,1) for d in(-1,1)],k=.02),'WoodU',*B(-2.8,2.8,-.4,.7,5.0,6.0),.026,900),(un(chim(2.90,2.50,3.3,6.0,.34),k=0),'WhiteU',(2.35,1.95,3.2),(3.45,3.05,6.2),.04,350),
 (oven,'White',*B(2.0,3.8,1.9,2.95,0,2.1),.034,1700),(slab(2.50,3.30,2.05,2.66,1.0,1.06),'Soot',*B(2.45,3.35,2.0,2.7,1.0,1.1,.04),.03,80),(un(*[ell((2.72+.09*i,2.36+.05*(i%2),1.10),(.075,.08,.055)) for i in range(5)],k=.02),'Ember',(2.55,2.2,1.0),(3.25,2.6,1.22),.016,400),
 (un(counter(-2.35,1.25,1.02),cw,shelf(-1.75,1.55,2.58,2.93,(.95,1.45,1.95),3,2.35),k=0),'Wood',*B(-3.95,1.75,.85,2.95,0,2.4,.05),.022,5200),(cf,'Wood',*rackb(-3.45,2.52),.022,1100),(ch_,'Iron',*rackb(-3.45,2.52),.015,900),
 (un(*[table(*t) for t in T2],k=0),'Wood',*spread([tarea(*t) for t in T2]),.023,4200),
 (un(*[ware(*t) for t in T2],mug(-1.9,1.25,.96),mug(-1.7,1.32,.96),mug(.75,1.22,.96),*[pot((-1.5+.42*i,2.76,.97),(.95,1.15,.8,1.05)[i%4]) for i in range(7)],*[mug(-1.5+.28*i,2.76,1.47) for i in range(10)],k=0),'Clay',*B(-3.3,3.3,-1.4,2.95,.76,1.8,.04),.0135,8200),(un(*[loaf(*t) for t in T2],bump(ell((-.4,1.28,1.03),(.19,.14,.085)),lambda p:0*p[:,0]),k=0),'Bread',*B(-1.9,3.1,-1.3,1.45,.78,1.12,.03),.018,400),
 # a sign with a mug, garlic and onions under the beam
 (un(box((0,-2.95,2.16),(.52,.030,.25),.02),*[cone((x,-2.94,2.38),(x,-2.82,2.52),.010) for x in(-.42,.42)],k=0),'WoodU',(-.65,-3.05,1.85),(.65,-2.75,2.6),.018,300),(un(lambda p:np.maximum(np.maximum(np.abs(p[:,0])-.095-.10*(p[:,2]-2.05)*0,np.abs(p[:,1]+2.985)-.012),np.abs(p[:,2]-2.13)-.115),ring(.135,-2.985,2.13,.060,.014),k=.004),'HoneyU',(-.2,-3.02,1.95),(.3,-2.95,2.3),.009,500),
 (un(*[ell((-.21*0+.03*math.cos(k*3)-.6+.13*0+x,-2.985,2.30),(.0,.0,.0)) if False else ell((x,-2.75,2.17-.10*k),(.045,.045,.050)) for x in(-3.3,-2.0,2.0,3.3) for k in range(4)],k=.004),'Trim',*B(-3.4,3.4,-2.85,-2.65,1.8,2.25,.03),.014,900),lod=.26)

# ---------------------------------------------------------------- step three: an inn of stone with rooms above, 9.6 x 7.6
xs4=(-4.4,-1.5,1.5,4.4); y4=-2.95; T3=[(-2.95,-.80),(0,-.80),(2.95,-.80)]
df_,dh_,dw_=rack(-3.75,2.72,3)
oven3=minus(plas(un(slab(2.25,3.95,2.10,3.12,0,1.02,.05),slab(2.35,3.85,2.20,3.12,1.0,2.95,.08),k=.06)),lambda p:np.maximum(move(arch(.44,1.34,1.2,2.80),3.10,0)(p),1.04-p[:,2]))
prop('Tavern3',(plas(un(arcade(xs4,y4,.22,1.55,3.12,.26),swap(arcade((-2.85,-.95,.95),-4.44,.20,1.72,3.12,.14)),swap(arcade((-2.85,-.95,.95),4.44,.20,1.72,3.12,.14)),slab(-4.64,4.64,3.15,3.37,-.02,3.12,.03),slab(-4.64,-4.42,.95,3.37,-.02,3.12,.03),slab(4.42,4.64,.95,3.37,-.02,3.12,.03),k=0)),'White',*B(-4.65,4.65,-3.2,3.4,0,3.15),.040,8000),
 (un(vous(xs4,y4-.22,1.55,.26),*[box((x,y4-.02,.24),(.31,.28,.24),.03) for x in xs4],*[box((x,y4-.02,1.53),(.30,.27,.05),.015) for x in xs4],k=0),'Brick',*B(-4.75,4.75,-3.3,-2.6,0,3.1),.023,6500),(un(oven3,k=0),'White',*B(2.2,4.0,2.05,3.15,0,3.0),.036,1700),
 (stone(slab(-4.8,4.8,-3.35,3.5,-.10,.055,.03)),'Rock',*B(-4.8,4.8,-3.4,3.55,-.1,.06),.065,1100),(slab(-4.5,4.5,-2.9,3.2,3.0,3.1),'WoodDarkU',*B(-4.5,4.5,-2.9,3.2,3.0,3.1),.09,200),
 *upbox(-4.64,4.64,-3.17,3.37,3.12,5.70,(-3.2,-1.07,1.07,3.2),(-1.3,1.5)),
 (sroof(5.30,4.05,5.48,8.75,2.35,.10),'Tile',*B(-5.35,5.35,-4.0,4.2,5.15,8.95),.060,10500),(un(bch(3.10,1.9,6.2,9.1,.34),bch(-2.7,1.3,6.6,8.9,.28),*[ell((s*2.35,.10,8.85),(.11,.11,.16)) for s in(-1,1)],k=0),'BrickU',*B(-3.1,3.55,-.1,2.3,6.1,9.2),.036,1300),
 (slab(2.68,3.52,2.2,2.82,1.0,1.06),'Soot',*B(2.65,3.55,2.15,2.85,1.0,1.1,.04),.03,80),(un(*[ell((2.92+.09*i,2.52+.05*(i%2),1.10),(.075,.08,.055)) for i in range(5)],k=.02),'Ember',(2.75,2.3,1.0),(3.45,2.8,1.22),.016,400),
 (un(counter(-3.2,1.45,1.18),dw_,shelf(-1.3,1.75,2.76,3.12,(.95,1.48,2.01),3,2.45),k=0),'WoodDark',*B(-4.25,1.95,1.0,3.15,0,2.5,.05),.023,5600),(df_,'Wood',*rackb(-3.75,2.72,3),.023,1500),(dh_,'Iron',*rackb(-3.75,2.72,3),.015,1300),
 (un(*[table(*t,.98,True,.68) for t in T3],k=0),'Wood',*spread([tarea(*t,True,L=1.05,W=.90) for t in T3]),.024,5600),
 (un(*[ware(*t,True) for t in T3],mug(-2.7,1.42,.96),mug(-2.45,1.5,.96),mug(.95,1.40,.96),*[pot((-1.1+.42*i,2.95,.97),(.95,1.15,.8,1.05)[i%4]) for i in range(7)],*[mug(-1.1+.28*i,2.95,1.50) for i in range(10)],k=0),'Clay',*B(-3.3,3.3,-1.75,3.1,.76,1.8,.04),.0135,9000),(un(*[loaf(*t,True) for t in T3],bump(ell((-.7,1.44,1.03),(.19,.14,.085)),lambda p:0*p[:,0]),k=0),'Bread',*B(-3.2,3.2,-.5,1.6,.78,1.12,.03),.018,450),
 (un(box((0,y4-.46,2.60),(.50,.032,.28),.02),box((0,y4-.32,2.96),(.05,.22,.03),.01),*[cone((x,y4-.46,2.86),(x,y4-.46,2.97),.010) for x in(-.03,.03)],k=0),'WoodDarkU',(-.65,-3.6,2.25),(.65,-2.9,3.05),.018,350),(un(lambda p:np.maximum(np.maximum(np.abs(p[:,0])-.105,np.abs(p[:,1]-y4+.50)-.012),np.abs(p[:,2]-2.60)-.13),ring(.15,y4-.50,2.60,.066,.015),k=.004),'HoneyU',(-.2,-3.5,2.42),(.3,-3.4,2.78),.009,500),lod=.24)

# ---------------------------------------------------------------- the school: letters on the board, benches, the stand of the teacher
def letters(x,y,z,s=1.): # А Б В and a sum
    S=[]; q=lambda a,b:S.append(cone((x+a[0]*s,y,z+a[1]*s),(x+b[0]*s,y,z+b[1]*s),.013*s))
    for a,b in(((-.50,.0),(-.38,.36)),((-.38,.36),(-.26,.0)),((-.45,.13),(-.31,.13)), ((-.10,.0),(-.10,.36)),((-.10,.36),(.08,.36)),((-.10,.19),(.04,.19)),((.04,.19),(.10,.10)),((.10,.10),(.04,.0)),((.04,.0),(-.10,.0)), ((.28,.0),(.28,.36)),((.28,.36),(.40,.34)),((.40,.34),(.42,.26)),((.42,.26),(.28,.19)),((.28,.19),(.44,.14)),((.44,.14),(.45,.05)),((.45,.05),(.28,.0)), ((-.48,-.16),(.46,-.16)),((-.48,-.28),(.18,-.28))): q(a,b)
    return un(*S,k=0)
def board(x,y,z,w=.72,h=.42): return (slab(x-w,x+w,y-.03,y,z-h,z+h),'Slate',*B(x-w,x+w,y-.03,y,z-h,z+h,.03),.013,120),(minus(slab(x-w-.06,x+w+.06,y-.05,y+.01,z-h-.06,z+h+.06,.01),slab(x-w,x+w,y-.2,y+.2,z-h,z+h)),'Wood',*B(x-w-.06,x+w+.06,y-.05,y+.01,z-h-.06,z+h+.06,.03),.016,500),(letters(x,y-.036,z-.02,1.15*w/.72),'Flour',(x-w,y-.07,z-h),(x+w,y,z+h),.0085,2600)
def stand(x,y): # the stand with an open book
    return (un(post(x,y,1.02,.045),box((x,y,.04),(.22,.20,.04),.015),box((x,y-.02,1.08),(.30,.20,.022),.01,R('X',18)),k=.01),'WoodDark',(x-.4,y-.35,-.03),(x+.4,y+.35,1.25),.018,500),(un(*[bump(box((x+s*.125,y-.02,1.125),(.12,.155,.016),.008,R('X',18)),lambda p:0*p[:,0]) for s in(-1,1)],k=.004),'Paper',(x-.3,y-.25,1.0),(x+.3,y+.25,1.28),.010,350)
bench_=lambda x,y,L:un(box((x,y,.36),(L,.14,.025),.01),*[box((x+a*(L-.18),y,.17),(.028,.12,.18),.01) for a in(-1,1)],k=.005)
desk_=lambda x,y,L:un(box((x,y,.60),(L,.17,.022),.01,R('X',6)),*[box((x+a*(L-.14),y,.29),(.028,.13,.30),.01) for a in(-1,1)],box((x,y+.05,.36),(L-.14,.02,.05),.008),k=.005)
bookp=lambda x,y:un(*[box((x+s*.062,y,.632),(.058,.080,.008),.004,R('X',6)) for s in(-1,1)],k=0)
def doorW(x,y,w=.55,h=1.95): b,f=door(w,h); return move(b,x,y+2.27),move(f,x,y+2.27)
# --- step one: beside the clerk, clay under thatch, 7 x 6.4
R1=[(0,-1.05,1.55),(0,-2.05,1.55)]
d1b,d1f=doorW(-1.55,1.0); w1a,w1s,w1g=win(-.0-2.55*0+2.62*0-.1+0,1.0,1.56,.0001) if False else win(2.65,1.0,1.55,.62)
prop('School1',(clay(un(slab(-3.1,3.1,1.0,3.05,-.02,2.6,.05),k=0)),'Lime',*B(-3.1,3.1,1.0,3.05,0,2.6),.05,1200),(clay(slab(-3.17,3.17,.93,3.12,-.03,.42,.05)),'Dado',*B(-3.2,3.2,.9,3.15,0,.45),.05,500),(un(d1f,w1a,k=0),'WoodDark',*B(-2.4,3.2,.5,1.05,0,2.35,.05),.021,1700),(d1b,'Wood',*B(-2.2,-.9,.7,1.05,0,2.1,.05),.016,900),(w1s,'Shutter',*B(2.0,3.3,.8,1.05,1.1,2.0,.05),.016,700),(w1g,'Glass',*B(2.2,3.1,.8,1.05,1.1,2.0,.05),.014,60),
 (un(*[tube([(x,-2.85,0),(x,-2.85,.35),(x,-2.85,.55),(x,-2.85,1.3),(x,-2.85,1.8),(x,-2.85,2.36)],[.095,.09,.064,.084,.062,.08]) for x in(-3.1,-1.05,1.05,3.1)],*[post(x,-.95,2.45,.075) for x in(-3.1,3.1)],box((0,-2.85,2.38),(3.35,.08,.08),.022),*[box((x,-.95,2.46),(.07,2.0,.07),.02) for x in(-3.1,3.1)],k=.012),'Wood',*B(-3.45,3.45,-3.0,1.1,0,2.6),.026,2400),
 (move(roof(3.95,3.70,2.28,5.05,1.45,'thatch',.28),0,.10),'Thatch',*B(-4.1,4.1,-3.8,4.0,1.9,5.3),.058,7500),(move(un(ridge(1.45,5.05,7),k=0),0,.10),'WoodU',*B(-1.6,1.6,-.5,.7,4.5,5.4),.022,700),
 *board(.75,1.0,1.55),*stand(-.72,.28),(un(*[bench_(*r) for r in R1],k=0),'Wood',*B(-1.65,1.65,-2.25,-.85,0,.45,.05),.018,1400),lod=.28)
# --- step two: the school of the brotherhood, white walls, shingles and a bell, 8 x 7
R2=[(s*1.42,y,1.02) for y in(-.85,-1.85,-2.85) for s in(-1,1)]
d2b,d2f=doorW(-2.35,1.05,.60,2.05); w2a,w2s,w2g=win(2.75,1.05,1.60,.80)
prop('School2',(plas(slab(-3.7,3.7,1.05,3.35,-.02,2.85,.05)),'White',*B(-3.7,3.7,1.05,3.35,0,2.85),.05,1300),(stone(slab(-3.80,3.80,.94,3.46,-.03,.48,.05)),'Stone',*B(-3.8,3.8,.9,3.5,0,.5),.045,900),(un(d2f,w2a,*[corner(x,y,2.85) for x in(-3.66,3.66) for y in(1.10,3.30)],k=0),'WoodDark',*B(-3.8,3.8,.5,3.45,0,2.9,.05),.026,2400),(d2b,'Wood',*B(-3.05,-1.65,.7,1.1,0,2.2,.05),.016,900),(w2s,'Blue',*B(1.9,3.65,.8,1.1,.95,2.25,.05),.017,900),(w2g,'Glass',*B(2.2,3.3,.8,1.1,1.0,2.2,.05),.014,60),
 (un(*[tube([(x,-3.55,0),(x,-3.55,.72),(x,-3.55,.80),(x,-3.55,1.30),(x,-3.55,1.72),(x,-3.55,1.82),(x,-3.55,2.40)],[.095,.095,.068,.102,.068,.10,.095]) for x in(-3.6,-1.3,1.3,3.6)],*[post(x,-1.25,2.62,.085) for x in(-3.62,3.62)],*[arc(a+.08,b-.08,-3.55,2.42,.44,0,.055) for a,b in((-3.6,-1.3),(-1.3,1.3),(1.3,3.6))],box((0,-3.55,2.46),(3.9,.09,.09),.022),*[box((x,-1.25,2.60),(.075,2.35,.075),.02) for x in(-3.62,3.62)],k=.01),'WoodDark',*B(-4.0,4.0,-3.75,1.2,0,2.8),.027,4200),
 (stone(slab(-3.85,3.85,-3.80,1.2,-.10,.045,.03)),'Stone',*B(-3.9,3.9,-3.85,1.25,-.1,.05),.06,800),(sroof(4.45,4.10,2.44,5.55,1.75,-.10),'Shake',*B(-4.5,4.5,-4.3,4.1,2.1,5.8),.056,9000),*bellhouse(0,-.10,5.35,.58),
 *board(.55,1.05,1.62,.86,.48),*stand(-1.0,.30),(un(*[bench_(*r) for r in R2],*[desk_(x,y+.44,L) for x,y,L in R2],k=0),'Wood',*B(-2.5,2.5,-3.05,-.2,0,.68,.05),.019,5200),(un(*[bookp(x+a,y+.42) for x,y,L in R2 for a in(-.5,.5)],k=0),'Paper',*B(-2.3,2.3,-2.55,-.3,.6,.66,.02),.011,900),lod=.26)
# --- step three: the college, 9.8 x 8.6, two floors behind an arcade
xs5=(-4.4,-2.64,-.88,.88,2.64,4.4); y5=-3.75; R3=[(s*1.60,y,1.20) for y in(-.45,-1.38,-2.31,-3.24+.06) for s in(-1,1)]
d3b,d3f=doorW(-3.0,1.35,.62,2.1); w3a,w3s,w3g=win(3.1,1.35,1.62,.86)
def lean(p): # tiles over the arcade
    y=p[:,1]; z=3.02+.30*(y+4.15); c=(y+4.15)/.30; i=np.floor(c); w=c-i; u=p[:,0]/.27+.5*(i%2); j=np.floor(u)
    d=(p[:,2]-z-.045*(1-w)-.012*hash2(i,j)+.012*np.clip((np.abs(u-j-.5)-.40)/.08,0,1)); d=np.maximum(d*.95,-(p[:,2]-z+.14)); return smax(d,smax(np.abs(p[:,0])-4.95,np.maximum(-4.16-y,y-1.42),.04),.05)
prop('School3',(plas(un(arcade(xs5,y5,.20,1.72,2.98,.20),swap(arcade((-3.60,-1.95,-.30,1.35),-4.42,.18,1.72,2.98,.12)),swap(arcade((-3.60,-1.95,-.30,1.35),4.42,.18,1.72,2.98,.12)),slab(-4.6,4.6,1.35,4.15,-.02,3.95,.04),k=0)),'White',*B(-4.65,4.65,-4.0,4.2,0,4.0),.042,8500),
 (un(vous(xs5,y5-.20,1.72,.20),*[box((x,y5-.02,.24),(.25,.25,.24),.03) for x in xs5],*[box((x,y5-.02,1.70),(.24,.24,.05),.015) for x in xs5],box((0,y5-.02,2.92),(4.68,.25,.06),.015),k=0),'Brick',*B(-4.75,4.75,-4.1,-3.4,0,3.0),.023,7000),(stone(slab(-4.8,4.8,-4.15,4.3,-.10,.055,.03)),'Rock',*B(-4.8,4.8,-4.2,4.35,-.1,.06),.065,1200),
 (un(d3f,w3a,k=0),'WoodDark',*B(-3.9,4.0,.8,1.4,0,2.4,.05),.022,2000),(d3b,'Wood',*B(-3.7,-2.3,1.0,1.4,0,2.3,.05),.016,900),(w3s,'Blue',*B(2.2,4.1,1.1,1.4,.95,2.3,.05),.018,900),(w3g,'Glass',*B(2.5,3.7,1.1,1.4,1.0,2.25,.05),.014,60),
 (lean,'Tile',*B(-5.0,5.0,-4.25,1.45,2.75,4.85),.046,6500),*upbox(-4.6,4.6,1.35,4.15,3.95,6.75,(-3.4,-1.7,0,1.7,3.4),(2.75,),5.75),
 (move(roof(5.15,1.98,6.52,8.55,3.6,'shake',.20),0,2.75),'Tile',*B(-5.2,5.2,.7,4.8,6.2,8.75),.054,8500),*bellhouse(0,2.75,8.30,.66,tall=1.5),(un(bch(-3.1,3.3,7.0,8.9,.28),bch(3.1,3.3,7.0,8.9,.28),k=0),'BrickU',*B(-3.5,3.5,2.9,3.7,6.9,9.0),.034,900),
 *board(.55,1.35,1.72,1.05,.56),*stand(-1.35,.62),(un(*[bench_(*r) for r in R3],*[desk_(x,y+.42,L) for x,y,L in R3],k=0),'Wood',*B(-2.85,2.85,-3.4,.2,0,.68,.05),.020,7000),(un(*[bookp(x+a,y+.40) for x,y,L in R3 for a in(-.6,.6)],k=0),'Paper',*B(-2.6,2.6,-2.9,.1,.6,.66,.02),.011,1200),lod=.24)

# ---------------------------------------------------------------- three hives of hollow logs on a bench of stone, 2.8 x 1.2
hv=(-.95,0,.95)
prop('Hive',(un(*[bump(cone((x,0,.42),(x,0,1.16),.26,.25),lambda p,x=x:-.012*np.abs(np.sin(np.arctan2(p[:,1],p[:,0]-x)*7+p[:,2]*2))) for x in hv],k=0),'Beam',(-1.35,-.35,.10),(1.35,.35,1.5),.024,2400),
 (un(*[move(roof(.42,.42,1.30,1.72,.02,'shake',.10),x,0) for x in hv],k=0),'Thatch',(-1.45,-.5,1.12),(1.45,.5,1.85),.026,1700),(un(*[box((x,-.262,.72+.16*k),(.075,.012,.013),.004) for x in hv for k in(0,1)],k=0),'Soot',(-1.15,-.3,.65),(1.15,-.24,.95),.010,300),(un(*[box((x,-.33,.66),(.13,.09,.012),.006) for x in hv],*[box((x,y,.09),(.10,.10,.09),.02) for x in(-1.2,-.4,.4,1.2) for y in(-.24,.24)],*[box((0,y,.215),(1.38,.11,.035),.012) for y in(-.24,0,.24)],k=0),'WoodDark',(-1.45,-.45,-.03),(1.45,.4,.72),.020,1300),
 (un(*[ell((x+dx,-.30+.0*dx,z),(.020,.014,.013)) for x,dx,z in((-.95,.10,.80),(-.95,-.05,.68),(0,.04,.90),(0,-.13,.70),(.95,.02,.69),(.95,.12,.88),(.5,-.0,1.05),(-.45,.02,1.15))],k=0),'Honey',(-1.2,-.36,.6),(1.2,-.24,1.2),.007,300),
 (un(*[tuft(-1.2+.4*i,-.52,.02,.26+.05*math.sin(i*2.1),6,.020,i) for i in range(7)],k=0),'LeafGreen',(-1.4,-.75,-.02),(1.4,-.3,.4),.018,900),(un(*[ell((-1.2+.4*i+.06*math.cos(k*2.4),-.55+.06*math.sin(k*2.4),.28+.03*k),(.034,.034,.026)) for i in range(7) for k in range(2)],k=0),'Violet',(-1.4,-.72,.2),(1.4,-.35,.42),.012,500),lod=.3)

# ---------------------------------------------------------------- the brewery: a copper over the fire, a mash tub, barrels, 3.6 x 2.4
hb=lambda p:np.maximum(np.maximum(np.hypot(p[:,0]+.85,p[:,1]-.18)-.72+.05*p[:,2],np.abs(p[:,2]-.38)-.40),-un(cone((-.85,.18,.5),(-.85,.18,1.2),.50),move(arch(.26,.26,-2,.2),-.85,0),k=0)(p))
prop('Brew',(bump(hb,lambda p:-.010*(np.abs(np.sin(p[:,2]*np.pi/.13))<.16)-.008*(np.abs(np.sin(np.arctan2(p[:,1]-.18,p[:,0]+.85)*9+np.floor(p[:,2]/.13)*1.57))<.10)),'Brick',(-1.7,-.65,-.05),(0,1.0,.85),.024,3000),(un(*[ell((-1.02+.085*i,-.22+.06*(i%2),.12),(.07,.08,.055)) for i in range(5)],k=.02),'Ember',(-1.2,-.4,.02),(-.5,0,.25),.016,400),(un(*[cone((-1.1+.12*i,-.75,.07+.03*(i%2)),(-1.02+.09*i,-.20,.09),.045) for i in range(4)],k=0),'Log',(-1.25,-.9,0),(-.5,0,.25),.016,400),
 (un(cut(loft([(.48,-.85,.18,.30,.30),(.62,-.85,.18,.50,.50),(.85,-.85,.18,.56,.56),(1.05,-.85,.18,.50,.50),(1.12,-.85,.18,.56,.56)]),loft([(.60,-.85,.18,.26,.26),(.75,-.85,.18,.47,.47),(1.2,-.85,.18,.47,.47)]),k=.006),*[ring(-.85+s*.60,.18,.95,.09,.016,1) for s in(-1,1)],k=.004),'Bronze',(-1.65,-.5,.42),(0,.85,1.2),.018,1600),(disk(-.85,.18,.98,.47,.012),'Brew',(-1.4,-.4,.93),(-.3,.75,1.03),.03,80),(bump(disk(-.85,.18,1.0,.38,.02),lambda p:.02*np.sin(p[:,0]*21)*np.sin(p[:,1]*19)),'Cream',(-1.3,-.3,.96),(-.4,.7,1.06),.02,300),
 (un(cone((-1.10,-.05,1.0),(-.45,.60,1.75),.024),tub(.55,.35,.46,.72),k=0),'Wood',(-1.2,-.2,-.03),(1.15,.95,1.8),.022,1500),(un(*hoops(.55,.35,.46,.72,(.14,.58)),k=0),'Iron',(0,-.2,.05),(1.15,.95,.68),.014,600),(bump(disk(.55,.35,.60,.44,.02),lambda p:.012*np.sin(p[:,0]*31)*np.sin(p[:,1]*29)),'Straw',(.05,-.15,.55),(1.05,.85,.66),.022,300),
 (un(staves(barrel(1.48,.52,.78),1.48,.52),staves(barrel(1.42,-.36,.62),1.42,-.36),k=0),'Wood',(1.05,-.75,-.03),(1.9,.9,.76),.021,1100),(un(*bands(1.48,.52,.78),*bands(1.42,-.36,.62),k=0),'Iron',(1.05,-.75,-.03),(1.9,.9,.76),.014,1100),(un(sack_(.42,-.62,.24,.52),sack_(.86,-.60,.21,.46),k=0),'Sack',(.1,-.95,-.03),(1.15,-.3,.65),.022,600),lod=.3)

if ARGS and ARGS[0]=='check': # which surfaces find nothing in their box
    for n in PR:
        if len(ARGS)>1 and n not in ARGS: continue
        for f,mat,lo,hi,vox,*_ in PR[n]['subs']:
            try: mesh(f,lo,hi,vox)
            except AssertionError: print('PART EMPTY',n,mat,lo,hi,vox)
        print('PART checked',n)
    sys.stdout.flush(); sys.exit()
VN=dict(shop=['Shop1','Shop2','Shop3'],tavern=['Tavern1','Tavern2','Tavern3'],school=['School1','School2','School3'],small=['Hive','Brew']+['Ware%d'%i for i in range(1,7)])
def mk(n): b=build(n,1.); b.vertex_groups.clear(); print('PART',n,len(b.data.polygons),[round(x,2) for x in b.dimensions]); return b
if ARGS and ARGS[0] in VN:
    stage.__globals__['RES']=(1900,800); obs=[]; x=0
    for n in VN[ARGS[0]]:
        b=mk(n); lo=min(v.co.x for v in b.data.vertices); hi=max(v.co.x for v in b.data.vertices); b.location.x=x-lo; x+=hi-lo+.9; obs.append(b)
    H=max(v.co.z for o in obs for v in o.data.vertices)
    stage(obs,{'':((x*.42,-x*1.25,x*.33),(x/2,0,H*.36),40)},'v-n-'+ARGS[0]); sys.exit()
if ARGS and ARGS[0]=='icons':
    want=dict(b_Hive='Hive',b_Brew='Brew',**{'b_%s%s'%(k,i if i>1 else ''):'%s%d'%(k,i) for k in('Shop','Tavern','School') for i in(1,2,3)})
    sc=bpy.context.scene; sc.render.film_transparent=True; stage.__globals__['RES']=(256,256); stage.__globals__['OUT']=TEX+'icons/'
    for icon,name in want.items():
        if len(ARGS)>1 and icon not in ARGS: continue
        for o in list(bpy.data.objects): bpy.data.objects.remove(o)
        o=mk(name); bpy.context.view_layer.update()
        P0=np.array([v.co for v in o.data.vertices]); lo,hi=P0.min(0),P0.max(0); mid=(lo+hi)/2; d=V(.48,-1,.40); d/=np.linalg.norm(d)
        u=np.cross(V(0,0,1),d); u/=np.linalg.norm(u); w=np.cross(d,u); q=P0-mid; half_=max(np.abs(q@u).max(),np.abs(q@w).max()); far_=half_*1.12/math.tan(math.radians(14))
        mid=mid+w*((q@w).max()+(q@w).min())/2
        stage([o],{'':(tuple(mid+d*(far_+half_*.4)),tuple(mid),18/math.tan(math.radians(14)))},icon)
    sys.exit()
# The whole takes half an hour in one process, so vn.sh makes the parts side by side: part <file> names..., then join <files...>
if ARGS and ARGS[0]=='part':
    for n in ARGS[2:]:
        mk(n)
        if LOD[n]: b=build(n,LOD[n]); b.vertex_groups.clear(); b.name=n+'_far'; b.data.name=b.name
    for o in list(bpy.data.objects):
        if o.type!='MESH' or o.name.replace('_far','') not in ARGS[2:]: bpy.data.objects.remove(o)
    bpy.ops.wm.save_as_mainfile(filepath=ARGS[1]); print('PART saved',ARGS[1]); sys.stdout.flush(); sys.exit()
if ARGS and ARGS[0]=='join':
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    for f in ARGS[1:]:
        with bpy.data.libraries.load(f) as (have,want): want.objects=list(have.objects)
        for o in want.objects: bpy.context.scene.collection.objects.link(o)
    for o in bpy.data.objects: # the parts bring copies of the same surfaces: Wood.001 is Wood
        for t in o.material_slots:
            k=t.material.name.split('.')[0]
            if k in COLORS: t.material=bpy.data.materials[k]
    print('PART missing',[n for n in PR if n not in bpy.data.objects or LOD[n] and n+'_far' not in bpy.data.objects])
    bpy.ops.export_scene.fbx(filepath=TEX+'Venues.fbx',object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='OFF',bake_anim=False,path_mode='STRIP',bake_space_transform=True)
    json.dump(COLORS,open(TEX+'venues.json','w'),indent=1); print('PART done'); sys.stdout.flush(); sys.exit()
exec('sc=bpy.context.scene; RES='+_T.split('\nsc=bpy.context.scene; RES=')[1].replace('Folk.fbx','Venues.fbx').replace('folk.json','venues.json'))
