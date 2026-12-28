"""Signs of service in the army (block 31), worn at the belt: a flanged mace, a case for pens with an inkwell, a ring of keys with a purse.
blender -b --factory-startup -P rank.py -- [preview names]   (writes out/Rank.fbx, rank.json).   Nought is at the belt, Z is up, -Y looks away from the body.
[ПРОПОЗИЦІЯ] The look is ours, see Docs/Research/ranks-1648.md."""
import os
_T=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'folk.py'),encoding='utf8').read()
exec(_T.split('\nsc=bpy.context.scene; RES=')[0])
PR.clear(); LOD.clear()
for m,c in dict(Crimson='8E2A2C',Bronze='9A7440',Paper='EADFC2',Feather='F6F1E4',Wax='A8302A',Strap='5E3D28').items():
    COLORS[m]=c
    if m not in bpy.data.materials: material(m,hexc(c),RAMP)
ang=lambda p:np.arctan2(p[:,1],p[:,0])
rad=lambda p:np.hypot(p[:,0],p[:,1])
band=lambda z,r,h=.006:(lambda p:np.maximum(rad(p)-r,np.abs(p[:,2]-z)-h))

# a mace of six plates, the sign of an otaman
def plates(p):
    t=np.clip((p[:,2]-.095)/.130,0,1); w=.020+.036*np.sin(np.pi*t**.85)**.8; a=np.round(ang(p)/(np.pi/3))*(np.pi/3)
    u=p[:,0]*np.cos(a)+p[:,1]*np.sin(a); v=-p[:,0]*np.sin(a)+p[:,1]*np.cos(a)
    return np.maximum(np.maximum(np.abs(v)-.0042,(u-w)*.8),np.abs(p[:,2]-.160)-.066)
prop('Pirnach',(cone((0,0,-.30),(0,0,.10),.0125,.0115),'WoodDark',(-.03,-.03,-.33),(.03,.03,.12),.006,200),
 (bump(lambda p:np.maximum(rad(p)-.0165,np.abs(p[:,2]+.225)-.062),lambda p:.0016*np.sin(p[:,2]*260+ang(p))),'Crimson',(-.03,-.03,-.30),(.03,.03,-.15),.0045,420),
 (un(plates,cone((0,0,.07),(0,0,.235),.019,.017),ell((0,0,.243),(.015,.015,.020)),band(-.298,.019,.009),band(-.158,.018),band(.03,.017),band(.078,.024,.007),k=.002),'Brass',(-.07,-.07,-.33),(.07,.07,.28),.0044,1900),
 (un(cone((0,-.013,.0),(0,-.013,-.035),.017,.015),k=0),'Strap',(-.03,-.04,-.05),(.03,.02,.02),.006,120),lod=0)

# a case for pens with an inkwell at its side, a pen and a sealed letter
prop('PenCase',(un(slab(-.024,.024,-.030,.004,-.185,.012,.008),slab(-.030,.030,-.034,.006,-.020,.018,.006),box((0,-.004,.035),(.012,.005,.028),.004),k=.002),'Strap',(-.05,-.06,-.21),(.05,.03,.08),.0055,620),
 (un(*[slab(-.0265,.0265,-.033,.006,z-.005,z+.005,.003) for z in(-.180,-.095)],cone((.043,-.014,-.085),(.043,-.014,-.020),.019,.019),cone((.043,-.014,-.022),(.043,-.014,-.006),.021,.013),ell((.043,-.014,.001),(.006,.006,.007)),k=.002),'Brass',(-.05,-.06,-.21),(.08,.03,.03),.0046,900),
 (un(cone((-.006,-.012,.01),(-.018,-.018,.130),.0022,.0014),lambda p:np.hypot((p[:,0]+.0145-(-.05)*(p[:,2]-.10))/.0135,(p[:,2]-.100)/.052)*.012-.012+np.maximum(0,np.abs(p[:,1]+.0165)-.0018)*3,k=.001),'Feather',(-.05,-.04,0),(.02,.01,.17),.0036,420),
 (un(cone((-.045,-.012,-.150),(-.045,-.012,.030),.0135,.0135),k=0),'Paper',(-.07,-.04,-.17),(-.02,.02,.05),.005,240),(un(band(0,.0,.0) if False else (lambda p:np.maximum(np.abs(np.hypot(p[:,0]+.045,p[:,1]+.012)-.0145)-.002,np.abs(p[:,2]+.060)-.006)),ell((-.045,-.027,-.060),(.010,.005,.010)),k=0),'Wax',(-.07,-.04,-.08),(-.02,.01,-.04),.0036,260),lod=0)

# keys of the stores and a purse
def key(a,l,s):
    A=math.radians(a); d=(math.sin(A),0,-math.cos(A)); o=(.034*d[0],0,-.052+.034*d[2]); e=tuple(o[i]+d[i]*l for i in range(3)); n=(math.cos(A),0,math.sin(A))
    at=lambda t,q=0.:tuple(o[i]+d[i]*l*t+n[i]*q for i in range(3)); y=-.010+.006*s
    sh=lambda c:(c[0],y,c[2])
    return un(cone(sh(at(.10)),sh(at(1.)),.0042,.0040),ring(at(.02)[0],y,at(.02)[2],.013,.0036),cone(sh(at(.90)),sh(at(.90,.021*(1 if s>=0 else -1))),.0042),cone(sh(at(.74)),sh(at(.74,.016*(1 if s>=0 else -1))),.0036),k=.002)
prop('Keys',(un(ring(0,-.010,-.045,.034,.0042),key(-26,.088,1),key(2,.105,-1),key(28,.082,0),k=0),'Iron',(-.09,-.05,-.22),(.09,.03,.0),.0042,1700),
 (un(box((0,-.006,.0),(.013,.006,.030),.004),k=0),'Strap',(-.03,-.03,-.05),(.03,.02,.05),.005,140),
 (bump(un(ell((-.082,-.024,-.070),(.040,.024,.046)),cone((-.082,-.018,-.035),(-.082,-.012,.0),.020,.026),k=.014),lambda p:.0022*np.cos(np.arctan2(p[:,1]+.02,p[:,0]+.082)*9)*np.clip((p[:,2]+.075)/.05,0,1)),'Strap',(-.14,-.07,-.13),(-.03,.03,.03),.0055,700),
 (un(lambda p:np.maximum(np.abs(np.hypot(p[:,0]+.082,(p[:,1]+.018)*1.05)-.0225)-.003,np.abs(p[:,2]+.026)-.004),ell((-.060,-.036,-.052),(.005,.005,.007)),ell((-.098,-.036,-.056),(.005,.005,.007)),k=.001),'Brass',(-.14,-.07,-.08),(-.03,.03,.0),.0038,420),lod=0)

exec('sc=bpy.context.scene; RES='+_T.split('\nsc=bpy.context.scene; RES=')[1].replace('Folk.fbx','Rank.fbx').replace('folk.json','rank.json'))
