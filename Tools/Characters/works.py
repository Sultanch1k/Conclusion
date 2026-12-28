"""Workshops and better buildings (block 33): forge, kiln, sawing trestles, a stone wall, the clay pit, the old adit, the good house, the stone house and the stone storehouse.
blender -b --factory-startup -P works.py -- [preview names|good|stone|adit|icons b_X]   (writes out/Works.fbx, works.json).   The front of everything looks to -Y.
[ПРОПОЗИЦІЯ] The three houses are steps of the game. Which features are known and which are ours is written in Docs/Research/crafts-1648.md."""
import os
_W=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'town.py'),encoding='utf8').read()
exec(_W.split('\n# ---------------------------------------------------------------- the town hall')[0])
PR.clear(); LOD.clear()
for m,c in dict(Brick='B5583A',ClayRaw='C2914F',ClayWet='8C6739',Tile='9C4A35',White='F5F0E2',Daub='C39468',BrickPale='CB7350',BrickDark='95432E',Rock='857F73',Dust='DDB87A',Gravel='8E8576',OreRed='A2603C',Steel='9FB0B8',Copper='5F9F88',Gold='E2B04A').items():
    COLORS[m]=c
    if m not in bpy.data.materials: material(m,hexc(c),RAMP)

# The dirt in the corners is painted from point to point. Bricks hidden in a wall would throw long stains over the plaster of the room, and a puddle is flat.
_made=build; _soil=_made.__globals__['ao']
def build(name,lod=1.):
    way=dict(Back=(1,-1),Front=(1,1),Left=(0,1),Right=(0,-1)).get(name.split('_')[-1].replace('Low','')) if name.startswith(('Good_','Stone_')) else None
    def room(full,p,nn,*a):
        s=_soil(full,p,nn,*a)
        if way: s=np.where(nn[:,way[0]]*way[1]>.6,np.maximum(s,.90),s)
        if name.startswith('Palace_'): s=.62+.38*s # white walls under wide eaves stay white
        if name=='ClayPit': s=np.where((nn[:,2]>.85)&(np.hypot((p[:,0]+.55)/.70,(p[:,1]-.25)/.44)<1.05),np.maximum(s,.90),s)
        return s
    _made.__globals__['ao']=room
    try: return _made(name,lod)
    finally: _made.__globals__['ao']=_soil

# ---------------------------------------------------------------- the forge, 3.5 x 2.6, open to the front
hx=-.82
prop('Forge',(un(*[post(x,y,2.24,.09) for x in(-1.62,1.62) for y in(-1.15,1.18)],*[box((0,y,2.26),(1.76,.085,.085),.025) for y in(-1.15,1.18)],*[box((x,0,2.26),(.085,1.28,.085),.025) for x in(-1.62,1.62)],
   *[cone((x-s*.03,y,1.62),(x-s*.52,y,2.20),.048) for x,s in((-1.62,-1),(1.62,1)) for y in(-1.15,1.18)],k=.015),'WoodDark',*bx(1.9,1.45,-.03,2.42),.028,2200),
 (roof(2.12,1.72,2.24,3.40,1.05,'shake',.20),'Shingle',*bx(2.45,2.05,1.95,3.65),.034,6500),
 (plank(-1.56,1.56,1.17,1.22,.05,1.62,12),'Wood',*bx(1.7,1.4,0,1.72),.026,1100),
 (minus(bump(un(slab(-1.44,-.20,.20,1.10,0,.80,.06),slab(-1.38,-.26,.84,1.12,.7,1.75,.05),chim(hx,.84,1.6,4.05,.25),k=.09),lump(.016,2.4)),ell((hx,.50,.86),(.36,.26,.14))),'Stone',(-1.6,.08,-.05),(-.02,1.35,4.25),.038,3600),
 (bump(minus(loft([(1.42,hx,.64,.62,.50),(1.58,hx,.66,.58,.48),(2.0,hx,.80,.34,.32),(2.3,hx,.86,.27,.27)]),loft([(1.2,hx,.64,.55,.43),(1.56,hx,.66,.51,.41),(1.9,hx,.78,.27,.25)])),lump(.010,2)),'Lime',(-1.55,.05,1.35),(-.08,1.35,2.42),.032,1100),
 (bump(ell((hx,.50,.80),(.34,.25,.09)),lambda p:.018*np.sin(p[:,0]*31)*np.sin(p[:,1]*37)),'Soot',(-1.3,.15,.7),(-.35,.9,.95),.022,500),
 (un(*[ell((hx+.13*np.cos(a),.50+.10*np.sin(a),.875),(.075,.065,.045)) for a in np.arange(5)*1.26],ell((hx,.50,.895),(.10,.08,.055)),k=.02),'Ember',(-1.15,.25,.8),(-.5,.8,1.0),.015,400),
 # the bellows breathe into the fire from the right
 ((lambda p:np.maximum(np.hypot((p[:,1]-.72)/.30,np.clip(np.abs(p[:,0]-.52)-.26,0,None)/.30)*.30-.30,np.abs(p[:,2]-.92)-.030-.12*np.clip((p[:,0]-.0)/.8,0,1)*(1+.18*np.sign(np.sin(p[:,2]*62))))),'Fur',(-.2,.3,.6),(1.25,1.1,1.25),.020,1200),
 (un(slab(.06,1.02,.48,.96,1.06,1.09,.01),slab(.06,1.02,.48,.96,.745,.775,.01),*[box((x,y,.38),(.036,.036,.38),.012) for x in(.14,.94) for y in(.52,.92)],cone((.92,.72,1.10),(1.36,.72,1.52),.025),cone((1.34,.72,.02),(1.34,.72,1.56),.040),k=.005),'Wood',(-.05,.4,-.03),(1.5,1.05,1.65),.021,900),
 (cone((-.32,.60,.89),(.14,.70,.92),.036,.052),'Iron',(-.5,.45,.8),(.25,.85,1.05),.014,160),
 # the anvil on its block with the hammer on it, the tub of water, a basket of coal
 (bump(cone((.12,-.48,0),(.12,-.48,.50),.25,.23),lambda p:.010*np.sin(np.arctan2(p[:,1]+.48,p[:,0]-.12)*11)),'Bark',(-.22,-.82,-.03),(.46,-.14,.56),.022,500),
 (un(box((.12,-.48,.53),(.16,.11,.035),.015),box((.12,-.48,.62),(.085,.06,.09),.02),box((.12,-.48,.750),(.22,.080,.058),.012),cone((.31,-.48,.760),(.57,-.48,.788),.056,.012),box((-.02,-.50,.842),(.030,.075,.030),.008),k=.012),'Iron',(-.22,-.7,.46),(.65,-.28,.92),.012,1100),
 (cone((-.02,-.50,.845),(.26,-.36,.835),.013),'Wood',(-.1,-.6,.8),(.35,-.3,.9),.008,100),
 (tub(1.16,-.56,.30,.52),'Wood',(.75,-.98,-.03),(1.58,-.14,.58),.018,900),(un(*hoops(1.16,-.56,.30,.52,(.12,.40)),k=0),'Iron',(.75,-.98,.05),(1.58,-.14,.48),.013,500),(disk(1.16,-.56,.42,.30,.012),'Water',(.8,-.92,.36),(1.52,-.2,.48),.03,60),
 (cut(bump(loft([(.0,-1.18,-.62,.24,.24),(.16,-1.18,-.62,.31,.31),(.34,-1.18,-.62,.33,.33)]),lambda p:.010*np.sin(np.arctan2(p[:,1]+.62,p[:,0]+1.18)*22)*np.sin(p[:,2]*55)),loft([(.05,-1.18,-.62,.20,.20),(.40,-1.18,-.62,.30,.30)]),k=.01),'Withy',(-1.6,-1.05,-.03),(-.78,-.2,.42),.016,900),
 (bump(ell((-1.18,-.62,.28),(.29,.29,.15)),lambda p:.035*np.sin(p[:,0]*21+2)*np.sin(p[:,1]*23)*np.sin(p[:,2]*19+1)),'Soot',(-1.55,-1.0,.1),(-.8,-.25,.52),.020,600),
 # tools on the back wall, shoes on the beam
 (un(*[cone((-.02+.24*i,1.135,1.20),(-.02+.24*i,1.135,1.56),.013) for i in range(6)],*[box((-.02+.24*i,1.12,1.57),((.070,.036,.052)[i%3],.026,(.032,.046,.028)[i%3]),.01) for i in range(6)],*[ring(x,-1.245,2.10,.080,.017) for x in(-.95,-.62,.62,.95)],k=.004),'Iron',*bx(1.45,1.35,1.1,2.3),.012,1500),
 (slab(-.14,1.32,1.11,1.165,1.27,1.32,.01),'WoodDark',(-.2,1.05,1.2),(1.4,1.2,1.4),.02,80))

# ---------------------------------------------------------------- only the anvil, for a smithy that has its fire within four walls
prop('Anvil',(bump(cone((0,0,0),(0,0,.50),.25,.23),lambda p:.010*np.sin(np.arctan2(p[:,1],p[:,0])*11)),'Bark',(-.36,-.36,-.03),(.36,.36,.56),.020,600),(un(*hoops(0,0,.215,.50,(.10,.38)),k=0),'Iron',(-.36,-.36,.02),(.36,.36,.5),.013,400),
 (un(box((0,0,.53),(.16,.11,.035),.015),box((0,0,.62),(.085,.06,.09),.02),box((0,0,.750),(.22,.080,.058),.012),cone((.19,0,.760),(.45,0,.788),.056,.012),box((-.14,-.02,.842),(.030,.075,.030),.008),k=.012),'Iron',(-.34,-.22,.46),(.53,.20,.92),.011,1300),
 (cone((-.14,-.02,.845),(.14,.12,.835),.013),'Wood',(-.22,-.12,.8),(.23,.22,.9),.008,100),
 (cut(bump(loft([(.0,-.62,.10,.17,.17),(.12,-.62,.10,.22,.22),(.25,-.62,.10,.235,.235)]),lambda p:.008*np.sin(np.arctan2(p[:,1]-.10,p[:,0]+.62)*22)*np.sin(p[:,2]*55)),loft([(.04,-.62,.10,.14,.14),(.31,-.62,.10,.21,.21)]),k=.01),'Withy',(-.92,-.2,-.03),(-.32,.4,.33),.013,700),
 (bump(ell((-.62,.10,.20),(.20,.20,.12)),lambda p:.028*np.sin(p[:,0]*27+2)*np.sin(p[:,1]*29)*np.sin(p[:,2]*25+1)),'Soot',(-.9,-.2,.05),(-.34,.4,.40),.016,500),lod=.35)

# ---------------------------------------------------------------- the kiln, 3.3 x 2.3
def cobr(R,h,n=15): # a round wall of field stones
    def f(p):
        a=np.arctan2(p[:,1],p[:,0]); r=np.hypot(p[:,0],p[:,1]); v=p[:,2]/.24; j=np.floor(v); u=a/(2*np.pi)*n+.5*(j%2)+.1*np.sin(j*3); i=np.floor(u); e=np.minimum(np.minimum(u-i,1-u+i)*2*np.pi*R/n,np.minimum(v-j,1-v+j)*.24)
        return smax(r-R+.03*p[:,2]-.045*np.clip(e/.08,0,1)**.5-.025*hash2(i%n,j)+.03,np.maximum(p[:,2]-h,-.10-p[:,2]),.04)*.85
    return f
kprof=lambda p:(np.hypot(p[:,0],p[:,1])-np.interp(p[:,2],[0,.8,1.05,1.45,1.80,2.05,2.30],[1.0,.98,.96,.82,.60,.44,.40]))*.85
kbody=bump(minus(smax_ if False else (lambda p:smax(kprof(p),np.maximum(.70-p[:,2],p[:,2]-2.28),.05)),cone((0,0,1.7),(0,0,2.6),.26,.30)),lump(.016,2.2))
kmouth=arch(.30,.50,-1.5,-.35)
brk=lambda x,y,z,a=0.:move(rot(box((0,0,0),(.150,.072,.043),.012),a),x,y,z)
bpile=[brk(1.36+.0*k,-.62+.158*i,.045+.092*k,(4*((i*7+k*5)%3-1))) for k in range(5) for i in range(5-(k==4)*3)]+[brk(1.36-.31,-.62+.158*i,.045+.092*k,3*((i+k)%3-1)) for k in range(2) for i in range(4) if i<2]
KL=[(-.62,.10),(-.40,.10),(-.18,.10),(.04,.10),(-.51,.292),(-.29,.292),(-.07,.292),(-.40,.484),(-.18,.484)]
prop('Kiln',(minus(cobr(1.0,.82),kmouth),'Stone',*bx(1.15,1.15,-.16,.9),.030,4600),(minus(kbody,kmouth),'Daub',*bx(1.15,1.15,.6,2.4),.036,2600),
 (lambda p:np.maximum(np.maximum(arch(.43,.50,-1.10,-.84)(p),-kmouth(p)),-p[:,2])+.010*(np.abs(np.sin(np.arctan2(p[:,2]-.5,p[:,0])*9))<.2),'Brick',(-.55,-1.2,-.02),(.55,-.75,1.05),.018,1100),
 (slab(-.40,.40,-.52,-.40,.02,.85),'Soot',(-.5,-.6,-.02),(.5,-.3,.95),.04,60),(un(*[cone((-.22+.11*i,-.95,.09+.03*(i%2)),(-.18+.09*i,-.50,.12),.05) for i in range(5)],k=0),'Log',(-.4,-1.05,.0),(.4,-.4,.25),.016,400),
 (un(*[ell((-.18+.09*i,-.66+.05*(i%2),.20),(.075,.09,.06)) for i in range(5)],k=.02),'Ember',(-.32,-.85,.1),(.32,-.5,.32),.015,400),(cone((0,0,1.95),(0,0,2.0),.27,.27),'Soot',*bx(.35,.35,1.9,2.06),.04,60),
 (un(*bpile,k=0),'Brick',(.75,-.85,-.03),(1.68,.35,.58),.014,3200),
 (un(*[lambda p,y=y,z=z:np.maximum(np.hypot(p[:,1]-y,p[:,2]-z)-.098,np.abs(p[:,0]+1.36)-.36) for y,z in KL],k=0),'Bark',(-1.8,-.85,-.03),(-.9,.25,.6),.017,2600),
 (un(*[lambda p,y=y,z=z:np.maximum(np.hypot(p[:,1]-y,p[:,2]-z)-.080,np.abs(p[:,0]+1.722)-.010) for y,z in KL],k=0),'Log',(-1.78,-.85,0),(-1.68,.25,.6),.011,900))

# ---------------------------------------------------------------- trestles with a log half sawn into boards, 3.0 x 1.5
LZ=1.18
logt=lambda p:np.maximum(np.hypot(p[:,1],p[:,2]-LZ)-.215*(1+.03*np.sin(p[:,0]*2.1))-.008*np.sin(np.arctan2(p[:,2]-LZ,p[:,1])*9),np.abs(p[:,0])-1.46)
kerf=[slab(.06,1.6,y-.013,y+.013,.8,1.6) for y in(-.115,-.0,.115)]
prop('Trestle',(un(*[cone((x,s*.46,0),(x,-s*.29,1.14),.055,.048) for x in(-.98,.98) for s in(-1,1)],*[cone((x,-.36,.17),(x,.36,.17),.035) for x in(-.98,.98)],cone((-.98,0,.60),(.98,0,.60),.042),k=.012),'WoodDark',(-1.1,-.58,-.03),(1.1,.58,1.25),.024,1700),
 (lambda p:np.maximum(logt(p),p[:,0]-.06),'Bark',(-1.55,-.3,.9),(.12,.3,1.45),.024,1100),(minus(lambda p:np.maximum(logt(p)+.012,.05-p[:,0]),*kerf),'Log',(0,-.3,.9),(1.55,.3,1.45),.0125,3000),(lambda p:np.maximum(np.hypot(p[:,1],p[:,2]-LZ)-.18,np.abs(p[:,0]+1.462)-.012),'Log',(-1.5,-.25,.9),(-1.42,.25,1.45),.016,300),
 # the frame of the saw: one man stands on the log, the other below
 (un(*[box((.13,y,1.24),(.026,.026,.72),.01) for y in(-.36,.36)],*[box((.13,0,z),(.030,.42,.034),.012) for z in(.54,1.94)],k=.006),'Wood',(.05,-.48,.45),(.22,.48,2.05),.013,900),(box((.13,0,1.24),(.050,.005,.70),.002),'Iron',(.05,-.03,.5),(.22,.03,1.98),.010,300),
 (bump(ell((.35,0,-.10),(1.05,.60,.25)),lambda p:.012*np.sin(p[:,0]*13)*np.sin(p[:,1]*17)),'Dust',(-.85,-.7,-.04),(1.55,.7,.25),.030,600),
 (un(*[box((-.05+.03*((i*5)%3-1),.92+.02*((i*3)%3-1)+.21*(k-.5),.035+.052*i),(1.32,.098,.022),.008) for i in range(4) for k in range(2)],k=0),'Wood',(-1.5,.62,-.02),(1.45,1.2,.26),.016,1500))

# ---------------------------------------------------------------- one section of a wall, 1.7 m
def cobw(p):
    u=(p[:,0]+.85)/.425; v=p[:,2]/.235; j=np.floor(v); u=u+.5*(j%2); i=np.floor(u); e=np.minimum(np.minimum(u-i,1-u+i)*.425,np.minimum(v-j,1-v+j)*.235)
    return np.maximum(np.abs(p[:,1])-.205+.03*p[:,2]-.055*np.clip(e/.085,0,1)**.5-.028*hash2(i%4,j)+.012*np.sin(p[:,0]*17)*np.sin(p[:,2]*19),np.maximum(np.abs(p[:,0])-.855,np.maximum(p[:,2]-.95,-.05-p[:,2])))*.85
def caps(p):
    u=(p[:,0]+.85)/.567; i=np.floor(u); e=np.minimum(u-i,1-u+i)*.567; return smax(np.abs(p[:,1])-.275-.015*hash2(i%3,3),np.maximum(np.abs(p[:,2]-1.005-.010*hash2(i%3,1))-.060+.03*np.clip(1-e/.035,0,1),np.abs(p[:,0])-.853),.03)
prop('Wall',(cobw,'Stone',(-.9,-.36,-.08),(.9,.36,1.0),.024,4200),(slab(-.85,.85,-.215,.215,-.03,.96),'Lime',(-.9,-.3,-.05),(.9,.3,1.0),.05,100),(caps,'Rock',(-.9,-.36,.9),(.9,.36,1.12),.022,900),lod=.22)

# ---------------------------------------------------------------- the clay pit, 4.8 x 3.7
def pit(p):
    x,y=p[:,0],p[:,1]; a=np.arctan2(y/1.75,x/2.3); q=np.hypot(x/2.3,y/1.75)/(1+.08*np.sin(3*a+.5)+.05*np.sin(5*a+2)); gap=1-.93*np.exp(-((a+np.pi/2)/.42)**2)
    h=.66*np.exp(-(np.where(q<.84,(q-.84)/.12,(q-.84)/.20))**2)*gap*(1+.18*np.sin(4*a+1)); h=h+.035*np.sin(x*4.1+1)*np.sin(y*4.7)*np.clip(1.2-q,0,1)+.015*np.sin(x*13)*np.sin(y*11)-.05*np.clip(q-1.0,0,1)*4-1.1*np.clip(q-1.10,0,1)
    return np.maximum(smax((p[:,2]-h-.022*np.sin(p[:,2]*34))*.62,(q-1.26)*1.2,.05),-.20-p[:,2])
lumpc=lambda x,y,z,r,s:bump(ell((x,y,z),(r,r*.85,r*.7)),lambda p:.10*r*np.sin(p[:,0]*17+s)*np.sin(p[:,1]*19+2*s)*np.sin(p[:,2]*21))
prop('ClayPit',(pit,'ClayRaw',(-3.05,-2.4,-.22),(3.05,2.4,.95),.055,4600),
 (bump(lambda p:(np.maximum(p[:,2]-.055,(np.hypot(p[:,0]/1.72,(p[:,1]+.05)/1.22)-1)*1.1)),lambda p:.018*np.sin(p[:,0]*5.3)*np.sin(p[:,1]*6.1)+.008*np.sin(p[:,0]*17)*np.sin(p[:,1]*15)),'ClayWet',(-1.9,-1.45,-.02),(1.9,1.4,.14),.045,1100),
 (lambda p:np.maximum(np.maximum(p[:,2]-.088,-.02-p[:,2]),(np.hypot((p[:,0]+.55)/.62,(p[:,1]-.25)/.36)-1-.10*np.sin(3*np.arctan2(p[:,1]-.25,p[:,0]+.55)))*.36),'Brew',(-1.4,-.3,-.06),(.3,.8,.16),.035,300),
 (un(lumpc(.62,.10,.13,.17,1),lumpc(.84,.30,.11,.13,2),lumpc(.46,.36,.10,.12,3),lumpc(.70,.22,.25,.11,4),lumpc(-1.02,-.35,.10,.12,5),lumpc(-.85,-.48,.09,.09,6),k=.01),'ClayRaw',(-1.3,-.7,.0),(1.1,.6,.42),.018,1500),
 # a spade in the bank, a full basket and boards to walk on
 (un(cone((1.28,.52,.42),(1.05,.10,1.42),.022),cone((.97,.14,1.42),(1.13,.06,1.42),.020),box((-.18,-1.45,.075),(.17,.66,.022),.01,R('Z',4)),box((.17,-1.50,.082),(.16,.62,.022),.01,R('Z',-5)),k=.004),'Wood',(-.5,-2.25,.0),(1.4,.7,1.5),.017,1100),
 (box((1.325,.60,.24),(.105,.022,.17),.02,R('X',-22)),'Iron',(1.15,.4,.0),(1.5,.85,.5),.014,200),
 (cut(bump(loft([(.04,1.12,-.55,.21,.21),(.20,1.12,-.55,.28,.28),(.36,1.12,-.55,.30,.30)]),lambda p:.010*np.sin(np.arctan2(p[:,1]+.55,p[:,0]-1.12)*22)*np.sin(p[:,2]*55)),loft([(.10,1.12,-.55,.18,.18),(.44,1.12,-.55,.27,.27)]),k=.01),'Withy',(.75,-.9,.0),(1.5,-.2,.45),.015,900),
 (un(lumpc(1.04,-.52,.35,.14,7),lumpc(1.22,-.60,.35,.13,8),lumpc(1.14,-.44,.38,.12,9),k=.02),'ClayRaw',(.8,-.85,.2),(1.45,-.25,.55),.016,700),lod=.28)

# ---------------------------------------------------------------- the old adit: a room of 8.8 x 6 m in a rocky hill
MX,MY,MT,MH=4.4,3.0,1.05,2.70; HF=5.05 # HF: how far in front of the middle the entrance stands
lampf=lambda x,y,z:un(box((x,y,z),(.075,.075,.012),.004),box((x,y,z+.20),(.085,.085,.016),.006),*[box((x+a*.066,y+b*.066,z+.10),(.009,.009,.10),.003) for a in(-1,1) for b in(-1,1)],cone((x,y,z+.21),(x,y,z+.42),.008),k=0)
facet=lambda p:.16*np.abs(np.sin(p[:,0]*1.13+.7*np.sin(p[:,2]*1.7)+.4))*np.abs(np.sin(p[:,1]*1.31+1.1))+.10*np.sin(p[:,0]*2.7+p[:,2]*1.9)*np.sin(p[:,1]*2.3-p[:,2]*1.3+.5)+.035*np.sin(p[:,0]*6.1)*np.sin(p[:,1]*5.3+1)*np.sin(p[:,2]*6.7)
inner=lambda p:.055*np.sin(p[:,0]*3.1+1)*np.sin(p[:,2]*3.7)+.055*np.sin(p[:,1]*3.3)*np.sin(p[:,2]*2.9+2)+.022*np.sin(p[:,0]*8.3)*np.sin(p[:,1]*7.7)*np.sin(p[:,2]*9.1)
gate_=slab(-.98,.98,-9,-MY+.6,-.5,2.18)
mw=lambda f:bump(f,inner)
mfront=mw(minus(slab(-MX-MT+.35,MX+MT-.35,-MY-MT+.45,-MY,-.2,MH+.05,.12),gate_)); mback=mw(slab(-MX-MT+.35,MX+MT-.35,MY,MY+MT-.45,-.2,MH+.05,.12))
mend=lambda s:mw(slab(min(s*MX,s*(MX+MT-.4)),max(s*MX,s*(MX+MT-.4)),-MY-.35,MY+.35,-.2,MH+.05,.12))
timber=un(*[box((s*1.04,-HF,1.12),(.14,.15,1.16),.035) for s in(-1,1)],box((0,-HF-.02,2.32),(1.50,.17,.16),.04),*[box((s*1.02,y,1.12),(.12,.12,1.14),.035) for s in(-1,1) for y in(-4.05,-MY-.12)],*[box((0,y,2.30),(1.26,.13,.13),.04) for y in(-4.05,-MY-.12)],k=.012)
prop('Adit_Front',(mfront,'Rock',(-MX-MT,-MY-MT,-.25),(MX+MT,-MY+.25,2.95),.075,3600),lod=0)
prop('Adit_Gate',(timber,'WoodDark',(-1.7,-HF-.3,-.03),(1.7,-MY+.1,2.6),.030,1800),(un(*[box((s*(1.15+.02*(i%2)),(-HF-MY)/2-.1,.16+.215*i),(.025,.98,.098),.01) for s in(-1,1) for i in range(10)],*[box((-1.05+.21*i,(-HF-MY)/2-.1,2.42),(.098,.98,.022),.01) for i in range(11)],k=0),'Wood',(-1.4,-HF-.1,-.02),(1.4,-MY+.1,2.5),.022,2200),(un(*[lampf(1.04-.0,-HF-.26,1.62)],k=0),'Iron',(.9,-HF-.42,1.55),(1.2,-HF-.1,2.1),.010,400),(ell((1.04,-HF-.26,1.72),(.032,.032,.060)),'Ember',(.95,-HF-.35,1.6),(1.15,-HF-.15,1.85),.010,100),lod=0)
prop('Adit_Back',(mback,'Rock',(-MX-MT,MY-.25,-.25),(MX+MT,MY+MT,2.95),.075,3000),lod=0)
prop('Adit_Left',(mend(-1),'Rock',(-MX-MT,-MY-.7,-.25),(-MX+.25,MY+.7,2.95),.075,2200),lod=0); prop('Adit_Right',(mend(1),'Rock',(MX-.25,-MY-.7,-.25),(MX+MT,MY+.7,2.95),.075,2200),lod=0)
low_=lambda f:(lambda p:np.maximum(f(p),p[:,2]-.40-.05*np.sin(p[:,0]*3.1)*np.sin(p[:,1]*2.7)))
prop('Adit_FrontLow',(low_(mfront),'Rock',(-MX-MT,-MY-MT,-.25),(MX+MT,-MY+.25,.6),.075,1100),lod=0); prop('Adit_BackLow',(low_(mback),'Rock',(-MX-MT,MY-.25,-.25),(MX+MT,MY+MT,.6),.075,900),lod=0)
prop('Adit_LeftLow',(low_(mend(-1)),'Rock',(-MX-MT,-MY-.7,-.25),(-MX+.25,MY+.7,.6),.075,700),lod=0); prop('Adit_RightLow',(low_(mend(1)),'Rock',(MX-.25,-MY-.7,-.25),(MX+MT,MY+.7,.6),.075,700),lod=0)
sup=lambda p,c,r,e=3.:((np.abs((p[:,0]-c[0])/r[0])**e+np.abs((p[:,1]-c[1])/r[1])**e+np.abs(p[:,2]/r[2])**e)**(1/e)-1)*min(r)
hill=lambda p:smin(smin(sup(p,(0,.25),(7.0,5.35,4.35)),sup(p,(-3.2,1.6),(4.3,4.2,5.35),2.4),.9),sup(p,(3.6,1.2),(3.9,4.1,4.75),2.4),.8)
hollow=lambda p:np.maximum(np.maximum(np.abs(p[:,0])-MX-.30,np.abs(p[:,1])-MY-.30),p[:,2]-MH-.02)
mouth_=lambda p:np.maximum(np.maximum(np.abs(p[:,0])-1.20,p[:,1]+MY+.1),p[:,2]-2.46)
prop('Adit_Hill',(minus(bump(hill,lambda p:-facet(p)*1.0),hollow,mouth_),'Rock',(-7.6,-5.9,-.5),(7.9,6.4,5.9),.11,8500),
 (lambda p:smax(bump(hill,lambda q:-facet(q)*.8)(p)-.09,3.25+.55*np.sin(p[:,0]*1.1+1)*np.sin(p[:,1]*.9)+.16*np.sin(p[:,0]*3.1+p[:,1]*2.3)-p[:,2],.10),'Turf',(-7.6,-5.9,2.3),(7.9,6.4,6.0),.10,3600),
 (un(*[bump(ell((x,y,z),(r,r*.85,r*.75)),lambda p,s=s,r=r:-r*(.30*np.abs(np.sin(p[:,0]*2.9/r**.5+s))*np.abs(np.sin(p[:,1]*3.1/r**.5+2*s))+.16*np.abs(np.sin(p[:,2]*3.7/r**.5+s)))) for x,y,z,r,s in((-2.0,-5.35,.12,.62,1),(-2.75,-5.0,.22,.80,2),(2.15,-5.4,.10,.55,3),(3.1,-5.05,.2,.78,4),(6.6,-3.2,.2,.85,5),(-6.5,-3.0,.2,.90,6),(-1.55,-5.75,.02,.33,7),(1.7,-5.85,.02,.30,8))],k=.02),'Gravel',(-7.7,-6.4,-.4),(7.8,-2.0,1.1),.055,2600),lod=.3)
prop('Adit_Floor',(bump(un(slab(-MX-.3,MX+.3,-MY-.3,MY+.3,-.08,.03),slab(-1.25,1.25,-HF-.9,-MY+.2,-.08,.03),k=.1),lambda p:.014*np.sin(p[:,0]*3.7)*np.sin(p[:,1]*4.1)+.007*np.sin(p[:,0]*11)*np.sin(p[:,1]*13)),'Gravel',(-MX-.4,-HF-1.1,-.12),(MX+.4,MY+.4,.1),.09,1300),
 # planks for the truck
 (un(*[box((x,-2.35,.055),(.085,3.75,.020),.008) for x in(-.26,.26)],*[box((0,-5.7+.62*i,.040),(.42,.055,.018),.008) for i in range(11)],k=0),'Wood',(-.6,-6.2,.0),(.6,1.6,.12),.020,1400),lod=0)
frames=un(*[box((x,s*(MY-.20),1.25),(.105,.105,1.27),.03) for x in(-2.55,2.55) for s in(-1,1)],*[box((x,0,2.52),(.115,MY-.06,.115),.03) for x in(-2.55,2.55)],*[cone((x,s*(MY-.24),1.95),(x,s*(MY-.80),2.46),.052) for x in(-2.55,2.55) for s in(-1,1)],k=.012)
prop('Adit_Props',(frames,'WoodDark',(-2.8,-3.1,-.03),(2.8,3.1,2.68),.030,2400),(un(lampf(-2.55,.9,1.98),lampf(2.55,-.6,1.98),k=0),'Iron',(-2.75,-.8,1.9),(2.75,1.1,2.48),.010,900),(un(*[ell((x,y,2.08),(.032,.032,.060)) for x,y in((-2.55,.9),(2.55,-.6))],k=0),'Ember',(-2.65,-.7,1.98),(2.65,1.0,2.18),.010,200),
 # the truck, kegs, a ladder
 (un(minus(box((0,.45,.44),(.40,.58,.24),.02),box((0,.45,.52),(.35,.53,.24),.01)),*[box((s*.405,.45,.44),(.012,.60,.03),.006) for s in(-1,1)],k=0),'Wood',(-.5,-.2,.15),(.5,1.1,.75),.020,1000),(un(*[lambda p,x=x,y=y:np.maximum(np.hypot(p[:,1]-y,p[:,2]-.17)-.105,np.abs(p[:,0]-x)-.030) for x in(-.27,.27) for y in(.12,.78)],*[cone((-.27,y,.17),(.27,y,.17),.022) for y in(.12,.78)],*[box((0,y,.47),(.414,.018,.245),.006) for y in(-.02,.92)],k=0),'Iron',(-.45,-.1,.03),(.45,1.0,.75),.012,1200),
 (un(*[bump(ell((-.18+.18*(i%3),.18+.27*(i//3),.66),(.16,.17,.12)),lambda p:.035*np.sin(p[:,0]*19)*np.sin(p[:,1]*17)*np.sin(p[:,2]*23)) for i in range(9)],k=.01),'OreRed',(-.4,-.1,.5),(.4,1.05,.85),.020,900),
 (un(*[cone((x,2.86,.0),(x,2.66,2.35),.034) for x in(3.42,3.86)],*[cone((3.42,2.85-.20*z/2.35,z),(3.86,2.85-.20*z/2.35,z),.024) for z in(.35,.72,1.09,1.46,1.83,2.20)],k=.004),'Wood',(3.3,2.5,-.03),(4.0,3.0,2.45),.018,900),lod=0)

# ---------------------------------------------------------------- the good house: white walls on stone, carved wood, shingles
plinth=slab(-3.56,3.56,-2.36,-2.20,-.03,.46,.05); notch=slab(-.72,.72,-3,-1.5,-1,2,.01)
def crest(x,y,z): return un(box((x,y,z+.64),(.66,.055,.055),.015),lambda p:np.maximum(np.maximum(np.abs(p[:,1]-y)-.030,z+.66-p[:,2]),p[:,2]-z-.70-.20*np.cos(np.clip((p[:,0]-x)/.62,-1,1)*np.pi/2)**.8+.03*np.abs(np.sin((p[:,0]-x)*14))),*[ell((x+d,y-.035,z+.76),(.045,.02,.045)) for d in(-.22,0,.22)],k=.004)
wide('Good_Front',(front,'White',(-3.55,-2.36,-.05),(3.55,-1.98,2.92),.034,5200),(minus(stone(plinth),notch),'Stone',(-3.66,-2.46,-.05),(3.66,-2.12,.56),.042,700),
 (un(w1,w2,df,corner(-3.42,-2.26),corner(3.42,-2.26),box((0,-2.30,2.70),(3.52,.05,.075),.02),k=0),'WoodDark',*F(-3.65,3.65,-.03,2.95),.021,3300),(un(s1,s2,k=0),'ClothC',*F(-3.05,3.05,.95,2.2),.016,1700),(un(g1,g2,k=0),'Glass',*F(-2.7,2.7,1,2.15),.03,60),
 (un(crest(-2.08,-2.42,1.56),crest(2.08,-2.42,1.56),k=0),'Wood',(-2.9,-2.55,2.05),(2.9,-2.3,2.6),.014,1600),(un(*[box((x,-2.02,1.02),(.60,.09,.035),.02) for x in(-2.08,2.08)],k=0),'Wood',(-2.8,-2.2,.95),(2.8,-1.85,1.1),.022,200),
 # flowers painted beside the door
 (un(*[ell((s*(.95+.10*np.cos(a)),-2.262,1.62+.10*np.sin(a)),(.050,.008,.050)) for s in(-1,1) for a in np.arange(5)*2*np.pi/5],*[ell((s*.95+.0,-2.262,1.05),(.045,.008,.10)) for s in(-1,1)],k=.004),'Accent',(-1.15,-2.29,.9),(1.15,-2.24,1.8),.009,900),
 (un(*[tube([(s*.95,-2.262,.62),(s*.93,-2.262,1.1),(s*.95,-2.262,1.55)],[.012]*3) for s in(-1,1)],*[ell((s*(.95+d*.09),-2.262,z),(.075,.008,.030)) for s in(-1,1) for d,z in((-1,.80),(1,.92),(-1,1.22),(1,1.34))],k=.004),'LeafGreen',(-1.15,-2.29,.55),(1.15,-2.24,1.6),.009,900))
backG=slab(-3.56,3.56,2.20,2.36,-.03,.46,.05)
wide('Good_Back',(clay(slab(-OX,OX,IY,OY,-.02,TOP,.05)),'White',(-3.55,1.98,-.05),(3.55,2.36,2.92),.05,1600),(stone(backG),'Stone',(-3.66,2.1,-.05),(3.66,2.46,.56),.045,500),(un(corner(-3.42,2.26),corner(3.42,2.26),box((0,2.30,2.70),(3.52,.05,.075),.02),k=0),'WoodDark',(-3.65,2.0,-.03),(3.65,2.45,2.95),.03,260))
def endG(a,lowly=False,wallm='White',shut='ClothC'):
    side=lambda f:rot(f,a); top=.5 if lowly else 2.92; c=lowcut if lowly else (lambda f:f); w=clay(slab(-IY,IY,-OX,-IX,-.02,TOP,.05) if lowly else minus(slab(-IY,IY,-OX,-IX,-.02,TOP,.05),hole2(0,-4,-3)))
    lo=(-3.75,-2.2,-.05) if a<0 else (2.95,-2.2,-.05); hi=(-2.95,2.2,top) if a<0 else (3.75,2.2,top); base=(side(c(stone(slab(-2.24,2.24,-3.56,-3.40,-.03,.46,.05)))),'Stone',lo,hi,.042,500)
    return ((side(c(w)),wallm,lo,hi,.040,500),base) if lowly else ((side(w),wallm,lo,hi,.034,3000),base,(side(wS),'WoodDark',lo,hi,.022,1000),(side(sS),shut,lo,hi,.018,800),(side(gS),'Glass',lo,hi,.03,40))
wide('Good_Left',*endG(-90)); wide('Good_Right',*endG(90)); wide('Good_LeftLow',*endG(-90,True)); wide('Good_RightLow',*endG(90,True))
wide('Good_FrontLow',(lowcut(front),'White',(-3.55,-2.36,-.05),(3.55,-1.98,.5),.034,700),(lowcut(minus(stone(plinth),notch)),'Stone',(-3.66,-2.46,-.05),(3.66,-2.12,.5),.042,500),(frame,'WoodDark',*F(-1.0,1.0,-.03,.5),.022,300))
wide('Good_BackLow',(lowcut(clay(slab(-OX,OX,IY,OY,-.02,TOP,.05))),'White',(-3.55,1.98,-.05),(3.55,2.36,.5),.045,400),(lowcut(stone(backG)),'Stone',(-3.66,2.1,-.05),(3.66,2.46,.5),.045,400))
horse=lambda s:un(*[tube([(s*3.0,d*.42,5.18),(s*3.02,-d*.05,5.66),(s*3.03,-d*.26,5.98),(s*3.03,-d*.44,6.02)],[.055,.050,.055,.030]) for d in(-1,1)],k=.02)
prop('Good_Roof',(roof(4.12+GX,3.0+GY,2.52,5.55,3.0,'shake',.24),'Shingle',*bx(4.4+GX,3.3+GY,2.1,5.8),.052,10000),(shed,'Shingle',(-4.05-GX,-4.7-GY,2.0),(4.05+GX,-2.1-GY,3.1),.045,3600),(un(cone((-3.05,0,5.57),(3.05,0,5.57),.07),horse(-1),horse(1),k=.015),'Wood',*bx(3.3,.6,5.0,6.15),.024,900),
 (un(chim(-2.85,1.60,3.2,5.75,.34),k=0),'White',(-3.45,1.0,3.3),(-2.25,2.2,5.95),.04,300),(un(*[box((-2.85,1.60,z),(.355,.355,.045),.02) for z in(5.30,5.52)],k=0),'ClothA',(-3.4,1.1,5.2),(-2.3,2.1,5.6),.03,200))
wide('Good_Porch',(un(*[tube([(x,PY,0),(x,PY,.72),(x,PY,.80),(x,PY,1.30),(x,PY,1.72),(x,PY,1.82),(x,PY,2.30)],[.085,.085,.060,.092,.060,.090,.085]) for x in px],*[arc(a+.08,b-.08,PY,2.30,.46,0,.050) for a,b in zip(px[:-1],px[1:])],box((0,PY,2.34),(3.72,.10,.09),.025),*[box(((a+b)/2,PY,z),((b-a)/2,.050,.038),.012) for a,b in((-3.35,-1.31),(1.31,3.35)) for z in(.10,.74)],
  *[lambda p,x=a+(b-a)*(i+.5)/6:np.maximum(np.maximum(np.abs(p[:,0]-x)-.075+.035*np.abs(np.sin((p[:,2]-.1)*np.pi/.30)),np.abs(p[:,1]-PY)-.018),np.abs(p[:,2]-.42)-.30) for a,b in((-3.35,-1.31),(1.31,3.35)) for i in range(6)],k=.008),'Wood',(-3.9,-3.95,-.03),(3.9,-3.4,2.55),.021,4200),
 (stone(slab(-3.62,3.62,-3.86,-2.30,-.08,.05,.03)),'Stone',(-3.75,-4.0,-.12),(3.75,-2.2,.12),.05,700))

# ---------------------------------------------------------------- the stone house: plaster and brick under tiles
quoin=lambda x,y,sx,sy,z1=2.70:un(*[box((x-sx*(.15 if i%2 else .06),y-sy*(.075 if i%2 else .15),.60+.215*(i+.5)),((.19 if i%2 else .10),(.115 if i%2 else .19),.098),.018) for i in range(int((z1-.60)/.215))],k=0) # the walls are .20 thick, nothing looks into the room
def surround(x,y=-2.30,z=1.56): # brick round a window, an arch above it
    n=9; r=.66; s=[box((x+d*.64,y-.03,z-.50+.158*i),(.095 if i%2 else .125,.055,.068),.012) for d in(-1,1) for i in range(7)]
    for i in range(n): a=np.pi*(.16+.68*i/(n-1)); s.append(box((x+r*1.02*np.cos(a),y-.03,z+.24+r*.66*np.sin(a)),(.062,.055,.105),.012,R('Y',90-math.degrees(a))))
    return un(*s,box((x,y-.06,z-.62),(.82,.10,.055),.015),k=0)
grille=lambda x,y=-2.36,z=1.56:un(*[cone((x+d,y,z-.52),(x+d,y,z+.52),.012) for d in(-.25,0,.25)],*[cone((x-.46,y,z+d),(x+.46,y,z+d),.012) for d in(-.26,.12)],k=0)
wf=lambda x,z=1.56,y=-2.30:un(*[box((x+a,y-.02,z+b),(c,.05,e),.015) for a,b,c,e in((-.50,0,.05,.55),(.50,0,.05,.55),(0,.52,.55,.05),(0,-.52,.55,.05),(0,0,.026,.5),(0,.16,.5,.024),(0,-.18,.5,.024))],k=0)
gls=lambda x,z=1.56,y=-2.30:box((x,y+.01,z),(.5,.025,.52),.01)
portal=lambda p:np.maximum(np.maximum(arch(1.02,1.52,-2.46,-2.22)(p),-arch(.70,1.52,-9,9)(p)),-p[:,2])+.014*(np.abs(np.sin(np.where(p[:,2]>1.52,np.arctan2(p[:,2]-1.52,p[:,0])*6.5,p[:,2]*np.pi/.20)))<.16)
plinS=slab(-3.60,3.60,-2.42,-2.20,-.03,.60,.05)
cornice=lambda y,s:un(box((0,y,2.80),(3.60,.10,.050),.015),*[box((-3.42+.285*i,y+s*.0,2.68),(.075,.085,.055),.012) for i in range(25)],k=0)
wide('Stone_Front',(front,'White',(-3.55,-2.36,-.05),(3.55,-1.98,2.92),.034,5200),(minus(stone(plinS),notch),'Rock',(-3.7,-2.52,-.05),(3.7,-2.12,.70),.042,800),
 (un(quoin(-3.46,-2.30,-1,-1),quoin(3.46,-2.30,1,-1),surround(-2.08),surround(2.08),portal,cornice(-2.32,-1),k=0),'Brick',(-3.75,-2.55,-.03),(3.75,-2.05,2.95),.019,9000),
 (un(wf(-2.08),wf(2.08),box((0,-2.26,2.14),(.70,.10,.05),.01),k=0),'WoodDark',*F(-2.7,2.7,.9,2.25),.019,1500),(un(gls(-2.08),gls(2.08),k=0),'Glass',*F(-2.7,2.7,1,2.15),.03,60),(un(grille(-2.08),grille(2.08),k=0),'Iron',*F(-2.7,2.7,.95,2.2),.010,1200),
 (un(*[box((x,-2.02,1.02),(.60,.09,.035),.02) for x in(-2.08,2.08)],k=0),'Wood',(-2.8,-2.2,.95),(2.8,-1.85,1.1),.022,200))
plinB=slab(-3.60,3.60,2.20,2.42,-.03,.60,.05)
wide('Stone_Back',(clay(slab(-OX,OX,IY,OY,-.02,TOP,.05)),'White',(-3.55,1.98,-.05),(3.55,2.36,2.92),.05,1600),(stone(plinB),'Rock',(-3.7,2.1,-.05),(3.7,2.52,.70),.045,600),(un(quoin(-3.46,2.30,-1,1),quoin(3.46,2.30,1,1),cornice(2.32,1),k=0),'Brick',(-3.75,2.0,-.03),(3.75,2.55,2.95),.022,3600))
def endS(a,lowly=False):
    side=lambda f:rot(f,a); top=.6 if lowly else 2.95; c=lowcut if lowly else (lambda f:f); w=clay(slab(-IY,IY,-OX,-IX,-.02,TOP,.05) if lowly else minus(slab(-IY,IY,-OX,-IX,-.02,TOP,.05),hole2(0,-4,-3)))
    lo=(-3.80,-2.3,-.05) if a<0 else (2.95,-2.3,-.05); hi=(-2.95,2.3,top) if a<0 else (3.80,2.3,top); base=(side(c(stone(slab(-2.28,2.28,-3.62,-3.40,-.03,.60,.05)))),'Rock',lo,hi,.042,500)
    cor=un(surround(0,-3.50),box((0,-3.52,2.80),(2.40,.10,.050),.015),*[box((-2.28+.285*i,-3.52,2.68),(.075,.085,.055),.012) for i in range(17)],k=0)
    return ((side(c(w)),'White',lo,hi,.040,500),base) if lowly else ((side(w),'White',lo,hi,.034,3000),base,(side(cor),'Brick',lo,hi,.020,3600),(side(wf(0,1.56,-3.50)),'WoodDark',lo,hi,.020,800),(side(gls(0,1.56,-3.50)),'Glass',lo,hi,.03,40),(side(grille(0,-3.56)),'Iron',lo,hi,.011,600))
wide('Stone_Left',*endS(-90)); wide('Stone_Right',*endS(90)); wide('Stone_LeftLow',*endS(-90,True)); wide('Stone_RightLow',*endS(90,True))
wide('Stone_FrontLow',(lowcut(front),'White',(-3.55,-2.36,-.05),(3.55,-1.98,.5),.034,700),(lowcut(minus(stone(plinS),notch)),'Rock',(-3.7,-2.52,-.05),(3.7,-2.12,.5),.042,600),(lowcut(portal),'Brick',(-1.1,-2.55,-.03),(1.1,-2.05,.5),.022,300))
wide('Stone_BackLow',(lowcut(clay(slab(-OX,OX,IY,OY,-.02,TOP,.05))),'White',(-3.55,1.98,-.05),(3.55,2.36,.5),.045,400),(lowcut(stone(plinB)),'Rock',(-3.7,2.1,-.05),(3.7,2.52,.5),.045,500))
bchim=lambda x,y,z0,z1,r:bump(un(box((x,y,(z0+z1)/2),(r,r,(z1-z0)/2),.03),box((x,y,z1),(r+.07,r+.07,.07),.02),box((x,y,z1-.22),(r+.04,r+.04,.04),.015),k=.01),lambda p:-.010*(np.abs(np.sin(p[:,2]*np.pi/.11))<.18))
PG=-3.72 # the porch: two round pillars, a pediment and steps
def tiles(p): # a small roof with the ridge along Y, over the steps
    ax=np.abs(p[:,0]); H=.86; n=math.hypot(H,1.62); h=(ax*H+(p[:,2]-3.52)*1.62)/n; s=(3.52-p[:,2])/.25; i=np.floor(s); w=s-i; u=(p[:,1])/.24+.5*(i%2); j=np.floor(u)
    return smax(smax(h-.045*w-.012*hash2(i,j),-(h+.13),.02),np.maximum(ax-1.66,np.maximum(p[:,1]+2.2+GY,-(p[:,1]-PG+.36))),.03)*.85
prop('Stone_Roof',(roof(4.02+GX,2.90+GY,2.80,6.15,3.05,'shake',.22),'Tile',*bx(4.3+GX,3.2+GY,2.4,6.4),.052,10500),(un(cone((-3.1,0,6.18),(3.1,0,6.18),.085),*[ell((s*3.1,0,6.30),(.12,.12,.16)) for s in(-1,1)],k=.03),'Brick',*bx(3.35,.25,6.0,6.55),.026,500),(un(bchim(-2.85,1.60,3.2,6.55,.36),bchim(2.95,1.10,3.4,6.45,.30),k=0),'Brick',(-3.5,.6,3.3),(3.5,2.2,6.75),.036,1100))
prop('Stone_Porch',(un(*[tube([(s*1.28,PG,0),(s*1.28,PG,.30),(s*1.28,PG,.36),(s*1.28,PG,1.95),(s*1.28,PG,2.02),(s*1.28,PG,2.34)],[.24,.24,.175,.150,.21,.21]) for s in(-1,1)],k=.01),'White',(-1.6,-4.05,-.03),(1.6,-3.4,2.45),.026,1500),
 (un(arc(-1.36,1.36,PG,2.62,.30,0,.15),*[box((s*1.28,(PG-2.3-GY)/2-.05,2.52),(.13,(-2.3-GY-PG)/2+.1,.12),.02) for s in(-1,1)],k=.01),'White',(-1.6,-4.0,2.2),(1.6,-2.6,2.8),.026,800),(lambda p:np.maximum(np.maximum(np.abs(p[:,1]-PG)-.10,2.60-p[:,2]),(np.abs(p[:,0])*.86+(p[:,2]-3.40)*1.62)/1.834),'White',(-1.7,-3.95,2.5),(1.7,-3.5,3.5),.035,300),
 (tiles,'Tile',(-1.85,-4.25,2.5),(1.85,-2.55,3.75),.036,2600),(un(*[ell((.0+.13*np.cos(a),PG-.105,2.95+.13*np.sin(a)),(.050,.012,.050)) for a in np.arange(6)*np.pi/3],ell((0,PG-.108,2.95),(.055,.015,.055)),k=0),'Brick',(-.25,PG-.15,2.75),(.25,PG-.08,3.15),.011,500),
 (stone(un(slab(-1.62,1.62,-4.18,-2.75,-.08,.06,.03),slab(-1.46,1.46,-3.98,-2.75,.0,.10,.03),k=0)),'Rock',(-1.75,-4.3,-.12),(1.75,-2.6,.16),.040,700))

# ---------------------------------------------------------------- the palace: an upper storey, a balcony over the door, a gable and a corner turret
# The ground floor is the one of the stone house, so the room and the furniture stay as they are. Everything here is gone while the hero is inside.
UX,UY,U0,U1=4.02,2.72,2.86,5.56; RX,RY=1.80,3.18 # the upper storey and its middle part, which stands a little forward
def nr(f,lo,hi,m=.16): # a small thing in a large box is asked only near itself
    lo,hi=np.array(lo,float)-m,np.array(hi,float)+m
    def g(p):
        q=np.all((p>lo)&(p<hi),axis=1); o=np.full(len(p),.12)
        if q.any(): o[q]=np.minimum(f(p[q]),9)
        return o
    return g
at_=lambda f,x,y,z:(lambda p,o=np.array([x,y,z],float):f(p-o))
aw=lambda x,z,w,h,b,y0,y1:at_(lambda p:np.maximum(arch(w,h,y0,y1)(p),-b-p[:,2]),x,0,z) # an opening with a round head
def win(x,d,z=4.12,w=.40,h=.42,b=.62): # hole, frame of brick, wood and glass of a window in a wall that looks to -Y
    fr=minus(aw(x,z,w+.13,h,b+.05,-d-.075,-d+.03),aw(x,z,w,h,b,-9,9)); sill=box((x,-d-.07,z-b-.07),(w+.24,.10,.05),.015); key=box((x,-d-.09,z+h+w+.07),(.075,.075,.12),.015)
    wood=un(minus(aw(x,z,w,h,b,-d+.02,-d+.08),aw(x,z,w-.055,h,b-.055,-9,9)),box((x,-d+.05,z-.06),(.022,.03,b+.30),.005),*[box((x,-d+.05,z+q),(w-.02,.03,.020),.005) for q in(-.22,.16,.44)],k=0)
    lo,hi=(x-w-.3,-d-.25,z-b-.2),(x+w+.3,-d+.2,z+h+w+.25)
    return tuple(nr(f,lo,hi) for f in(aw(x,z,w,h,b,-9,-d+.15),un(fr,sill,key,k=0),wood,aw(x,z,w+.02,h,b,-d+.09,-d+.17)))
_w=[(0,UY,-2.95),(0,UY,2.95),(0,RY,-1.18),(0,RY,1.18),(180,UY,-2.7),(180,UY,0),(180,UY,2.7),(-90,UX,-1.1),(-90,UX,1.1),(90,UX,-1.1),(90,UX,1.1)]
W_=[tuple(rot(f,a) for f in win(x,d,w=.27 if d==RY else .40)) for a,d,x in _w]
bdoor=aw(0,3.70,.50,.52,.80,-9,-RY+.16); bframe=minus(aw(0,3.70,.64,.52,.80,-RY-.08,-RY+.03),aw(0,3.70,.50,.52,.80,-9,9))
bleaf=un(*[box((s_*.245,-RY+.12,3.72),(.235,.03,.86),.015) for s_ in(-1,1)],*[box((s_*.245,-RY+.085,z),(.16,.02,.24),.03) for s_ in(-1,1) for z in(3.28,3.92)],k=.004)
body=un(box((0,0,(U0+U1)/2),(UX,UY,(U1-U0)/2),.04),box((0,-(RY+1)/2,(U0+U1)/2),(RX,(RY-1)/2,(U1-U0)/2),.04),k=0)
belt=lambda z,o,h:un(box((0,0,z),(UX+o,UY+o,h),.015),box((0,-(RY+1)/2,z),(RX+o,(RY-1)/2+o,h),.015),k=0)
bb=lambda c,h,r_=.012:nr(box(c,h,r_),tuple(np.array(c)-h),tuple(np.array(c)+h))
dent=un(*[bb((-UX-.05+.30*i,-UY-.06,5.33),(.075,.085,.06),.012) for i in range(28) if abs(-UX-.05+.30*i)>RX],*[bb((-UX+.0+.30*i,UY+.06,5.33),(.075,.085,.06),.012) for i in range(28)],*[bb((s_*(UX+.06),-UY+.1+.30*i,5.33),(.085,.075,.06),.012) for s_ in(-1,1) for i in range(19)],*[bb((-1.65+.30*i,-RY-.06,5.33),(.075,.085,.06),.012) for i in range(12)],k=0)
uq=un(*[bb((x-sx*(.10 if i%2 else .02),y-sy*(.02 if i%2 else .10),3.10+.215*(i+.5)),((.19 if i%2 else .11),(.11 if i%2 else .19),.098),.018) for x,y,sx,sy in((UX-.06,-UY+.06,1,-1),(-UX+.06,UY-.06,-1,1),(UX-.06,UY-.06,1,1),(-RX+.06,-RY+.06,-1,-1),(RX-.06,-RY+.06,1,-1)) for i in range(10)],k=0)
def gw(z): # half width of the gable: two waves and a round head
    z=np.asarray(z); a=1.86-.62*np.clip((z-5.72)/.72,0,1)**.55; b=1.10-.50*np.clip((z-6.62)/.62,0,1)**.6; c=.62*np.sqrt(np.clip(1-((z-7.30)/.52)**2,0,1))
    return np.where(z<6.50,a,np.where(z<7.30,b,c))
gab=lambda o,y0,y1,top=7.82:(lambda p:np.maximum(np.maximum((np.abs(p[:,0])-gw(p[:,2]-o)-o)*.62,np.maximum(y0-p[:,1],p[:,1]-y1)),np.maximum(U1-.12-p[:,2],p[:,2]-top-o)))
eye_=lambda r,y0,y1:(lambda p:np.maximum(np.hypot(p[:,0],p[:,2]-6.42)-r,np.maximum(y0-p[:,1],p[:,1]-y1)))
TX,TY,TR=-UX+.02,-UY+.02,.98 # the turret grows out of the corner
def turret(p):
    r=np.hypot(p[:,0]-TX,p[:,1]-TY); z=p[:,2]; R_=np.where(z<2.95,TR*np.clip((z-1.95)/1.0,.05,1)**.55,TR)
    return np.maximum((r-R_)*.75,np.maximum(1.98-z,z-6.62))
def ring(z,o,h): return lambda p:np.maximum(np.abs(np.hypot(p[:,0]-TX,p[:,1]-TY)-TR-o/2+.06)-o/2-.06,np.abs(p[:,2]-z)-h)
tw=[tuple(at_(rot(f,a),TX,TY,0) for f in win(0,TR-.05,z=5.36,w=.22,h=.26,b=.46)) for a in(-125,-45,35)]
tl=[tuple(at_(rot(f,a),TX,TY,0) for f in win(0,TR-.05,z=3.75,w=.20,h=.20,b=.34)) for a in(-90,0)]
tw=tw+tl
def onion(p):
    z=p[:,2]; r=np.hypot(p[:,0]-TX,p[:,1]-TY); a=np.arctan2(p[:,1]-TY,p[:,0]-TX)
    R_=np.interp(z,[6.52,6.62,6.80,7.10,7.45,7.80,8.10,8.35,8.75,9.05],[1.20,1.24,1.02,1.10,1.12,.86,.50,.26,.13,.05])
    return np.maximum((r-R_-.022*np.abs(np.cos(a*6)))*.6,np.maximum(6.50-z,z-9.05))
prop('Palace_Roof',(minus(body,*[w[0] for w in W_],bdoor),'White',(-4.1,-3.3,2.8),(4.1,2.8,5.62),.040,7000),
 (un(*[w[1] for w in W_],bframe,belt(2.95,.09,.07),belt(5.48,.16,.07),dent,uq,k=0),'Brick',(-4.35,-3.5,2.84),(4.35,3.05,5.6),.024,15000),
 (un(*[w[2] for w in W_],bleaf,k=0),'WoodDark',(-4.1,-3.3,3.0),(4.1,2.8,5.2),.020,6000),(un(*[w[3] for w in W_],k=0),'Glass',(-4.1,-3.3,3.3),(4.1,2.8,5.1),.032,700),
 (minus(gab(0,-RY,-2.80),eye_(.27,-9,-RY+.12)),'White',(-2.0,-3.3,5.4),(2.0,-2.7,7.95),.030,1600),
 (un(minus(gab(.085,-RY-.07,-2.74),gab(-.045,-9,9,7.80)),minus(eye_(.38,-RY-.07,-RY+.04),eye_(.27,-9,9)),box((0,-3.0,7.95),(.17,.15,.11),.02),k=0),'Brick',(-2.15,-3.4,5.4),(2.15,-2.6,8.15),.022,3600),(eye_(.29,-RY+.06,-RY+.14),'Glass',(-.35,-3.2,6.0),(.35,-2.9,6.8),.03,80),
 (roof(UX+.52,UY+.46,5.40,8.62,2.75,'shake',.22),'Tile',*bx(UX+.85,UY+.80,5.0,8.9),.056,10500),(un(cone((-2.78,0,8.65),(2.78,0,8.65),.085),*[ell((s_*2.78,0,8.80),(.13,.13,.18)) for s_ in(-1,1)],k=.03),'Brick',*bx(3.05,.25,8.45,9.1),.026,500),
 (un(bchim(1.9,1.35,6.2,9.0,.34),bchim(-1.7,1.45,6.2,8.9,.34),k=0),'Brick',(-2.3,.9,6.3),(2.4,1.9,9.2),.036,1100),
 (minus(turret,*[w[0] for w in tw]),'White',(-5.1,-3.8,1.9),(-2.9,-1.6,6.7),.032,3200),(un(ring(2.95,.13,.07),ring(4.62,.10,.055),ring(6.52,.18,.08),*[w[1] for w in tw],k=0),'Brick',(-5.35,-4.05,2.7),(-2.7,-1.4,6.7),.022,3800),
 (un(*[w[2] for w in tw],k=0),'WoodDark',(-5.1,-3.8,3.2),(-2.9,-1.6,6.1),.018,700),(un(*[w[3] for w in tw],k=0),'Glass',(-5.1,-3.8,3.2),(-2.9,-1.6,6.1),.028,200),
 (onion,'Copper',(-5.4,-4.1,6.4),(-2.6,-1.3,9.1),.036,3000),(un(ell((TX,TY,9.12),(.13,.13,.13)),cone((TX,TY,9.0),(TX,TY,9.95),.022),box((TX+.17,TY,9.72),(.17,.010,.10),.004),ell((0,-3.0,8.18),(.12,.12,.14)),k=.01),'Gold',(-4.3,-3.3,8.0),(.3,-2.3,10.0),.018,900))
PX=(-2.55,-1.22,1.22,2.55); PB=-3.80
balu=lambda x,y:nr(tube([(x,y,2.93),(x,y,3.02),(x,y,3.14),(x,y,3.28),(x,y,3.42),(x,y,3.50)],[.055,.032,.066,.040,.030,.052]),(x-.07,y-.07,2.92),(x+.07,y+.07,3.52),.08)
prop('Palace_Porch',(un(*[tube([(x,PB,0),(x,PB,.26),(x,PB,.32),(x,PB,1.95),(x,PB,2.02),(x,PB,2.30)],[.235,.235,.170,.145,.205,.205]) for x in PX],k=.01),'White',(-2.9,-4.1,-.03),(2.9,-3.5,2.4),.026,2800),
 (un(*[arc(a-.05,b+.05,PB,2.56,.28,0,.15) for a,b in zip(PX[:-1],PX[1:])],*[box((s_*2.55,-3.25,2.48),(.13,.60,.13),.02) for s_ in(-1,1)],box((0,-3.33,2.66),(2.74,.64,.11),.02),k=.01),'White',(-2.9,-4.1,2.1),(2.9,-2.6,2.85),.028,1800),
 (un(box((0,-3.36,2.83),(2.86,.70,.075),.02),box((0,PB-.02,3.56),(2.70,.075,.045),.02),*[box((s_*2.62,-3.50,3.56),(.075,.34,.045),.02) for s_ in(-1,1)],*[box((s_*x,PB-.02,3.24),(.10,.10,.38),.02) for s_ in(-1,1) for x in(2.62,1.22)],k=0),'Brick',(-3.0,-4.2,2.7),(3.0,-2.6,3.75),.026,2200),
 (un(*[balu(x,PB-.02) for x in np.concatenate([np.linspace(-2.38,-1.46,5),np.linspace(-.98,.98,9),np.linspace(1.46,2.38,5)])],*[balu(s_*2.62,y) for s_ in(-1,1) for y in(-3.56,-3.34)],k=0),'White',(-2.8,-4.0,2.88),(2.8,-3.2,3.56),.018,5200),
 (stone(un(slab(-2.92,2.92,-4.28,-2.75,-.08,.06,.03),slab(-2.78,2.78,-4.08,-2.75,.0,.10,.03),k=0)),'Rock',(-3.05,-4.4,-.12),(3.05,-2.6,.16),.044,800))

# ---------------------------------------------------------------- the stone storehouse, 4.9 x 3.6
SXh,SYh,ST=2.28,1.58,2.42
brickw=lambda p:(lambda side,u,v:(lambda j:(lambda u2:(lambda i:np.minimum(np.minimum(u2-i,1-u2+i)*.30,np.minimum(v-j,1-v+j)*.135))(np.floor(u2)))(u+.5*(j%2)))(np.floor(v)))(None,np.where(np.abs(p[:,0])/SXh>np.abs(p[:,1])/SYh,p[:,1],p[:,0])/.30,p[:,2]/.135)
swall=box((0,0,ST/2),(SXh,SYh,ST/2+.02),.03)
def scatter(hx,hy,z0,z1,keep,seed,out=.014,free=lambda side,u,z:True): # single bricks that stand out of a smooth wall, neighbours together
    L,H=.235,.115
    def f(p):
        r=np.full(len(p),9.)
        for a,(half,off) in enumerate([(hx,hy),(hy,hx)]):
            u=p[:,a]; o=p[:,1-a]; side=a*2+(o>0); j=np.floor((p[:,2]-z0)/H); i=np.floor((u+half)/L+.5-.5*(j%2)); uc=-half+(i+.5*(j%2))*L; zc=z0+(j+.5)*H
            k=.5+.5*np.sin(uc*2.3+seed+side*1.7)*np.sin(zc*3.1+seed*2+side)+.35*(hash2(i+side*31,j+seed*7)-.5)
            ok=(np.abs(uc)<=half-.16)&(zc>z0)&(zc<z1)&(k>=keep)&free(side,uc,zc)
            w=np.abs(np.abs(o)-off)-out; r=np.minimum(r,np.where(ok,np.maximum(np.maximum(np.abs(u-uc)-.105,np.abs(p[:,2]-zc)-.045),w),np.maximum(.05,w)))
        return r
    return f
near_=lambda side,u,z:(side!=0)|(np.abs(u)>.90)&~((np.abs(u)>1.0)&(np.abs(u)<1.86)&(z>1.32))
brA=scatter(SXh,SYh,.55,2.36,.66,1,free=near_); brB=scatter(SXh,SYh,.55,2.36,.70,4,free=near_)
butt=un(*[lambda p,x=x,y=y:np.maximum(np.maximum(np.abs(p[:,0]-x)-.24+.0*p[:,2],np.abs(p[:,1]-y)-.30+.10*p[:,2]),np.maximum(p[:,2]-1.95,-.03-p[:,2])) for x in(-2.12,2.12) for y in(-1.66,1.66)],k=0)
dS=arch(.60,1.28,-1.75,-1.45)
prop('StoneStore',(minus(bump(swall,lambda p:.010*np.sin(p[:,0]*7.1+1)*np.sin(p[:,2]*8.3)*np.sin(p[:,1]*7.7+2)+.006*np.sin((p[:,0]+p[:,1])*15)*np.sin(p[:,2]*13)),dS),'Brick',*bx(2.4,1.7,-.05,2.5),.040,4200),(brA,'BrickPale',*bx(2.4,1.7,.4,2.45),.0165,3600),(brB,'BrickDark',*bx(2.4,1.7,.4,2.45),.0165,3200),(stone(minus(box((0,0,.24),(SXh+.09,SYh+.09,.27),.05),arch(.60,1.28,-3,-1.2))),'Rock',*bx(2.5,1.8,-.06,.6),.045,1200),(butt,'Lime',*bx(2.5,2.15,-.05,2.05),.028,900),
 (lambda p:np.maximum(np.maximum(arch(.80,1.28,-1.72,-1.52)(p),-arch(.58,1.28,-9,9)(p)),-p[:,2]),'Lime',(-.9,-1.8,-.02),(.9,-1.45,2.2),.022,700),
 (un(*[lambda p,i=i:np.maximum(arch(.585,1.28,-1.60,-1.52)(p),np.abs(p[:,0]-(-.49+.196*i))-.090) for i in range(6)],k=0),'WoodDark',(-.7,-1.7,.0),(.7,-1.45,1.95),.016,1200),
 (un(*[box((0,-1.615,z),(.54,.014,.036),.008) for z in(.42,1.12)],*[ell((-.42+.21*i,-1.632,z),(.024,.012,.024)) for i in range(5) for z in(.42,1.12)],box((.30,-1.625,.80),(.085,.030,.11),.02),*[cone((x+d,-1.638,1.52),(x+d,-1.638,1.98),.013) for x in(-1.42,1.42) for d in(-.12,0,.12)],k=0),'Iron',(-1.65,-1.7,.3),(1.65,-1.55,2.05),.011,1600),
 (un(*[box((x,-1.60,1.75),(.23,.022,.25),.005) for x in(-1.42,1.42)],k=0),'Soot',(-1.7,-1.65,1.45),(1.7,-1.5,2.05),.03,60),(un(*[minus(box((x,-1.60,1.75),(.33,.05,.35),.02),box((x,-1.60,1.75),(.21,.2,.23),.01)) for x in(-1.42,1.42)],box((0,0,2.40),(SXh+.10,SYh+.10,.07),.02),k=0),'Lime',*bx(2.5,1.8,1.35,2.52),.024,1300),
 (roof(2.78,2.10,2.44,3.98,1.40,'shake',.20),'Shingle',*bx(3.05,2.4,2.1,4.25),.036,7500),(un(cone((-1.45,0,3.87),(1.45,0,3.87),.06),*[cone((s*1.43,0,3.82),(s*1.43,0,4.16),.040,.012) for s in(-1,1)],k=.02),'WoodDark',*bx(1.6,.15,3.72,4.25),.022,300),lod=.26)

HOUSES=dict(good=['Good_Front','Good_Back','Good_Left','Good_Right','Good_Roof','Good_Porch'],stone=['Stone_Front','Stone_Back','Stone_Left','Stone_Right','Stone_Roof','Stone_Porch'],palace=['Stone_Front','Stone_Back','Stone_Left','Stone_Right','Palace_Roof','Palace_Porch'],adit=['Adit_Front','Adit_Back','Adit_Left','Adit_Right','Adit_Hill','Adit_Gate','Adit_Floor','Adit_Props'],mine=['Adit_FrontLow','Adit_Back','Adit_Left','Adit_RightLow','Adit_Floor','Adit_Props'])
def mk(n): b=build(n,1.); b.vertex_groups.clear(); print('PART',n,len(b.data.polygons),[round(x,2) for x in b.dimensions]); return b
if ARGS and ARGS[0] in HOUSES:
    stage.__globals__['RES']=(1300,850); obs=[mk(n) for n in HOUSES[ARGS[0]]]
    H=max(v.co.z for o in obs for v in o.data.vertices); eye=(H*1.5,-H*2.7,H*1.5) if ARGS[0]!='mine' else (3.5,-11,9.5)
    stage(obs,{'':(eye,(0,0,H*.38),38)},'v-w-'+ARGS[0]); sys.exit()
if ARGS and ARGS[0]=='icons':
    want=dict(b_Forge=['Forge'],b_Kiln=['Kiln'],b_Trestle=['Trestle'],b_Wall=['Wall'],b_House2=HOUSES['good'],b_House3=HOUSES['stone'],b_House4=HOUSES['palace'],b_Storage2=['StoneStore'])
    sc=bpy.context.scene; sc.render.film_transparent=True; stage.__globals__['RES']=(256,256); stage.__globals__['OUT']=TEX+'icons/'
    for icon,names in want.items():
        if len(ARGS)>1 and icon not in ARGS: continue
        for o in list(bpy.data.objects): bpy.data.objects.remove(o)
        obs=[mk(n) for n in names]
        bpy.context.view_layer.update()
        P0=np.array([o.matrix_world@v.co for o in obs for v in o.data.vertices]); lo,hi=P0.min(0),P0.max(0); mid=(lo+hi)/2; d=V(.52,-.95,.50) if len(names)==1 else V(.45,-1,.36); d/=np.linalg.norm(d)
        u=np.cross(V(0,0,1),d); u/=np.linalg.norm(u); w=np.cross(d,u); q=P0-mid; half_=max(np.abs(q@u).max(),np.abs(q@w).max()); far_=half_*1.12/math.tan(math.radians(14))
        cm=((q@w).max()+(q@w).min())/2; mid=mid+w*cm
        stage(obs,{'':(tuple(mid+d*(far_+half_*.4)),tuple(mid),18/math.tan(math.radians(14)))},icon)
    sys.exit()
exec('sc=bpy.context.scene; RES='+_T.split('\nsc=bpy.context.scene; RES=')[1].replace('Folk.fbx','Works.fbx').replace('folk.json','works.json'))
