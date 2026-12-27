"""Modular villager wardrobe. Every part is modelled on one shared rest pose."""
import numpy as np
from sdf import *
S=V(.185,.0,1.41); D=V(.766,0,-.643); D=D/np.linalg.norm(D); E=S+.27*D; W=E+.25*D; Nm=V(D[2],0,-D[0]); H=V(0,0,1.635)
h=lambda x,y,z:(H[0]+x,H[1]+y,H[2]+z)
arm=lambda a,w=0,n=0:tuple(S+a*D+w*V(0,1,0)+n*Nm)
PARTS={}
def part(name,bones,*subs,slot): PARTS[name]=dict(bones=bones,subs=subs,slot=slot)
# sub = (sdf, material, lo, hi, voxel, tris, occluder, tint)
G=lambda p,c,r:np.exp(-((p-V(*c))**2).sum(1)/r**2)

# ---------------------------------------------------------------- heads
def head(f):
    j=.0 if f else 1.
    skull=ell(h(0,.012,.032),(.104,.122,.122))
    jaw=ell(h(0,-.026,-.062),(.074+.012*j,.084,.074+.004*j))
    chin=ell(h(0,-.082+.0*j,-.112-.004*j),(.026+.012*j,.026,.024+.003*j))
    cheek=ell(h(.052,-.070,-.026),(.034,.034,.032))
    b=un(skull,jaw,k=.05); b=un(b,mir(cheek),k=.04); b=un(b,chin,k=.035)
    if not f: b=un(b,mir(ell(h(.062,-.020,-.084),(.024,.034,.026))),k=.04)
    b=un(b,mir(tube([h(.014,-.104,.036),h(.046,-.100,.046),h(.076,-.076,.034)],[.012+.003*j,.012+.004*j,.009])),k=.028)
    b=cut(b,mir(ell(h(.041,-.122,.006),(.028,.022,.020))),k=.024)
    n=un(cone(h(0,-.106,.022),h(0,-.137-.008*j,-.022-.002*j),.0070+.0025*j,.0112+.0043*j),mir(ell(h(.0112+.0043*j,-.126,-.030),(.0082+.0033*j,.011,.008+.001*j))),k=.012)
    b=un(b,n,k=.018)
    eye=(.041,-.0835,.008); R=.0262
    lid=cone(h(*eye),h(*eye),R+.0042)
    hgt=(.0168 if f else .0132)
    b=un(b,mir(lid),k=.010)
    ap=mir(ell(h(.0415,-.118,.0075),(.0232,.036,hgt)))
    b=cut(b,ap,k=.004)
    # mouth
    b=cut(b,tube([h(-.030,-.106,-.0665),h(0,-.118,-.070),h(.030,-.106,-.0665)],[.0035,.0045,.0035]),k=.008)
    # ears
    ear=ell(h(.107,.018,-.004),(.0125,.023,.033)); ear=cut(ear,ell(h(.120,.012,-.002),(.010,.013,.021)),k=.008)
    b=un(b,mir(ear),k=.012)
    r=.046 if f else .058
    b=un(b,cone(h(0,.020,-.09),h(0,.022,-.215),r,r+.006),k=.03)
    b=un(b,mir(cone(h(.02,.02,-.215),(.11,.012,1.405),.045 if f else .055,.05)),k=.05)
    def blush(p):
        q=np.column_stack([np.abs(p[:,0]),p[:,1:]])
        return np.clip(.42*G(q,h(.058,-.09,-.030),.030)+(.18 if f else .40)*G(q,h(0,-.15,-.028),.022)+.45*G(q,h(.112,.01,0),.03),0,1)
    return b,blush
def lips(f):
    q=.0018 if f else 0
    u=tube([h(-.022,-.1045,-.0640),h(-.008,-.1125,-.0600),h(0,-.1130,-.0618),h(.008,-.1125,-.0600),h(.022,-.1045,-.0640)],[.0028,.0056+q,.0052+q,.0056+q,.0028])
    l=tube([h(-.0185,-.1035,-.0715),h(-.007,-.1090,-.0755),h(.007,-.1090,-.0755),h(.0185,-.1035,-.0715)],[.0030,.0066+q,.0066+q,.0030])
    return un(u,l,k=.0015)
EYE=(.041,-.0835,.008)
def lashes(f):
    c=h(*EYE); s=cone(c,c,.0262+.0058)
    up=ell(h(.0415,-.118,.0075),(.0250,.040,.0198 if f else .0157)); low=ell(h(.0415,-.118,.0050),(.0262,.044,.0173 if f else .0138))
    g=both(cut(up,low,k=0),s,k=0); return mir(both(g,half((0,1,0),-.090),k=0))
def brow(f,ang=0):
    t=.0052 if f else .0088
    return mir(tube([h(.017,-.1185,.0475-ang),h(.043,-.1165,.0535),h(.075,-.086,.044)],[t*.9,t,t*.45]))
def face_y(b,x,z,lo=-.17,hi=-.03):
    y=np.linspace(lo,hi,400); q=np.column_stack([np.full(400,x+H[0]),y+H[1],np.full(400,z+H[2])]); i=np.argmax(b(q)<0); return y[i]
EYE_F=(.0405,-.0790,.006); RF=.0285
def head_f():
    skull=ell(h(0,.012,.034),(.101,.119,.120)); jaw=ell(h(0,-.026,-.052),(.069,.080,.068))
    b=un(skull,jaw,k=.055); b=un(b,mir(ell(h(.047,-.066,-.026),(.033,.031,.031))),k=.045); b=un(b,ell(h(0,-.079,-.099),(.0235,.0225,.0205)),k=.046)
    b=un(b,mir(tube([h(.020,-.096,.046),h(.046,-.093,.050),h(.074,-.072,.038)],[.007,.0085,.007])),k=.034)
    b=cut(b,mir(ell(h(.042,-.118,.006),(.027,.019,.019))),k=.028)
    n=un(cone(h(0,-.100,.008),h(0,-.1185,-.0180),.0034,.0066),mir(ell(h(.0064,-.1105,-.0220),(.0046,.0070,.0046))),k=.012); b=un(b,n,k=.020)
    c=h(*EYE_F); b=un(b,mir(cone(c,c,RF+.0036)),k=.012); b=cut(b,mir(ell(h(.0420,-.114,.0050),(.0250,.036,.0172))),k=.004)
    b=un(b,mir(cut(ell(h(.103,.018,-.006),(.0105,.020,.028)),ell(h(.115,.012,-.004),(.009,.011,.018)),k=.008)),k=.012)
    b=un(b,cone(h(0,.020,-.09),h(0,.022,-.215),.0415,.047),k=.034); b=un(b,mir(cone(h(.02,.02,-.215),(.11,.012,1.405),.043,.046)),k=.05)
    def blush(p):
        q=np.column_stack([np.abs(p[:,0]),p[:,1:]]); return np.clip(.46*G(q,h(.060,-.088,-.032),.027)+.16*G(q,h(0,-.13,-.024),.016)+.35*G(q,h(.108,.01,0),.03)+.22*G(q,h(0,-.10,-.088),.02),0,1)
    return b,blush
HF=head_f()[0]
def lips_f():
    at=lambda x,z,d=0:h(x,face_y(HF,abs(x),z)+d,z)
    u=tube([at(-.0245,-.0590,.001),at(-.0095,-.0622,.0005),at(0,-.0638,.0012),at(.0095,-.0622,.0005),at(.0245,-.0590,.001)],[.0014,.0040,.0036,.0040,.0014])
    l=tube([at(-.0215,-.0612,.001),at(-.008,-.0702,.0008),at(.008,-.0702,.0008),at(.0215,-.0612,.001)],[.0016,.0050,.0050,.0016]); return un(u,l,k=.0012)
def lashes_f():
    c=h(*EYE_F); s=cone(c,c,RF+.0056); up=ell(h(.0422,-.114,.0056),(.0277,.040,.0218)); low=ell(h(.0420,-.114,.0026),(.0280,.044,.0175))
    lid=both(both(cut(up,low,k=0),s,k=0),half((0,1,0),-.082),k=0)
    fl=tube([h(.060,-.0965,.0150),h(.0690,-.0890,.0205),h(.0750,-.0820,.0255)],[.0036,.0028,.0010]); return mir(lid)
def brow_f():
    at=lambda x,z:h(x,face_y(HF,x,z)-.0005,z); return mir(tube([at(.0195,.0545),at(.036,.0575),at(.056,.0560),at(.074,.0455)],[.0032,.0044,.0036,.0012]))
hF,bF=head_f(); lo,hi=(-.24,-.18,1.33),(.24,.16,1.80)
part('Head_F',['Neck','Head','Chest'],(hF,'Skin',lo,hi,.0048,4400,None,bF),(un(lashes_f(),brow_f(),k=0),'Hair',h(-.10,-.16,-.03),h(.10,-.05,.08),.0021,1300,None,None),(lips_f(),'Lips',h(-.04,-.14,-.09),h(.04,-.08,-.045),.0017,620,None,None),slot='Head')
PARTS['Head_F']['eye']=(EYE_F,RF,1.13)
for n,f in(('M',0),):
    b,bl=head(f); lo,hi=(-.24,-.18,1.33),(.24,.16,1.80)
    part('Head_'+n,['Neck','Head','Chest'],(b,'Skin',lo,hi,.0050,3600,None,bl),
         (un(lashes(f),brow(f),k=0),'Hair',h(-.10,-.16,-.03),h(.10,-.05,.08),.0024,1000,None,None),(lips(f),'Lips',h(-.04,-.14,-.09),h(.04,-.08,-.045),.0021,560,None,None),slot='Head')
HM=head(0)[0]
skull=ell(h(0,.012,.032),(.104,.122,.122))

# ---------------------------------------------------------------- hair
def grooves(n,a,ph=0): return lambda p:a*np.abs(np.sin(np.arctan2(p[:,0],p[:,1]-.0+1e-9)*n/2+ph+14*(p[:,2]-1.7)))
def strands(root,tip,m,w,r0,r1,spread=.0):
    return un(*[tube([np.array(a)+(i-(m-1)/2)*np.array(w) for a in root+tip],np.linspace(r0,r1,len(root+tip))) for i in range(m)],k=.012)
def cap(t,front,side,back,k=.012):
    """Skull shell above a hairline that drops from forehead to nape."""
    def line(p):
        y=p[:,1]; a=np.clip((y+.09)/.075,0,1); b=np.clip((y-.0)/.05,0,1)
        z=front+(side-front)*a**1.5+(back-side)*b
        return z+H[2]-p[:,2]
    return both(grow(skull,t),lambda p:line(p)*.7,k=k)
def tufts(rows,t0,k=.006):
    """Overlapping locks. rows: (elevation, azimuths from the face, sweep vector, length, radius)."""
    o=[]
    for e,az,sw,ln,r in rows:
        for q,a in enumerate(az):
            n=V(np.sin(a)*np.cos(e),-np.cos(a)*np.cos(e),np.sin(e)); b=V(*h(0,.012,.032))+n*V(.104,.122,.122)*t0
            w=V(sw[0]+np.sign(np.sin(a)+1e-9)*sw[3],sw[1],sw[2]); w=w-(w@n)*n*.75; w=w/np.linalg.norm(w); l=ln*(1+.16*np.sin(5*a+9*e+q))
            o.append(tube([b-w*l*.25,b+n*r*.55+w*l*.35,b+n*r*.55+w*l*.78,b+n*r*.15+w*l*1.12],[r*.75,r,r*.72,r*.16]))
    return un(*o,k=k)
L=lambda a,b,n:np.linspace(a,b,n)
hero=un(cap(.010,.076,.022,-.075),
    tufts([(.60,L(-1.0,1.0,5),(.75,.30,1.0,0),.082,.0255),(.95,L(-1.4,1.4,6),(.70,.9,.5,0),.088,.025),(1.35,L(-2.6,2.6,5),(.3,1,.1,0),.082,.024),
           (.80,L(1.9,4.38,6),(.1,.7,-.7,.1),.082,.022),(.42,L(1.55,4.73,8),(0,.5,-1,0),.080,.020),(.05,L(1.95,4.33,7),(0,.3,-1,0),.076,.018),(-.32,L(2.25,4.03,5),(0,.0,-1,0),.058,.015),
           (.40,[1.22,-1.22],(0,.7,-.5,0),.062,.017)],.98),k=.010)
hero=un(hero,mir(tube([h(.103,-.036,.056),h(.107,-.030,.016),h(.105,-.026,-.024)],[.011,.010,.004])),k=.010)
part('Hair_Swept',['Head'],(hero,'Hair',(-.17,-.17,1.52),(.17,.20,1.88),.0048,2600,None,None),slot='Hair')
bowl=un(cap(.018,.058,-.004,-.060),tufts([(.98,L(-1.2,1.2,6),(.2,-1,-.4,.1),.078,.023),(.95,L(1.6,4.68,6),(0,.5,-1,.5),.085,.027),(1.45,L(-2.4,2.4,4),(0,-.3,-.2,1),.09,.028),
    (.52,L(-1.05,1.05,8),(0,-.5,-1,.1),.056,.0185),(.40,L(1.35,4.93,11),(0,0,-1,.15),.078,.020),(.02,L(1.75,4.53,9),(0,0,-1,.0),.070,.018)],1.0),k=.015)
part('Hair_Bowl',['Head'],(bowl,'Hair',(-.17,-.17,1.52),(.17,.17,1.84),.0050,2400,None,None),slot='Hair')
low=bump(cap(.010,.070,-.012,-.082),grooves(26,.003))
part('Hair_Short',['Head'],(low,'Hair',(-.16,-.16,1.50),(.16,.17,1.80),.0055,1300,None,None),slot='Hair')
# centre parting, soft waves by the cheeks, a plait laid over the left shoulder
wave=lambda p:.0042*np.abs(np.sin((np.abs(p[:,0])*64+p[:,1]*30+p[:,2]*12)))-.009*np.exp(-(p[:,0]/.006)**2)*(p[:,1]<.03)
girl=bump(cap(.017,.076,.006,-.098,k=.016),wave)
girl=un(girl,mir(un(tube([h(.006,-.104,.098),h(.040,-.112,.080),h(.078,-.090,.050),h(.103,-.046,.014),h(.107,.010,-.020),h(.078,.080,-.055),h(.020,.112,-.080)],[.012,.017,.0195,.021,.021,.021,.020]),
    tube([h(.010,-.100,.112),h(.052,-.094,.100),h(.092,-.054,.066),h(.112,.004,.020)],[.012,.018,.020,.016]),k=.008)),k=.012)
girl=un(girl,mir(tube([h(.094,-.066,.036),h(.104,-.066,-.004),h(.099,-.070,-.040),h(.088,-.072,-.070),h(.091,-.068,-.094)],[.0095,.0088,.0075,.0058,.002])),k=.008)
girl=un(girl,tube([h(.072,-.092,.050),h(.088,-.080,.012),h(.086,-.082,-.020)],[.0065,.0055,.0015]),k=.006)
pp=[np.array(h(*q)) for q in((.015,.108,-.095),(.062,.088,-.128),(.092,.040,-.160),(.100,-.024,-.190),(.094,-.078,-.232),(.086,-.112,-.285),(.082,-.132,-.340),(.080,-.138,-.395),(.079,-.134,-.450),(.080,-.130,-.475))]
def along(t):
    i=min(int(t*(len(pp)-1)),len(pp)-2); u=t*(len(pp)-1)-i; return pp[i]*(1-u)+pp[i+1]*u
pl=[]
for i in range(23):
    t=i/22; c=along(t); tn=along(min(1,t+.05))-along(max(0,t-.05)); sd=np.cross(tn/np.linalg.norm(tn),V(-.5,-1,0)); sd=sd/np.linalg.norm(sd); k=1-.36*t
    tn=tn/np.linalg.norm(tn); o=(-1)**i*sd; pl.append(cone(tuple(c+o*.0120*k+tn*-.010),tuple(c-o*.007*k+tn*.013),.0205*k,.0135*k))
tail=along(1.)
part('Hair_Plait',['Head','Neck','Chest'],(un(un(girl,pl[0],k=.02),*pl[1:],k=.0045),'Hair',(-.17,-.20,1.07),(.17,.19,1.84),.0050,4300,None,None),
    (un(ell(tuple(tail+V(0,0,-.012)),(.019,.019,.011)),*[tube([tuple(tail+V(0,-.004,-.012)),tuple(tail+V(a,-.010,-.050)),tuple(tail+V(b,-.006,-.095))],[.006,.0115,.008]) for a,b in((.014,.020),(-.012,-.020))],*[ell(tuple(tail+V(d,-.016,-.006)),(.017,.009,.012)) for d in(-.018,.018)],k=.005),'Accent',(.02,-.19,1.00),(.14,-.06,1.16),.0042,620,None,None),slot='Hair')

# ---------------------------------------------------------------- facial hair
mst=mir(un(tube([h(.003,-.128,-.047),h(.022,-.127,-.053),h(.044,-.106,-.066),h(.060,-.086,-.088)],[.0095,.0118,.0090,.0035]),tube([h(.004,-.131,-.045),h(.024,-.122,-.046),h(.046,-.106,-.056)],[.006,.0075,.003]),k=.007))
part('Moustache',['Head'],(mst,'Hair',h(-.09,-.17,-.12),h(.09,-.05,-.02),.0028,900,None,None),slot='Beard')
cossack=mir(tube([h(.003,-.128,-.047),h(.026,-.126,-.056),h(.047,-.106,-.078),h(.055,-.092,-.112),h(.052,-.088,-.142)],[.0095,.0120,.0100,.0075,.003]))
part('Moustache_Long',['Head'],(cossack,'Hair',h(-.09,-.17,-.17),h(.09,-.05,-.02),.0028,900,None,None),slot='Beard')
bd=both(grow(HM,.013),lambda p:np.maximum(p[:,2]-(H[2]-.052+np.clip((p[:,1]+.075)*.75,-.004,.075)),p[:,1]-.004),k=.012)
bd=cut(bd,ell(h(0,-.128,-.0665),(.030,.03,.0125)),k=.008)
bd=un(bd,*[tube([h(x*.8,-.098+abs(x)*.5,-.102),h(x*.9,-.104+abs(x)*.5,-.140),h(x*.45,-.090+abs(x)*.3,-.182+abs(x)*.5)],[.021,.021,.007]) for x in(-.048,-.024,0,.024,.048)],k=.012)
bd=un(bd,mst,k=.006)
part('Beard_Full',['Head'],(bd,'Hair',h(-.13,-.17,-.21),h(.13,.02,.05),.0050,1300,None,None),slot='Beard')

# ---------------------------------------------------------------- headwear
crown=loft([(H[2]+.060,0,.012,.128,.144),(H[2]+.11,0,.014,.130,.146),(H[2]+.165,0,.022,.112,.124),(H[2]+.200,0,.034,.066,.076),(H[2]+.214,0,.040,.02,.02)])
crown=bump(crown,lambda p:.004*np.sin(np.arctan2(p[:,0],p[:,1])*6))
fur=lambda p:.0045*np.sin(p[:,0]*170+np.sin(p[:,2]*150))*np.sin(p[:,1]*165)*np.sin(p[:,2]*190+1)
rim=bump(loft([(H[2]+.036,0,.010,.132,.150),(H[2]+.060,0,.010,.150,.168),(H[2]+.092,0,.010,.150,.168),(H[2]+.114,0,.012,.132,.148)]),fur)
part('Hat_Fur',['Head'],(crown,'ClothA',(-.19,-.19,1.66),(.19,.21,1.88),.007,900,None,None),(rim,'Fur',(-.19,-.20,1.64),(.19,.22,1.78),.006,1500,None,None),slot='Hat')
band=both(cut(grow(girl,.005),grow(skull,.004)),lambda p:np.abs(p[:,2]-(H[2]+.112+.10*p[:,1]))-.0105,k=.004)
part('Ribbon',['Head'],(band,'Accent',(-.16,-.16,1.66),(.16,.17,1.78),.0055,900,None,None),slot='Hat')

ring=lambda a,r=0:V(*h((.113+r)*np.sin(a),.020-(.128+r)*np.cos(a),.100+.022*np.cos(a)*-1+.012))
leafs=[];petal=[];core=[]
for i in range(30):
    a=2*np.pi*i/30; c=ring(a,.004); d=ring(a+.1)-ring(a); d=d/np.linalg.norm(d); u=V(0,0,1 if i%2 else -.6)
    leafs.append(cone(tuple(c),tuple(c+.026*d+.012*u+.006*V(np.sin(a),-np.cos(a),0)),.0062,.0022))
for i in range(13):
    a=-2.1+4.2*i/12; c=ring(a,.012); o=V(np.sin(a),-np.cos(a),.25); o=o/np.linalg.norm(o); t1=np.cross(o,V(0,0,1)); t1=t1/np.linalg.norm(t1); t2=np.cross(o,t1); R=.0125 if i%2==0 else .0092
    for j in range(5): g=2*np.pi*j/5+i; petal.append((i%2,ell(tuple(c+R*(np.cos(g)*t1+np.sin(g)*t2)),(R*.80,)*3)))
    core.append(ell(tuple(c+o*R*.55),(R*.62,)*3))
near_u=lambda fs,k:un(*fs,k=k)
band=tube([tuple(ring(a)) for a in np.linspace(0,2*np.pi,25)],[.0062]*25)
part('Wreath',['Head'],(un(band,*leafs,k=.003),'Leaf',(-.17,-.17,1.68),(.17,.19,1.81),.0046,1500,None,None),(near_u([f for q,f in petal if q==0],.002),'Accent',(-.17,-.17,1.68),(.17,.19,1.82),.0042,1300,None,None),
    (near_u([f for q,f in petal if q],.002),'Linen',(-.17,-.17,1.68),(.17,.19,1.82),.0040,900,None,None),(near_u(core,.0),'Trim',(-.17,-.18,1.68),(.17,.19,1.82),.0036,420,None,None),slot='Hat')

# ---------------------------------------------------------------- hands
def hand(f):
    k=.94 if f else 1.17; a0=.52
    P=lambda a,w,n:arm(a0+a*k,w*k,n*k)
    palm=un(cone(P(-.02,0,0),P(.03,0,0),.026*k,.028*k),*[tube([P(.03,w*.75,.001),P(.088,w,.001)],[.021*k,.0185*k]) for w in(-.030,-.010,.011,.030)],k=.016*k)
    fs=[tube([P(.088,w,.001),P(.088+l*.45,w*1.06,.009),P(.088+l*.80,w*1.04,.030),P(.088+l*.86,w,.050)],[.0158*k,.0142*k,.0130*k,.0112*k]) for w,l in((-.031,.084),(-.0105,.094),(.0105,.088),(.030,.072))]
    th=tube([P(.018,-.020,.008),P(.048,-.054,.018),P(.080,-.066,.034),P(.100,-.062,.046)],[.021*k,.0175*k,.0152*k,.0120*k])
    d=palm
    for q in fs: d=smin_f(d,q,.007*k)
    d=smin_f(d,th,.016*k)
    return mir(d) if False else d
def smin_f(a,b,k): return lambda p:smin(a(p),b(p),k)
kn=lambda p:.35*np.clip(((p-V(*arm(.52)))@D-.09)/.1,0,1)
for n,f in(('M',0),('F',1)):
    x=hand(f); part('Hands_'+n,['Hand','LowerArm'],(x,'Skin',(.50,-.12,.84),(.80,.09,1.14),.0050,850,None,kn),slot='Hands')   # mirrored by the builder

# ---------------------------------------------------------------- torso
def wrinkle(c,dirn,amp,freq,r):
    dirn=V(*dirn)/np.linalg.norm(dirn); c=V(*c)
    return lambda p:amp*np.sin((p-c)@dirn*freq+3*p[:,1]*8)*np.exp(-(((p-c)**2).sum(1))/r**2)
def torso(f,g=0.,sh=0.):
    rows=[(.93,0,.004,.150,.112),(1.02,0,.002,.140,.104),(1.10,0,0,.146,.108),(1.22,0,-.004,.172,.122),(1.32,0,0,.178,.118),(1.40,0,.008,.140,.092),(1.455,0,.016,.080,.074)] if not f else \
         [(.93,0,.004,.150,.110),(1.02,0,.002,.114,.086),(1.08,0,.002,.106,.080),(1.18,0,0,.126,.090),(1.29,0,.004,.140,.092),(1.385,0,.012,.112,.074),(1.45,0,.018,.058,.056)]
    d=loft([(z,a,b,c+g,e+g) for z,a,b,c,e in rows])
    if f: d=un(d,mir(ell((.056,-.066,1.240),(.058+g,.054+g,.058+g))),k=.062)
    return un(d,mir(cone((.10,.004,1.395),tuple(S-V(.012,0,.006)),.055*(1 if not f else .84)+g+sh,(.064 if not f else .048)+g+sh)),k=.06)
def sleeve(f,g=0.,puff=1.):
    q=.78 if f else 1; puff=puff*(1.55 if f else 1)
    d=tube([arm(-.02),arm(.10),arm(.24),arm(.36),arm(.455),arm(.505)],[(.061*q)+g,(.066*q)+g,(.058+.008*puff)*q+g,(.058+.014*puff)*q+g,(.050+.006*puff)*q+g,.036*q+g])
    d=bump(d,wrinkle(arm(.27),D+V(0,.3,0),.0050,150,.10)); return bump(d,wrinkle(arm(.47),D,.0050,190,.06))
def neckhole(r,y=-.05,z=1.47): return ell((0,y,z),(r,.075,.075))
SK=torso(0),torso(1)
for n,f in(('M',0),('F',1)):
    t=torso(f); t=both(t,lambda p:.995-p[:,2],k=.01) if f else t; t=bump(t,wrinkle((0,-.08,1.04),(.2,0,1),.0045,130,.16)); t=cut(t,neckhole(.034 if not f else .040,-.095,1.445),k=.012)
    t=cut(t,box((0,-.12,1.36),(.0045,.07,.075),.002),k=.008) if not f else t
    col=both(cut(ell((0,.012,1.452),(.082 if not f else .066,.080 if not f else .066,.036)),ell((0,.010,1.475),(.066 if not f else .053,.064 if not f else .053,.075)),k=.006),cut(half((0,0,1),1.49),box((0,-.1,1.47),(.014,.07,.05),.004)),k=.004)
    part('Shirt_'+n,['Spine','Chest','Hips','UpperArm','LowerArm','Shoulder'],(un(t,mir(sleeve(f)),k=.03),'Linen',(-.62,-.21,.90),(.62,.19,1.54),.0085,2700,None,None),
         (col,'Linen',(-.12,-.12,1.41),(.12,.12,1.51),.0050,700,None,None),
         (mir(both(cone(arm(.480),arm(.505),(.0425 if f else .049),(.036 if f else .045)),lambda p:np.abs((p-V(*arm(.4925)))@D)-.0095,k=.003)),'Accent',(-.62,-.08,1.0),(.62,.08,1.18),.0055,600,None,None),slot='Shirt')
def shell(d,t=.012): return lambda p:np.maximum(d(p),-(d(p)+t))
def coat(long=.60,flare=1.,belly=0.):
    g=.016
    up=torso(0,g,.007)
    if belly: up=un(up,ell((0,-.045,1.10),(.150+belly*.3,.118+belly,.15)),k=.06)
    sk=loft([(long,0,.004,.232*flare,.196*flare),(long+.13,0,.004,.212*flare,.176*flare),(.90,0,.004,.188+belly*.5,.146+belly*.8),(1.00,0,.0,.160+belly*.7,.122+belly),(1.05,0,0,.156+belly*.7,.120+belly)])
    fold=lambda p:.010*np.sin(np.arctan2(p[:,0],-p[:,1])*9+.6)*np.clip((.98-p[:,2])/.3,0,1)*(p[:,1]>-.10)
    sk=bump(sk,fold); inner=grow(sk,-.021)
    sk=cut(sk,lambda p:np.maximum(inner(p),p[:,2]-.90),k=.004)
    d=un(up,sk,k=.03)
    def slit(p): return np.maximum(np.abs(p[:,0])-(.004+np.clip(.93-p[:,2],0,1)*.16),p[:,1]+.02)
    d=cut(d,slit,k=.012)
    v=lambda p:np.maximum(np.abs(p[:,0])-(.010+np.clip(p[:,2]-1.17,0,1)*.17),p[:,1]+.01)
    return cut(d,v,k=.012),slit,v
def arm_hole(): return mir(lambda p:np.minimum((p-S)@(V(1,0,-.28)/1.0385)-.012,p[:,2]-1.17))
AH=arm_hole(); c,slit,vee=coat()
body=both(c,arm_hole(),k=.012)
def trimmed(c,slit,vee,extra=None):
    e=lambda p:np.minimum(np.maximum(slit(p)-.017,p[:,2]-.97),np.maximum(vee(p)-.017,1.18-p[:,2]))
    hem=lambda p:p[:,2]-.627
    r=lambda p:np.maximum(grow(c,.0065)(p),np.maximum(-c(p)-.010,np.minimum(e(p),hem(p)) if extra is None else np.minimum(np.minimum(e(p),hem(p)),extra(p))))
    return r
lo,hi=(-.30,-.27,.57),(.30,.27,1.55)
legs=['Hips','Spine','Chest','Shoulder','UpperArm','UpperLeg','Skirt']
part('Coat_Sleeveless',legs,(body,'ClothA',lo,hi,.0090,3000,None,None),(trimmed(body,slit,vee,lambda p:np.maximum(-.015-AH(p),1.150-p[:,2])),'Trim',lo,hi,.0062,1900,None,None),slot='Coat')
cb,sb,vb=coat(.50,1.06,.045)
sl=mir(sleeve(0,.014,.25)); zup=un(cb,sl,k=.03)
cuff=lambda p:np.abs((np.column_stack([np.abs(p[:,0]),p[:,1:]])-V(*arm(.478)))@D)-.022
def trim_z(p):
    e=np.minimum(np.maximum(sb(p)-.017,p[:,2]-.97),np.maximum(vb(p)-.017,1.18-p[:,2])); k=np.minimum(np.minimum(e,p[:,2]-.53),np.maximum(cuff(p),.40-np.abs(p[:,0])))
    return np.maximum(np.maximum(grow(zup,.0065)(p),-zup(p)-.010),k)
part('Zhupan',legs+['LowerArm'],(zup,'ClothA',(-.62,-.30,.47),(.62,.29,1.55),.0092,3800,None,None),(trim_z,'Trim',(-.62,-.30,.47),(.62,.29,1.55),.0070,1500,None,None),slot='Coat')

# ---------------------------------------------------------------- fitted bodice, strap, bracers
kt=un(torso(1,.0145,.010),loft([(.905,0,.004,.176,.142),(.95,0,.004,.156,.120),(1.02,0,.002,.127,.098),(1.05,0,.002,.121,.093)]),k=.02)
kh=mir(lambda p:np.minimum((p-S)@(V(1,0,-.28)/1.0385)+.012,p[:,2]-1.20))
kv=lambda p:np.maximum(np.abs(p[:,0])-(.012+np.clip(p[:,2]-1.19,0,1)*.44),p[:,1]+.01)
kb=both(cut(cut(kt,kv,k=.012),lambda p:np.maximum(np.maximum(np.abs(p[:,0])-(.004+np.clip(1.0-p[:,2],0,1)*.30),p[:,1]+.02),p[:,2]-1.0),k=.010),kh,k=.012); kb=both(cut(kb,lambda p:np.maximum(grow(kt,-.024)(p),p[:,2]-.985),k=.004),lambda p:.908-p[:,2],k=.004)
def ktrim(p):
    e=np.minimum(np.minimum(np.maximum(kv(p)-.013,1.16-p[:,2]),np.maximum(kh(p)*-1-.0,1.19-p[:,2])+0*p[:,0]+.0),p[:,2]-.926); e=np.minimum(np.minimum(np.maximum(kv(p)-.013,1.16-p[:,2]),np.maximum(-.013-kh(p),1.19-p[:,2])),p[:,2]-.926)
    return np.maximum(np.maximum(grow(kb,.0055)(p),-kb(p)-.009),e)
ky=lambda z:-1*np.interp(z,[1.06,1.12,1.18],[.100,.104,.116])
lace=un(*[tube([(-.017,ky(z)-.002,z),(0,ky(z)-.006,z+.009*q),(.017,ky(z)-.002,z+.018*q)],[.0030]*3) for z in(1.10,1.125,1.150,1.175) for q in(1,-1)],k=.001)
part('Kersetka',['Spine','Chest','Hips','Shoulder','UpperArm'],(kb,'ClothC',(-.24,-.20,.88),(.24,.18,1.50),.0074,2700,None,None),(ktrim,'Trim',(-.24,-.20,.88),(.24,.18,1.50),.0056,1500,None,None),slot='Coat')
def strap(base,w,n,c,z0,z1):
    n=V(*n)/np.linalg.norm(n); c=V(*c); f=lambda p:np.maximum(np.maximum(grow(base,.0125)(p),-base(p)-.002),np.maximum(np.abs((p-c)@n)-w,np.maximum(z0-p[:,2],p[:,2]-z1))); return f
solid=un(torso(0,.016,.007),loft([(.97,0,.0,.166,.126),(1.05,0,0,.158,.122),(1.10,0,0,.162,.124)]),k=.02)
bn=V(.80,0,.60); bc=V(.0,0,1.235); bs=strap(solid,.0185,bn,bc,1.03,1.50)
by=-.150; rg=lambda c,R,t:(lambda p:np.hypot(np.hypot(p[:,0]-c[0],p[:,2]-c[2])-R,p[:,1]-c[1])-t)
bk=V(-.045,-.1465,1.295)
part('Strap',['Spine','Chest','Shoulder'],(bs,'Leather',(-.24,-.20,1.0),(.24,.18,1.52),.0058,1500,None,None),(rg(bk,.0215,.0052),'Brass',(-.09,-.18,1.25),(.0,-.11,1.34),.0034,420,None,None),slot='Strap')
br=both(cone(arm(.33),arm(.500),.0835,.0600),lambda p:np.abs((p-V(*arm(.418)))@D)-.066,k=.008)
bt1=[both(cone(arm(.33),arm(.500),.0872,.0637),lambda p,a=a,w=w:np.abs((p-V(*arm(a)))@D)-w,k=.004) for a,w in((.358,.0085),(.478,.0085))]
bt2=both(cone(arm(.33),arm(.500),.0875,.0640),lambda p:np.abs((p-V(*arm(.418)))@D)-.0095,k=.004)
part('Bracers',['LowerArm'],(mir(br),'Leather',(-.62,-.10,.98),(.62,.10,1.24),.0068,1100,None,None),(mir(un(*bt1,k=0)),'Trim',(-.62,-.10,.98),(.62,.10,1.24),.0058,900,None,None),(mir(bt2),'Sole',(-.62,-.10,.98),(.62,.10,1.24),.0058,450,None,None),
     (mir(ell(arm(.418,-.078,.0),(.012,.006,.012))),'Brass',(-.55,-.10,1.05),(.55,-.04,1.20),.0038,160,None,None),slot='Wrists')

# ---------------------------------------------------------------- waist
def sash(r,ry,z=1.035,tail=1,oy=0):
    w=bump(loft([(z-.050,0,oy,r+.004,ry+.004),(z-.02,0,oy,r+.010,ry+.010),(z+.02,0,oy,r+.010,ry+.010),(z+.050,0,oy,r+.002,ry+.002)]),lambda p:.0045*np.sin((p[:,2]+p[:,0]*.16)*260))
    if tail:
        x=.062; y=-(ry+.010)+oy
        w=un(w,ell((x,y-.006,z),(.030,.022,.030)),k=.010)
        for a,b in((-.002,.028),(.030,.060)): w=un(w,bump(box((x+(a+b)/2-.010,y-.020,z-.135),(.0165,.0085,.115),.006),lambda p:.002*np.sin(p[:,0]*420)),k=.010)
    return w
part('Sash_M',['Spine','Hips'],(sash(.158,.122),'Accent',(-.25,-.24,.76),(.25,.20,1.11),.0060,1500,None,None),slot='Belt')
part('Sash_Wide',['Spine','Hips'],(sash(.196,.176,1.03),'Accent',(-.27,-.28,.76),(.27,.22,1.11),.0066,1500,None,None),slot='Belt')
part('Sash_F',['Spine','Hips'],(sash(.123,.095,1.035,1),'Accent',(-.21,-.20,.77),(.21,.16,1.12),.0058,1400,None,None),slot='Belt')
lb=bump(loft([(1.005,0,0,.170,.132),(1.02,0,0,.172,.134),(1.05,0,0,.172,.134),(1.065,0,0,.169,.131)]),lambda p:0*p[:,0])
bkl=un(lambda p:np.maximum(np.hypot(p[:,0],p[:,2]-1.035)-.036,np.abs(p[:,1]+.139)-.008),rg(V(0,-.147,1.035),.031,.0055),ell((0,-.147,1.035),(.013,.007,.013)),k=.004)
part('Belt_Leather',['Spine','Hips'],(lb,'Leather',(-.22,-.18,.98),(.22,.18,1.09),.0062,900,None,None),(bkl,'Brass',(-.06,-.18,.98),(.06,-.11,1.09),.0040,700,None,None),slot='Belt')
pouch=un(box((-.158,-.052,.955),(.030,.046,.050),.018),box((-.166,-.054,.975),(.028,.050,.030),.014),k=.004)
part('Pouch',['Hips'],(pouch,'Leather',(-.24,-.14,.88),(-.09,.03,1.03),.006,420,None,None),slot='Bag')

# ---------------------------------------------------------------- legs and feet
KN=(.108,.0,.50)
def trousers(w):
    d=un(loft([(.84,0,.006,.165,.125),(.92,0,.004,.162,.122),(1.03,0,.002,.146,.110)]),mir(tube([(.090,.004,.90),(.110,.0,.68),(.114,.002,.50),(.112,.004,.42),(.108,.006,.345)],[.092,.090*w,.092*w,.088*w,.058])),k=.035)
    d=cut(d,cone((0,.0,.30),(0,.0,.78),.010,.004),k=.03)
    return bump(bump(d,mir(wrinkle((.11,-.03,.42),(.25,.5,1),.0042,92,.10))),mir(wrinkle((.06,-.05,.86),(1,0,.6),.0045,120,.10)))
part('Sharovary',['Hips','UpperLeg','LowerLeg'],(trousers(1.0),'ClothB',(-.25,-.18,.27),(.25,.18,1.05),.0085,1900,None,None),slot='Legs')
def boot(hh=.405,w=1.):
    d=tube([(.108,.010,hh),(.106,.010,.25),(.106,.020,.135)],[.071*w,.064*w,.054*w])
    d=un(d,tube([(.106,.034,.060),(.110,-.050,.056),(.116,-.128,.046)],[.053*w,.052*w,.051*w]),k=.05)
    d=bump(d,wrinkle((.106,-.02,.17),(0,.6,1),.0036,120,.06))
    d=both(d,lambda p:.020-p[:,2],k=.012); return both(d,lambda p:p[:,2]-hh-.004,k=.010)
bt=mir(boot()); sole=mir(both(both(grow(boot(),.007),lambda p:p[:,2]-.026,k=.004),lambda p:.002-p[:,2],k=.004))
top=mir(both(cone((.108,.010,.33),(.108,.010,.42),.079,.088),lambda p:np.abs(p[:,2]-.376)-(.034+.010*np.sin(np.arctan2(p[:,0]-.108,p[:,1]-.01)*2)),k=.010))
bst=mir(un(both(grow(boot(),.0065),lambda p:np.abs(p[:,2]-.128-.22*(p[:,1]-.02))-.011,k=.003),both(grow(boot(),.0065),lambda p:np.abs(p[:,2]-.300)-.0095,k=.003),k=0))
bbk=mir(un(box((.170,.012,.126),(.006,.013,.014),.003),box((.112,-.0575,.300),(.013,.006,.013),.003),k=0))
part('Boots',['LowerLeg','Foot','Toes'],(un(bt,top,k=.006),'Leather',(-.22,-.21,.01),(.22,.13,.44),.0075,1700,None,None),(un(sole,cut(bst,boot(),k=0) if False else bst,k=0),'Sole',(-.22,-.22,-.01),(.22,.13,.33),.0060,1500,None,None),(bbk,'Brass',(-.20,-.09,.09),(.20,.05,.33),.0042,240,None,None),slot='Feet')
bf=mir(boot(.30,.88)); part('Boots_F',['LowerLeg','Foot','Toes'],(bf,'Leather',(-.20,-.20,.01),(.20,.12,.34),.0078,1300,None,None),slot='Feet')

# ---------------------------------------------------------------- skirt, wrap, beads
sr=[(.19,0,.006,.292,.278),(.38,0,.006,.256,.238),(.62,0,.006,.216,.192),(.84,0,.006,.174,.142),(.97,0,.003,.132,.100),(1.045,0,.002,.113,.086)]
sf=lambda p:.011*np.sin(np.arctan2(p[:,0],p[:,1])*13)*np.clip((.95-p[:,2])/.5,0,1)
sk=bump(loft(sr),sf); sk=cut(sk,lambda p:np.maximum(grow(sk0,-.013)(p),p[:,2]-.80),k=.004) if False else sk
s0=sk; sk=cut(s0,lambda p:np.maximum(s0(p)+.021,p[:,2]-.80),k=.004)
hemF=lambda p:np.maximum(np.maximum(s0(p)-.006,-s0(p)-.012),np.abs(p[:,2]-.262)-.017)
wrap=lambda p:np.maximum(np.maximum(s0(p)-.013,-s0(p)-.008),np.maximum(np.maximum(.335-p[:,2],p[:,2]-1.035),np.abs(p[:,0])-(.105+.10*(1.03-p[:,2])) + 9*(p[:,1]>0)))
wrapT=lambda p:np.maximum(np.maximum(s0(p)-.0175,-s0(p)-.003),np.maximum(np.abs(p[:,2]-.372)-.020,np.abs(p[:,0])-(.101+.10*(1.03-p[:,2])) + 9*(p[:,1]>0)))
K=['Hips','Spine','UpperLeg','Skirt']
part('Skirt',K,(sk,'ClothA',(-.33,-.32,.16),(.33,.32,1.07),.0095,3000,None,None),(hemF,'Trim',(-.33,-.32,.23),(.33,.32,.30),.0078,900,None,None),
     (wrap,'ClothB',(-.30,-.30,.30),(.30,.02,1.06),.0080,1100,None,None),(wrapT,'Trim',(-.30,-.30,.33),(.30,.02,.41),.0070,300,None,None),slot='Legs')
beads=[]
for r,z,n in((.060,1.418,23),(.074,1.392,27)):
    for i in range(n):
        a=np.pi*(i/(n-1)); x=-r*np.cos(a); s=np.sin(a); beads.append(((x,-.052-.050*s,z+.030-.038*s),.0072))
Tf=torso(1)
def bead(p): 
    d=np.full(len(p),9.)
    for q,r in B2: d=np.minimum(d,np.linalg.norm(p-q,axis=1)-r)
    return d
B2=[]
for q,r in beads:
    q=V(*q)
    for _ in range(12): 
        g=np.minimum(Tf(q[None]),HF(q[None]))[0]; q[1]-=np.clip(g*-1+.004,-.02,.02)
    B2.append((q,r))
part('Beads',['Chest','Neck'],(bead,'Bead',(-.12,-.20,1.32),(.12,.02,1.49),.0036,1100,None,None),slot='Neck')

# ---------------------------------------------------------------- tools, modelled in the closed right hand
g0=V(*arm(.63,0,.026)); T=lambda y,d,n=0:tuple((g0+V(0,y,0)+d*D+n*Nm)*V(-1,1,1))
def lens(c,r1,r2,th):
    return lambda p:0
def blade(pts,w,t):
    pts=[np.array(q) for q in pts]
    nn=Nm*V(-1,1,1)
    def f(p):
        k=p-pts[0]; q=p-(k@nn)[:,None]*nn; return np.maximum(tube([tuple(a) for a in pts],w)(q),np.abs(k@nn)-t)
    return f
haft=lambda a,b,r=.0135:tube([T(a,0),T((a+b)/2,.006),T(b,0)],[r*1.15,r*.92,r*1.05])
part('Tool_Axe',['RightHand'],(haft(.20,-.50),'Wood',(-.95,-.60,.80),(-.55,.30,1.10),.0055,260,None,None),
     (un(blade([T(-.455,-.030),T(-.455,.050)],[.026,.024],.016),blade([T(-.455,.045),T(-.455,.105),T(-.455,.125)],[.022,.050,.056],.0075),k=.012),'Metal',(-1.0,-.60,.74),(-.55,-.35,1.12),.0050,420,None,None),slot='Tool')
part('Tool_Pick',['RightHand'],(haft(.20,-.54),'Wood',(-.95,-.66,.80),(-.55,.30,1.10),.0055,260,None,None),
     (tube([T(-.47,-.20),T(-.515,-.10),T(-.525,0),T(-.515,.10),T(-.47,.21)],[.004,.014,.020,.014,.004]),'Metal',(-1.1,-.66,.66),(-.45,-.40,1.22),.0055,360,None,None),slot='Tool')
sk_=[T(-.085-.17*np.sin(a),.115-.125*np.cos(a)) for a in np.linspace(0,3.9,9)]
part('Tool_Sickle',['RightHand'],(haft(.055,-.080,.015),'Wood',(-.80,-.14,.80),(-.55,.12,1.05),.0055,160,None,None),
     (blade(sk_,[.010,.013,.014,.014,.0135,.012,.010,.007,.003],.0045),'Metal',(-1.05,-.34,.66),(-.5,.02,1.12),.0042,420,None,None),slot='Tool')

OUTFITS={
 'Hero':dict(parts='Head_M Hair_Swept Moustache Hands_M Shirt_M Coat_Sleeveless Strap Bracers Sash_M Pouch Sharovary Boots',colors=dict(Skin='E3A57C',Hair='7A4526',Linen='EDE3CB',ClothA='2F6470',ClothB='4B3A34',Trim='8E5A34',Accent='A8392C',Leather='5C3A25',Sole='2E211B',Brass='D0A047',Leaf='5F8440',ClothC='2F5D50',Fur='4A3528',Bead='A8392C',Lips='B9705A'),scale=1.0),
 'Ostap':dict(parts='Head_M Hair_Bowl Moustache_Long Hands_M Shirt_M Belt_Leather Pouch Bracers Sharovary Boots',colors=dict(Skin='DB9A70',Hair='B98448',Linen='E6DCC2',ClothA='5E6B3C',ClothB='5A6A45',Trim='C49A55',Accent='4C7A4A',Leather='6B4630',Sole='2E211B',Brass='D0A047',Leaf='5F8440',ClothC='2F5D50',Fur='4A3528',Bead='A8392C',Lips='B9705A'),scale=.98),
 'Oksana':dict(parts='Head_F Hair_Plait Wreath Hands_F Shirt_F Kersetka Skirt Sash_F Beads Boots_F',colors=dict(Skin='F3BE9A',Hair='6A3B22',Linen='F2EAD6',ClothA='7E3340',ClothB='35505E',Trim='D2A24E',Accent='B23A34',Leather='7A3B2A',Sole='2E211B',Brass='D0A047',Leaf='5F8440',ClothC='2F5D50',Fur='4A3528',Bead='C2402F',Lips='D0685F'),scale=.93),
 'Luka':dict(parts='Head_M Hair_Bowl Beard_Full Hands_M Shirt_M Zhupan Sash_M Pouch Sharovary Boots',colors=dict(Skin='E0A783',Hair='A9A39A',Linen='EDE3CB',ClothA='34495A',ClothB='3C3A44',Trim='B9A06A',Accent='6A4A36',Leather='4A3024',Sole='2E211B',Brass='D0A047',Leaf='5F8440',ClothC='2F5D50',Fur='4B382B',Bead='A8392C',Lips='B06A56'),scale=.97),
 'Mykyta':dict(parts='Head_M Hair_Short Beard_Full Hat_Fur Hands_M Shirt_M Zhupan Sash_Wide Pouch Sharovary Boots',colors=dict(Skin='DDA07A',Hair='6E5F55',Linen='EDE3CB',ClothA='7C3B2B',ClothB='3C3A44',Trim='CFA04A',Accent='3F6B5C',Leather='4A3024',Sole='2E211B',Brass='D0A047',Leaf='5F8440',ClothC='2F5D50',Fur='4B382B',Bead='A8392C',Lips='B06A56'),scale=1.02)}
