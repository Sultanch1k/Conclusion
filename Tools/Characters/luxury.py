"""Rich things for a house (block 62): gilt, silver, cut stones, tiles. Ours, in the taste of the middle of the 17th century.
blender -b --factory-startup -P luxury.py -- [preview names]   (writes out/Luxury.fbx, luxury.json).   Z is up, the front looks to -Y, nought is on the floor."""
import os
_H=os.path.dirname(os.path.abspath(__file__))
_T=open(os.path.join(_H,'folk.py'),encoding='utf8').read()
exec(_T.split('\nsc=bpy.context.scene; RES=')[0])
PR.clear(); LOD.clear()
_R=open(os.path.join(_H,'relic.py'),encoding='utf8').read(); exec(_R[_R.index('ang=lambda'):_R.index('# ---- the golden mace')])
for m,c in dict(Gilt62='E2AC3F',GiltOld62='A87A2C',Silver62='D3D8E0',Walnut='5A3A26',WalnutDark='3C2619',Velvet62='7C1428',Velvet62B='1F3F66',Mirror62='BFD6DE',Ruby62='C2183A',Diamond62='E4F6FF',Emerald62='1F9E62',Tile62='F2EEE2',Cobalt62='2C559A',Flame62='FFC45A',Wax62='F3E7C6',Book62A='7A2A22',Book62B='2F5A48',Book62C='B08A42',Page62='E6D6AE',Sea62='5E93A8',Land62='C9A868',Linen62='F0E8D8',Rug62='8E1F2B',Rug62B='20395C').items():
    COLORS[m]=c
    if m not in bpy.data.materials: material(m,hexc(c),RAMP)
cyl=lambda x,y,z0,z1,r0,r1=None:loft([(z0,x,y,r0,r0),(z1,x,y,r1 or r0,r1 or r0)])
ringy=lambda x,y,z,r,t:(lambda p:np.hypot(np.hypot(p[:,0]-x,p[:,2]-z)-r,p[:,1]-y)-t)
ringz=lambda x,y,z,r,t:(lambda p:np.hypot(np.hypot(p[:,0]-x,p[:,1]-y)-r,p[:,2]-z)-t)
ball=lambda x,y,z,r:ell((x,y,z),(r,r,r))
turnd=lambda x,y,z0,z1,r=.045:loft([(z0+(z1-z0)*t,x,y,r*k,r*k) for t,k in((0,1.),(.08,1.15),(.16,.7),(.35,1.1),(.5,.75),(.68,1.15),(.84,.7),(.92,1.15),(1,1.))])
# ---- a mirror as tall as a man
oval=lambda a,b,z:(lambda p:np.hypot(p[:,0]/a,(p[:,2]-z)/b)*min(a,b)-min(a,b))
prop('Lux_Mirror',((lambda p:np.maximum(oval(.34,.62,1.12)(p),np.abs(p[:,1]+.005)-.012)),'Mirror62',*bx(.40,.05,.45,1.80),.016,300),
 (un(lambda p:np.maximum(np.maximum(oval(.43,.71,1.12)(p),-oval(.335,.615,1.12)(p)),np.abs(p[:,1])-.032)-.006,*[ball(.43*math.cos(a),-.03,1.12+.71*math.sin(a),.036) for a in np.arange(16)*math.pi/8],*[ell((s*.10,-.01,1.88),(.10,.03,.045)) for s in(-1,1)],ell((0,-.01,1.93),(.055,.04,.085)),k=.012),'Gilt62',*bx(.52,.10,.32,2.05),.013,2600),
 (un(*[box((s*.40,0,.62),(.035,.04,.62),.012) for s in(-1,1)],*[box((s*.40,0,.035),(.045,.20,.035),.015) for s in(-1,1)],box((0,0,.20),(.40,.025,.035),.01),k=.01),'Walnut',*bx(.5,.25,-.02,1.3),.017,700),
 (gem((0,-.055,1.94),.042),'Ruby62',*bx(.06,.12,1.87,2.0),.007,90))
# ---- a gilt candlestick of five lights
arms=[(.24*math.cos(a),.24*math.sin(a)) for a in np.arange(4)*math.pi/2+.78]
prop('Lux_Candelabrum',(un(loft([(0,0,0,.20,.20),(.04,0,0,.19,.19),(.08,0,0,.07,.07),(.12,0,0,.05,.05)]),turnd(0,0,.10,1.30,.040),*[rope([(0,0,1.15),(x*.6,y*.6,1.08),(x,y,1.18),(x,y,1.30)],.016) for x,y in arms],*[cyl(x,y,1.29,1.32,.05) for x,y in arms+[(0,0)]],ball(0,0,.62,.062),k=.01),'Gilt62',*bx(.33,.33,-.01,1.40),.013,2400),
 (un(*[cyl(x,y,1.31,1.47+.05*(x==0),.019) for x,y in arms+[(0,0)]],k=0),'Wax62',*bx(.30,.30,1.3,1.55),.010,300),
 (un(*[ell((x,y,1.505+.05*(x==0)),(.014,.014,.036)) for x,y in arms+[(0,0)]],k=0),'Flame62',*bx(.30,.30,1.45,1.62),.007,260),
 (un(*[gem((.062*math.cos(a),.062*math.sin(a),.62),.018) for a in np.arange(6)*math.pi/3],k=0),'Emerald62',*bx(.1,.1,.58,.66),.006,240))
# ---- an armchair of velvet
prop('Lux_Armchair',(un(*[turnd(x,y,0,z,.034) for x,y,z in((-.30,-.26,.66),(.30,-.26,.66),(-.30,.26,.45),(.30,.26,.45))],*[box((s*.30,.27,.85),(.032,.032,.45),.01) for s in(-1,1)],*[box((s*.30,-.01,.68),(.040,.30,.024),.015) for s in(-1,1)],box((0,0,.39),(.31,.28,.045),.01),box((0,.27,1.27),(.31,.035,.04),.015),*[box((0,y,.14),(.29,.02,.02),.008) for y in(-.26,.26)],k=.008),'Walnut',*bx(.40,.36,-.02,1.35),.015,2200),
 (un(box((0,-.01,.465),(.285,.265,.045),.035),box((0,.245,.92),(.255,.045,.27),.035),k=0),'Velvet62',*bx(.33,.34,.4,1.22),.016,700),
 (un(*[ball(s*.30,.27,1.345,.035) for s in(-1,1)],*[ball(s*.30,-.30,.69,.028) for s in(-1,1)],*[ball(x,-.275,.45,.010) for x in np.linspace(-.25,.25,9)],*[ball(s*.245,.20,z,.010) for s in(-1,1) for z in np.linspace(.70,1.14,7)],k=0),'Gilt62',*bx(.36,.34,.42,1.40),.0085,1100))
# ---- a bed under a canopy
P4=[(x,y) for x in(-.62,.62) for y in(-1.,1.)]
drape=lambda p:np.maximum(np.maximum(np.abs(np.abs(p[:,0])-.62-.018*np.sin(p[:,1]*46))-.020,np.abs(np.abs(p[:,1])-.84)-.15),np.abs(p[:,2]-1.20)-.88)
val=lambda p:np.maximum(np.maximum(np.maximum(np.abs(p[:,0])-.68,np.abs(p[:,1])-1.06),-np.maximum(np.abs(p[:,0])-.645,np.abs(p[:,1])-1.025)),np.maximum(p[:,2]-2.16,1.95+.035*np.cos((p[:,0]+p[:,1])*26)-p[:,2]))
prop('Lux_Bed',(un(*[turnd(x,y,0,2.16,.046) for x,y in P4],box((0,0,.62),(.60,.98,.09),.012),box((0,.99,.92),(.58,.03,.42),.03),box((0,-.99,.68),(.58,.03,.24),.02),box((0,0,2.17),(.68,1.06,.025),.01),k=.008),'Walnut',*bx(.75,1.12,-.02,2.23),.024,2400),
 (un(box((0,0,.78),(.56,.94,.09),.05),box((0,.70,.89),(.40,.18,.06),.05),k=0),'Linen62',*bx(.63,1.0,.66,1.0),.025,420),
 (un(box((0,-.25,.80),(.585,.68,.085),.05),drape,k=0),'Velvet62',*bx(.72,1.03,.28,2.12),.021,3200),(val,'Velvet62',*bx(.72,1.10,1.88,2.2),.017,1700),
 (un(*[ball(x,y,2.25,.055) for x,y in P4],*[box((s*.685,0,2.17),(.014,1.07,.018),.006) for s in(-1,1)],*[box((0,s*1.065,2.17),(.69,.014,.018),.006) for s in(-1,1)],ell((0,.95,1.22),(.20,.03,.07)),k=0),'Gilt62',*bx(.75,1.12,.9,2.32),.015,1400))
# ---- a cupboard of silver
plate=lambda x,z,r:(lambda p:np.maximum(np.hypot(p[:,0]-x,p[:,2]-z)-r,np.abs(p[:,1]-.13+.18*(p[:,2]-z))-.011))
cup=lambda x,y,z,s=1.:loft([(z,x,y,.045*s,.045*s),(z+.015*s,x,y,.04*s,.04*s),(z+.03*s,x,y,.012*s,.012*s),(z+.09*s,x,y,.012*s,.012*s),(z+.12*s,x,y,.045*s,.045*s),(z+.20*s,x,y,.052*s,.052*s)])
ewer=lambda x,y,z:un(loft([(z,x,y,.05,.05),(z+.03,x,y,.025,.025),(z+.10,x,y,.075,.075),(z+.18,x,y,.055,.055),(z+.24,x,y,.03,.03),(z+.29,x,y,.045,.045)]),rope([(x+.04,y,z+.26),(x+.11,y,z+.22),(x+.07,y,z+.11)],.009),k=.004)
prop('Lux_Silver',(un(*[box((s*.60,.02,1.0),(.03,.20,1.0),.01) for s in(-1,1)],box((0,.205,1.0),(.60,.012,.97),.004),box((0,.0,.44),(.60,.21,.38),.01),box((0,0,.84),(.65,.235,.022),.01),box((0,.05,1.24),(.58,.16,.014),.004),box((0,.05,1.60),(.58,.16,.014),.004),box((0,.0,2.0),(.67,.24,.04),.02),box((0,0,.04),(.63,.22,.04),.01),k=.004),'WalnutDark',*bx(.72,.28,-.02,2.08),.019,2600),
 (un(*[plate(x,z,.125) for x in(-.36,-.06,.24) for z in(1.395,1.755)],cup(.46,0,1.255,.95),cup(.46,0,1.615,.95),ewer(-.38,-.03,.863),cup(-.12,-.06,.863),cup(.02,-.02,.863),ewer(.34,-.03,.863),k=0),'Silver62',*bx(.58,.24,.84,1.95),.0105,4200),
 (un(*[lambda p,x=x,z=z:np.maximum(np.abs(np.hypot(p[:,0]-x,p[:,2]-z)-.100)-.008,np.abs(p[:,1]-.122+.18*(p[:,2]-z))-.012) for x in(-.36,-.06,.24) for z in(1.395,1.755)],*[box((s*.30,-.213,.45),(.235,.008,.30),.004) for s in(-1,1)],*[ball(s*.05,-.235,.47,.018) for s in(-1,1)],k=0),'Gilt62',*bx(.60,.26,.1,1.92),.0105,2200),
 (un(*[box((s*.30,-.212,.45),(.205,.022,.27),.004) for s in(-1,1)],k=0),'Walnut',*bx(.56,.25,.14,.76),.015,200))
# ---- books
rows=[]; rng=np.random.RandomState(5)
for z in(.10,.49,.88,1.27):
    x=-.47
    while x<.42:
        w=rng.uniform(.022,.040); h=rng.uniform(.11,.155); rows.append((x+w,z+h,w,h,rng.randint(3))); x+=2*w+.004
books=lambda k:un(*[box((x,-.02,z),(w*.94,.13,h),.006) for x,z,w,h,c in rows if c==k],k=0)
prop('Lux_Books',(un(*[box((s*.54,.02,.90),(.028,.19,.90),.01) for s in(-1,1)],box((0,.195,.90),(.54,.012,.88),.004),*[box((0,.02,z),(.53,.18,.015),.004) for z in(.085,.475,.865,1.255,1.645)],box((0,0,1.80),(.60,.22,.035),.015),box((0,0,.035),(.57,.20,.035),.01),k=.004),'Walnut',*bx(.66,.26,-.02,1.87),.019,2200),
 *[(books(k),m,*bx(.52,.18,.08,1.62),.013,1500) for k,m in enumerate(('Book62A','Book62B','Book62C'))],
 (un(*[box((x,-.152,z+h*t),(w*.9,.004,.006),.002) for x,z,w,h,c in rows[::2] for t in(-.5,.5)],k=0),'Gilt62',*bx(.52,.18,.08,1.62),.009,1500))
# ---- a globe
prop('Lux_Globe',(un(*[turnd(.24*math.cos(a),.24*math.sin(a),0,.62,.030) for a in np.arange(4)*math.pi/2+.78],lambda p:np.maximum(np.abs(rad(p)-.325)-.045,np.abs(p[:,2]-.64)-.016),ringz(0,0,.16,.22,.018),k=.008),'Walnut',*bx(.42,.42,-.02,.70),.015,1700),
 (ball(0,0,.66,.255),'Sea62',*bx(.28,.28,.38,.94),.022,700),
 ((lambda p:np.maximum(ball(0,0,.66,.2585)(p),-(np.sin(p[:,0]*17+1.3)*np.cos(p[:,2]*15+.4)+np.sin(p[:,1]*16+p[:,2]*6)*.8-.45)*.05)),'Land62',*bx(.28,.28,.38,.94),.013,2600),
 (un(ringy(0,0,.66,.285,.011),ball(0,0,.955,.022),k=0),'Gilt62',*bx(.32,.05,.34,1.0),.0095,700))
# ---- a stove of painted tiles
tx=lambda u:np.abs(np.mod(u+.11,.22)-.11)
front=lambda p:np.maximum(np.abs(p[:,0])-.43,np.abs(p[:,1])-.36)
def tiles(p):
    u=np.where(np.abs(p[:,0])/.43>np.abs(p[:,1])/.36,p[:,1],p[:,0]); a=tx(u); b=tx(p[:,2]-.13); return np.minimum(a+b-.046,.190-(a+b))
body=un(box((0,0,.66),(.43,.36,.60),.012),box((0,.02,1.55),(.34,.28,.34),.012),k=0)
def tilesup(p):
    u=np.where(np.abs(p[:,0])/.34>np.abs(p[:,1]-.02)/.28,p[:,1],p[:,0]); a=tx(u); b=tx(p[:,2]-.02); return np.minimum(a+b-.046,.190-(a+b))
hole=lambda p:np.maximum(np.maximum(np.abs(p[:,0])-.15,np.abs(p[:,2]-.40)-.15),np.abs(p[:,1]+.36)-.16)
prop('Lux_Stove',(cut(body,hole,k=.008),'Tile62',*bx(.50,.42,.04,1.92),.022,1700),
 (lambda p:np.maximum(np.maximum(box((0,0,.66),(.446,.376,.60),.012)(p),tiles(p)),-(np.maximum(np.maximum(np.abs(p[:,0])-.20,np.abs(p[:,2]-.40)-.20),p[:,1]+.2))),'Cobalt62',*bx(.46,.39,.06,1.28),.0105,5200),
 (lambda p:np.maximum(box((0,.02,1.55),(.356,.296,.34),.012)(p),tilesup(p)),'Cobalt62',*bx(.37,.33,1.22,1.9),.0105,2600),
 (un(box((0,0,.035),(.47,.40,.04),.012),box((0,0,1.27),(.47,.40,.030),.015),box((0,.02,1.90),(.39,.33,.035),.015),ell((0,.02,1.95),(.10,.10,.08)),k=.004),'Cobalt62',*bx(.52,.45,-.02,2.06),.019,700),
 (un(ell((0,-.27,.30),(.11,.08,.05)),ell((.02,-.28,.37),(.03,.03,.07)),ell((-.05,-.27,.35),(.025,.03,.055)),k=.01),'Flame62',*bx(.16,.38,.24,.46),.012,260),
 ((lambda p:np.maximum(np.maximum(np.maximum(np.abs(p[:,0])-.185,np.abs(p[:,2]-.40)-.185),-np.maximum(np.abs(p[:,0])-.150,np.abs(p[:,2]-.40)-.150)),np.abs(p[:,1]+.366)-.014)),'Gilt62',*bx(.22,.40,.18,.62),.011,420))
# ---- a clock with a lantern body
prop('Lux_Clock',(un(box((0,0,.45),(.17,.15,.45),.012),box((0,0,.04),(.22,.19,.04),.012),box((0,0,.92),(.21,.18,.025),.01),k=.006),'WalnutDark',*bx(.26,.24,-.02,.97),.016,900),
 (un(box((0,0,1.14),(.145,.11,.16),.008),*[turnd(x,y,.945,1.33,.022) for x in(-.165,.165) for y in(-.13,.13)],*[ball(x,y,1.35,.026) for x in(-.165,.165) for y in(-.13,.13)],box((0,0,1.32),(.17,.135,.014),.004),ell((0,0,1.36),(.13,.11,.11)),cyl(0,0,1.44,1.52,.014),ball(0,0,1.53,.022),k=.004),'Gilt62',*bx(.22,.18,.93,1.57),.0115,2400),
 ((lambda p:np.maximum(np.hypot(p[:,0],p[:,2]-1.14)-.135,np.abs(p[:,1]+.118)-.008)),'Silver62',*bx(.15,.14,1.0,1.28),.009,300),
 (un(*[box((.108*math.sin(a),-.128,1.14+.108*math.cos(a)),(.006,.004,.016),.002,R('Y',math.degrees(a))) for a in np.arange(12)*math.pi/6],rope([(0,-.130,1.14),(.055,-.130,1.20)],.0065),rope([(0,-.130,1.14),(-.02,-.130,1.05)],.0055),k=0),'WalnutDark',*bx(.14,.15,1.0,1.28),.006,900))
# ---- a casket of stones on a stand
prop('Lux_Casket',(un(*[turnd(x,y,0,.72,.030) for x in(-.22,.22) for y in(-.16,.16)],box((0,0,.74),(.29,.22,.022),.01),box((0,0,.20),(.22,.16,.014),.006),k=.006),'Walnut',*bx(.33,.26,-.02,.79),.015,1000),
 (box((0,0,.775),(.25,.19,.016),.012),'Velvet62',*bx(.28,.22,.75,.80),.012,120),
 (un(cut(box((0,-.02,.865),(.18,.12,.075),.008),box((0,-.02,.93),(.160,.10,.10),.004),k=.003),box((0,.145,1.01),(.18,.014,.105),.008,R('X',-14)),*[ball(s*.17,y,.795,.018) for s in(-1,1) for y in(-.13,.09)],k=0),'Gilt62',*bx(.22,.22,.77,1.14),.0095,1900),
 (un(gem((-.07,-.05,.945),.040),gem((.085,.01,.940),.033),gem((0,-.147,.865),.030),k=0),'Ruby62',*bx(.14,.19,.82,1.0),.007,360),
 (un(gem((.03,-.05,.950),.046),gem((-.06,.04,.945),.036),gem((-.10,-.145,.865),.018),gem((.10,-.145,.865),.018),k=0),'Diamond62',*bx(.14,.19,.82,1.01),.007,480),
 (un(gem((.10,-.07,.935),.028),gem((-.125,-.02,.94),.026),gem((.0,.125,1.02),.026),k=0),'Emerald62',*bx(.16,.19,.88,1.06),.007,300),
 (rope([(-.13,-.10,.945),(-.19,-.15,.90),(-.20,-.16,.82),(-.14,-.185,.797),(-.05,-.17,.797)],.008),'Gilt62',*bx(.23,.21,.78,.96),.006,420))
# ---- a great carpet of the East
def rug(p,a,b,h=0.): return np.maximum(np.maximum(np.abs(p[:,0])-a,np.abs(p[:,1])-b),np.abs(p[:,2]-.012-h)-.010)
med=lambda p:np.hypot(p[:,0]/.62,p[:,1]/.46)*(1+.10*np.cos(np.arctan2(p[:,1]/.46,p[:,0]/.62)*8))
def orn(p):
    m=med(p); cx=np.abs(p[:,0])-1.16; cy=np.abs(p[:,1])-.74; c=np.hypot(cx/.30,cy/.24); e=np.maximum(np.abs(p[:,0])/1.5*1.5-1.36,np.abs(p[:,1])-.92); bo=np.abs(e)-.016; u=np.where(np.abs(p[:,0])-1.5>np.abs(p[:,1])-1.06,p[:,1],p[:,0]); dots=np.hypot(np.mod(u+.10,.20)-.10,np.maximum(np.abs(p[:,0])-1.43,np.abs(p[:,1])-.99))-.032
    return np.min([(np.abs(m-.97)-.05)*.45,(np.abs(m-.45)-.06)*.45,(np.abs(c-.9)-.10)*.25,bo,dots],axis=0)
prop('Lux_Carpet',(lambda p:rug(p,1.50,1.06),'Rug62',*bx(1.56,1.12,-.01,.05),.022,500),
 (lambda p:np.maximum(rug(p,1.50,1.06,.003),np.minimum((med(p)-.95)*.45,np.maximum(1.36-np.abs(p[:,0]),-9)*0+np.minimum(np.abs(np.abs(p[:,0])-1.43)-.055,np.where(np.abs(p[:,0])<1.49,np.abs(np.abs(p[:,1])-.99)-.055,9)))),'Rug62B',*bx(1.56,1.12,-.01,.05),.015,2600),
 (lambda p:np.maximum(rug(p,1.49,1.05,.006),orn(p)),'Gilt62',*bx(1.56,1.12,-.01,.05),.013,5200),
 (un(*[cone((s*1.50,y,.012),(s*1.60,y+.01,.008),.009) for s in(-1,1) for y in np.linspace(-1.02,1.02,26)],k=0),'Linen62',*bx(1.64,1.1,-.01,.04),.011,900))
# ---- a writing desk
prop('Lux_Desk',(un(box((0,0,.74),(.70,.34,.024),.01),*[turnd(x,y,0,.72,.040) for x in(-.60,.60) for y in(-.26,.26)],box((0,0,.645),(.62,.28,.07),.006),box((0,.27,.90),(.66,.06,.14),.008),k=.006),'Walnut',*bx(.77,.40,-.02,1.08),.018,2000),
 (box((0,-.06,.766),(.46,.22,.005),.003),'Velvet62B',*bx(.5,.3,.75,.78),.012,120),
 (un(box((.02,-.08,.778),(.15,.11,.004),.002,R('Z',9)),box((-.30,-.05,.785),(.10,.13,.010),.004,R('Z',-12)),k=0),'Page62',*bx(.46,.26,.765,.81),.009,260),
 (un(*[box((x,-.285,.645),(.17,.010,.045),.004) for x in(-.40,0,.40)],k=0),'WalnutDark',*bx(.6,.31,.58,.71),.012,240),
 (un(*[ball(x,-.305,.645,.014) for x in(-.40,0,.40)],cyl(.33,-.04,.766,.80,.045),cyl(.33,-.04,.80,.83,.030),box((0,.27,1.045),(.67,.065,.010),.004),k=0),'Gilt62',*bx(.72,.36,.6,1.07),.0095,800),
 (rope([(.33,-.04,.82),(.37,.0,.95),(.44,.02,1.06)],.006,.022,.4),'Linen62',*bx(.5,.1,.8,1.1),.007,300))
for k in LOD: LOD[k]=0
if __name__=='__main__' and '__LUXICONS' not in globals(): exec('sc=bpy.context.scene; RES='+_T.split('\nsc=bpy.context.scene; RES=')[1].replace('Folk.fbx','Luxury.fbx').replace('folk.json','luxury.json'))
