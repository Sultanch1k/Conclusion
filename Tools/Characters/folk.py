"""Workplaces of the settlement (block 28): the open smithy, the inn yard, the furrier's frames, the miller's sacks, the herb garden and small things of the square.
blender -b --factory-startup -P folk.py -- [preview names]   (writes out/Folk.fbx, folk.json).   The front of everything looks to -Y, as in house.py."""
import sys,os
ARGS=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE); sys.argv=['x','--']
exec(open(os.path.join(HERE,'house.py'),encoding='utf8').read().split('\ndef clear():')[0].replace("ARGS=sys.argv","_A=sys.argv"))
PR.clear(); LOD.clear()
def prop(n,*subs,lod=.3): P.part(n,['Hips'],*[tuple(s)+(None,None) for s in subs],slot='Prop'); LOD[n]=lod
NEW2=dict(Water='4F6B70',Brew='6B4630',HideA='C49A6C',HideB='A9764A',Herb='7E9A5A',HerbDry='A8A060',Flour='F2ECDC',Sack='D6C49C',Violet='7C6AA0',Yellow='DDB43E',Hot='F08A3C')
for m,c in NEW2.items():
    COLORS[m]=c
    if m not in bpy.data.materials: material(m,hexc(c),RAMP)
ring=lambda x,y,z,r,t,ax=1:(lambda p,o=[i for i in range(3) if i!=ax],c=(x,y,z):np.hypot(np.hypot(p[:,o[0]]-c[o[0]],p[:,o[1]]-c[o[1]])-r,p[:,ax]-c[ax])-t)
tub=lambda x,y,r,h,w=.035:(lambda p:np.maximum(np.maximum(np.abs(np.hypot(p[:,0]-x,p[:,1]-y)-(r+.10*r*np.clip(p[:,2]/h,0,1))+w)-w-.006*(np.abs(np.sin(np.arctan2(p[:,1]-y,p[:,0]-x)*9))<.14)*-1,p[:,2]-h),-p[:,2]))
hoops=lambda x,y,r,h,zs:[(lambda p,z=z:np.maximum(np.abs(np.hypot(p[:,0]-x,p[:,1]-y)-(r+.10*r*z/h)-.006)-.012,np.abs(p[:,2]-z)-.022)) for z in zs]
disk=lambda x,y,z,r,t:(lambda p:np.maximum(np.hypot(p[:,0]-x,p[:,1]-y)-r,np.abs(p[:,2]-z)-t))
post=lambda x,y,h,r=.10:box((x,y,h/2),(r,r,h/2),.03)
plank=lambda x0,x1,y0,y1,z0,z1,n,ax=0:un(*[slab(*((x0+(x1-x0)*i/n+.006,x0+(x1-x0)*(i+1)/n-.006,y0,y1) if ax==0 else (x0,x1,y0+(y1-y0)*i/n+.006,y0+(y1-y0)*(i+1)/n-.006)),z0+.008*(i%2),z1-.012*(i%3),.010) for i in range(n)],k=0)

# ---------------------------------------------------------------- the smithy, open to the front, 5.4 x 4.8
SX,SY=2.45,2.05
prop('Smithy',(un(*[post(x,y,2.42,.105) for x in(-SX,SX) for y in(-SY,SY)],post(0,SY,2.42,.09),*[box((0,y,2.44),(SX+.16,.10,.10),.03) for y in(-SY,SY)],*[box((x,0,2.44),(.10,SY+.16,.10),.03) for x in(-SX,SX)],
   *[cone((x+s*.03,y,1.75),(x+s*.62,y,2.38),.055) for x in(-SX,SX) for y in(-SY,SY) for s in(-1 if x>0 else 1,)],k=.02),'WoodDark',*bx(2.75,2.35,-.03,2.6),.032,2600),
 (roof(3.05,2.72,2.42,4.05,1.55,'shake',.27),'Shingle',*bx(3.55,3.25,2.0,4.3),.038,9000),
 (un(plank(-2.36,2.36,SY-.03,SY+.03,.05,1.52,16),plank(SX-.03,SX+.03,-.35,SY-.1,.05,1.25,9,1),k=0),'Wood',*bx(2.55,2.2,0,1.6),.030,1700),
 (minus(bump(un(slab(-1.95,-.35,.62,1.86,0,.80,.06),slab(-1.90,-.40,1.55,1.90,.7,1.9,.06),chim(-1.15,1.55,1.7,4.75,.30),k=.10),lump(.018,2.2)),ell((-1.15,1.02,.86),(.44,.34,.15))),'Stone',(-2.1,.5,-.05),(-.2,2.1,4.95),.045,4200),
 (bump(minus(loft([(1.45,-1.15,1.22,.78,.62),(1.62,-1.15,1.24,.74,.60),(2.1,-1.15,1.45,.42,.38),(2.5,-1.15,1.55,.32,.32)]),loft([(1.2,-1.15,1.22,.70,.54),(1.60,-1.15,1.24,.66,.52),(2.0,-1.15,1.42,.34,.30)])),lump(.010,2)),'Lime',(-2.05,.5,1.4),(-.25,2.05,2.6),.036,1200),
 (bump(ell((-1.15,1.02,.80),(.42,.32,.10)),lambda p:.02*np.sin(p[:,0]*31)*np.sin(p[:,1]*37)),'Soot',(-1.7,.6,.7),(-.6,1.5,.95),.026,600),
 (un(*[ell((-1.15+.16*np.cos(a),1.02+.12*np.sin(a),.885),(.09,.08,.05)) for a in np.arange(5)*1.26],ell((-1.15,1.02,.90),(.12,.10,.06)),k=.02),'Ember',(-1.5,.75,.8),(-.8,1.3,1.0),.018,400),
 # bellows beside the fire, a trough with water, a heap of coal
 (un(loft([(-.02,0,0,.05,.05),(.10,0,0,.34,.13),(.62,0,0,.40,.16),(.92,0,0,.30,.12)]),k=0) and (lambda p:np.maximum(np.hypot((p[:,1]-1.18)/.34,np.clip(np.abs(p[:,0]-.42)-.30,0,None)/.34)*.34-.34,np.abs(p[:,2]-.92)-.035-.13*np.clip((p[:,0]+.05)/.8,0,1)*(1+.18*np.sign(np.sin(p[:,2]*62))))),'Leather' if 'Leather' in COLORS else 'Fur',(-.4,.7,.6),(1.2,1.6,1.25),.022,1200),
 (un(slab(-.02,1.06,.92,1.44,1.07,1.10,.01),slab(-.02,1.06,.92,1.44,.735,.765,.01),*[box((x,y,.38),(.04,.04,.38),.012) for x in(.08,.98) for y in(.96,1.40)],cone((.95,1.18,1.12),(1.5,1.18,1.62),.028),cone((1.42,1.18,0),(1.42,1.18,1.60),.045),k=.005),'Wood',(-.1,.8,-.03),(1.6,1.55,1.75),.024,900),
 (cone((-.30,1.10,.90),(.05,1.16,.92),.045,.06),'Iron',(-.5,.95,.8),(.2,1.3,1.05),.016,160),
 (minus(plank(1.25,2.20,-1.05,-.45,0,.52,5),slab(1.31,2.14,-.99,-.51,.10,.8)),'Wood',(1.15,-1.15,-.03),(2.3,-.35,.6),.022,700),(slab(1.31,2.14,-.99,-.51,.36,.42),'Water',(1.2,-1.1,.3),(2.25,-.4,.5),.04,40),
 (bump(ell((1.75,1.25,.02),(.55,.48,.36)),lambda p:.05*np.sin(p[:,0]*11+2)*np.sin(p[:,1]*13)*np.sin(p[:,2]*9+1)),'Soot',(1.1,.6,-.05),(2.36,1.85,.55),.036,900),
 # the anvil on its block
 (bump(cone((0,-.30,0),(0,-.30,.50),.27,.25),lambda p:.010*np.sin(np.arctan2(p[:,1]+.3,p[:,0])*11)),'Bark',(-.35,-.65,-.03),(.35,.05,.56),.024,500),
 (un(box((0,-.30,.53),(.17,.12,.035),.015),box((0,-.30,.62),(.09,.065,.09),.02),box((0,-.30,.755),(.23,.085,.060),.012),cone((.20,-.30,.765),(.47,-.30,.795),.060,.012),k=.03),'Iron',(-.32,-.5,.46),(.55,-.1,.88),.013,900),
 # tools on the back wall and shoes on the beam
 (un(*[cone((.35+.24*i,1.985,1.05),(.35+.24*i,1.985,1.50),.014) for i in range(5)],*[box((.35+.24*i,1.97,1.50),((.075,.04,.055)[i%3],.028,(.035,.05,.03)[i%3]),.01) for i in range(5)],*[ring(x,-2.17,2.30,.085,.018) for x in(-1.1,-.75,.75,1.1)],k=.004),'Iron',*bx(1.7,2.25,.95,2.5),.013,1500),
 (slab(.20,1.55,1.955,2.01,1.10,1.16,.01),'WoodDark',(.1,1.9,1.0),(1.65,2.05,1.25),.02,80))

# ---------------------------------------------------------------- the yard of the inn
seat=lambda y:un(box((0,y,.45),(1.12,.15,.028),.012),*[box((x,y,.22),(.030,.13,.22),.012) for x in(-.86,.86)],k=.006)
mug=lambda x,y,z,s=1.:cut(un(cone((x,y,z),(x,y,z+.125*s),.056*s,.052*s),ring(x+.068*s,y,z+.062*s,.034*s,.013*s),k=.004),lambda p:np.maximum(np.hypot(p[:,0]-x,p[:,1]-y)-.034*s,z+.045*s-p[:,2]),k=.004)
prop('Feast',(un(*[box((0,-.27+.18*i,.755),(1.18,.085,.028),.010) for i in range(4)],*[cone((x-.0,s*.30,0),(x,-s*.16,.74),.045) for x in(-.88,.88) for s in(-1,1)],box((0,0,.40),(.88,.035,.045),.01),seat(-.72),seat(.72),k=.005),'Wood',*bx(1.25,.95,-.03,.82),.022,2600),
 (un(mug(-.72,-.16,.783),mug(-.30,.18,.783),mug(.42,-.18,.783),mug(.80,.16,.783),pot((.05,.02,.783),1.05),pot((-.52,.08,.783),.55),bowl(.60,.02,.79,.14),k=0),'Clay',*bx(1.0,.35,.76,1.12),.009,3600),
 (un(bump(ell((-.92,.04,.85),(.17,.12,.075)),lambda p:-.007*(np.abs(np.sin(p[:,0]*38))<.2)),*[ell((.60+.06*np.cos(a),.02+.06*np.sin(a),.86),(.05,.05,.035)) for a in(0,2.1,4.2)],k=.004),'Bread',(-1.15,-.2,.75),(.8,.2,.98),.012,500))
prop('Canopy',(un(*[post(x,y,2.35,.085) for x in(-2.15,2.15) for y in(-1.55,1.55)],*[box((0,y,2.36),(2.35,.08,.085),.025) for y in(-1.55,1.55)],*[box((x,0,2.36),(.08,1.72,.085),.025) for x in(-2.15,2.15)],*[cone((x-np.sign(x)*.02,y,1.78),(x-np.sign(x)*.50,y,2.30),.045) for x in(-2.15,2.15) for y in(-1.55,1.55)],k=.02),'WoodDark',*bx(2.45,1.85,-.03,2.5),.030,1800),
 (roof(2.70,2.10,2.30,3.55,1.35,'thatch',.26),'Thatch',*bx(2.95,2.35,2.0,3.8),.050,4200),
 (un(*[cone((-1.7+.42*i,-1.55,2.28),(-1.7+.42*i,-1.55,2.02-.05*(i%2)),.010) for i in range(9)],k=0),'Withy',(-1.9,-1.62,1.9),(1.9,-1.48,2.32),.010,200),
 (un(*[bump(ell((-1.7+.42*i,-1.55,1.98-.05*(i%2)),(.040,.040,.075)),lambda p:.0) for i in range(9) if i%3!=1],k=0),'Trim',(-1.9,-1.65,1.8),(1.9,-1.45,2.12),.012,500),
 (un(*[ell((-1.7+.42*i,-1.55,1.93-.05*(i%2)),(.030,.030,.14)) for i in range(9) if i%3==1],k=0),'Accent',(-1.9,-1.65,1.6),(1.9,-1.45,2.12),.012,240))
barrel=lambda x,y,s:loft([(0,x,y,.27*s,.27*s),(.22*s,x,y,.33*s,.33*s),(.45*s,x,y,.355*s,.355*s),(.68*s,x,y,.33*s,.33*s),(.90*s,x,y,.27*s,.27*s)])
bands=lambda x,y,s:[(lambda p,z=z,r=r:np.maximum(np.abs(np.hypot(p[:,0]-x,p[:,1]-y)-r*s)-.014,np.abs(p[:,2]-z*s)-.028)) for z,r in((.12,.302),(.30,.342),(.60,.342),(.78,.302))]
staves=lambda f,x,y:bump(f,lambda p:-.008*(np.abs(np.sin(np.arctan2(p[:,1]-y,p[:,0]-x)*8))<.13))
def lie(f,x,y,z): return lambda p:f(np.column_stack([p[:,0]-x,p[:,2]-z,p[:,1]-y+.36]))
prop('Barrels',(un(staves(barrel(-.42,.12,1.),-.42,.12),staves(barrel(.36,.20,.92),.36,.20),lie(staves(barrel(0,0,.8),0,0),1.12,-.02,.46),k=0),'Wood',(-.85,-.5,-.03),(1.5,.6,.98),.024,2600),
 (un(*bands(-.42,.12,1.),*bands(.36,.20,.92),*[lie(b,1.12,-.02,.46) for b in bands(0,0,.8)],k=0),'Iron',(-.85,-.5,-.03),(1.5,.6,.98),.016,1700),
 (un(box((1.12,-.18,.10),(.36,.05,.10),.015),box((1.12,.18,.10),(.36,.05,.10),.015),disk(-.42,.12,.885,.235,.02),disk(.36,.20,.815,.215,.02),k=0),'WoodDark',(-.8,-.4,-.03),(1.55,.5,.95),.022,500),
 (un(cone((1.12,-.36,.36),(1.12,-.50,.34),.022),cone((1.12,-.45,.34),(1.12,-.45,.42),.012),k=.004),'Brass',(1.05,-.55,.28),(1.2,-.3,.46),.009,160),(un(mug(-.50,.05,.905),mug(-.34,.20,.905),k=0),'Clay',(-.62,-.05,.88),(-.2,.3,1.05),.009,800))
# A pole with a wisp of straw stood before an inn, so that a traveller saw it from the road.
prop('InnPole',(un(tube([(0,0,0),(.03,0,2.4),(-.02,0,5.3)],[.085,.070,.045]),box((.36,0,2.62),(.40,.035,.035),.01),cone((.05,0,2.20),(.55,0,2.60),.025),k=.01),'WoodDark',(-.2,-.2,-.03),(.9,.2,5.4),.028,700),
 (bump(un(cone((-.02,0,4.55),(-.02,0,5.25),.30,.07),cone((-.02,0,4.55),(-.02,0,4.15),.30,.16),k=.05),lambda p:.022*np.sin(np.arctan2(p[:,1],p[:,0])*19+p[:,2]*5)),'Thatch',(-.45,-.45,4.0),(.42,.45,5.45),.030,1300),
 (lambda p:np.maximum(np.abs(np.hypot(p[:,0]+.02,p[:,1])-.225)-.03,np.abs(p[:,2]-4.78)-.06),'Accent',(-.4,-.4,4.65),(.36,.4,4.9),.022,300),
 (un(box((.42,0,2.17),(.31,.026,.25),.02),k=0),'Wood',(.05,-.06,1.85),(.8,.06,2.5),.018,160),(un(*[cone((x,0,2.42),(x,0,2.60),.010) for x in(.20,.64)],k=0),'Iron',(.1,-.05,2.38),(.75,.05,2.65),.009,100),
 (un(box((.40,-.030,2.14),(.105,.012,.115),.02),lambda p:np.maximum(np.abs(np.hypot(p[:,0]-.52,p[:,2]-2.15)-.062)-.014,np.abs(p[:,1]+.030)-.012),k=.004),'Trim',(.2,-.06,1.95),(.68,.0,2.35),.009,300),(un(*[ell((.33+.07*i,-.032,2.27),(.05,.014,.032)) for i in range(3)],k=.01),'Flour',(.2,-.06,2.2),(.6,.0,2.33),.009,160))

# ---------------------------------------------------------------- the furrier
def hide(p,w=.56,hh=.70,y=0.,z0=1.08):
    x,z=np.abs(p[:,0]),p[:,2]-z0; b=np.maximum(x/(w-.10*np.cos(z*3.2)),np.abs(z)/hh)-1; pull=np.hypot((x-w*.92)/.16,(np.abs(z)-hh*.88)/.18)-1
    return np.maximum(smin(b*.45,pull*.14,.12)+.008*np.sin(p[:,0]*19)*np.sin(p[:,2]*17),np.abs(p[:,1]-y)-.012)
prop('TanFrame',(un(*[cone((x,.0,0),(x,.0,2.05),.050,.042) for x in(-.80,.80)],*[cone((-.92,.0,z),(.92,.0,z),.042) for z in(.24,1.94)],*[cone((x,.62,0),(x*.98,.03,1.62),.038) for x in(-.80,.80)],k=.012),'WoodDark',(-1.0,-.12,-.03),(1.0,.72,2.12),.022,1100),
 (hide,'HideA',(-.75,-.05,.25),(.75,.05,1.9),.020,1500),
 (un(*[cone((s*.50,0,1.08+t*.60),(s*.80,0,1.08+t*.78),.008) for s in(-1,1) for t in(-1,1)],*[cone((s*.56,0,1.08+t),(s*.80,0,1.08+t*1.1),.007) for s in(-1,1) for t in(-.25,.25)],*[cone((x,0,1.08+t*.68),(x*1.1,0,1.08+t*.86),.007) for x in(-.25,.25) for t in(-1,1)],k=0),'Withy',(-.9,-.04,.2),(.9,.04,2.0),.0085,700))
prop('TanVats',(un(tub(-.62,0,.50,.62),tub(.55,.10,.42,.55),k=0),'Wood',(-1.25,-.65,-.03),(1.12,.65,.68),.024,1900),(un(*hoops(-.62,0,.50,.62,(.12,.48)),*hoops(.55,.10,.42,.55,(.10,.42)),k=0),'Iron',(-1.25,-.65,-.03),(1.12,.65,.68),.016,1000),
 (un(disk(-.62,0,.50,.49,.03),disk(.55,.10,.42,.41,.03),k=0),'Brew',(-1.2,-.6,.36),(1.1,.6,.56),.05,120),
 (un(cone((-.62,.0,.95),(.62,.10,.90),.030),cone((-.95,.30,.0),(-.40,-.12,1.35),.026),k=0),'WoodDark',(-1.1,-.3,-.03),(.8,.5,1.42),.018,300),
 (lambda p:np.maximum(np.maximum(np.abs(p[:,0]-.02)-.30-.05*np.sin(p[:,2]*8),np.minimum(np.abs(np.abs(p[:,1]-.055-.0*p[:,0])-.045)-.010,np.hypot(np.abs(p[:,1]-.055),p[:,2]-.95)-.055)),np.maximum(p[:,2]-1.0,.42+.05*np.sin(p[:,0]*9)-p[:,2])),'HideB',(-.4,-.08,.35),(.42,.2,1.05),.014,700))

# ---------------------------------------------------------------- the miller
sack=lambda x,y,z,s,a=0.:move(rot(bump(un((lambda p:smax(ell((0,0,.22*s),(.27*s,.22*s,.28*s))(p),-p[:,2],.05)),ell((0,0,.50*s),(.11*s,.10*s,.10*s)),ell((0,0,.60*s),(.13*s,.10*s,.045*s)),k=.10*s),lambda p:.010*np.sin(p[:,0]*17+p[:,2]*9)*np.sin(p[:,1]*15)),a),x,y,z)
lying=lambda x,y,z,s,a:move(rot(lambda p:bump(un(ell((.0,0,.17*s),(.36*s,.21*s,.18*s)),ell((.40*s,0,.17*s),(.10*s,.10*s,.10*s)),k=.08*s),lambda q:.010*np.sin(q[:,0]*15)*np.sin(q[:,1]*17+q[:,2]*8))(p),a),x,y,z)
prop('Sacks',(un(sack(-.55,.10,0,1.05,10),sack(-.02,.18,0,1.,-20),sack(.50,.12,0,1.05,35),lying(-.22,.12,.40,.95,12),k=0),'Sack',(-.95,-.3,-.03),(.95,.55,1.0),.026,3600),
 (cut(cut(bump(cone((.18,-.42,0),(.18,-.42,.44),.23,.25),lump(.012,3)),ell((.18,-.42,.50),(.20,.20,.16)),k=.02),slab(9,10,9,10,9,10)),'Sack',(-.15,-.75,-.03),(.5,-.1,.55),.022,700),(ell((.18,-.42,.385),(.195,.195,.055)),'Flour',(-.1,-.7,.3),(.45,-.15,.47),.022,200),
 (un(*[lambda p,a=a,b=b:np.maximum(np.abs(np.hypot(p[:,0]-a,p[:,1]-b)-.088)-.014,np.abs(p[:,2]-.545)-.016) for a,b in((-.55,.10),(.50,.12))],k=0),'Withy',(-.7,-.05,.5),(.65,.25,.6),.010,200))
prop('Quern',(un(*[cone((x,y,0),(x*.88,y*.88,.56),.055) for x in(-.42,.42) for y in(-.42,.42)],plank(-.56,.56,-.56,.56,.54,.62,5),k=.006),'Wood',*bx(.62,.62,-.03,.68),.024,1200),
 (un(bump(disk(0,0,.70,.42,.075),lump(.006,5)),bump(cut(disk(0,0,.85,.40,.070),disk(0,0,.95,.07,.12),k=.01),lump(.006,5)),k=0),'Stone',*bx(.5,.5,.58,.98),.022,1500),(un(cone((.29,0,.90),(.29,0,1.28),.026,.022),k=0),'WoodDark',(.2,-.1,.85),(.4,.1,1.32),.014,160),
 (lambda p:np.maximum(np.hypot(p[:,0],p[:,1])-.52-.02*np.sin(np.arctan2(p[:,1],p[:,0])*7),np.maximum(.615-p[:,2],p[:,2]-.632+.10*np.clip(np.hypot(p[:,0],p[:,1])-.42,0,1))),'Flour',*bx(.6,.6,.6,.66),.016,300))

# ---------------------------------------------------------------- the herbalist
tuft=lambda x,y,z,h,n,r=.016,o=.0:un(*[cone((x,y,z),(x+h*.42*math.cos(a+o),y+h*.42*math.sin(a+o),z+h*(.75+.25*math.sin(a*3))),r,r*.55) for a in np.arange(n)*6.283/n],k=.004)
bed_=lambda y:un(*[tuft(-1.05+.35*i,y,.17,.34+.05*math.sin(i*2.1+y*5),6,.026,i) for i in range(7)],k=0)
prop('HerbBed',(un(slab(-1.28,1.28,-.62,-.56,0,.24,.01),slab(-1.28,1.28,.56,.62,0,.24,.01),slab(-1.28,-1.22,-.6,.6,0,.24,.01),slab(1.22,1.28,-.6,.6,0,.24,.01),*[box((x,y,.17),(.035,.035,.17),.01) for x in(-1.25,1.25) for y in(-.59,.59)],k=0),'Withy',*bx(1.34,.68,-.03,.36),.024,900),
 (bump(slab(-1.22,1.22,-.56,.56,0,.18,.02),lambda p:.03*np.sin(p[:,1]*17)+.01*np.sin(p[:,0]*23)),'Soil' if 'Soil' in COLORS else 'Dado',*bx(1.26,.6,-.02,.26),.04,500),
 (bed_(-.36),'Herb',(-1.4,-.62,.12),(1.4,-.1,.62),.018,2400),(bed_(.0),'LeafGreen',(-1.4,-.26,.12),(1.4,.26,.62),.018,2400),(bed_(.36),'HerbDry',(-1.4,.1,.12),(1.4,.62,.62),.018,2400),
 (un(*[ell((-1.05+.35*i+.10*math.cos(k*2.1+i),-.0+.10*math.sin(k*2.1+i),.47+.05*math.sin(i+k)),(.026,.026,.060)) for i in range(7) for k in range(3)],k=0),'Violet',(-1.3,-.25,.35),(1.3,.25,.65),.013,1100),
 (un(*[ell((-1.05+.35*i+.09*math.cos(k*2.1+i),.36+.09*math.sin(k*2.1+i),.48+.04*math.sin(i*2+k)),(.034,.034,.020)) for i in range(7) for k in range(3)],k=0),'Yellow',(-1.3,.1,.38),(1.3,.6,.6),.012,900))
bunch=lambda x,z,s,o:un(*[cone((x,-.02,z),(x+.16*s*math.sin(a),-.02+.05*math.cos(a*2+o),z-.34*s*(.85+.15*math.cos(a*5))),.012,.022) for a in np.linspace(-.9,.9,7)],k=.012)
prop('HerbRack',(un(*[cone((x,s*.34,0),(x,0,1.72),.036,.030) for x in(-.82,.82) for s in(-1,1)],*[cone((-.95,0,z),(.95,0,z),.024) for z in(1.66,)],*[cone((-.86,s*.20,.72),(.86,s*.20,.72),.018) for s in(-1,1)],k=.008),'WoodDark',*bx(1.0,.42,-.03,1.78),.020,900),
 (un(*[bunch(-.66+.44*i,1.62,1.,i) for i in range(0,4,2)],k=0),'HerbDry',(-.95,-.15,1.15),(.95,.12,1.68),.014,900),(un(*[bunch(-.66+.44*i,1.62,1.1,i) for i in range(1,4,2)],k=0),'Herb',(-.95,-.15,1.1),(.95,.12,1.68),.014,900),
 (un(*[bunch(-.66+.44*i,1.62,.55,i+2) for i in range(4)],k=0) and un(*[ell((-.66+.44*i+.05*math.sin(k*2),-.03,1.27+.04*k),(.028,.024,.030)) for i in range(0,4,3) for k in range(3)],k=0),'Violet',(-.9,-.12,1.15),(.9,.1,1.45),.012,300),
 (cut(bump(loft([(.74,0,0,.50,.20),(.80,0,0,.58,.24),(.90,0,0,.62,.26)]),lambda p:.008*np.sin(p[:,0]*40)*np.sin(p[:,2]*60)),loft([(.80,0,0,.50,.19),(.95,0,0,.60,.24)]),k=.01),'Withy',*bx(.7,.32,.68,.96),.018,700),
 (un(*[ell((-.40+.16*i,.05*math.sin(i*2),.86),(.10,.10,.05)) for i in range(6)],k=.03),'Herb',*bx(.6,.25,.78,.95),.020,400))

# ---------------------------------------------------------------- the square
prop('Lantern',(un(tube([(0,0,0),(.01,0,1.2),(0,0,2.55)],[.075,.062,.055]),box((.24,0,2.42),(.28,.030,.030),.01),cone((.02,0,2.05),(.36,0,2.40),.022),box((0,0,.05),(.17,.17,.06),.02),k=.01),'WoodDark',(-.25,-.25,-.03),(.6,.25,2.62),.024,600),
 (un(cone((.42,0,2.42),(.42,0,2.30),.009),cone((.42,0,2.22),(.42,0,2.31),.13,.02),disk(.42,0,1.94,.115,.014),*[cone((.42+.10*math.cos(a),.10*math.sin(a),1.94),(.42+.10*math.cos(a),.10*math.sin(a),2.23),.010) for a in np.arange(4)*1.571+.785],k=.003),'Iron',(.25,-.17,1.88),(.6,.17,2.45),.010,900),
 (un(cone((.42,0,1.95),(.42,0,2.05),.038),k=0),'Flour',(.35,-.06,1.93),(.5,.06,2.08),.010,100),(ell((.42,0,2.10),(.030,.030,.060)),'Ember',(.36,-.05,2.02),(.48,.05,2.18),.009,120))
prop('RoundBench',(un(lambda p:np.maximum(np.maximum(1.00-np.hypot(p[:,0],p[:,1]),np.hypot(p[:,0],p[:,1])-1.38),np.maximum(np.abs(p[:,2]-.45)-.030,.012-np.abs(np.mod(np.arctan2(p[:,1],p[:,0])+.3927,.7854)-.3927)*1.2)),*[box((1.19*math.cos(a),1.19*math.sin(a),.21),(.055,.055,.22),.012) for a in np.arange(8)*.7854+.3927],k=0),'Wood',*bx(1.45,1.45,-.03,.52),.026,2600))
# The hammer of the smith, for the fist: the handle along Z, the fist at nought.
prop('Hammer',(cone((0,0,-.12),(0,0,.30),.016,.014),'Wood',(-.03,-.03,-.15),(.03,.03,.33),.007,160),(un(box((0,0,.30),(.030,.075,.032),.006),box((0,-.075,.30),(.034,.012,.036),.004),k=.004),'Iron',(-.06,-.12,.24),(.06,.12,.36),.007,260),lod=0)
prop('Tongs',(un(*[cone((s*.022,0,-.13),(s*.006,0,.16),.008) for s in(-1,1)],*[cone((-s*.006,0,.16),(-s*.022,0,.25),.009) for s in(-1,1)],*[cone((-s*.022,0,.25),(-s*.006,0,.33),.009) for s in(-1,1)],k=.003),'Iron',(-.05,-.03,-.16),(.05,.03,.36),.005,300),(box((0,0,.40),(.011,.011,.09),.003),'Hot',(-.03,-.03,.28),(.03,.03,.52),.006,60),lod=0)
prop('Scraper',(cone((-.13,0,0),(.13,0,0),.016),'Wood',(-.16,-.03,-.03),(.16,.03,.03),.007,120),(box((0,0,.045),(.10,.004,.035),.003),'Iron',(-.12,-.02,.0),(.12,.02,.09),.005,80),lod=0)

sc=bpy.context.scene; RES=(1500,900); stage.__globals__["RES"]=RES
def clear():
    for l in [x for x in bpy.data.objects if x.type in('LIGHT','CAMERA')]: bpy.data.objects.remove(l)
def make(n,q=1.):
    b=build(n,q); b.vertex_groups.clear(); print('PART',n,len(b.data.polygons),[round(x,2) for x in b.dimensions]); return b
if ARGS:
    x=0; obs=[]
    for n in ARGS:
        b=make(n); lo=min(v.co.x for v in b.data.vertices); hi=max(v.co.x for v in b.data.vertices); b.location.x=x-lo; x+=hi-lo+.35; obs.append(b)
    H=max(b.dimensions.z for b in obs)
    # Holes are edges with one face only.
    import bmesh
    for b in obs: m=bmesh.new(); m.from_mesh(b.data); print('PART open edges',b.name,sum(e.is_boundary for e in m.edges)); m.free()
    stage(obs,{'':((x/2-x*.30,-1.5*max(x,H*1.3),H*.9+.4),(x/2,0,H*.42),42)},'v-'+ARGS[0]); sys.exit()
obs=[]
for n in PR:
    obs.append(make(n))
    if LOD[n]: b=make(n,LOD[n]); b.name=n+'_far'; b.data.name=b.name; obs.append(b)
bpy.ops.export_scene.fbx(filepath=TEX+'Folk.fbx',object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='OFF',bake_anim=False,path_mode='STRIP',bake_space_transform=True)
json.dump(COLORS,open(TEX+'folk.json','w'),indent=1); print('PART done')
