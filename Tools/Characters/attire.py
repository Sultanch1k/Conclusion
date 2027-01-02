"""Rich clothes and jewellery of block 63, on the bones and in the rest pose of the common figure.
blender -b --factory-startup -P attire.py -- preview <set> [...] | export   (writes out/Attire.fbx, attire.json)
[ПРОПОЗИЦІЯ] The cuts follow the dress of the middle of the XVII century, the things themselves are ours. Villager.fbx is not touched."""
import sys,os
_A=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else ['export']
sys.argv=sys.argv[:1]+['--','none']; _H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,_H)
exec(open(os.path.join(_H,'villager.py'),encoding='utf8').read())
from parts import coat,sleeve,torso,arm,S,D,E,W,Nm,H,h,boot,wrinkle
OLD=set(P.PARTS); part=P.part
TONES=dict(Rich='8E1B2E',RichTwo='1F4A78',Gold63='E2AC3F',Silver63='D3D8E0',Ruby63='C2183A',Diamond63='E4F6FF',Emerald63='1F9E62',Pearl63='F3EBDD',Sable='4A3226',Plume='F4F1E8',Black63='1E1B22',Copper69='C0713A',Hide69='4E2F1E')
GL=dict(Copper69=.35,Gold63=.3,Silver63=.3,Ruby63=.1,Diamond63=.05,Emerald63=.1,Pearl63=.25,Rich=.7)
def gem(c,r,n=(0,-1,0)):
    """A cut stone that looks along n."""
    n=V(*n)/np.linalg.norm(n); u=np.cross(n,V(.13,.2,1)); u/=np.linalg.norm(u); v=np.cross(n,u); c=V(*c)
    F=[u*np.cos(a)*np.cos(b)+v*np.sin(a)*np.cos(b)+n*np.sin(b) for b in(.35,.95) for a in np.arange(8)*np.pi/4+(.0 if b<.5 else np.pi/8)]+[n,-n]; K=[.94]*16+[.78,.82]
    return lambda p:np.max([(p-c)@f-r*k for f,k in zip(F,K)],axis=0)
def rope(pts,r,s=None): n=len(pts); s=r if s is None else s; return tube(pts,[r+(s-r)*i/(n-1) for i in range(n)])
def push(f,x,z,d=0.,back=False):
    """The point of the surface of f before (or behind) x,z."""
    y=np.linspace(-.36,.02,400) if not back else np.linspace(.36,-.02,400); q=np.column_stack([np.full(400,x),y,np.full(400,z)]); i=np.argmax(f(q)<0); return (x,y[i]+(d if back else -d),z)
ball=lambda c,r:ell(c,(r,r,r))
AX=lambda p:np.column_stack([np.abs(p[:,0]),p[:,1:]])
def furry(f,a=.006): return bump(f,lambda p:a*(np.sin(p[:,0]*170+1.7*np.sin(p[:,2]*90))*np.sin(p[:,1]*150+p[:,2]*120)))
LEGS=['Hips','Spine','Chest','Shoulder','UpperArm','UpperLeg','Skirt']

# ================================================================ coats. Everybody's coat is as wide as the widest old one, so the belt and the chain fit them all.
def closed(long,flare,belly=.045):
    """A coat that is closed from the neck to the belt: the slit opens only under it."""
    c,slit,v=coat(long,flare,belly); up=un(torso(0,.016,.007),ell((0,-.045,1.10),(.150+belly*.3,.118+belly,.15)),k=.06)
    plug=both(up,lambda p:np.maximum(np.abs(p[:,0])-.10,np.maximum(1.0-p[:,2],p[:,2]-1.425)),k=.004)
    return un(c,plug,k=.004),slit,v
def stand(hh=.05,g=.0,open_=.022):
    """A standing collar."""
    r=loft([(1.415,0,.012,.088+g,.083+g),(1.44+hh*.5,0,.014,.080+g,.078+g),(1.44+hh,0,.012,.086+g,.083+g)]); i=loft([(1.39,0,.012,.072+g,.067+g),(1.44+hh*.5,0,.014,.068+g,.066+g),(1.50+hh,0,.012,.077+g,.074+g)])
    return cut(cut(r,i,k=.003),lambda p:np.maximum(np.abs(p[:,0])-open_-(p[:,2]-1.42)*.25,p[:,1]+.01),k=.006)
def skirt_trim(c,slit,hem,w=.020,edge=True):
    e=lambda p:np.minimum(np.maximum(slit(p)-w,p[:,2]-1.0),p[:,2]-hem)
    return lambda p:np.maximum(np.maximum(grow(c,.0065)(p),-c(p)-.010),e(p))
cuffs=lambda a=.476,w=.026:(lambda p:np.maximum(np.abs((AX(p)-V(*arm(a)))@D)-w,.38-np.abs(p[:,0])))
def frogs(c,zs,wide,tassel=True):
    """Gold loops across the chest, a jewelled button in the middle of each."""
    L,B=[],[]
    for z in zs:
        for s in(-1,1):
            a=[push(c,s*x,z+.004*np.sin(x*60),.0035) for x in np.linspace(.0,wide,5)]; L.append(rope(a,.0052,.0046)); b=push(c,s*(wide+.008),z,.004); L.append(ell(b,(.0125,.0065,.0125)))
            if tassel: e=push(c,s*(wide+.012),z-.034,.005); L.append(cone(b,e,.0045,.0095))
        B.append(push(c,0,z,.009))
    return un(*L,k=.002),B
def coat_part(name,cloth,sub,extra=()): part(name,LEGS+['LowerArm'],cloth,*sub,slot='Coat')
box_=lambda z,x=.66:((-x,-.34,z),(x,.34,1.56))
def full(f,m,z,vox,t): lo,hi=box_(z); return (f,m,lo,hi,vox,t,None,None)

# ---- kuntush: velvet, loops of gold, split sleeves that hang behind the arms
c1,s1,v1=closed(.47,1.12); sl1=mir(sleeve(0,.012,.20)); k1=un(c1,mir(both(sleeve(0,.022,.3),lambda p:(p-V(*arm(.15)))@D,k=.01)),k=.03); under=both(sl1,lambda p:.10-np.minimum((AX(p)-V(*S))@D,9),k=.004)
f1,b1=frogs(c1,[1.365,1.305,1.245,1.185,1.125],.078)
edge1=mir(lambda p:np.maximum(np.maximum(sleeve(0,.030,.3)(p),-sleeve(0,.008,.3)(p)),np.abs((p-V(*arm(.145)))@D)-.011))
coat_part('Coat_Kuntush',full(k1,'Rich',.44,.0092,4200),[full(under,'Linen',.90,.0085,1300),full(un(skirt_trim(k1,s1,.505),edge1,f1,k=0),'Gold63',.44,.0062,4200),full(furry(grow(stand(.030,.010),.006),.004),'Sable',1.36,.0062,900),
    full(un(*[gem(b,.0095) for b in b1],k=0),'Ruby63',1.09,.0036,420)])
hang=lambda o=0.:mir(loft([(.60+o,.262,.120,.050-o,.014-o*.3),(.80,.262,.128,.047-o,.016-o*.3),(1.05,.246,.118,.043-o,.019-o*.3),(1.26,.214,.088,.040-o,.022-o*.3),(1.385,.176,.050,.034-o,.022-o*.3)]))
h0=bump(hang(),lambda p:.0035*np.sin(p[:,0]*150)*np.clip((1.3-p[:,2])/.3,0,1))
part('Kuntush_Sleeves',['Chest','Spine','Hips'],(h0,'Rich',(-.36,-.02,.55),(.36,.20,1.45),.0075,1500,None,None),
    (un(both(grow(h0,.004),lambda p:np.minimum(np.abs(p[:,2]-.635)-.014,np.abs(p[:,2]-.68)-.005),k=.002),mir(un(*[gem((.262,.149,z),.008,(0,1,0)) for z in(.75,.84,.93)],k=0)),k=0),'Gold63',(-.36,-.02,.55),(.36,.20,1.0),.0052,1000,None,None),slot='Strap')

# ---- feryaz: a long robe of brocade, clasps to the ground, a tall pearl collar
c2,s2,v2=closed(.235,1.20); q2=bump(c2,lambda p:.010*np.sin(np.arctan2(p[:,0],-p[:,1])*7+.9)*np.clip((.80-p[:,2])/.4,0,1)*(np.abs(p[:,0])>.06)); sl2=mir(sleeve(0,.020,1.1)); k2=un(q2,sl2,k=.03)
zs2=[1.36,1.27,1.18,1.09]; f2,b2=frogs(c2,zs2,.095,False)
def brocade(c,n=.098):
    """Leaves of gold woven into the cloth: every second row stands between the others."""
    def f(p):
        a=np.arctan2(p[:,0],-p[:,1])*.17; w=p[:,2]/n; i=np.floor(w); u=a/n*1.15+.5*(i%2); x=(u-np.floor(u)-.5)*n/1.15; z=(w-i-.5)*n
        leaf=(np.abs(x)+np.abs(z)*.62-.0165)*.8
        return np.maximum(np.maximum(c(p)-.0022,-c(p)-.006),leaf)
    return f
body2=both(q2,lambda p:np.abs(p[:,0])-.24,k=.002)
coat_part('Coat_Feryaz',full(k2,'Rich',.20,.0098,4600),[full(un(skirt_trim(q2,s2,.285,.026),lambda p:np.maximum(np.maximum(grow(k2,.007)(p),-k2(p)-.010),cuffs(.470,.036)(p)),f2,k=0),'Gold63',.20,.0066,4200),full(brocade(both(q2,lambda p:np.abs(p[:,0])-.205,k=.002)),'Gold63',.28,.0050,7500),
    full(grow(stand(.085,.014,.030),.004),'Rich',1.38,.0062,1100),
    full(un(*[ball(b,.0105) for b in b2],*[ball(tuple(V(0,.012,1.512)+V(np.sin(a)*.104,-np.cos(a)*.100,0)),.0070) for a in np.linspace(.42,2*np.pi-.42,30)],*[ball(tuple(V(0,.013,1.470)+V(np.sin(a)*.100,-np.cos(a)*.096,0)),.0058) for a in np.linspace(.34,2*np.pi-.34,32)],k=0),'Pearl63',1.05,.0036,3200)])

# ---- khalat: a striped silk robe of Bakhchysarai, wide sleeves, edges of sable
c3,s3,v3=coat(.27,1.18,.045); q3=bump(c3,lambda p:.011*np.sin(np.arctan2(p[:,0],-p[:,1])*8)*np.clip((.85-p[:,2])/.4,0,1)*(np.abs(p[:,0])>.06))
wide3=mir(un(tube([arm(-.02),arm(.12),arm(.26),arm(.38)],[.078,.085,.090,.104]),k=0)); wide3=both(wide3,lambda p:(AX(p)-V(*arm(.385)))@D,k=.008); hole3=mir(both(tube([arm(.28),arm(.44)],[.074,.096]),lambda p:V(*arm(.30))@D-AX(p)@D,k=.004)); k3=cut(un(q3,wide3,k=.03),hole3,k=.004)
stripe=lambda p:np.maximum((np.abs(np.mod(np.arctan2(p[:,0],-p[:,1])/(np.pi/9)+.5,1)-.5)-.17)*.06,np.maximum(np.abs(p[:,0])-.196,p[:,2]-1.36))
inner3=un(torso(0,.010,.004),ell((0,-.040,1.10),(.155,.150,.15)),k=.05); inner3=both(inner3,lambda p:np.maximum(np.abs(p[:,0])-.12,np.maximum(.98-p[:,2],p[:,1])),k=.004)
def edge3(p):
    e=np.minimum(np.minimum(np.maximum(s3(p)-.022,p[:,2]-1.0),np.maximum(v3(p)-.026,1.10-p[:,2])),p[:,2]-.315); a=np.maximum(np.abs((AX(p)-V(*arm(.372)))@D)-.020,.30-np.abs(p[:,0])); return np.minimum(e,a)
coat_part('Coat_Khalat',full(k3,'Rich',.23,.0098,4600),[full(both(brocade(both(q3,lambda p:np.abs(p[:,0])-.205,k=.002),.128),lambda p:p[:,2]-1.34),'Gold63',.33,.0054,5200),full(mir(un(*[lambda p,a=a:np.maximum(np.maximum(grow(wide3,.004)(p),-wide3(p)-.006),np.abs((p-V(*arm(a)))@D)-.010) for a in(.17,.25,.33)],k=0)),'Gold63',.90,.0056,1500),full(furry(lambda p:np.maximum(np.maximum(grow(k3,.013)(p),-k3(p)-.012),edge3(p)),.004),'Sable',.23,.0074,3600),full(inner3,'Linen',.95,.0080,500),full(both(mir(sleeve(0,.004,.2)),lambda p:V(*arm(.26))@D-AX(p)@D,k=.004),'Linen',.90,.0080,900)])

# ---- a mantle on the shoulders, sable round the neck, a great clasp
mo=loft([(.33,0,.075,.330,.170),(.60,0,.070,.300,.152),(.90,0,.066,.268,.166),(1.06,0,.060,.262,.166),(1.20,0,.045,.248,.145),(1.30,0,.030,.236,.130),(1.40,0,.020,.170,.112),(1.455,0,.014,.100,.088)]); mo=bump(mo,lambda p:.013*np.sin(np.arctan2(p[:,0],p[:,1])*9)*np.clip((1.25-p[:,2])/.6,0,1))
mantle=both(cut(mo,grow(mo,-.016),k=.003),lambda p:-(p[:,1]-np.interp(p[:,2],[.3,1.2,1.36,1.46],[.080,.055,-.035,-.060])),k=.010)
fur=lambda r,y0=-.050:[((.098+.030*np.sin(t*np.pi))*np.cos(a)*(1+.18*max(0,np.sin(a))),.018+(.098+.02)*np.sin(a),1.440-.055*max(0,-np.sin(a))-.004) for a,t in((a,0) for a in np.linspace(-np.pi*.5+.30,np.pi*1.5-.30,22))]
collar=furry(rope(fur(0),.040),.006)
part('Mantle',['Chest','Spine','Hips'],(mantle,'Rich',(-.40,-.14,.28),(.40,.30,1.50),.0090,3600,None,None),(furry(collar,.003),'Sable',(-.24,-.20,1.30),(.24,.22,1.52),.0070,2000,None,None),
    (lambda p:np.maximum(np.maximum(grow(mantle,.006)(p),-mantle(p)-.009),np.minimum(p[:,2]-.385,np.abs(p[:,2]-.420)-.006)),'Gold63',(-.42,-.05,.28),(.42,.30,.50),.0066,1700,None,None),
    (un(lambda p:np.maximum(np.hypot(p[:,0],p[:,2]-1.375)-.029,np.abs(p[:,1]+.166)-.008),*[box((s*.052,-.158,1.384),(.020,.008,.010),.004) for s in(-1,1)],*[ball((.0275*np.sin(a),-.174,1.375+.0275*np.cos(a)),.0050) for a in np.arange(10)*np.pi/5],k=.002),'Gold63',(-.09,-.20,1.33),(.09,-.13,1.43),.0038,900,None,None),
    (gem((0,-.177,1.375),.0185),'Emerald63',(-.04,-.21,1.34),(.04,-.13,1.42),.0034,170,None,None),slot='Bag')

# ================================================================ hats. The hair under them is short: see Attire63.
def rim(z0,z1,r,ry,fat=.020,tilt=0.): return furry(tube([(r*np.sin(a),.012-ry*np.cos(a),(z0+z1)/2+tilt*np.cos(a)) for a in np.linspace(0,2*np.pi,33)],[fat]*33),.005)
def solid_rim(z,hh,r,ry,fat=.014): return furry(cut(loft([(z-hh,0,.012,r,ry),(z,0,.012,r+fat,ry+fat),(z+hh,0,.012,r+fat*.6,ry+fat*.6)]),loft([(z-hh-.02,0,.012,r-.016,ry-.016),(z+hh+.02,0,.012,r-.016,ry-.016)]),k=.004),.005)
HAT=lambda f,m,v,t,z0=1.64,z1=2.02:(f,m,(-.26,-.24,z0),(.26,.28,z1),v,t,None,None)
# the cap of a cossack: sable, and a long crown that falls on the shoulder with a tassel
sh=un(loft([(1.72,0,.012,.112,.126),(1.79,0,.014,.110,.122),(1.832,.006,.018,.094,.104)]),both(tube([(.03,.02,1.815),(.095,.030,1.818),(.146,.036,1.785),(.166,.040,1.735)],[.058,.052,.046,.040]),lambda p:1.715-p[:,2],k=.006),k=.030)
part('Hat_Shlyk',['Head'],HAT(bump(sh,lambda p:.0035*np.sin(p[:,0]*80+p[:,2]*40)),'Rich',.0068,1700),HAT(solid_rim(1.735,.036,.114,.130,.018),'Sable',.0062,1700),
    HAT(un(ball((.170,.040,1.706),.011),cone((.171,.040,1.692),(.173,.040,1.648),.007,.014),k=.002),'Gold63',.0038,420,1.60),HAT(lambda p:np.maximum(np.hypot(p[:,0]-.045,p[:,2]-1.742)-.021,np.abs(p[:,1]+.136)-.012),'Gold63',.0042,260),HAT(gem((.045,-.152,1.742),.0140),'Ruby63',.0032,140),slot='Hat')
# kolpak: split sable rim, heron feathers held by a diamond
kp=loft([(1.72,0,.012,.112,.126),(1.80,0,.013,.116,.130),(1.865,0,.014,.100,.112),(1.89,0,.014,.05,.06)]); kr=cut(solid_rim(1.765,.060,.117,.132,.016),lambda p:np.maximum(np.abs(p[:,0]-.045)-.010-(p[:,2]-1.74)*.16,p[:,1]),k=.006)
def feather(x,y,z,l,lean,w=.017):
    pts=[(x+lean*t*t*.9,y+.10*t*t,z+l*(t-.18*t*t)) for t in np.linspace(0,1,8)]; flat=[np.interp(t,[0,.25,.6,1],[.003,w,w*.9,.003]) for t in np.linspace(0,1,8)]
    return bump(lambda p:np.maximum(tube(pts,flat)(p),np.abs(p[:,1]-np.interp(p[:,2],[q[2] for q in pts],[q[1] for q in pts]))-.0055),lambda p:.0012*np.sin(p[:,2]*420))
part('Hat_Kolpak',['Head'],HAT(kp,'Rich',.0068,1300),HAT(kr,'Sable',.0064,2100),HAT(un(feather(.045,-.120,1.775,.205,.045),feather(.040,-.112,1.775,.175,-.030),feather(.050,-.110,1.775,.160,.085),k=0),'Plume',.0046,1100,1.70,2.06),
    HAT(un(lambda p:np.maximum(np.hypot((p[:,0]-.045)*1.25,p[:,2]-1.772)-.027,np.abs(p[:,1]+.140)-.010),*[ball((.045+.024*np.sin(a),-.150,1.772+.029*np.cos(a)),.0052) for a in np.arange(8)*np.pi/4],k=.001),'Gold63',.0040,620),HAT(gem((.045,-.154,1.772),.0165),'Diamond63',.0032,160),slot='Hat')
# the tall sable hat of a boyar, wider above, a velvet top and a band of pearls
bo=lambda g:loft([(1.700,0,.012,.114+g,.128+g),(1.80,0,.014,.120+g,.132+g),(1.935,0,.018,.140+g,.150+g)])
part('Hat_Boyar',['Head'],HAT(furry(both(bo(.006),lambda p:np.abs(p[:,2]-1.815)-.108,k=.016),.006),'Sable',.0070,2600),HAT(both(ell((0,.018,1.920),(.134,.144,.032)),lambda p:1.915-p[:,2],k=.004),'Rich',.0066,600),
    HAT(un(lambda p:np.maximum(np.maximum(bo(.013)(p),-bo(.0)(p)),np.abs(p[:,2]-1.742)-.010),k=0),'Gold63',.0052,900),HAT(un(*[ball(tuple(V(0,.013,1.742)+V(np.sin(a)*.1325,-np.cos(a)*.1460,0)),.0068) for a in np.arange(30)*2*np.pi/30],k=0),'Pearl63',.0036,1900),HAT(gem((0,-.149,1.742),.0160),'Emerald63',.0032,160),slot='Hat')
# a turban, a ruby and a white aigrette
def wrap(z,r,ry,t,ti,ph): return tube([(r*np.sin(a),.014-ry*np.cos(a),z+ti*np.sin(a+ph)) for a in np.linspace(0,2*np.pi,29)],[t]*29)
tb=un(wrap(1.735,.104,.116,.030,.012,0),wrap(1.765,.108,.120,.032,.016,2.2),wrap(1.797,.103,.114,.033,.016,4.2),wrap(1.828,.086,.096,.031,.012,1.0),ell((0,.014,1.83),(.085,.095,.045)),k=.006); tb=bump(tb,lambda p:.0022*np.sin(p[:,2]*300+p[:,0]*40))
part('Hat_Turban',['Head'],HAT(tb,'Linen',.0062,3000),HAT(ell((0,.014,1.862),(.052,.056,.030)),'Rich',.0060,360),HAT(un(feather(0,-.135,1.80,.165,.022,.014),feather(0,-.130,1.80,.140,-.035,.012),k=0),'Plume',.0044,800,1.70,2.06),
    HAT(un(lambda p:np.maximum(np.hypot(p[:,0]*1.35,p[:,2]-1.790)-.031,np.abs(p[:,1]+.148)-.009),ball((0,-.152,1.747),.007),k=.002),'Gold63',.0040,420),HAT(gem((0,-.160,1.790),.0175),'Ruby63',.0032,180),slot='Hat')

# ================================================================ the belt, the boots
bl=lambda g,z0=.965,z1=1.095:loft([(z0,0,0,.204+g,.184+g),(z0+.02,0,0,.208+g,.188+g),(z1-.02,0,0,.207+g,.187+g),(z1,0,0,.201+g,.181+g)]); bw=bump(bl(0),lambda p:.0022*np.sin(p[:,2]*190))
tail=un(*[box((x,-.204,.845),(.027,.008,.125),.005) for x in(-.052,.012)],k=0); belt=un(bw,tail,ell((-.020,-.198,1.028),(.046,.024,.046)),k=.008)
def weave(p): return np.minimum(np.abs(p[:,2]-.985)-.0045,np.minimum(np.abs(p[:,2]-1.075)-.0045,np.maximum(np.abs(np.abs(p[:,2]-1.030)+np.abs(np.mod(np.arctan2(p[:,0],-p[:,1])*.196/.052,1)-.5)*.052-.026)-.0042,p[:,1]*0-1)))
tw=lambda p:np.maximum(p[:,2]-.95,np.minimum(np.abs(p[:,2]-.785)-.006,np.abs(np.mod(p[:,2]/.036,1)-.5)*.036-.0040))
part('Belt_Gold',['Spine','Hips'],(belt,'Gold63',(-.26,-.26,.69),(.26,.24,1.13),.0062,2300,None,None),(lambda p:np.maximum(np.maximum(belt(p)-.0026,-belt(p)-.006),np.where(p[:,2]>.955,weave(p),tw(p))),'Rich',(-.26,-.26,.72),(.26,.24,1.13),.0048,3600,None,None),
    (un(*[cone((x+d,-.205,.722),(x+d,-.208,.685),.0036,.0050) for x in(-.052,.012) for d in(-.020,-.010,0,.010,.020)],k=0),'Gold63',(-.10,-.24,.66),(.06,-.18,.74),.0038,700,None,None),slot='Belt')
bt=boot(.43,1.); toe=tube([(.116,-.150,.050),(.117,-.190,.060),(.117,-.208,.088)],[.036,.022,.009]); bt=un(bt,toe,k=.02); leg=un(bt,both(cone((.108,.010,.33),(.108,.010,.46),.088,.108),lambda p:np.abs(p[:,2]-.405)-.050,k=.006),k=.006); leg=both(leg,lambda p:.020-p[:,2],k=.010)
gold=lambda p:np.maximum(np.maximum(leg(p)-.006,-leg(p)-.008),np.minimum(np.abs(p[:,2]-.442)-.011,np.maximum(np.abs(p[:,2]-.395+.020*np.cos(np.arctan2(p[:,0]-.108,-p[:,1])*6))-.0045,.34-p[:,2])))
heel=un(both(both(grow(boot(),.007),lambda p:p[:,2]-.022,k=.004),lambda p:.002-p[:,2],k=.004),k=0)
part('Boots_Fine',['LowerLeg','Foot','Toes'],(mir(leg),'Rich',(-.22,-.24,.01),(.22,.13,.47),.0072,2200,None,None),(mir(gold),'Gold63',(-.22,-.14,.33),(.22,.13,.47),.0050,1500,None,None),(mir(heel),'Black63',(-.22,-.22,-.01),(.22,.13,.05),.0064,700,None,None),slot='Feet')

# ================================================================ jewellery
wide=un(c1,ell((0,-.045,1.10),(.1635,.163,.15)),k=.01)
pc=[push(wide,x,1.435-.205*(1-(abs(x)/.098)**2.2),.006) for x in np.linspace(-.098,.098,31)]
links=[un(ell(tuple(q),(.0088,.0062,.0088)),k=0) for q in pc[1:-1]]
md=push(wide,0,1.188,.010); disc=lambda c,r,t:(lambda p:np.maximum(np.hypot(p[:,0]-c[0],p[:,2]-c[2])-r,np.abs(p[:,1]-c[1])-t))
part('Chain_Gold',['Spine','Chest'],(un(*links,rope([pc[0],(-.104,.02,1.452),(-.06,.085,1.47),(.06,.085,1.47),(.104,.02,1.452),pc[-1]],.0062),disc(md,.034,.006),*[ball(tuple(V(*md)+V(.033*np.sin(a),-.002,.033*np.cos(a))),.0062) for a in np.arange(12)*np.pi/6],k=.0008),'Gold63',(-.13,-.24,1.12),(.13,.12,1.50),.0046,4200,None,None),
    (gem((md[0],md[1]-.008,md[2]),.0175),'Ruby63',(-.03,-.26,1.16),(.03,-.10,1.22),.0034,170,None,None),(un(*[ball((md[0]+.024*np.sin(a),md[1]-.007,md[2]+.024*np.cos(a)),.0038) for a in np.arange(10)*np.pi/5],k=0),'Pearl63',(-.05,-.26,1.14),(.05,-.10,1.24),.0026,420,None,None),slot='Neck')
st=(0,-.118,1.418)
part('Brooch_Diamond',['Chest'],(un(disc(st,.020,.006),*[cone(st,tuple(V(*st)+V(.036*np.sin(a),0,.036*np.cos(a))),.0052,.0024) for a in np.arange(8)*np.pi/4],ball((0,-.120,1.370),.006),k=.001),'Silver63',(-.05,-.14,1.35),(.05,-.09,1.47),.0034,1100,None,None),
    (un(gem((0,-.127,1.418),.0175),*[gem((.0335*np.sin(a),-.122,1.418+.0335*np.cos(a)),.0068) for a in np.arange(8)*np.pi/4],gem((0,-.124,1.362),.0085),k=0),'Diamond63',(-.05,-.16,1.34),(.05,-.10,1.47),.0026,900,None,None),slot='Neck')
er=lambda p:np.hypot(np.hypot(p[:,1]-H[1]-.006,p[:,2]-H[2]+.052)-.0185,p[:,0]-.114)-.0036
part('Earring_Ruby',['Head'],(un(er,ball(h(.114,.006,-.077),.0060),k=.001),'Gold63',h(.085,-.03,-.10),h(.14,.04,-.02),.0021,520,None,None),(gem(h(.114,.006,-.097),.0155,(.6,-.8,0)),'Ruby63',h(.085,-.03,-.125),h(.145,.04,-.065),.0024,150,None,None),slot='Ears')
# A ring sits on the second finger, a little larger than life, so that it is seen from a step away.
K=1.17; PF=lambda a,w,n:V(*arm(.52+a*K,w*K,n*K)); fa,fb=PF(.088,-.0105,.001),PF(.130,-.0111,.009); fd=(fb-fa)/np.linalg.norm(fb-fa); fc=fa+fd*.016; up=-Nm-((-Nm)@fd)*fd; up/=np.linalg.norm(up)
def hoop(p,R=.0245,t=.0055): q=p-fc; a=q@fd; return np.hypot(np.linalg.norm(q-a[:,None]*fd,axis=1)-R,a*.55)-t
def ring(name,slot,metal,stone,sx,small):
    M=V(sx,1,1); m=lambda f:(lambda p:f(p*M)); top=fc+up*.0225; side=np.cross(up,fd); lo=(.60,-.07,.93) if sx>0 else (-.76,-.07,.93); hi=(.76,.07,1.07) if sx>0 else (-.60,.07,1.07)
    part(name,['Hand'],(m(un(hoop,lambda p:np.maximum(np.linalg.norm((p-fc)-((p-fc)@up)[:,None]*up,axis=1)-(.0290 if small else .0225),np.abs((p-fc)@up-.0225)-.0085),*[cone(tuple(fc+up*.0265),tuple(fc+up*.0215+s*.027*side),.0085,.0050) for s in(-1,1)],k=.002)),metal,lo,hi,.0022,1000,None,None),(m(lambda p,gs=un(gem(tuple(fc+up*.0365),.0170,up),*([gem(tuple(fc+up*.0325+.0228*(np.cos(a)*side+np.sin(a)*fd)),.0062,up) for a in np.arange(8)*np.pi/4] if small else []),k=0):np.maximum(gs(p),.0300-(p-fc)@up)),stone,lo,hi,.0016,900,None,None),slot=slot)
ring('Ring_Ruby','Wrists','Gold63','Ruby63',1,False); ring('Ring_Diamond','Wrists','Silver63','Diamond63',-1,True)

# ---- a sabre in a sheath of gold at the left side, the hilt forward
Q=lambda t:(.222+.030*t,-.150+.62*t,.985-.40*t-.085*np.sin(np.pi*t)); SB=[Q(t) for t in np.linspace(0,1,13)]; HI=[(.220,-.150-.125*t,.985+.085*t+.016*np.sin(np.pi*t)) for t in np.linspace(0,1,5)]
at=lambda t:Q(t); flat=lambda f:f
sw=lambda p:tube(SB,list(np.interp(np.linspace(0,1,13),[0,1],[.0235,.0165])))(p)
fit=un(*[rope([at(t-.030),at(t+.030)],.0268-.007*t,.0262-.007*t) for t in(.035,.33,.62,.965)],rope([(.221,-.150,.925),(.221,-.150,1.050)],.0078),ball((.221,-.150,.920),.0125),ball((.221,-.150,1.054),.0125),rope([HI[-1],(.220,-.296,1.050)],.0155,.0125),k=.0015)
part('Sabre_Gold',['Hips'],(sw,'Rich',(.17,-.20,.50),(.30,.52,1.03),.0056,900,None,None),(fit,'Gold63',(.17,-.33,.50),(.30,.52,1.10),.0046,2400,None,None),(bump(rope(HI,.0132,.0125),lambda p:.0014*np.sin(p[:,1]*260)),'Black63',(.18,-.30,.95),(.26,-.12,1.10),.0044,380,None,None),
    (un(*[gem(tuple(V(*at(t))+V(.0265-.006*t,0,0)),.0095,(1,0,0)) for t in(.035,.33,.62)],gem((.240,-.150,.990),.0100,(1,0,0)),gem((.233,-.292,1.046),.0085,(1,0,0)),k=0),'Ruby63',(.20,-.33,.60),(.30,.35,1.10),.0034,760,None,None),
    (un(rope([at(.33),(.205,.03,1.02)],.0055),rope([at(.62),(.195,.12,1.01)],.0055),k=0),'Black63',(.16,-.02,.55),(.30,.30,1.06),.0050,260,None,None),slot='Strap')

# ---- block 69: the belt of a strong man, a hand and a half wide, and heavy copper bracers. The belt is earned at the anvil, the bracers are sold.
wb=lambda g,z0=.940,z1=1.120:loft([(z0,0,0,.209+g,.189+g),(z0+.025,0,0,.216+g,.196+g),(1.03,0,0,.214+g,.194+g),(z1-.025,0,0,.213+g,.193+g),(z1,0,0,.204+g,.184+g)]); strong=bump(wb(0),lambda p:.0016*np.sin(p[:,0]*120+p[:,2]*60))
wrim=lambda p:np.maximum(np.maximum(wb(0)(p)-.0055,-wb(0)(p)-.010),np.abs(np.abs(p[:,2]-1.030)-.078)-.0085)
def round_(a,z,out=.004): x,y=.216*np.sin(a),-.196*np.cos(a); d=V(x/.216**2,y/.196**2,0); d/=np.linalg.norm(d); return V(x,y,z)+d*out,d
knobs=un(*[ell(tuple(round_(a,z)[0]),(.0125,.0125,.0125)) for a in np.linspace(.62,2*np.pi-.62,15) for z in(.995,1.065)],k=0)
plate=lambda p:np.maximum(np.hypot(p[:,0],p[:,2]-1.03)-.083,np.abs(p[:,1]+.204)-.011); petals=un(*[cone((.030*np.sin(a),-.216,1.03+.030*np.cos(a)),(.068*np.sin(a),-.214,1.03+.068*np.cos(a)),.0105,.0035) for a in np.arange(8)*np.pi/4],ell((0,-.216,1.03),(.024,.013,.024)),k=.002)
rim_=lambda p:np.hypot(np.hypot(p[:,0],p[:,2]-1.03)-.080,p[:,1]+.214)-.0075
part('Belt_Strong',['Spine','Hips'],(strong,'Hide69',(-.27,-.27,.90),(.27,.25,1.16),.0066,1700,None,None),(un(wrim,knobs,plate,rim_,k=.001),'Copper69',(-.27,-.27,.90),(.27,.25,1.16),.0050,3600,None,None),(petals,'Gold63',(-.10,-.24,.93),(.10,-.19,1.13),.0038,700,None,None),slot='Belt')
al=lambda p:(p-S)@D
hard=both(cone(arm(.33),arm(.500),.0885,.0650),lambda p:np.abs(al(p)-.418)-.074,k=.008)
hoops_=un(*[both(cone(arm(.33),arm(.500),.0885+g,.0650+g),lambda p,t=t,w=w:np.abs(al(p)-t)-w,k=.003) for t,w,g in((.352,.0095,.0055),(.418,.0045,.0040),(.484,.0095,.0055))],k=0)
part('Bracers_Copper',['LowerArm'],(mir(hard),'Copper69',(-.66,-.12,.94),(.66,.12,1.26),.0056,1500,None,None),(mir(hoops_),'Gold63',(-.66,-.12,.94),(.66,.12,1.26),.0046,1700,None,None),slot='Wrists')

NEW=[n for n in P.PARTS if n not in OLD]
_w=weights
def weights(pts,allow,name):
    # The long coats swing like the old ones.
    c,Wt=_w(pts,allow,'Zhupan' if name.startswith('Coat_') else name); return c,Wt
BASE='Head_M Hair_Short Moustache_Long Hands_M Shirt_M Sharovary'
SETS=dict(Hetman=BASE+' Coat_Kuntush Kuntush_Sleeves Belt_Gold Boots_Fine Hat_Shlyk Chain_Gold Sabre_Gold Earring_Ruby Ring_Ruby',Crown=BASE+' Coat_Kuntush Kuntush_Sleeves Belt_Gold Boots_Fine Hat_Kolpak Brooch_Diamond Sabre_Gold Ring_Diamond',
    Tsar=BASE+' Coat_Feryaz Boots_Fine Hat_Boyar Chain_Gold Ring_Ruby',Khan=BASE+' Coat_Khalat Belt_Gold Boots_Fine Hat_Turban Brooch_Diamond Sabre_Gold',Lord=BASE+' Zhupan Mantle Belt_Gold Boots_Fine Hat_Kolpak Chain_Gold')
TINT=dict(Hetman='8E1B2E',Crown='1F4A78',Tsar='1F5A43',Khan='5B2A66',Lord='26262E')
def paint(rich):
    for m in list(bpy.data.materials): bpy.data.materials.remove(m)
    col={**dict(Wood='8A5F3A',Metal='99A2A6'),**P.OUTFITS['Hero']['colors']}
    for m in MATS: material(m,hexc(col[m]),RAMP)
    for m,c in TONES.items(): material(m,hexc(rich if m=='Rich' and rich else c),RAMP,GL.get(m,.8))
    material('Eye',(1,1,1,1),EYE,.25); gloss()
if _A[0]=='preview':
    for s in _A[1:]:
        for x in list(bpy.data.objects): bpy.data.objects.remove(x)
        paint(TINT.get(s)); obs=[build(q) for q in (SETS[s] if s in SETS else BASE+' '+s).split()]
        stage(obs,{'full':((1.0,-4.2,1.35),(0,0,1.0),56),'face':((.42,-1.45,1.66),(0,0,1.55),58),'back':((-1.9,3.7,1.5),(0,0,1.0),56)},'at-'+s+'-')
else:
    for m in MATS+list(TONES)+['Eye']: bpy.data.materials.new(m)
    o,obs=assemble(NEW); bpy.context.scene.render.fps=30; clip(o,*CLIPS[0])
    if bpy.context.mode!='OBJECT': bpy.ops.object.mode_set(mode='OBJECT')
    for b in o.pose.bones: b.rotation_quaternion=(1,0,0,0); b.location=(0,0,0)
    EXPORT(TEX+'Attire.fbx')
    import json; json.dump(dict(slots={n:P.PARTS[n]['slot'] for n in NEW},tones=TONES),open(TEX+'attire.json','w'),indent=1); print('PART done',len(NEW))
