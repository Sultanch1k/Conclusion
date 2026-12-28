"""Grown women of the settlement: a softer face, finer hair and an embroidered shirt (after block 35).
Loaded by villager.py after parts.py. The older Head_F and Hair_Plait stay as they are for girls and pupils."""
import numpy as np
from sdf import *
import parts as P
from parts import part,h,arm,H,D,S,E,W,G,cap,mir,torso,sleeve,neckhole,wrinkle,PARTS

# ---------------------------------------------------------------- the face
EYE_W=(.0400,-.0765,.0045); RW=.0295; TILT=np.radians(7); AP=(.0422,.0030,.0268,.0163)   # opening: centre x, z, half width, half height
def _open(ax,az,dz=0.):
    c,s=np.cos(TILT),np.sin(TILT)
    def f(p):
        q=p-V(*h(AP[0],-.114,AP[1]+dz)); x=q[:,0]*c+q[:,2]*s; z=-q[:,0]*s+q[:,2]*c
        k=np.sqrt((x/ax)**2+(z/az)**2+(q[:,1]/.040)**2); return (k-1)*az*.8
    return f
def lid(t,out=.0042,wide=1.):
    """A point on the edge of the opening, t in radians: pi is the inner corner, 0 the outer one, half pi the top."""
    c,s=np.cos(TILT),np.sin(TILT); a,b=AP[2]*np.cos(t)*wide,AP[3]*np.sin(t)*wide; x=AP[0]+a*c-b*s; z=AP[1]+a*s+b*c
    r=RW+out; dx,dz=x-EYE_W[0],z-EYE_W[2]; return V(x,EYE_W[1]-np.sqrt(max(r*r-dx*dx-dz*dz,1e-6)),z)
def head_w():
    b=un(ell(h(0,.012,.036),(.100,.118,.119)),ell(h(0,-.024,-.048),(.0655,.078,.067)),k=.058)
    b=un(b,mir(ell(h(.0445,-.064,-.022),(.0325,.031,.030))),k=.046); b=un(b,ell(h(0,-.0775,-.0965),(.0205,.0205,.0185)),k=.048)
    b=un(b,mir(tube([h(.018,-.095,.050),h(.046,-.092,.054),h(.074,-.070,.043)],[.006,.0070,.006])),k=.036)
    b=cut(b,mir(ell(h(.0425,-.116,.005),(.027,.018,.0185))),k=.028)
    n=un(cone(h(0,-.099,.012),h(0,-.1168,-.0165),.0026,.0052),mir(ell(h(.0050,-.1085,-.0204),(.0038,.0060,.0036))),k=.011); b=un(b,n,k=.020)
    c=h(*EYE_W); b=un(b,mir(cone(c,c,RW+.0034)),k=.013); b=cut(b,mir(_open(AP[2],AP[3])),k=.003)
    b=un(b,mir(cut(ell(h(.1015,.018,-.004),(.0100,.019,.027)),ell(h(.113,.012,-.002),(.009,.011,.017)),k=.008)),k=.012)
    b=un(b,cone(h(0,.020,-.09),h(0,.022,-.215),.0375,.0425),k=.036); b=un(b,mir(cone(h(.015,.02,-.215),(.066,.014,1.408),.036,.030)),k=.04)
    def blush(p):
        q=np.column_stack([np.abs(p[:,0]),p[:,1:]])
        return np.clip(.40*G(q,h(.060,-.086,-.026),.028)+.12*G(q,h(0,-.13,-.022),.014)+.30*G(q,h(.106,.01,0),.03)+.16*G(q,h(0,-.10,-.092),.02)+.20*G(q,h(.058,-.095,.026),.018),0,1)
    return b,blush
hW,bW=head_w(); HW=hW
def on(x,z,d=0.):
    return h(x,P.face_y(HW,abs(x),z)+d,z)
def lips_w():
    X=np.linspace(-1,1,17); w=.0256
    seam=lambda t:-.0650+.0058*t*t
    ru=lambda t:.0010+.0036*(1-abs(t))**.62*(1-.22*np.exp(-(t/.13)**2)); rl=lambda t:.0010+.0050*(1-t*t)**.9
    u=tube([on(x*w,seam(x)+ru(x)*.80,.0012) for x in X],[ru(x) for x in X]); l=tube([on(x*w*.94,seam(x)-rl(x)*.80,.0012) for x in X],[rl(x) for x in X])
    return un(u,l,k=.0008)
def lashes_w():
    T=np.linspace(np.pi*1.02,-.10,18); liner=tube([h(*lid(t)) for t in T],[.0011+.0017*(i/17)**.8 for i in range(18)])
    o=lid(-.10); wing=tube([h(*o),h(*(o+V(.0050,.0030,.0030))),h(*(o+V(.0095,.0072,.0070)))],[.0027,.0019,.0006]); hair=[]
    for t,l in((.95,.0058),(.68,.0074),(.42,.0088),(.17,.0096)):
        a=lid(t); v=V(np.cos(t)*.75+.25,-.62,np.sin(t)*.55+.62); v=v/np.linalg.norm(v); m=a+v*l*.55+V(0,0,-.0004)
        hair.append(tube([h(*a),h(*m),h(*(a+v*l+V(0,0,.0022)))],[.0019,.0013,.0004]))
    return mir(un(liner,wing,*hair,k=.0008))
def brow_w():
    z=[.0535,.0560,.0582,.0592,.0580,.0545,.0485]; x=np.linspace(.0175,.0765,7)
    return mir(tube([on(a,b,-.0002) for a,b in zip(x,z)],[.0026,.0037,.0040,.0037,.0030,.0020,.0008]))
part('Head_W',['Neck','Head','Chest'],(hW,'Skin',(-.24,-.18,1.33),(.24,.16,1.80),.0042,6200,None,bW),
     (un(lashes_w(),brow_w(),k=0),'Hair',h(-.10,-.16,-.03),h(.10,-.05,.08),.0014,3200,None,None),(lips_w(),'Lips',h(-.04,-.14,-.09),h(.04,-.08,-.045),.0012,1100,None,None),slot='Head')
PARTS['Head_W']['eye']=(EYE_W,RW,1.10)

# ---------------------------------------------------------------- hair: strands leave the parting, run down and back
def comb(a=.0024,f=250,c=.55):
    def g(p):
        x,y,z=np.abs(p[:,0]),p[:,1],p[:,2]-H[2]; u=y-c*(.155-z)
        return a*(np.abs(np.sin(u*f*.5))-.5)+a*.6*(np.abs(np.sin(u*f*.23+1.3))-.5)-.0085*np.exp(-(p[:,0]/.0042)**2)*(y<.035)*(z>.06)
    return g
def base(back=-.094):
    b=un(cap(.0145,.080,.008,back,k=.016),
         mir(un(tube([h(.005,-.100,.104),h(.036,-.109,.088),h(.072,-.091,.058),h(.0985,-.048,.020),h(.103,.006,-.014),h(.078,.074,-.050),h(.020,.106,-.074)],[.010,.0155,.0180,.0185,.0190,.0190,.018]),
                tube([h(.008,-.092,.122),h(.050,-.088,.108),h(.090,-.050,.072),h(.108,.006,.024)],[.012,.017,.019,.015]),k=.012)),k=.014)
    return bump(b,comb())
def lock(*pts,r): return mir(tube([h(*q) for q in pts],r))
# two fine locks that escape by the temple
wisps=un(lock((.086,-.074,.044),(.098,-.069,.012),(.0965,-.070,-.018),(.089,-.074,-.046),(.090,-.071,-.070),(.096,-.066,-.088),r=[.0062,.0060,.0052,.0042,.0030,.0008]),
         lock((.092,-.064,.040),(.103,-.056,.004),(.103,-.054,-.026),(.098,-.056,-.050),r=[.0055,.0050,.0036,.0008]),k=.004)
def braid(pts,n,r0,r1,side=(-.5,-1,0),k=.0040):
    """Three strands that cross. pts: the line of the braid."""
    pp=[V(*q) for q in pts]; L_=np.concatenate([[0],np.cumsum([np.linalg.norm(b-a) for a,b in zip(pp,pp[1:])])]); L_/=L_[-1]
    at=lambda t:V(*[np.interp(t,L_,[q[i] for q in pp]) for i in range(3)]); o=[]
    for i in range(n):
        t=i/(n-1); c=at(t); tn=at(min(1,t+.04))-at(max(0,t-.04)); tn=tn/np.linalg.norm(tn); sd=np.cross(tn,V(*(side(t) if callable(side) else side))); sd=sd/np.linalg.norm(sd); r=r0+(r1-r0)*t; s=(-1)**i
        o.append(cone(tuple(c+s*sd*r*.72-tn*r*.70),tuple(c-s*sd*r*.42+tn*r*.92),r*1.02,r*.62))
    return un(*o,k=k)
over=[h(*q) for q in((.010,.108,-.088),(.056,.090,-.120),(.088,.044,-.152),(.098,-.020,-.184),(.094,-.076,-.226),(.087,-.112,-.280),(.083,-.134,-.336),(.081,-.142,-.392),(.080,-.139,-.448),(.081,-.134,-.500))]
def bow(c,s=1.):
    c=V(*c); f=[ell(tuple(c+V(0,0,-.010)),(.017*s,.017*s,.010*s))]
    f+=[ell(tuple(c+V(d*.021*s,-.012,-.004)),(.018*s,.008,.012*s)) for d in(-1,1)]
    f+=[tube([tuple(c+V(0,-.006,-.010)),tuple(c+V(a,-.012,-.060)),tuple(c+V(b,-.008,-.125))],[.0055,.0105,.0085]) for a,b in((.016,.026),(-.013,-.022))]
    return un(*f,k=.004)
tip=over[-1]; tail=lambda c:tube([tuple(V(*c)+V(0,0,.004)),tuple(V(*c)+V(.002,-.004,-.034)),tuple(V(*c)+V(.004,.002,-.070))],[.0135,.0125,.0020])
part('Hair_Maiden',['Head','Neck','Chest'],(un(un(base(),wisps,k=.005),braid(over,30,.0225,.0140),tail(tip),k=.006),'Hair',(-.17,-.20,1.03),(.17,.19,1.84),.0044,7200,None,None),
     (bow(tip),'Accent',(.02,-.20,.97),(.15,-.06,1.18),.0040,800,None,None),slot='Hair')
# a braid laid round the head
ring=[h((.098)*np.sin(a),.026-.106*np.cos(a),.106+.016*np.cos(a)) for a in np.linspace(0,2*np.pi,41)]
part('Hair_Crown',['Head'],(un(un(base(-.086),wisps,k=.005),braid(ring,42,.0200,.0200,side=lambda t:(np.sin(2*np.pi*t)*.8,-np.cos(2*np.pi*t)*.8,.75),k=.0025),k=.001),'Hair',(-.18,-.18,1.50),(.18,.19,1.84),.0044,6800,None,None),slot='Hair')
two=[h(*q) for q in((.074,.066,-.062),(.092,.030,-.112),(.098,-.018,-.166),(.096,-.070,-.222),(.092,-.108,-.280),(.090,-.128,-.340),(.089,-.134,-.400),(.090,-.130,-.450))]
part('Hair_Braids',['Head','Neck','Chest'],(un(un(base(),wisps,k=.005),mir(un(braid(two,25,.0190,.0120),tail(two[-1]),k=.005)),k=.006),'Hair',(-.17,-.20,1.07),(.17,.19,1.84),.0046,8000,None,None),
     (mir(bow(two[-1],.86)),'Accent',(-.15,-.20,1.0),(.15,-.06,1.22),.0042,1100,None,None),slot='Hair')
# loose hair down the back, for a girl of age under her wreath
fall=loft([(1.10,0,.128,.070,.014),(1.16,0,.130,.098,.026),(1.28,0,.120,.116,.034),(1.40,0,.104,.112,.040),(1.50,0,.082,.106,.054),(1.60,0,.056,.104,.070),(1.68,0,.030,.090,.070)])
fall=bump(fall,lambda p:.0046*(np.abs(np.sin(p[:,0]*120+2.2*np.sin(p[:,2]*15)))-.5)+.0070*np.sin(p[:,2]*24+p[:,0]*9)*np.clip((1.52-p[:,2])/.2,0,1))
part('Hair_Loose',['Head','Neck','Chest'],(un(un(base(),wisps,k=.005),fall,mir(un(tube([h(.092,.026,-.030),h(.108,.018,-.085),h(.112,.004,-.140),h(.118,-.022,-.190),h(.110,-.058,-.235),h(.116,-.082,-.285),h(.106,-.098,-.335)],[.020,.022,.022,.020,.017,.012,.002]),tube([h(.096,.040,-.060),h(.120,.036,-.130),h(.126,.020,-.190),h(.140,.004,-.240)],[.020,.022,.018,.003]),k=.012)),k=.022),'Hair',(-.17,-.17,1.07),(.17,.21,1.84),.0050,6400,None,None),slot='Hair')

# under a veil only the hair by the forehead and the temples shows
part('Hair_Veiled',['Head'],(both(grow(un(base(),wisps,k=.005),-.0015),lambda p:np.maximum(p[:,2]-H[2]-.092,p[:,1]-.050),k=.006),'Hair',(-.17,-.17,1.50),(.17,.10,1.76),.0044,2600,None,None),slot='Hair')
# ---------------------------------------------------------------- earrings, the cap and veil of a married woman
er=mir(un(lambda p:np.hypot(np.hypot(p[:,1]-H[1]-.004,p[:,2]-H[2]+.040)-.0068,p[:,0]-.1035)-.0014,ell(h(.1035,.004,-.0530),(.0052,.0052,.0066)),k=.001))
part('Earrings',['Head'],(er,'Brass',h(-.12,-.02,-.07),h(.12,.03,-.02),.0016,420,None,None),slot='Ears')
capf=un(both(grow(P.skull,.027),lambda p:H[2]+.080-1.0*np.clip(p[:,1]+.055,0,.14)-p[:,2],k=.014),ell(h(0,.045,.105),(.092,.092,.070)),k=.05)
wrapf=bump(un(tube([h(.118*np.sin(a),.014-.130*np.cos(a),.060+.030*np.cos(a)) for a in np.linspace(0,2*np.pi,33)],[.0185]*33),k=0),lambda p:.0030*np.sin(p[:,2]*330+p[:,0]*30))
veil=loft([(1.06,0,.150,.086,.010),(1.16,0,.150,.100,.013),(1.32,0,.136,.108,.016),(1.46,0,.122,.100,.020),(1.60,0,.112,.080,.026),(1.70,0,.090,.060,.030)])
veil=bump(veil,lambda p:.0060*np.sin(p[:,0]*95+.8*np.sin(p[:,2]*7)))
part('Namitka',['Head','Neck','Chest'],(capf,'Accent',(-.17,-.17,1.62),(.17,.20,1.86),.0056,1500,None,None),(un(wrapf,veil,k=.014),'Linen',(-.18,-.18,1.04),(.18,.20,1.80),.0056,3600,None,None),
     (lambda p:np.maximum(np.maximum(veil(p)-.0035,-veil(p)-.004),np.abs(p[:,2]-1.105)-.016),'Accent',(-.15,.10,1.06),(.15,.19,1.15),.0042,700,None,None),slot='Hat')

# ---------------------------------------------------------------- embroidered shirt with full sleeves and a low stand collar
def sleeve_w(g=0.):
    q=.78; d=tube([arm(-.02),arm(.08),arm(.18),arm(.30),arm(.40),arm(.465),arm(.505)],[.0500+g,.0550+g,.0560+g,.0620+g,.0660+g,.0560+g,.0290+g])
    d=bump(d,lambda p:.0036*np.sin(np.arctan2(p[:,1],(p-V(*S))@P.Nm)*9)*np.clip(((p-S)@D-.33)/.10,0,1)); return bump(d,wrinkle(arm(.24),D+V(0,.3,0),.0040,150,.10))
t=torso(1); t=both(t,lambda p:.995-p[:,2],k=.01); t=bump(t,wrinkle((0,-.08,1.04),(.2,0,1),.0045,130,.16)); t=cut(t,neckhole(.036,-.090,1.462),k=.012)
sw=mir(sleeve_w()); shirt=un(t,sw,k=.03)
col=both(cut(ell((0,.014,1.452),(.062,.062,.040)),ell((0,.012,1.478),(.0495,.0495,.080)),k=.005),cut(half((0,0,1),1.482),lambda p:np.maximum(np.abs(p[:,0])-(.004+np.clip(p[:,2]-1.43,0,1)*.22),p[:,1]),k=.004),k=.004)
def along_(p): q=np.column_stack([np.abs(p[:,0]),p[:,1:]])-S; a=q@D; return a,np.arctan2(q[:,1],q@P.Nm)
def stitch(p):
    """Bands on the upper sleeve: two lines and a row of lozenges between them."""
    a,w=along_(p); line=np.minimum(np.minimum(np.abs(a-.098)-.0040,np.abs(a-.172)-.0040),np.abs(a-.186)-.0022)
    m=8; u=np.abs(((w*m/(2*np.pi))%1)-.5)*2; loz=(np.abs(a-.135)/.0290+u-1)*.017; hole=(np.abs(a-.135)/.0125+u*1.0-.42)*.017
    return np.maximum(np.maximum(grow(sw,.0042)(p),-sw(p)-.003),np.minimum(line,np.maximum(loz,-hole)))
front=lambda p:np.maximum(np.maximum(t(p)-.0036,-t(p)-.003),np.maximum(np.minimum(np.abs(np.abs(p[:,0])-.034)-.0032,(np.abs(p[:,0])/.026+np.abs(((p[:,2]*22)%1)-.5)*2-1)*.012),np.maximum(p[:,1],np.maximum(1.245-p[:,2],p[:,2]-1.405))))
cuffs=mir(both(cone(arm(.486),arm(.512),.0350,.0325),lambda p:np.abs((p-V(*arm(.499)))@D)-.0115,k=.003))
colT=lambda p:np.maximum(np.maximum(grow(col,.0026)(p),-col(p)-.003),1.466-p[:,2])
part('Shirt_W',['Spine','Chest','Hips','UpperArm','LowerArm','Shoulder'],(shirt,'Linen',(-.62,-.21,.90),(.62,.19,1.54),.0076,4200,None,None),(col,'Linen',(-.10,-.10,1.41),(.10,.10,1.50),.0042,700,None,None),
     (stitch,'Accent',(-.42,-.12,1.18),(.42,.12,1.46),.0036,3600,None,None),(un(front,cuffs,colT,k=0),'Accent',(-.62,-.21,1.0),(.62,.10,1.50),.0046,2200,None,None),slot='Shirt')
for n,(hair,extra,hat) in {'Maiden':('Hair_Maiden','Kersetka','Wreath'),'Crown':('Hair_Crown','Kersetka',''),'Braids':('Hair_Braids','','Ribbon'),'Loose':('Hair_Loose','Kersetka','Wreath'),'Wife':('Hair_Veiled','Kersetka','Namitka')}.items():
    c=dict(P.OUTFITS['Oksana']['colors']); c.update({'Maiden':{},'Crown':dict(Hair='B98448',ClothA='34507A',ClothC='7E3340'),'Braids':dict(Hair='4A3528',ClothA='B0643F',Accent='2F6470'),'Loose':dict(Hair='C99A4E',ClothA='4F7350',ClothC='34495A'),'Wife':dict(Hair='7A4526',ClothA='2F5D50',ClothC='A8392C',Accent='A8392C')}[n]); c['Lips']='C9646A'; c['Iris']=dict(Maiden='4E7FA8',Crown='6E8FA0',Braids='6B4226',Loose='4F7F5C',Wife='7A5A30')[n]
    P.OUTFITS['W_'+n]=dict(parts=' '.join(q for q in('Head_W',hair,hat,'Hands_F','Shirt_W',extra,'Skirt','Sash_F','Beads','Earrings','Boots_F') if q),colors=c,scale=.93,trial=True)
NEW=['Head_W','Hair_Maiden','Hair_Crown','Hair_Braids','Hair_Loose','Hair_Veiled','Earrings','Namitka','Shirt_W']
