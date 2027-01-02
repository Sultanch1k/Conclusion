"""Eight things that are one in the world (block 58), worn at the belt, on the chest and on the back.
blender -b --factory-startup -P relic.py -- [preview names]   (writes out/Relic.fbx, relic.json).   Nought is where it hangs, Z is up, -Y looks away from the body.
[ПРОПОЗИЦІЯ] The people are real, the things and their stories are ours."""
import os
_T=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'folk.py'),encoding='utf8').read()
exec(_T.split('\nsc=bpy.context.scene; RES=')[0])
PR.clear(); LOD.clear()
for m,c in dict(Gold='E2AC3F',GoldOld='B8832E',Diamond='E4F6FF',Ruby='C2183A',Emerald='1F9E62',Turquoise='35B3AC',SilverFine='D3D8E0',Scabbard='1E1B22',Velvet='7C1428',Fang='F1E6CC',FurGrey='7B7872',Cord='3A2A20',Strap='5E3D28').items():
    COLORS[m]=c
    if m not in bpy.data.materials: material(m,hexc(c),RAMP)
ang=lambda p:np.arctan2(p[:,1],p[:,0])
rad=lambda p:np.hypot(p[:,0],p[:,1])
band=lambda z,r,h=.006:(lambda p:np.maximum(rad(p)-r,np.abs(p[:,2]-z)-h))
def gem(c,r,flat=1.):
    """A cut stone: a ball with eight facets and a flat table, -Y is its face."""
    N=[(math.cos(a)*math.cos(b),-math.sin(b),math.sin(a)*math.cos(b)) for b in(.35,.95) for a in np.arange(8)*math.pi/4+(.0 if b<.5 else math.pi/8)]+[(0,-1,0),(0,1,0)]
    return lambda p:np.max([((p[:,0]-c[0])*n[0]+(p[:,1]-c[1])*n[1]/flat+(p[:,2]-c[2])*n[2])-r*(.82 if abs(n[1])==1 else .94) for n in N],axis=0)
def rope(pts,r0,r1=None,flat=1.):
    r1=r0 if r1 is None else r1; n=len(pts)-1
    F=[cone(tuple(np.array(pts[i])*(1,1/flat,1)),tuple(np.array(pts[i+1])*(1,1/flat,1)),r0+(r1-r0)*i/n,r0+(r1-r0)*(i+1)/n) for i in range(n)]
    return lambda p:un(*F,k=0)(p*np.array([1,1/flat,1]))
def bound(pts,m=.04): a=np.array(pts); return tuple(a.min(0)-m),tuple(a.max(0)+m)
def along(pts,t):
    a=np.array(pts,float); s=np.r_[0,np.cumsum(np.linalg.norm(np.diff(a,axis=0),axis=1))]; t*=s[-1]
    return tuple(np.interp(t,s,a[:,i]) for i in range(3))

# ---- the golden mace of the hetman
def plates(p):
    t=np.clip((p[:,2]-.095)/.140,0,1); w=.022+.040*np.sin(np.pi*t**.85)**.8; a=np.round(ang(p)/(np.pi/4))*(np.pi/4)
    u=p[:,0]*np.cos(a)+p[:,1]*np.sin(a); v=-p[:,0]*np.sin(a)+p[:,1]*np.cos(a)
    return np.maximum(np.maximum(np.abs(v)-.0045,(u-w)*.8),np.abs(p[:,2]-.165)-.071)
prop('Relic_Pernach',(bump(cone((0,0,-.30),(0,0,.10),.0125,.0125),lambda p:.0012*np.sin(p[:,2]*210+2*ang(p))),'GoldOld',(-.03,-.03,-.33),(.03,.03,.12),.0045,420),
 (un(plates,cone((0,0,.07),(0,0,.24),.019,.018),ell((0,0,-.305),(.020,.020,.020)),band(-.285,.019,.007),band(-.158,.0185),band(.03,.0185),band(.078,.026,.008),k=.002),'Gold',(-.08,-.08,-.34),(.08,.08,.26),.0042,2600),
 (un(*[ell((.0165*math.cos(a),.0165*math.sin(a),z),(.0052,.0052,.0052)) for z in(-.24,-.20,-.01,-.05) for a in np.arange(6)*math.pi/3],k=0),'Turquoise',(-.03,-.03,-.26),(.03,.03,.01),.003,700),
 (un(gem((0,0,.262),.019),*[gem((.026*math.cos(a),.026*math.sin(a),.078),.0062) for a in np.arange(6)*math.pi/3],k=0),'Diamond',(-.045,-.045,.06),(.045,.045,.29),.0028,700),
 (un(cone((0,-.013,.0),(0,-.013,-.035),.017,.015),k=0),'Strap',(-.03,-.04,-.05),(.03,.02,.02),.006,120),lod=0)

# ---- the black sabre of Bohun
S=[(-.10+.66*t+0*t,0,.055-.50*t-.10*math.sin(math.pi*t)) for t in np.linspace(0,1,12)]
H=[(-.10-.13*t,0,.055+.105*t+.018*math.sin(math.pi*t)) for t in np.linspace(0,1,5)]
lo,hi=bound(S); h0,h1=bound(H)
prop('Relic_Sabre',(rope(S,.021,.014,.55),'Scabbard',lo,hi,.0055,900),
 (un(*[lambda p,a=along(S,t-.022),b=along(S,t+.022):rope([a,b],.0245,.0235,.58)(p) for t in(.03,.30,.55,.965)],rope([(-.118,0,-.005),(-.082,0,.115)],.0075),ell((-.118,0,-.008),(.012,.012,.012)),ell((-.082,0,.118),(.012,.012,.012)),rope([H[-1],(-.262,0,.140)],.016,.013,.8),k=.001),'SilverFine',(lo[0]-.16,-.05,lo[2]),(hi[0],.05,.20),.0045,1900),
 (bump(rope(H,.0135,.0125,.8),lambda p:.0012*np.sin(p[:,0]*240)),'Scabbard',h0,h1,.0045,320),
 (un(gem((-.100,-.014,.055),.0105),*[gem(tuple(np.array(along(S,t))+(0,-.0135,0)),.0075) for t in(.30,.55)],gem((-.252,-.012,.146),.0085),k=0),'Ruby',(lo[0]-.16,-.05,lo[2]),(hi[0],.02,.20),.0032,520),
 (un(rope([along(S,.30),(.02,.012,.055)],.006),rope([along(S,.55),(.13,.014,.05)],.006),k=0),'Cord',(-.05,-.05,-.35),(.35,.05,.1),.0055,260),lod=0)

# ---- the fang of Sirko
fx=lambda x:-.004+1.4*x*x
L=[(-.088,fx(.088),.115),(-.060,fx(.06),.050),(-.030,fx(.03),.008),(0,-.006,-.010),(.030,fx(.03),.008),(.060,fx(.06),.050),(.088,fx(.088),.115)]
prop('Relic_Fang',(rope(L,.0042),'Cord',*bound(L,.02),.0034,520),
 (un(rope([(0,-.012,-.030),(.004,-.016,-.060),(.014,-.016,-.088),(.030,-.012,-.108)],.0135,.0022),*[rope([(s*.034,fx(.034)-.008,-.008),(s*.040,fx(.04)-.012,-.030),(s*.050,fx(.05)-.008,-.046)],.0078,.0018) for s in(-1,1)],k=0),'Fang',(-.07,-.04,-.13),(.07,.03,.01),.0028,900),
 (un(cone((0,-.010,-.012),(0,-.012,-.036),.0115,.0155),*[cone((s*.032,fx(.032)-.005,.004),(s*.0345,fx(.034)-.008,-.012),.0065,.0092) for s in(-1,1)],*[ell((s*.050,fx(.05)-.003,.034),(.0085,.0085,.0085)) for s in(-1,1)],k=0),'SilverFine',(-.07,-.04,-.05),(.07,.03,.06),.0028,760),
 (gem((0,-.026,-.024),.0062),'Emerald',(-.012,-.04,-.036),(.012,-.01,-.012),.002,120),lod=0)

# ---- the diamond clasp of the Vyshnevetskys
star=lambda p:(lambda a,r:np.maximum(r-(.030+.011*np.abs(np.cos(a*4))**1.5),np.abs(p[:,1]+.006)-.0055))(np.arctan2(p[:,2],p[:,0]),np.hypot(p[:,0],p[:,2]))
C=[(-.085,fx(.085),.022),(-.060,fx(.06)-.004,-.002),(-.035,fx(.035)-.004,-.004)]
prop('Relic_Clasp',(un(star,*[ell((s*.088,fx(.088),.024),(.013,.008,.013)) for s in(-1,1)],*[bump(rope([(s*-x,y,z+dz) for x,y,z in C],.0036),lambda p:.0014*np.sin(p[:,0]*700)) for s in(-1,1) for dz in(0,-.011)],k=0),'Gold',(-.12,-.03,-.06),(.12,.03,.06),.0026,2400),
 (un(gem((0,-.014,0),.0168),*[gem((.0325*math.cos(a),-.0125,.0325*math.sin(a)),.0056) for a in np.arange(8)*math.pi/4],*[gem((s*.088,fx(.088)-.009,.024),.0068) for s in(-1,1)],k=0),'Diamond',(-.12,-.04,-.05),(.12,.02,.05),.0022,1300),lod=0)

# ---- the dagger of the Girays
D=[(.02+.05*t+.03*t*t*t,0,-.01-.215*t) for t in np.linspace(0,1,9)]
G=[(.02-.030*t,0,-.01+.125*t) for t in np.linspace(0,1,4)]
prop('Relic_Dagger',(bump(rope(D,.0225,.0125,.62),lambda p:.0011*np.cos(p[:,2]*190)*np.cos(p[:,0]*190)),'Gold',*bound(D),.0036,1300),
 (un(rope(G,.0135,.0155,.9),ell((-.012,0,.124),(.021,.016,.017)),cone((-.016,0,-.008),(.056,0,-.008),.0085,.0085),ell((.098,0,-.226),(.012,.010,.012)),k=.002),'GoldOld',(-.05,-.04,-.26),(.13,.04,.16),.0036,800),
 (un(*[gem(tuple(np.array(along(G,t))+(0,-.0125,0)),.0112) for t in(.24,.55,.84)],gem((.046,-.014,-.115),.0095),k=0),'Emerald',(-.05,-.05,-.15),(.08,.02,.14),.0026,620),
 (un(*[gem(tuple(np.array(along(D,t))+(dx,-.0125,0)),.0044) for t in(.14,.28,.68,.82) for dx in(-.008,.008)],gem((-.012,-.014,.126),.0085),*[gem((x,-.008,-.008),.0044) for x in(-.010,.050)],k=0),'Diamond',(-.05,-.05,-.24),(.12,.02,.15),.0021,820),lod=0)

# ---- the torc of Tugay
arc=lambda r,a0,a1,n=22,dz=.085,sq=.92:[(r*math.sin(a),fx(r*math.sin(a))-.006,dz-r*sq*math.cos(a)) for a in np.linspace(a0,a1,n)]
T=arc(.092,-1.75,1.75)
prop('Relic_Torc',(bump(rope(T,.0115),lambda p:.0024*np.sin(np.arctan2(p[:,2]-.085,p[:,0])*46+np.arctan2(p[:,1],.01)*2)),'Gold',*bound(T),.0030,2600),
 (un(*[ell(T[i],(.0175,.0165,.0175)) for i in(0,-1)],rope(arc(.092,-.30,.30,5),.0155),k=.002),'GoldOld',*bound(T,.045),.0034,600),
 (un(gem((0,-.022,.0),.0115),*[gem((T[i][0],T[i][1]-.014,T[i][2]),.0078) for i in(0,-1)],k=0),'Ruby',(-.12,-.05,-.03),(.12,.04,.13),.0025,340),lod=0)

# ---- the Scythian breast-plate
def crescent(p):
    x,z=p[:,0],p[:,2]-.088; r=np.hypot(x,z/.96); a=np.arctan2(x,-z); w=.030*np.clip(np.cos(a*.86),0,1)**.55
    return np.maximum(np.maximum(np.abs(r-.116)-w,np.abs(p[:,1]-(1.25*x*x-.002))-.0028),np.abs(a)-1.62)
R=[arc(r,-1.60,1.60,24,.088,.96) for r in(.084,.116,.148)]
spots=[(r*math.sin(a),1.25*(r*math.sin(a))**2-.006,.088-r*.96*math.cos(a)) for r,n in((.100,9),(.132,13)) for a in np.linspace(-1.05,1.05,n)]
prop('Relic_Pectoral',(crescent,'GoldOld',(-.16,-.03,-.08),(.16,.06,.12),.0032,1500),
 (un(*[bump(rope(q,.0056 if i!=1 else .0045),lambda p:.0013*np.sin(np.arctan2(p[:,2]-.088,p[:,0])*70)) for i,q in enumerate(R)],*[ell(q,(.0062,.0045,.0062)) for q in spots[::2]],*[ell(R[1][i],(.011,.010,.011)) for i in(0,-1)],k=0),'Gold',(-.18,-.04,-.08),(.18,.07,.13),.0030,3600),
 (un(*[gem((q[0],q[1]-.003,q[2]),.0060) for q in spots[1::2]],k=0),'Turquoise',(-.15,-.03,-.07),(.15,.05,.10),.0026,760),
 (gem((0,-.010,-.028),.0095),'Diamond',(-.02,-.03,-.045),(.02,.01,-.012),.0022,160),lod=0)

# ---- the sword of Bayda, across the back from the right shoulder to the left hip
d=np.array((.57,0,-.82)); d/=np.linalg.norm(d); n=np.array((-d[2],0,d[0])); o=np.array((-.17,-.028,.245)); q=lambda s,t=0,y=0:tuple(o+d*s+n*t+np.array((0,y,0)))
B=[q(s) for s in np.linspace(0,.74,8)]
prop('Relic_Sword',(rope(B,.030,.020,.42),'Scabbard',*bound(B),.006,700),
 (un(*[rope([q(a),q(b)],.0335,.0325,.44) for a,b in((.0,.045),(.25,.285),(.49,.525))],rope([q(.685),q(.765)],.0245,.010,.5),rope([q(-.018,-.105),q(-.004,-.05),q(-.004,.05),q(-.018,.105)],.0105),*[ell(q(-.021,s*.110),(.0165,.0145,.0165)) for s in(-1,1)],ell(q(-.208),(.027,.019,.027)),rope([q(-.03),q(-.045)],.0165),rope([q(-.178),q(-.190)],.0155),k=.001),'Gold',(-.42,-.09,-.46),(.40,.04,.50),.0050,3200),
 (bump(rope([q(-.035),q(-.185)],.0140,.0130),lambda p:.0017*np.sin(((p-o)@d)*330)),'Velvet',*bound([q(-.03),q(-.19)]),.0042,420),
 (un(gem(q(-.208,0,-.020),.0135),gem(q(.022,0,-.013),.0095),gem(q(.267,0,-.013),.0085),gem(q(.507,0,-.013),.0080),k=0),'Ruby',(-.42,-.09,-.35),(.40,.0,.50),.0032,500),
 (un(*[gem(q(-.021,s*.110,-.0145),.0075) for s in(-1,1)],gem(q(-.004,0,-.011),.0095),k=0),'Diamond',(-.42,-.09,.1),(.05,.0,.50),.0028,300),lod=0)

exec('sc=bpy.context.scene; RES='+_T.split('\nsc=bpy.context.scene; RES=')[1].replace('Folk.fbx','Relic.fbx').replace('folk.json','relic.json').replace('H*.9+.4','H*.45').replace('+.35','+.09').replace("-1.5*max(x,H*1.3)",'-1.15*max(x,H*1.3)').replace('x/2-x*.30','x/2-x*.08').replace('(x/2,0,H*.42)','(x/2,0,-.02)'))
