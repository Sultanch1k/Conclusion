"""Post stations of the five countries (block 58): an office open to the street with a counter, letters and a map, and three stalls for horses under one roof. 12.6 x 6.4.
blender -b --factory-startup -P station.py -- [preview names]   (writes out/Station.fbx, station.json).   The front looks to -Y, the office is on the left, the stalls on the right.
Surfaces that end with U and roofs step out of sight when somebody stands under them.   [ПРОПОЗИЦІЯ] The buildings are ours."""
import os
_S=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'venues.py'),encoding='utf8').read()
exec(_S.split('\n# ---------------------------------------------------------------- goods for the shelves')[0])
_L=_S.split('\n'); exec('\n'.join(_L[next(i for i,l in enumerate(_L) if l.startswith('sroof=')):next(i for i,l in enumerate(_L) if l.startswith('bch='))+1]))
PR.clear(); LOD.clear()
def build(name,lod=1.):
    def room(full,p,nn,*a): s_=_soil(full,p,nn,*a); return np.where(np.abs(nn[:,2])<.35,.68+.32*s_,s_)
    _made.__globals__['ao']=room
    try: return _made(name,lod)
    finally: _made.__globals__['ao']=_soil
for m,c in dict(Teal='2F8F86',Sand='E3CFA4',Reed='B79B5E',Gilt='D9A437',Carpet='8C2433',Pole='6F5236').items():
    for n in(m,m+'U'):
        COLORS[n]=c
        if n not in bpy.data.materials: material(n,hexc(c),RAMP)
W=6.2; Y0,Y1=-2.9,2.9; PW=-.15                     # half of the width, the front, the back, the wall between the office and the stalls
back=slab(-W,W,Y1-.2,Y1,-.02,2.95,.04); ends=[slab(x-.1,x+.1,Y0+1.6,Y1,-.02,2.95,.04) for x in(-W+.1,W-.1)]; mid=slab(PW-.09,PW+.09,-1.2,Y1,-.02,2.95,.03)
shellw=un(back,*ends,mid,k=0); WB=B(-W,W,Y0+1.5,Y1,0,2.95)
# the office: counter, pigeonholes with letters, a map of the roads, a strong box
office=[(un(counter(-5.3,-2.2,-.15),shelf(-3.6,-.75,2.28,2.66,(.55,.98,1.41,1.84),5,2.1),k=0),'Wood',*B(-5.5,-.6,-.4,2.75,0,2.2,.05),.022,5200),
 (un(*[box((-3.25+.57*i,2.44,(.63,1.06,1.49)[j]),(.15,.12,.035+.012*((i+j)%3)),.008) for i in range(5) for j in range(3) if (i*3+j)%4],box((-2.3,.10,.985),(.24,.17,.018),.006),box((-4.2,.05,.995),(.17,.12,.03),.006),slab(-5.55,-4.05,2.655,2.69,1.05,2.10),k=0),'Paper',*B(-5.6,-.7,-.2,2.7,.5,2.2,.05),.014,2600),
 (minus(slab(-5.63,-3.97,2.63,2.70,.97,2.18,.01),slab(-5.53,-4.07,2.3,2.9,1.07,2.08)),'WoodDark',*B(-5.65,-3.95,2.6,2.7,.95,2.2,.05),.018,500),
 (un(*[cone((a,2.645,b),(c,2.645,d),.012) for a,b,c,d in((-5.4,1.2,-5.0,1.55),(-5.0,1.55,-4.55,1.45),(-4.55,1.45,-4.2,1.9),(-5.0,1.55,-5.15,1.95))],*[ell((a,2.64,b),(.035,.018,.035)) for a,b in((-5.4,1.2),(-5.0,1.55),(-4.55,1.45),(-4.2,1.9),(-5.15,1.95))],*[ell((x,.02,1.035),(.030,.030,.014)) for x in(-4.25,-4.12)],k=0),'Crimson',*B(-5.5,-4.0,-.1,2.7,.95,2.0,.05),.010,900),
 (un(loft([(0,-5.55,1.6,.34,.24),(.38,-5.55,1.6,.36,.26),(.52,-5.55,1.6,.30,.20),(.60,-5.55,1.6,.16,.10)]),k=0),'WoodDark',*B(-5.95,-5.15,1.3,1.9,0,.65,.05),.022,600)]
# the stalls: dividers, mangers with hay, a trough at the front
stalls=[(un(*[plank(x-.05,x+.05,-.9,2.65,.10,1.25,9,1) for x in(2.0,4.1)],*[post(x,-.95,1.5,.075) for x in(2.0,4.1)],*[un(slab(x-.85,x+.85,2.0,2.06,.42,.92,.01),slab(x-.85,x+.85,2.0,2.68,.40,.46,.01),*[slab(x+s*.85-.04,x+s*.85+.04,2.0,2.68,0,.92,.01) for s in(-1,1)],k=0) for x in(.95,3.05,5.1)],k=0),'Wood',*B(0,6.1,-1.1,2.75,0,1.6,.05),.026,4600),
 (un(*[bump(ell((x,2.36,.82),(.78,.27,.26)),lambda p:.030*np.sin(p[:,0]*31+p[:,2]*9)*np.sin(p[:,1]*27+p[:,2]*19)) for x in(.95,3.05,5.1)],bump(slab(.05,6.0,-.6,1.95,-.05,.045,.03),lambda p:.022*np.sin(p[:,0]*23)*np.sin(p[:,1]*27)),k=0),'Straw',*B(0,6.1,-.7,2.7,-.05,1.15,.05),.036,4200),
 (un(*[ring(x,2.66,1.75,.085,.018) for x in(.55,.80,3.0)],*[cone((x,2.66,1.72),(x,2.55,1.70),.02) for x in(1.5,3.5,5.2)],*[ring(x,2.54,1.45,.20,.022) for x in(1.5,5.2)],k=0),'Iron',*B(.3,5.6,2.4,2.7,1.1,2.0,.05),.014,1000)]
def sign(x,y,z,m='HoneyU'): # a post horn on a board
    return ((un(box((x,y,z),(.50,.03,.30),.02),box((x,y,z+.33),(.56,.05,.035),.01),*[cone((x+s*.4,y,z+.34),(x+s*.4,y+.05,z+.62),.012) for s in(-1,1)],k=0),'WoodDarkU',*B(x-.6,x+.6,y-.05,y+.1,z-.3,z+.65,.04),.018,420),
     (un(lambda p:np.maximum(np.abs(np.hypot(np.hypot(p[:,0]-x,(p[:,2]-z))-.14,p[:,1]-y+.05))-.030,-1+0*p[:,0]),cone((x+.06,y-.05,z-.135),(x+.36,y-.05,z-.10),.030,.085),cone((x-.04,y-.05,z-.14),(x-.30,y-.05,z-.02),.022,.014),k=.006),m,*B(x-.35,x+.45,y-.16,y+.03,z-.25,z+.2,.03),.011,900))
floor=lambda m='Stone':(stone(slab(-W-.15,W+.15,Y0-.15,Y1+.12,-.12,.045,.03)),m,*B(-W-.2,W+.2,Y0-.2,Y1+.2,-.12,.05),.07,1300)
def posts_(xs,y,z=2.72,r=.10): return [tube([(x,y,0),(x,y,.50),(x,y,.62),(x,y,1.25),(x,y,1.78),(x,y,1.90),(x,y,z)],[r,r,r*.68,r*1.08,r*.68,r,r]) for x in xs]
X5=(-6.05,-3.15,-.15,2.0,4.1,6.05)
beams=un(box((0,Y0+.1,2.84),(W+.15,.11,.11),.025),*[box((x,-.6,2.90),(.09,2.3,.09),.02) for x in(-6.05,-.15,6.05)],k=.01)

# ---- the regiment: white clay, turned posts, straw
prop('Station_Host',(clay(shellw),'Lime',*WB,.055,3400),(clay(un(slab(-W-.06,W+.06,Y1-.26,Y1+.06,-.03,.45,.05),*[slab(x-.16,x+.16,Y0+1.55,Y1+.05,-.03,.45,.05) for x in(-W+.1,W-.1)],k=0)),'Dado',*B(-W,W,Y0+1.5,Y1,0,.5),.06,900),
 (un(*posts_(X5,Y0+.1),beams,k=0),'WoodDark',*B(-W-.1,W+.1,Y0,1.8,0,3.0),.028,6000),(un(*[arc(a+.08,b-.08,Y0+.1,2.80,.42,0,.05) for a,b in zip(X5,X5[1:])],k=0),'WoodDarkU',*B(-W,W,Y0,Y0+.2,2.2,2.8),.028,1800),
 (roof(W+.75,Y1+.85,2.62,5.75,4.3,'thatch',.30),'Thatch',*B(-W-.9,W+.9,Y0-1,Y1+1,2.3,6.0),.070,13000),(un(ridge(4.3,5.75,15),k=0),'WoodU',*B(-4.5,4.5,-.6,.6,5.2,6.2),.030,1500),
 (un(*[cone((s*5.0-.0,Y0-.12,0),(s*5.0,Y0-.12,0),.0) if False else box((x,Y0-.02,1.86),(.17,.014,.48),.01) for s,x in((0,-3.15),(0,-.15))],k=0),'Crimson',*B(-3.4,.1,Y0-.1,Y0+.05,1.3,2.4,.04),.018,240),(un(*[box((x,Y0-.04,1.95),(.085,.010,.085),.004,R('Y',45)) for x in(-3.15,-.15)],k=0),'Gilt',*B(-3.4,.1,Y0-.1,Y0,1.8,2.1,.04),.011,160),
 *sign(-4.6,Y0-.35,2.28),*office,*stalls,floor('Sand'),lod=.24)

# ---- the yam of the tsar: heavy logs, steep shingles, a tent with a small gilt ball, a painted front
prop('Station_Tsar',(logs_(shellw),'Beam',*WB,.040,6500),(un(*[corner(x,y,3.0) for x in(-W+.05,W-.05) for y in(Y0+1.7,Y1-.05)],*[bump(post(x,Y0+.1,2.8,.15),lambda p:.03*np.sin(p[:,2]*9)) for x in X5],beams,k=0),'WoodDark',*B(-W-.1,W+.1,Y0,Y1+.1,0,3.05),.032,5200),
 (un(*[arc(a+.10,b-.10,Y0+.1,2.80,.62,0,.06) for a,b in zip(X5,X5[1:])],k=0),'CrimsonU',*B(-W,W,Y0,Y0+.2,1.9,2.8),.026,2400),(un(*[ell((-6.0+.5*i,Y0-.02,2.90),(.10,.035,.10)) for i in range(25)],k=0),'GiltU',*B(-6.2,6.2,Y0-.1,Y0+.05,2.75,3.05,.04),.020,1500),
 (sroof(W+.65,Y1+.80,2.80,6.30,4.9,.15),'Shake',*B(-W-.8,W+.8,Y0-.95,Y1+.95,2.4,6.5),.068,14000),
 (un(*[box((-3.15+a*.72,-.2+b*.72,5.9),(.08,.08,.85),.02) for a in(-1,1) for b in(-1,1)],*[box((-3.15,-.2+b*.72,z),(.82,.07,.07),.015) for b in(-1,1) for z in(6.0,6.72)],*[box((-3.15+a*.72,-.2,z),(.07,.82,.07),.015) for a in(-1,1) for z in(6.0,6.72)],k=0),'WoodDarkU',*B(-4.1,-2.2,-1.1,.7,5.0,6.85),.032,1400),
 (loft([(6.72,-3.15,-.2,1.10,1.10),(6.95,-3.15,-.2,.95,.95),(8.9,-3.15,-.2,.14,.14),(9.0,-3.15,-.2,.10,.10)]),'GreenRoof',*B(-4.35,-1.95,-1.4,1.0,6.65,9.05),.045,1300),(un(ell((-3.15,-.2,9.18),(.24,.24,.22)),cone((-3.15,-.2,9.3),(-3.15,-.2,9.85),.05,.012),k=.04),'GiltU',*B(-3.45,-2.85,-.5,.1,8.9,9.9,.04),.025,500),
 *sign(-4.6,Y0-.35,2.20),*office,*stalls,floor('Stone'),lod=.24)

# ---- the royal post: an arcade of brick and plaster under tiles
XC=(-6.0,-3.1,-.15,2.9,6.0)
prop('Station_Crown',(plas(un(shellw,arcade(XC,Y0+.25,.24,1.50,3.05,.24),k=0)),'White',*B(-W,W,Y0-.05,Y1,0,3.08),.046,9000),(un(vous(XC,Y0+.0,1.50,.24,t=.07),*[box((x,Y0+.23,.24),(.32,.28,.24),.03) for x in XC],*[box((x,Y0+.23,1.48),(.31,.27,.05),.015) for x in XC],k=0),'Brick',*B(-W-.2,W+.2,Y0-.2,Y0+.6,0,3.0),.028,8000),
 (sroof(W+.60,Y1+.65,3.0,5.85,4.6,.12),'Tile',*B(-W-.75,W+.75,Y0-.8,Y1+.8,2.65,6.05),.064,14000),(un(bch(-4.6,1.2,4.2,6.6,.34),bch(4.4,1.0,4.3,6.3,.28),k=0),'BrickU',*B(-5.1,4.9,.6,1.7,4.1,6.8),.040,1200),(box((0,Y0+.02,3.05),(W+.1,.08,.07),.02),'WoodDarkU',*B(-W-.2,W+.2,Y0-.1,Y0+.15,2.95,3.15),.03,300),
 (un(*[box((x,Y0-.08,2.02),(.17,.014,.55),.01) for x in(-3.1,-.15)],k=0),'Crimson',*B(-3.4,.1,Y0-.15,Y0,1.4,2.7,.04),.018,240),*sign(-4.55,Y0-.35,2.30),*office,*stalls,floor('Rock'),lod=.22)

# ---- the caravanserai: pointed arches, a flat roof with a parapet, domes the colour of the sea
def parch(w,s,y0,y1): r=w*1.35; return lambda p:np.maximum(np.where(p[:,2]>s,np.hypot(np.abs(p[:,0])+r-w,p[:,2]-s)-r,np.abs(p[:,0])-w),np.maximum(y0-p[:,1],p[:,1]-y1))
front=slab(-W,W,Y0,Y0+.42,-.02,3.55,.04)
for a,b in zip(XC,XC[1:]): front=minus(front,move(parch((b-a)/2-.26,1.45,Y0-1,Y0+1),(a+b)/2,0))
def frame_(a,b): f=parch((b-a)/2-.14,1.45,Y0-.05,Y0+.06); g=parch((b-a)/2-.26,1.45,Y0-1,Y0+1); return move(lambda p:np.maximum(np.maximum(f(p),-g(p)),.02-p[:,2]),(a+b)/2,0)
dome=lambda x,y,z,r:loft([(z,x,y,r,r),(z+r*.30,x,y,r*1.02,r*1.02),(z+r*.62,x,y,r*.88,r*.88),(z+r*.95,x,y,r*.55,r*.55),(z+r*1.15,x,y,r*.18,r*.18),(z+r*1.28,x,y,.03,.03)])
prop('Station_Khan',(plas(un(shellw,front,k=0)),'Lime',*B(-W,W,Y0-.05,Y1,0,3.6),.046,10000),(un(*[frame_(a,b) for a,b in zip(XC,XC[1:])],box((0,Y0,3.30),(W+.04,.05,.10),.01),k=0),'Teal',*B(-W-.1,W+.1,Y0-.1,Y0+.1,0,3.5),.026,5200),
 (un(slab(-W-.1,W+.1,Y0+.1,Y1+.1,2.95,3.15,.03),*[slab(-W-.05,W+.05,y-.1,y+.1,3.1,3.62,.03) for y in(Y1,)],*[slab(x-.1,x+.1,Y0,Y1,3.1,3.62,.03) for x in(-W+.05,W-.05)],*[cone((x,y,3.5),(x,y,4.25),.19,.15) for x in(-W+.1,W-.1) for y in(Y0+.2,Y1-.1)],loft([(3.0,-3.1,0,1.62,1.62),(3.95,-3.1,0,1.62,1.62)]),loft([(3.0,2.9,0,1.12,1.12),(3.65,2.9,0,1.12,1.12)]),k=.01),'CreamU',*B(-W-.2,W+.2,Y0-.1,Y1+.2,2.9,4.3),.055,5200),
 (un(dome(-3.1,0,3.92,1.66),dome(2.9,0,3.62,1.15),*[dome(x,y,4.22,.24) for x in(-W+.1,W-.1) for y in(Y0+.2,Y1-.1)],k=0),'TealU',*B(-W-.3,W+.3,Y0-.2,Y1+.3,3.55,6.2),.048,5200),(un(*[cone((x,0,z),(x,0,z+.55),.045,.012) for x,z in((-3.1,5.95),(2.9,5.05))],*[ell((x,0,z+.12),(.10,.10,.10)) for x,z in((-3.1,5.95),(2.9,5.05))],k=.02),'GiltU',*B(-3.3,3.1,-.2,.2,4.9,6.6,.04),.022,500),
 (slab(-5.5,-1.2,-2.0,-.45,.04,.100,.01),'Carpet',*B(-5.6,-1.1,-2.1,-.4,.0,.13,.03),.03,300),(un(*[slab(-5.4+.0*i,-1.3,y-.035,y+.035,.08,.120,.005) for i,y in enumerate((-1.88,-.57))],*[box((-4.9+.78*i,-1.22,.106),(.17,.17,.014),.004,R('Z',45)) for i in range(5)],k=0),'Gilt',*B(-5.6,-1.1,-2.1,-.4,.05,.15,.03),.016,900),
 *office,*stalls,floor('Sand'),lod=.22)

# ---- the ferry post of the Sich: a wall of standing trunks, reeds, a lookout over the river, oars
pal=lambda x0,x1,y,h:[cone((x0+(x1-x0)*(i+.5)/n,y,0),(x0+(x1-x0)*(i+.5)/n,y,h+.10*((i*7)%3)),.135,.115) for n in[max(1,round(abs(x1-x0)/.25))] for i in range(n)]
paly=lambda y0,y1,x,h:[cone((x,y0+(y1-y0)*(i+.5)/n,0),(x,y0+(y1-y0)*(i+.5)/n,h),.135,.115) for n in[round((y1-y0)/.25)] for i in range(n)]
prop('Station_Free',(un(*pal(-W,W,Y1-.1,2.75),k=.01),'Pole',*B(-W,W,Y1-.3,Y1+.1,0,3.05),.042,5200),(un(*paly(Y0+1.6,Y1,-W+.1,2.8),*paly(Y0+1.6,Y1,W-.1,2.8),*paly(-1.2,Y1,PW,2.8),k=.01),'Pole',*B(-W,W,Y0+1.5,Y1,0,2.95),.046,5600),
 (un(*[bump(post(x,Y0+.1,2.78,.13),lambda p:.02*np.sin(p[:,2]*5+p[:,0])) for x in X5],beams,*[cone((x,Y0+.1,2.0),(x+s*.55,Y0+.1,2.75),.06) for x in X5 for s in(-1,1) if abs(x+s*.55)<W],k=.02),'WoodDark',*B(-W-.2,W+.2,Y0,1.8,0,3.05),.032,5200),
 (roof(W+.75,Y1+.85,2.62,5.45,4.5,'thatch',.28),'Thatch',*B(-W-.9,W+.9,Y0-1,Y1+1,2.3,5.8),.070,13000),
 (un(*[cone((4.3+a*.95,b*.95,3.4),(4.3+a*.75,b*.75,8.05),.10,.08) for a in(-1,1) for b in(-1,1)],slab(3.2,5.4,-1.1,1.1,6.15,6.27,.02),*[box((4.3,b*.95,z),(1.05,.05,.05),.015) for b in(-1,1) for z in(6.65,7.05)],*[box((4.3+a*.95,0,z),(.05,1.05,.05),.015) for a in(-1,1) for z in(6.65,7.05)],k=.01),'WoodU',*B(3.0,5.6,-1.3,1.3,3.3,8.2),.036,3000),
 (both_(move(roof(1.35,1.35,7.85,9.0,.15,'thatch',.20),4.3,0),box((4.3,0,8.4),(1.75,1.75,1.1),.02)),'Thatch',*B(2.8,5.8,-1.5,1.5,7.5,9.2),.055,2200),
 (un(*[un(cone((-.15-s*1.1,Y0-.10-.05*s,1.0),(-.15+s*1.1,Y0-.10-.05*s,2.75),.030),box((-.15+s*1.28,Y0-.10-.05*s,2.95),(.13,.022,.26),.02,R('Y',s*32)),k=.01) for s in(-1,1)],k=0),'WoodU',*B(-1.9,1.6,Y0-.35,Y0+.05,.9,3.3,.04),.020,1600),
 *sign(-4.6,Y0-.35,2.24),*office,*stalls,floor('Sand'),lod=.24)

_E=_T.split('\nsc=bpy.context.scene; RES=')[1] if '_T' in globals() else open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'folk.py'),encoding='utf8').read().split('\nsc=bpy.context.scene; RES=')[1]
exec('sc=bpy.context.scene; RES='+_E.replace('Folk.fbx','Station.fbx').replace('folk.json','station.json').replace('+.35','+1.2'))
