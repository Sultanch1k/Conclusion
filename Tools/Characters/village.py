"""Homestead kit. blender -b --factory-startup -P village.py -- [only names]   (writes out/Homestead.fbx, homestead.json, MeadowGround.png)
World x,z equal Blender x,y once the objects are placed with a half turn, so the front of a house looks to -Y."""
import sys,os; WANT=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
sys.argv=['x','--','none']; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from villager import *
import parts as P, json
PR=P.PARTS; PR.clear(); LOD={}
def prop(n,*subs,lod=.25): P.part(n,['Hips'],*[tuple(s)+(None,None) for s in subs],slot='Prop'); LOD[n]=lod
R=lambda ax,a:np.array(Matrix.Rotation(math.radians(a),3,ax))
smax=lambda a,b,k:-smin(-a,-b,k)
def hash2(a,b): return np.modf(np.abs(np.sin(a*127.1+b*311.7)*43758.5453))[0]
lump=lambda a,f=1.:(lambda p:a*(np.sin(p[:,0]*2.3*f+1.7)*np.sin(p[:,1]*2.9*f+.4)+np.sin(p[:,2]*3.7*f+p[:,0]*1.3*f)))

# ---------------------------------------------------------------- houses
def roof(ex,ey,z0,z1,rx,kind,t=.30):
    """Hipped roof: half sizes at the eaves, ridge half length rx."""
    H=z1-z0; ny,nx=math.hypot(H,ey),math.hypot(H,ex-rx)
    def f(p):
        ax,ay=np.abs(p[:,0]),np.abs(p[:,1]); a=(ay*H+(p[:,2]-z1)*ey)/ny; b=((ax-rx)*H+(p[:,2]-z1)*(ex-rx))/nx
        side=b>a; along=np.where(side,p[:,1],p[:,0]); d=smax(a,b,.35)
        if kind=='thatch':
            c=(z1-p[:,2])/.56+.05*np.sin(along*3.1); fr=c-np.floor(c); d=d-.075*fr**1.5-.014*np.sin(along*27+2*np.sin(p[:,2]*5))-.010*np.sin(along*61)
        else:
            c=(z1-p[:,2])/.30; i=np.floor(c); u=along/.27+.5*(i%2); j=np.floor(u); w=c-i; w=w*np.clip((1-w)/.18,0,1) if kind=='shake' else w; d=d-.060*w-.016*hash2(i,j)+.012*np.clip((np.abs(u-j-.5)-.40)/.08,0,1)
        d=d+.05*np.exp(-((p[:,2]-z1)/.2)**2)
        return smax(d,-(smax(a,b,.2)+t),.08)*.8
    return f
def ridge(rx,z,n):
    w=[]
    for i in range(n):
        x=-rx+.12+(2*rx-.24)*i/(n-1)
        for s in(1,-1): w.append(cone((x+.05*s,-.42*s,z-.34),(x-.03*s,.15*s,z+.24),.038,.030))
    return un(*w,k=0)
def walls(z=1.42): return bump(box((0,0,z),(3.46,2.26,z),.10),lump(.018))
def window(x,z=1.56,y=-2.30):
    fr=un(*[box((x+a,y-.05,z+b),(c,.075,e),.018) for a,b,c,e in((-.50,0,.055,.55),(.50,0,.055,.55),(0,.52,.60,.06),(0,-.52,.55,.05),(0,0,.030,.5),(0,.08,.5,.028))],box((x,y-.12,z-.60),(.68,.17,.045),.02),k=0)
    sh=un(*[box((x+s*(.60+.165*(.5+i)),y-.045,z+.01),(.078,.034,.54),.014) for s in(1,-1) for i in range(2)],*[box((x+s*.765,y-.085,z+b),(.15,.018,.045),.01) for s in(1,-1) for b in(.33,-.33)],k=0)
    gl=box((x,y-.02,z),(.5,.03,.52),.01); return fr,sh,gl
def door(w,hh,y=-2.30,n=5):
    b=un(*[box((-w+w/n+2*w/n*i,y-.07,hh/2+.06),(w/n-.012,.045,hh/2-.02+.012*(i%2)),.014) for i in range(n)],*[box((0,y-.13,z),(w-.08,.028,.07),.015) for z in(.42,hh-.36)],cone((-w+.18,y-.13,.5),(w-.18,y-.13,hh-.44),.045),k=0)
    f=un(box((-w-.08,y-.06,hh/2+.05),(.085,.10,hh/2+.08),.03),box((w+.08,y-.06,hh/2+.05),(.085,.10,hh/2+.08),.03),box((0,y-.07,hh+.12),(w+.26,.12,.10),.035),box((0,y-.22,.06),(w+.12,.24,.07),.03),k=.02)
    return b,f
bx=lambda x,y,z0,z1:((-x,-y,z0),(x,y,z1))
F=lambda x0,x1,z0,z1,y=-2.75,y1=-2.16:((x0,y,z0),(x1,y1,z1))
# --- khata: limewashed clay, hipped thatch, deep porch over the beds
w1,s1,g1=window(-2.08); w2,s2,g2=window(2.08); d1,df=door(.62,2.05)
def porch(p):
    y=p[:,1]; z=2.86+.235*(y+2.45); c=(y+4.55)/.55; fr=c-np.floor(c); x=p[:,0]
    d=p[:,2]-z-.05*(1-fr)**1.5-.012*np.sin(x*27)-.009*np.sin(x*61)-.03*np.sin(x*1.1)**2; d=np.maximum(d*.95,-(p[:,2]-z+.17))
    return smax(d,smax(np.abs(x)-3.92,np.maximum(-4.56-y,y+2.2),.06),.08)
posts=un(*[tube([(x,-3.66,0),(x,-3.66,.35),(x,-3.66,.55),(x,-3.66,1.3),(x,-3.66,1.8),(x,-3.66,2.32)],[.10,.095,.068,.088,.066,.085]) for x in(-3.35,-1.31,1.31,3.35)],*[cone((x+s*.02,-3.66,1.92),(x+s*.36,-3.66,2.28),.045) for x in(-3.35,-1.31,1.31,3.35) for s in(1,-1) if abs(x+s*.36)<3.5],box((0,-3.66,2.34),(3.72,.085,.085),.025),k=.02)
chim=lambda x,y,z0,z1,r=.33:un(box((x,y,(z0+z1)/2),(r,r,(z1-z0)/2),.07),box((x,y,z1),(r+.09,r+.09,.09),.05),k=.05)
prop('Khata',(walls(),'Lime',*bx(3.6,2.4,-.05,2.95),.07,900),(roof(4.12,3.0,2.52,5.0,2.0,'thatch'),'Thatch',*bx(4.4,3.3,2.1,5.3),.055,7000),(porch,'Thatch',(-4.05,-4.7,2.0),(4.05,-2.1,3.1),.045,3000),
 (bump(box((0,0,.24),(3.56,2.36,.27),.10),lump(.012)),'Dado',*bx(3.7,2.5,-.05,.6),.06,500),(posts,'Wood',(-3.9,-3.95,-.03),(3.9,-3.4,2.55),.026,2200),(un(ridge(2.0,5.0,9),k=0),'Wood',*bx(2.2,.6,4.5,5.4),.022,900),
 (un(w1,w2,df,k=0),'WoodDark',*F(-2.95,2.95,-.03,2.4),.020,2600),(un(s1,s2,k=0),'Shutter',*F(-3.05,3.05,.95,2.2),.016,1700),(un(g1,g2,k=0),'Glass',*F(-2.7,2.7,1,2.15),.03,60),(d1,'Wood',*F(-.7,.7,0,2.2),.014,1000),
 (un(chim(2.05,.55,3.2,5.35),k=0),'Lime',(1.5,0,3.3),(2.6,1.1,5.55),.04,300),(ell((.42,-2.46,1.02),(.05,.05,.05)),'Iron',(.3,-2.6,.9),(.55,-2.35,1.15),.014,60))
# --- komora: log store
def logs(p):
    r=.165; z=p[:,2]; ax,ay=np.abs(p[:,0]),np.abs(p[:,1]); s=.305
    def row(off):
        i=np.clip(np.round((z-.17-off)/s),0,8); return z-.17-off-i*s,i
    a,i=row(0); b,j=row(.15); rr=r*(1+.05*np.sin(p[:,0]*2+i*2.1)); q=r*(1+.05*np.sin(p[:,1]*2+j*1.7))
    f=np.maximum(np.hypot(a,ay-2.12)-rr,ax-3.74); g=np.maximum(np.hypot(b,ax-3.34)-q,ay-2.5)
    core=np.maximum(np.maximum(ax-3.36,ay-2.14),np.maximum(-z,z-2.8)); return np.minimum(np.minimum(f,g),core)
d2,df2=door(.85,2.0,n=6)
iron=un(*[box((s*.42,-2.46,z),(.36,.016,.038),.012) for s in(1,-1) for z in(.62,1.62)],box((0,-2.47,1.1),(.085,.05,.10),.03),k=0)
prop('Komora',(logs,'Log',*bx(3.85,2.6,-.03,2.98),.040,6500),(roof(4.15,3.0,2.50,4.85,2.3,'thatch'),'ThatchOld',*bx(4.4,3.3,2.1,5.2),.055,7000),(ridge(2.3,4.85,10),'WoodDark',*bx(2.5,.6,4.3,5.3),.022,900),
 (d2,'Wood',*F(-.9,.9,0,2.2),.016,1100),(df2,'WoodDark',*F(-1.2,1.2,-.03,2.4),.022,700),(iron,'Iron',*F(-.85,.85,.5,1.8,-2.6,-2.4),.012,500),
 (un(*[bump(ell((x,y,.06),(.36,.30,.24)),lump(.02,3)) for x in(-3.4,-1.7,1.7,3.4) for y in(-2.15,2.15)],k=0),'Stone',*bx(3.9,2.6,-.05,.4),.045,500))
# --- kuznia: field stone below, clay above, shingle roof
def cobble(p):
    d=box((0,0,.62),(3.52,2.32,.64),.08)(p); side=np.abs(p[:,0])/3.52>np.abs(p[:,1])/2.32; u=np.where(side,p[:,1],p[:,0])/.52; v=p[:,2]/.33; j=np.floor(v); u=u+.5*(j%2)+.12*np.sin(j*3); i=np.floor(u)
    e=np.minimum(np.minimum(u-i,1-u+i)*.52,np.minimum(v-j,1-v+j)*.33); return d-.05*np.clip(e/.09,0,1)**.5-.03*hash2(i,j)
d3,df3=door(.95,2.1,n=7); w3,s3,g3=window(-2.35,1.85); w4,s4,g4=window(2.35,1.85)
beams=un(*[box((x,y,2.05),(.085,.09,.80),.025) for x in(-3.40,-1.25,1.25,3.40) for y in(-2.27,2.27)],*[box((0,y,2.74),(3.55,.10,.10),.03) for y in(-2.27,2.27)],*[box((x,0,2.74),(.10,2.3,.10),.03) for x in(-3.42,3.42)],k=.01)
shoe=lambda p:np.maximum(np.linalg.norm(np.column_stack([np.hypot(p[:,0],p[:,2]-2.42)-.12,p[:,1]+2.49]),axis=1)-.028,p[:,2]-2.50)
prop('Kuznia',(walls(),'Lime',*bx(3.6,2.4,.9,2.95),.07,800),(cobble,'Stone',*bx(3.75,2.5,-.03,1.4),.045,5000),(roof(4.1,2.95,2.55,4.75,2.2,'shingle',.2),'Shingle',*bx(4.4,3.3,2.2,5.0),.040,12000),
 (beams,'WoodDark',*bx(3.7,2.5,1.1,2.95),.03,1200),(un(w3,w4,df3,k=0),'WoodDark',*F(-3.1,3.1,-.03,2.55),.022,2400),(un(s3,s4,k=0),'Shutter',*F(-3.3,3.3,1.25,2.45),.018,1500),(un(g3,g4,k=0),'Glass',*F(-3,3,1.3,2.4),.03,60),(d3,'Wood',*F(-1,1,0,2.3),.016,1300),
 (bump(chim(2.2,.4,3.0,5.5,.42),lump(.02,3)),'Stone',(1.55,-.2,3.2),(2.85,1.0,5.75),.04,500),(shoe,'Iron',(-.2,-2.6,2.2),(.2,-2.4,2.6),.010,200))
# ---------------------------------------------------------------- yard
arch=lambda w,h,y0,y1:(lambda p:np.maximum(np.where(p[:,2]>h,np.hypot(p[:,0],p[:,2]-h),np.abs(p[:,0]))-w,np.maximum(y0-p[:,1],p[:,1]-y1)))
hole=lambda p:np.maximum(arch(.36,1.02,-1.2,.2)(p),.80-p[:,2])
prop('ClayOven',(cut(bump(un(box((0,.12,1.0),(.86,.72,.55),.30),ell((0,.12,1.45),(.90,.76,.62)),chim(0,.55,1.6,2.45,.17),k=.16),lump(.012,1.6)),hole,k=.05),'Lime',*bx(1.05,1.0,.5,2.65),.035,1900),
 (bump(box((0,0,.32),(.94,.84,.33),.07),lambda p:.02*(np.abs(np.sin(p[:,2]*9.5))>.2)),'Dado',*bx(1.05,.95,-.03,.75),.035,900),(box((0,-.10,.74),(.98,.86,.055),.03),'Stone',*bx(1.1,1.05,.6,.85),.03,300),
 (un(cone((-.2,-.25,.87),(.22,-.05,.88),.07),cone((.2,-.3,.87),(-.15,.0,.90),.065),k=0),'Ember',*bx(.5,.6,.78,1.05),.022,200),(lambda p:smax(np.maximum(arch(.44,1.02,-.72,-.50)(p),-arch(.345,1.02,-2,2)(p)),.79-p[:,2],.02),'Dado',(-.5,-.80,.74),(.5,-.42,1.52),.022,500),(box((0,.16,1.08),(.40,.04,.32),.02),'Soot',(-.45,.05,.7),(.45,.25,1.45),.03,60))
def lid(p): return np.maximum(np.hypot((p[:,1])/.60,(p[:,2]-.80)/.36)*.38-.38,np.maximum(np.abs(p[:,0])-1.0,.82-p[:,2]))
prop('Pantry',(un(*[box((0,s*.52,.24+.215*i),(.96,.045,.1085),.015) for i in range(4) for s in(1,-1)],*[box((s*.95,0,.24+.215*i),(.045,.54,.1085),.015) for i in range(4) for s in(1,-1)],box((0,0,.45),(.93,.50,.36),.01),k=0),'Wood',*bx(1.06,.62,.05,1.0),.022,1700),
 (bump(lid,lambda p:-.012*(np.abs(np.sin(p[:,1]*13))<.18)),'WoodDark',*bx(1.08,.7,.78,1.3),.022,900),(un(*[box((x,0,.08),(.08,.56,.09),.02) for x in(-.8,.8)],k=0),'WoodDark',*bx(1,.65,-.03,.2),.025,150),
 (un(*[lambda p,x=x:np.maximum(np.abs(p[:,0]-x)-.055,np.minimum(np.maximum(lid(p)-.022,.80-p[:,2]),box((0,0,.50),(1,.585,.36),.02)(p))) for x in(-.72,.72)],box((0,-.59,.80),(.12,.035,.14),.03),k=0),'Iron',*bx(.95,.70,.1,1.3),.018,900),(ell((0,-.63,.78),(.05,.03,.06)),'Brass',(-.1,-.72,.68),(.1,-.55,.9),.012,80))
quilt=lambda p:np.maximum(smax(box((.34,0,.66),(.80,.61,.21),.09)(p)-.012*np.sin(p[:,0]*7.8)*np.sin(p[:,1]*7.8)-.010*np.sin(p[:,0]*9+p[:,1]*3),-(p[:,2]-.42-.03*np.sin(p[:,0]*9)),.03),-box((.34,0,.5),(2,.555,.24),.02)(p))
prop('Bed',(un(*[tube([(x,y,0),(x,y,hh)],[.055,.05]) for x,hh in((-1.12,1.12),(1.12,.80)) for y in(-.52,.52)],*[box((-1.12,0,.62+.17*i),(.026,.50,.070),.015) for i in range(3)],box((1.12,0,.55),(.026,.5,.13),.02),*[box((0,s*.53,.42),(1.1,.035,.10),.02) for s in(1,-1)],k=.01),'Wood',*bx(1.22,.64,-.03,1.25),.024,1500),
 (box((0,0,.62),(1.07,.50,.155),.06),'Linen',*bx(1.15,.56,.42,.82),.03,300),(quilt,'Quilt',(-.52,-.68,.36),(1.2,.68,.95),.026,1100),(box((-.46,0,.872),(.10,.60,.022),.02),'Linen',(-.62,-.66,.8),(-.3,.66,.95),.018,250),(bump(box((-.80,0,.86),(.23,.42,.11),.10),lambda p:.012*np.sin(p[:,1]*14)),'Linen',(-1.1,-.5,.7),(-.5,.5,1.02),.025,350))
prop('Workbench',(un(*[box((0,-.36+.24*i,1.06),(1.18-.01*(i%2),.112,.055),.018) for i in range(4)],*[box((x,y,.50),(.075,.075,.50),.02,R('Y',4*np.sign(x))) for x in(-.95,.95) for y in(-.36,.36)],box((0,.36,.42),(.95,.03,.07),.015),*[box((x,0,.36),(.04,.36,.06),.015) for x in(-.95,.95)],box((-.98,-.56,1.0),(.16,.05,.13),.02),cone((-.98,-.68,.98),(-.98,-.5,.98),.035),k=0),'Wood',*bx(1.28,.75,-.03,1.16),.020,2200),
 (un(box((.30,-.05,1.155),(.21,.055,.045),.02),cone((.45,-.05,1.2),(.48,-.05,1.27),.025),cone((-.35,-.18,1.145),(-.05,-.05,1.145),.018),box((-.38,-.195,1.16),(.05,.10,.05),.015,R('Z',23)),box((.75,.18,1.14),(.32,.09,.022),.008,R('Z',8)),box((.72,.20,1.185),(.32,.09,.022),.008,R('Z',-6)),k=0),'Log',(-.6,-.4,1.10),(1.15,.45,1.32),.013,900),
 (un(box((-.02,.26,1.130),(.26,.055,.010),.006,R('Z',-12)),box((.24,-.05,1.21),(.02,.045,.05),.006),k=0),'Iron',(-.4,.1,1.11),(.4,.45,1.28),.010,160))
def stack(p):
    d=smin(ell((0,0,.42),(1.55,.62,.98))(p),ell((-.35,0,.95),(.72,.42,.62))(p),.45); c=p[:,2]/.42+.10*np.sin(p[:,0]*3); a=np.arctan2(p[:,1]*2.2,p[:,0]); return d+.05*(c-np.floor(c))**1.5*np.clip(p[:,2]*3,0,1)-.012*np.sin(a*47+3*np.sin(p[:,2]*4))-.012*np.sin(p[:,0]*23+p[:,2]*5)
prop('Haystack',(stack,'Thatch',*bx(1.8,.75,0,1.75),.036,3000),(cone((-.35,0,1.2),(-.33,.02,1.95),.035,.025),'WoodDark',(-.5,-.15,1.3),(-.2,.15,2.),.02,90))
prop('LogPile',(un(*[tube([(-.92+.05*np.sin(i*3),y,z),(.92+.05*np.sin(i*5),y+.01,z)],[.128,.124]) for i,(y,z) in enumerate([(-.27,.12),(0,.12),(.27,.12),(-.135,.345),(.135,.345),(0,.565)])],k=0),'Bark',*bx(1.12,.5,-.02,.75),.034,4200),
 (un(*[lambda p,x=x,y=y,z=z,i=i:np.maximum(np.hypot(p[:,1]-y,p[:,2]-z)-.095,np.abs(p[:,0]-x)-.012) for i,(y,z) in enumerate([(-.27,.12),(0,.12),(.27,.12),(-.135,.345),(.135,.345),(0,.565)]) for x in(-.92+.05*np.sin(i*3)-.125,.92+.05*np.sin(i*5)+.115)],k=0),'Log',*bx(1.2,.5,-.02,.75),.016,900),lod=.5)
# wattle: 1.7 m repeat, four stakes
ST=.425
def withies(p):
    x,y,z=p.T; i=np.clip(np.round((z-.14)/.098),0,8); o=np.ones(len(p))*9
    for q in(0,1):
        j=np.clip(i+q-(z-.14<i*.098),0,8); c=.14+.098*j+.012*np.sin(2*np.pi*x/1.7+j*2.4); a=.052*np.cos(np.pi*x/ST+j*np.pi); r=.036+.006*np.sin(2*np.pi*x/.85+j*1.9); o=np.minimum(o,np.hypot(y-a,z-c)*.85-r*.85)
    return np.maximum(o,np.maximum(-x-.01,x-1.71))
stakes=lambda xs:un(*[tube([(x,.0,0),(x+.01*np.sin(k*3),0,.6),(x+.02*np.sin(k*5),.01*np.cos(k*4),t)],[.044,.040,.032]) for k,x,t in xs],k=0)
prop('Wattle',(withies,'Withy',(-.05,-.13,.02),(1.75,.13,1.05),.0155,3000),(stakes([(0,0,1.26),(1,ST,1.13),(2,2*ST,1.20),(3,3*ST,1.10)]),'WoodDark',(-.08,-.1,-.02),(1.45,.1,1.36),.018,420),lod=.2)
prop('WattleEnd',(stakes([(0,0,1.28)]),'WoodDark',(-.1,-.1,-.02),(.1,.1,1.36),.018,160))
soil=lambda p:smax((p[:,2]-.075-.040*np.cos(2*np.pi*p[:,0]/.61)-.012*np.sin(p[:,1]*5+p[:,0]*3)*np.sin(p[:,1]*2.1)-.010*np.sin(p[:,0]*19)*np.sin(p[:,1]*17))*.9,(np.maximum(np.abs(p[:,0])-2.9-.05*np.sin(p[:,1]*3),np.abs(p[:,1])-4.0-.05*np.sin(p[:,0]*4))+(p[:,2])*.9)*.7,.05)
prop('Soil',(soil,'Soil',*bx(3.1,4.2,-.03,.2),.062,5200))
def trap(p): return un(*[cone((x,-.45,.02),(x*.8,.45,.62),.030) for x in(-.6,-.3,0,.3,.6)],cone((-.72,.42,.60),(.72,.42,.60),.036),cone((-.7,-.45,.05),(.7,-.45,.05),.036),cone((-.62,.42,0),(-.60,.42,.62),.036),cone((.62,.42,0),(.60,.42,.62),.036),*[cone((-.6,y,.35+y*.68),(.6,y,.35+y*.68),.022) for y in(-.2,.1)],k=0)(p)
prop('SnareTrap',(trap,'Wood',*bx(.85,.6,-.02,.75),.018,1500),(un(tube([(.0,-.1,.02),(.12,-.2,.10),(.02,-.30,.20),(-.12,-.2,.10),(0,-.1,.02)],[.014]*5),cone((0,-.30,.2),(0,-.05,.45),.012),k=0),'Withy',*bx(.3,.5,-.01,.6),.010,300))
# ---------------------------------------------------------------- nature
def fir(z0,H,Rm,n,seed):
    g=np.random.default_rng(seed); T=[]
    for i in range(n):
        q=i/n; b=z0+(H-z0)*q*.93; T.append((b,(H-z0)/n*(1.9-.35*q) if i<n-1 else H-b,Rm*(1-q)**.82+.12,7+(n-i)//2,g.uniform(0,6),g.uniform(-.05,.05,2)))
    def f(p):
        o=np.ones(len(p))*9
        for b,hh,r,k,ph,c in T:
            x,y=p[:,0]-c[0],p[:,1]-c[1]; q=np.hypot(x,y); a=np.arctan2(y,x); lobe=np.abs(np.cos(a*k/2+ph)); rr=r*(.80+.24*lobe**.7); t=np.clip((p[:,2]-b)/hh,-.3,1.2); s=rr*np.clip(1-t,0,2)**1.12
            d=(q-s)*hh/math.hypot(hh,r); low=b+.22*r*(1-q/r)-.10*lobe-p[:,2]; o=smin(o,smax(d,low*.85,.07),.05)
        return o*.8
    return f
trunk=lambda z:un(tube([(0,0,-.05),(0,0,.25),(0,0,z)],[.30,.21,.14]),*[cone((.24*np.cos(a),.24*np.sin(a),-.02),(0,0,.34),.07,.10) for a in(.3,1.6,2.9,4.2,5.3)],k=.08)
prop('Fir_A',(trunk(1.6),'Bark',*bx(.5,.5,-.06,1.7),.05,220),(fir(.75,5.6,1.55,6,1),'Fir',*bx(1.85,1.85,.5,5.8),.065,1700),lod=.18)
prop('Fir_B',(trunk(1.6),'Bark',*bx(.5,.5,-.06,1.7),.05,220),(fir(.9,4.9,1.35,5,5),'FirLight',*bx(1.65,1.65,.6,5.1),.065,1500),lod=.18)
prop('Fir_Work',(trunk(2.6),'Bark',*bx(.5,.5,-.06,2.7),.05,260),(fir(2.05,5.9,1.25,5,9),'Fir',*bx(1.55,1.55,1.7,6.1),.055,1700),lod=.25)
prop('Stump',(both(trunk(1.),lambda p:p[:,2]-.36,k=.03),'Bark',*bx(.5,.5,-.06,.34),.03,300),(lambda p:np.maximum(np.hypot(p[:,0],p[:,1])-.165,np.abs(p[:,2]-.352)-.018),'Log',*bx(.25,.25,.30,.40),.015,120))
def leafy(c,n,sp,r0,flat=.8,seed=0):
    g=np.random.default_rng(seed); o=[]
    for i in range(n):
        a=i*2.399; q=np.sqrt((i+.5)/n); rr=r0*(1.08-.35*q)*g.uniform(.88,1.12); o.append(ell((c[0]+sp[0]*q*np.cos(a),c[1]+sp[1]*q*np.sin(a),c[2]+(1-q*q)*sp[2]*(1 if i%3 else -.5)),(rr,rr,rr*flat)))
    f=un(*o,k=.09); return bump(f,lambda p:.028*np.sin(p[:,0]*17+1)*np.sin(p[:,1]*16)*np.sin(p[:,2]*18)+.014*np.sin(p[:,0]*35)*np.sin(p[:,1]*33+2)*np.sin(p[:,2]*37))
bush=un(leafy((0,0,.52),10,(.52,.30,.30),.37,.9,4),ell((0,0,.18),(.62,.44,.30)),k=.12)
def onto(f,n,seed):
    g=np.random.default_rng(seed); p=np.column_stack([g.uniform(-.8,.8,n*6),g.uniform(-.7,.7,n*6),g.uniform(.35,1.1,n*6)]); 
    for _ in range(12): p-=f(p)[:,None]*grad(f,p)*.8
    p=p[(p[:,2]>.35)&(np.abs(f(p))<.02)]; k=[p[0]]
    for q in p[1:]:
        if min(np.linalg.norm(q-a) for a in k)>.17: k.append(q)
    return k[:n]
berries=[ell(tuple(q+np.array(o)),(.048,)*3) for q in onto(bush,17,3) for o in((0,0,0),(.05,.02,-.05),(-.04,.03,-.045))]
prop('Bush',(bush,'Leaf',*bx(1.05,.85,0,1.25),.042,1700)); prop('Berries',(un(*berries,k=0),'Berry',*bx(1.05,.9,.2,1.25),.020,1500))
def rock(c,r,seed,n=9):
    g=np.random.default_rng(seed); r=V(*r); c=V(*c); N=g.normal(size=(n,3)); N/=np.linalg.norm(N,axis=1)[:,None]; N[:,2]=np.abs(N[:,2])*.8; e=ell((0,0,0),(1,1,1)); w=g.uniform(.66,.86,n)
    def f(p):
        q=(p-c)/r; d=np.linalg.norm(q,axis=1)-1
        for a,b in zip(N,w): d=smax(d,q@a-b,.10)
        return (d-.02*np.sin(q[:,0]*7)*np.sin(q[:,1]*6)*np.sin(q[:,2]*8))*r.min()*.9
    return f
prop('Outcrop',(un(rock((-.55,.05,.30),(.62,.62,.62),1),rock((.15,.08,.48),(.68,.64,.86),2),rock((.72,-.05,.24),(.48,.50,.50),3),rock((-.05,-.45,.10),(.36,.30,.28),4),k=.02),'Stone',*bx(1.3,.85,-.05,1.4),.045,1500))
nug=[(-.50,-.33,.42,.17),(-.25,-.38,.24,.13),(.02,-.28,.74,.18),(.30,-.36,.42,.16),(.55,-.30,.36,.14),(.16,.02,.98,.14),(-.42,.05,.68,.14)]
prop('Vein',(un(rock((-.45,.05,.26),(.50,.50,.52),5),rock((.10,.08,.40),(.55,.50,.70),6),rock((.55,0,.22),(.40,.42,.44),7),k=.02),'Stone',*bx(1.05,.7,-.05,1.2),.04,1100),(un(*[rock((x,y,z),(r,r,r),20+i,6) for i,(x,y,z,r) in enumerate(nug)],k=0),'Nugget',*bx(.9,.7,0,1.25),.026,900))
prop('RiverStone',(rock((0,0,.08),(.40,.34,.26),11),'Stone',*bx(.5,.45,-.05,.4),.035,260))

COLORS=dict(Lime='F0E8D6',Dado='A9583A',Thatch='CDA45A',ThatchOld='A8895A',Shingle='7C5644',Log='A07247',Wood='8A5F3A',WoodDark='5E4230',Shutter='2F6E78',Glass='F3BE62',Stone='9C978E',Iron='565B60',Brass='D0A047',Ember='FF872F',Soot='2E221C',Linen='EDE3CB',Quilt='2F6470',Withy='A67C4E',
 Soil='7B5034',Bark='6A4A36',Fir='3F6B4A',FirLight='568052',Leaf='6E943F',Berry='C4303F',Nugget='B45A37',Grass='86A247',GrassDry='B9AE5A',Poppy='D2402F',Corn='4F6FC4',Daisy='FBF3DF',Butter='F2C23E',Reed='5F8440',Cattail='6A4530',Wheat='D9B04E')
for m,c in COLORS.items(): material(m,hexc(c),RAMP)

# ---------------------------------------------------------------- meadow in world coordinates (x, z)
rng=np.random.default_rng(1648)
POND=(15.,-5.,6.,4.5)
def pond(x,z): return np.hypot((x-POND[0])/POND[2],(z-POND[1])/POND[3])
def seg(x,z,a,b): d=np.hypot(b[0]-a[0],b[1]-a[1]); t=np.clip(((x-a[0])*(b[0]-a[0])+(z-a[1])*(b[1]-a[1]))/d**2,0,1); return np.hypot(x-a[0]-t*(b[0]-a[0]),z-a[1]-t*(b[1]-a[1]))
wob=lambda x,z:.22*np.sin(x*.9+z*.35)+.16*np.sin(z*1.3-x*.5)+.07*np.sin(x*3.1+1)*np.sin(z*2.7)
_e=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','World','out','exits.json'); EXITS=json.load(open(_e)) if os.path.exists(_e) else []   # roads of the big world
def path(x,z): # signed distance to trodden ground
    d=np.abs(z-3)-1.3; d=np.maximum(d,np.abs(x)-16.5); d=np.minimum(d,np.maximum(np.abs(x)-1.35,np.abs(z+5)-12.5))
    for a,b,w in(((0,4),(0,7),1.0),((-11,4),(-11,6.4),1.3),((11,4),(11,6.3),1.5),((15.6,3),(15.6,5),.9),((6,-3.2),(0,-3.4),1.0),((5.9,-3.8),(5.9,2.5),.9),((1,-9.2),(9,-9.3),.6),((-6,-9.4),(0,-9.3),.6),((0,-15.8),(17,-16.0),.7),((-16,-13.6),(0,-13.6),.6)): d=np.minimum(d,seg(x,z,a,b)-w)
    for r in EXITS:
        for a,b in zip(r['line'],r['line'][1:]): d=np.minimum(d,seg(x,z,a,b)-r['w']+.25)
    return d+wob(x,z)
def blocked(x,z):
    r=(path(x,z)<.18)|(pond(x,z)<1.12)
    for x0,x1,z0,z1 in((-17.1,-11,-8.2,.2),(-10.5,-4.4,-8.2,.2),(-3.7,3.7,5.6,12.6),(-14.9,-7.1,5.2,11.6),(7.1,14.9,4.4,11.6),(14.5,16.8,5,7.1),(-17.2,-13.5,4.9,6.2),(4,8,-3.1,-.6)): r|=(x>x0)&(x<x1)&(z>z0)&(z<z1)
    return r
def ground(path_):
    w,hh=2048,1920; x=(np.arange(w)+.5)/w*64-32; z=(np.arange(hh)+.5)/hh*60-30; x,z=np.meshgrid(x,z); g=np.random.default_rng(5)
    def noise(n):
        a=g.random((n+1,n+1)); u=(x+32)/64*n; v=(z+30)/60*n; i,j=np.minimum(u.astype(int),n-1),np.minimum(v.astype(int),n-1); u,v=u-i,v-j; u,v=u*u*(3-2*u),v*v*(3-2*v); return (a[j,i]*(1-u)+a[j,i+1]*u)*(1-v)+(a[j+1,i]*(1-u)+a[j+1,i+1]*u)*v
    n1,n2,n3,n4=noise(9),noise(38),noise(150),noise(620); st=lambda a,b,t:(lambda q:q*q*(3-2*q))(np.clip((t-a)/(b-a),0,1))
    C=lambda s:V(*[int(s[i:i+2],16)/255 for i in(0,2,4)]); mix=lambda a,b,t:a*(1-t[...,None])+b*t[...,None]
    c=mix(mix(np.broadcast_to(C('93A94E'),x.shape+(3,)),C('A9B45C'),st(.35,.8,n1*.6+n2*.4)),C('7E9644'),st(.55,.85,n2*.5+n3*.5)*.7)
    wood=st(0,5,np.maximum(np.abs(x)-20,np.maximum(z-15,-19-z))); c=mix(c,C('6F8443'),wood*.65); c=c*(1+.10*(n3-.5)+.10*(n4-.5))[...,None]
    d=path(x,z)+.30*(n3-.5)+.14*(n4-.5); dirt=mix(np.broadcast_to(C('C39A62'),c.shape),C('D3AD75'),st(.3,.75,n2)); dirt=mix(dirt,C('AD8552'),st(.55,.9,n3)*.45)*(1+.09*(n4-.5))[...,None]
    c=mix(c,C('8E8A4B'),(1-st(.0,.55,d))*.75); c=mix(c,dirt,1-st(-.14,.10,d))
    q=pond(x,z)+.03*(n3-.5)+.02*(n4-.5); c=mix(c,C('A79A5E'),1-st(1.10,1.24,q)); c=mix(c,C('CDB57C'),1-st(1.04,1.13,q))
    for x0,x1,z0,z1 in((-3.6,3.6,7.6,12.4),(-14.6,-7.4,6.6,11.4),(7.4,14.6,6.6,11.4)): # damp earth along the walls
        e=np.hypot(np.maximum(np.maximum(x0-x,x-x1),0),np.maximum(np.maximum(z0-z,z-z1),0)); c=mix(c,C('A5845A'),(1-st(.1,.75,e+.3*(n3-.5)))*.85)
    im=np.ones((hh,w,4),np.float32); im[...,:3]=np.clip(c,0,1); i=bpy.data.images.new('MeadowGround',w,hh); i.pixels.foreach_set(im.ravel()); i.filepath_raw=path_; i.file_format='PNG'; i.save()
class Poly:
    def __init__(s): s.v,s.n,s.t,s.f,s.m=[],[],[],[],[]
    def add(s,v,n,shade,f,m):
        b=len(s.v); s.v+=[tuple(q) for q in v]; s.n+=[tuple(q) for q in n]; s.t+=[(.03,.04+.92*float(q)) for q in shade]; s.f+=[tuple(b+i for i in q) for q in f]; s.m+=[m]*len(f)
    def blade(s,x,y,a,l,w,lean,m,z=0,dark=.45):
        d=V(math.cos(a),math.sin(a),0); e=V(-d[1],d[0],0); o=V(x,y,z); mid=o+V(0,0,l*.55)+d*lean*l*.30; tip=o+V(0,0,l*.95)+d*lean*l; n=V(0,0,1)*.8-d*.35; n/=np.linalg.norm(n)
        s.add([o-e*w,o+e*w,mid+e*w*.72,mid-e*w*.72,tip],[n]*5,[dark,dark,.8,.8,1],[(0,1,2),(0,2,3),(3,2,4)],m)
    def blob(s,c,r,m,k=5,top=1.,low=.6):
        c=V(*c); a=np.arange(k)*2*np.pi/k; ring=[c+V(r[0]*math.cos(t),r[1]*math.sin(t),0) for t in a]; v=[c+V(0,0,r[2])]+ring+[c-V(0,0,r[2])]; n=[V(0,0,1)]+[V(math.cos(t),math.sin(t),.3) for t in a]+[V(0,0,-1)]
        s.add(v,n,[top]+[.85*top]*k+[low],[(0,1+i,1+(i+1)%k) for i in range(k)]+[(k+1,1+(i+1)%k,1+i) for i in range(k)],m)
    def flower(s,x,y,hh,m,g):
        a=g.uniform(0,6.3); s.blade(x,y,a,hh*1.04,.011,.10,'Grass'); d=.10*hh; c=V(x+d*math.cos(a),y+d*math.sin(a),hh); r=g.uniform(.050,.068)*(1.15 if m=='Poppy' else 1); k=6
        t=a+np.arange(k)*2*np.pi/k; v=[c-V(0,0,.012)]; sh=[.55]
        for q in t: v+=[c+V(r*math.cos(q-.42),r*math.sin(q-.42),.022),c+V(1.16*r*math.cos(q),1.16*r*math.sin(q),.012+.03*(m=='Poppy')),c+V(r*math.cos(q+.42),r*math.sin(q+.42),.022)]; sh+=[.9,1,.9]
        s.add(v,[V(0,0,1)]*len(v),sh,[f for i in range(k) for f in((0,1+3*i,2+3*i),(0,2+3*i,3+3*i))],m); s.blob(c+V(0,0,.012),(.020,.020,.016),'Cattail' if m in('Poppy','Corn') else 'Butter',5)
    def make(s,name):
        me=bpy.data.meshes.new(name); me.from_pydata(s.v,[],s.f); used=list(dict.fromkeys(s.m))
        for m in used: me.materials.append(bpy.data.materials[m])
        me.polygons.foreach_set('material_index',[used.index(m) for m in s.m]); me.polygons.foreach_set('use_smooth',[True]*len(s.f)); l=me.uv_layers.new(name='UV'); idx=np.zeros(len(me.loops),int); me.loops.foreach_get('vertex_index',idx); l.data.foreach_set('uv',np.array(s.t,np.float32)[idx].ravel())
        n=np.array(s.n,float); n/=np.linalg.norm(n,axis=1)[:,None]; me.normals_split_custom_set_from_vertices(n.tolist()); ob=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(ob); print('PART',name,len(s.v),len(s.f)); return ob
def meadow():
    cells={}; g=rng; at=lambda x,z:cells.setdefault((int((x+32)//11),int((z+30)//11)),Poly())
    def tuft(x,z,k,s,dry):
        c=at(x,z); m='GrassDry' if dry else 'Grass'
        for i in range(k): a=g.uniform(0,6.3); q=.09*s*g.random(); c.blade(x+q*math.cos(a),z+q*math.sin(a),a,g.uniform(.16,.34)*s,g.uniform(.013,.020)*s,g.uniform(.25,.75),m)
    n=0
    while n<2700:
        x,z=g.uniform(-30.5,30.5),g.uniform(-28.5,28.5)
        if blocked(np.array([x]),np.array([z]))[0]: continue
        if math.sin(x*.55+1)*math.sin(z*.6)+math.sin(x*.21-z*.27)<g.uniform(-1.6,.8): continue
        tuft(x,z,int(g.integers(5,9)),g.uniform(.75,1.35),g.random()<.12); n+=1
    # taller fringe along fences and walls
    for a,b in(((-17.4,-8.95),(-4.3,-8.95)),((-17.95,-8.4),(-17.95,-.4)),((-3.8,-8.4),(-3.8,-.4)),((-3.75,8),(-3.75,12.4)),((3.75,8),(3.75,12.4)),((-14.8,7),(-14.8,11.4)),((-7.2,7),(-7.2,11.4)),((7.2,7),(7.2,11.4)),((14.8,7),(14.8,11.4))):
        for t in np.arange(0,1,.42/math.hypot(b[0]-a[0],b[1]-a[1])): tuft(a[0]+(b[0]-a[0])*t+g.normal()*.07,a[1]+(b[1]-a[1])*t+g.normal()*.07,7,g.uniform(1.,1.6),g.random()<.2)
    kinds=['Poppy','Corn','Daisy','Butter']
    for i in range(95):
        while True:
            x,z=(g.uniform(-19,19),g.uniform(-17,14)) if i<75 else (g.uniform(-29,29),g.uniform(-27,27))
            if not blocked(np.array([x]),np.array([z]))[0]: break
        m=kinds[i%4]
        for j in range(int(g.integers(3,8))):
            u,v=x+g.normal()*.38,z+g.normal()*.38
            if blocked(np.array([u]),np.array([v]))[0]: continue
            at(u,v).flower(u,v,g.uniform(.20,.42),m if g.random()<.8 else kinds[int(g.integers(4))],g)
        tuft(x,z,6,1.1,False)
    for i in range(46): # reeds follow the bank, the approach from the west stays open
        a=g.uniform(-2.5,2.5); q=g.uniform(1.0,1.10); x,z=POND[0]+POND[2]*q*math.cos(a),POND[1]+POND[3]*q*math.sin(a); c=at(x,z)
        for j in range(6): t=g.uniform(0,6.3); c.blade(x+.12*math.cos(t),z+.12*math.sin(t),t,g.uniform(.7,1.3),.022,g.uniform(.1,.35),'Reed')
        if i%2: hh=g.uniform(1.,1.35); c.blade(x,z,a,hh,.012,.02,'Reed'); c.blob((x,z,hh),(.035,.035,.13),'Cattail',6)
    return [p.make('Meadow_%d_%d'%k) for k,p in sorted(cells.items())]
def crop():
    c=Poly(); g=np.random.default_rng(3)
    for i in range(9):
        for j in range(30):
            for q in range(3):
                x=-2.44+.61*i+g.normal()*.07; y=-3.8+7.6*(j+.5)/30+g.normal()*.07; a=g.uniform(0,6.3); hh=g.uniform(.78,1.0); l=g.uniform(.06,.2); c.blade(x,y,a,hh,.011,l,'Wheat',dark=.35)
                if q<2: c.blade(x,y,a+2,hh*.6,.018,.5,'Wheat',dark=.4)
                c.blob((x+l*hh*math.cos(a),y+l*hh*math.sin(a),hh+.02),(.028,.028,.105),'Wheat',4)
    return c.make('Wheat')

def clear():
    for l in [x for x in bpy.data.objects if x.type in('LIGHT','CAMERA')]: bpy.data.objects.remove(l)
sc=bpy.context.scene
if WANT and WANT[0]=='ground': ground(TEX+'MeadowGround.png'); sys.exit()
names=WANT or list(PR); obs=[]
for n in names:
    if n in PR:
        for l in((1.,) if WANT else (1.,LOD[n])): b=build(n,l); b.vertex_groups.clear(); obs.append(b)
if WANT:
    x=0
    for b in obs: w=b.dimensions.x; b.location.x=x+w/2; x+=w+.4
    H=max(b.dimensions.z for b in obs); W=x; stage(obs,{'':((W/2-W*.35,-1.5*max(W,H*1.3),H*.9+.4),(W/2,0,H*.42),42)},'v-'+WANT[0]); sys.exit()
obs+=meadow()+[crop()]
bpy.ops.export_scene.fbx(filepath=TEX+'Homestead.fbx',object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='OFF',bake_anim=False,path_mode='STRIP',bake_space_transform=True)
json.dump(COLORS,open(TEX+'homestead.json','w'),indent=1); ground(TEX+'MeadowGround.png'); print('PART done')
