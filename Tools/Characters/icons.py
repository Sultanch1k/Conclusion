"""blender -b --factory-startup -P icons.py -- none   Renders UI icons from the same SDF toolkit."""
import sys,os; sys.argv=[a for a in sys.argv if a!='none']+['none']
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'villager.py'),encoding='utf-8').read().split("# ================================================================ rig")[0].replace("sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))","sys.path.insert(0,'D:/CONCLUSION/Tools/Characters')"))
IC='D:/CONCLUSION/Tools/Characters/out/icons/'; os.makedirs(IC,exist_ok=True)
C=dict(onion='D89B4C',cab='A8CC80',cabd='6C9C56',beet='8E2B4C',soup='E3BB62',borsch='B5382F',hop='A8C45A',cloth='F0E7D4',soil='5D4735',crumb='DDAE66',bigf='8C9B5E',fried='BC7A32',bowl='A5663E',scale='7F9C95',belly='EFE8D2',fin='CF5B38',reed='C9A35C',wood='B07A48',bark='7A5236',cut='E0B983',stone='A7A9A6',ore='B5673F',rock='7E7F80',coal='3A3B42',coal2='565962',leaf='6FA345',seed='C99A4E',grain='EBB84A',steel='B9C3C8',iron='8C979D',string='F1E8D2',red='C6402F',hide='A9764A',fur='E3CDA9',leather='8E5530',dark='4A2F22',brass='E0A93C',lead='6D7480',powder='4B4C54',white='F4F1E8',pale='DDE7EA',yellow='F0CF3E',bread='D08E45',crust='F2C98A',teal='2F7D80',cream='F3E7C9',blue='4E7FB5',night='F2D679',roof='C9743F',pink='E4696B',green='4F8A53',clay='C08B4C',claydark='9A5F38',brick='B9553A',brickpale='D27A54',blued='7E9FBC',pale2='B7D0E2',edge='E3EEF5',glass='A9DDE4',oakbark='5C4131',oakcut='D8A163',acorn='A9702F',jade='3F9C72')
mt=lambda p,f:bump(f,p)
rock=lambda c,r,s:bump(ell(c,r),lambda p:.07*np.sin(p[:,0]*3.1+s)*np.sin(p[:,1]*3.7+2*s)*np.sin(p[:,2]*3.3+s)+.035*np.abs(np.sin(p[:,0]*6+s)*np.cos(p[:,2]*5)))
def rot(f,ax,a):
    a=np.radians(a); c,s=np.cos(a),np.sin(a); R=dict(x=[[1,0,0],[0,c,-s],[0,s,c]],y=[[c,0,s],[0,1,0],[-s,0,c]],z=[[c,-s,0],[s,c,0],[0,0,1]])[ax]; R=np.array(R); return lambda p:f(p@R)
def disc(c,r,h,ax=1,k=.03):
    o=[i for i in range(3) if i!=ax]; return both(lambda p:np.hypot(p[:,o[0]]-c[o[0]],p[:,o[1]]-c[o[1]])-r,lambda p:np.abs(p[:,ax]-c[ax])-h,k=k)
def log(c): 
    x,z=c; return disc((x,0,z),.33,.85),disc((x,-.86,z),.27,.02),both(disc((x,-.885,z),.17,.02),lambda p:-(np.hypot(p[:,0]-x,p[:,2]-z)-.12))
logs=[log(c) for c in((-.36,-.36),(.36,-.36),(0,.25))]
haft=tube([(-.55,0,-.85),(-.1,0,-.05),(.34,0,.62)],[.075,.07,.075])
head=un(both(lambda p:np.maximum(np.hypot(p[:,0]-.95,p[:,2]-.02)-.62,-(np.hypot(p[:,0]-1.15,p[:,2]+.62)-.55)),lambda p:np.abs(p[:,1])-.05*np.clip(1.3-p[:,0],0.2,1),k=.02),box((.38,0,.62),(.16,.09,.16),.03),k=.05)
axeh=rot(un(box((.0,0,.55),(.17,.10,.15),.03),both(both(lambda p:np.hypot(p[:,0]-.05,p[:,2]-.55)-.68,lambda p:-(p[:,0]-.1)+.0),both(lambda p:np.abs(p[:,2]-.55)-(.13+.42*np.clip(p[:,0]-.1,0,1)),lambda p:np.abs(p[:,1])-.07+.06*np.clip(p[:,0],0,1)),k=.02),k=.04),'y',30)
axew=rot(tube([(0,0,-1.0),(.03,0,-.1),(0,0,.78)],[.085,.07,.08]),'y',30)
bowc=[(-.30+.62*np.cos(t),0,.95*np.sin(t)) for t in np.linspace(-1.45,1.45,13)]
bow=rot(tube(bowc,[.035,.05,.06,.065,.065,.07,.085,.07,.065,.065,.06,.05,.035]),'y',-25); bstr=rot(tube([bowc[0],bowc[-1]],[.016,.016]),'y',-25)
def arrow(x,a): return [rot(q,'y',a) for q in(tube([(x,0,-.8),(x,0,.65)],[.035,.035]),cone((x,0,.68),(x,0,.98),.085,.008),un(*[both(box((x+.09*s,0,-.68+.0),(.09,.02,.20),.01),lambda p:p[:,2]*0-1) for s in(-1,1)],k=0))]
ar=[arrow(-.22,28),arrow(0,20),arrow(.22,12)]
spread=lambda t:un(ell((0,0,0),(.62,t,.62)),*[ell((x,0,z),(.30,t,.28)) for x,z in((-.62,-.62),(.62,-.62),(-.6,.55),(.6,.55))],ell((0,0,.78),(.20,t,.24)),k=.22)
wrap=lambda f:f
def sheaf():
    st=[];gr=[]
    for i in range(5):
        a=(i-2)*.27; st.append(tube([(-a*.55,.05*(i%2),-1.0),(a*.12,.05*(i%2),-.35),(a*1.0,.05*(i%2),.10)],[.055]*3))
        d=V(a*1.25,0,1); d/=np.linalg.norm(d); b=V(a*1.0,.05*(i%2)-.03,.02)
        for j in range(5):
            for s in(-1,1): c=b+d*.165*j; o=V(d[2],0,-d[0])*s*.085; gr.append(cone(tuple(c+o),tuple(c+o*1.5+d*.13),.098,.035))
    return un(*st,k=.02),un(*gr,k=.01)
sst,sgr=sheaf()
ingot=lambda c,a:rot(both(both(lambda p:np.abs(p[:,0]-c[0])-(.62-.28*(p[:,2]-c[2])),lambda p:np.abs(p[:,1]-c[1])-(.27-.28*(p[:,2]-c[2]))),lambda p:np.abs(p[:,2]-c[2])-.17,k=.03),'z',a)
keg=loft([(-.8,0,0,.44,.44),(-.4,0,0,.57,.57),(0,0,0,.62,.62),(.4,0,0,.57,.57),(.8,0,0,.44,.44)]); hoop=lambda z:both(grow(keg,.035),lambda p:np.abs(p[:,2]-z)-.075,k=.01)
crys=lambda pts:un(*[both(cone(a,b,r,r*.75),lambda p,a=V(*a),b=V(*b):(p-b)@((b-a)/np.linalg.norm(b-a)),k=.0) for a,b,r in pts],k=0)
sack=un(ell((0,0,-.32),(.70,.58,.58)),ell((0,0,.22),(.40,.34,.25)),ell((0,0,.55),(.34,.30,.13)),k=.25)
heart=both(un(mir(ell((.33,0,.25),(.42,.30,.42))),cone((0,0,.0),(0,0,-.55),.42,.08),k=.25),lambda p:np.abs(p[:,1])-.28,k=.1)
sh=both(both(lambda p:np.hypot(np.abs(p[:,0])+.45,p[:,2]-.25)-1.18,lambda p:p[:,2]-.72-.10*np.cos(p[:,0]*3.3)),lambda p:np.abs(p[:,1]+.25*p[:,0]**2*-1)-.10,k=.05)
moon=cut(ell((0,0,0),(.82,.25,.82)),ell((.42,0,.22),(.66,.6,.66)),k=.06); star=lambda x,z,r:ell((x,-.05,z),(r,r*.6,r))
bub=un(ell((0,0,.15),(.92,.28,.66)),cone((-.35,0,-.35),(-.62,0,-.82),.20,.03),k=.12)
boot=un(tube([(-.18,0,.75),(-.16,0,.0),(-.12,0,-.45)],[.33,.29,.27]),tube([(-.10,0,-.52),(.35,0,-.56),(.68,0,-.60)],[.27,.25,.20]),k=.15); boot=both(boot,lambda p:-.76-p[:,2],k=.04); boot=both(boot,lambda p:p[:,2]-.78,k=.03)
house=box((0,0,-.35),(.62,.50,.42),.03); roof=both(lambda p:np.abs(p[:,0])*.72+p[:,2]*.70-.44,lambda p:np.maximum(np.abs(p[:,1])-.64,.02-p[:,2]),k=.03)
hamh=rot(box((0,0,.55),(.50,.21,.21),.05),'y',30); hamw=rot(tube([(0,0,-.95),(0,0,.62)],[.09,.075]),'y',30)
pack=un(box((0,0,-.12),(.60,.36,.62),.18),box((0,-.36,-.32),(.42,.16,.30),.09),k=.03); flap=both(grow(box((0,0,.10),(.60,.36,.46),.18),.05),lambda p:.16-p[:,2],k=.03)
scr=un(box((0,0,0),(.52,.05,.66),.02),k=0); rolls_=un(tube([(-.66,-.03,.70),(.66,-.03,.70)],[.15,.15]),tube([(-.66,-.03,-.70),(.66,-.03,-.70)],[.15,.15]),k=0); ln=un(*[box((-.04 if i%2 else 0,-.06,.38-.24*i),(.30 if i%2 else .36,.02,.035),.01) for i in range(4)],k=0)
gearf=lambda p:np.hypot(p[:,0],p[:,2])-(.66+.13*np.clip(3*np.cos(8*np.arctan2(p[:,2],p[:,0])),-1,1)); gear=cut(both(gearf,lambda p:np.abs(p[:,1])-.16,k=.05),lambda p:np.hypot(p[:,0],p[:,2])-.27,k=.04)
spr=un(tube([(0,0,-.6),(.03,0,-.1),(0,0,.25)],[.07,.06,.05]),rot(ell((.42,0,.28),(.44,.09,.20)),'y',-14),rot(ell((-.40,0,.30),(.42,.09,.19)),'y',16),k=.04)
coin=lambda c,a:rot(disc(c,.52,.075,1,.03),'z',a)
stall=un(*[both(tube([(x,-.55,.32),(x,.35,.72)],[.155,.155]),lambda p:p[:,2]*0-1) for x in(-.60,.60,0)],k=0); stall2=un(*[tube([(x,-.55,.32),(x,.35,.72)],[.155,.155]) for x in(-.30,.30)],k=0); post=un(*[tube([(x,-.3,-.85),(x,-.3,.42)],[.06,.06]) for x in(-.62,.62)],box((0,-.25,-.35),(.74,.32,.08),.02),box((0,-.25,-.62),(.66,.26,.20),.02),k=0)
trap=un(both(lambda p:np.hypot(np.hypot(p[:,0],p[:,2]-.05)-.50,p[:,1])-.045,lambda p:p[:,2]*0-1),tube([(0,0,-.45),(0,0,-.95)],[.05,.05]),k=.03); peg=box((0,0,-.80),(.10,.10,.22),.03)
berries=[ell((x,y,z),(.24,.24,.24)) for x,y,z in((-.30,-.1,-.30),(.28,-.12,-.34),(0,-.2,.06),(-.02,.2,-.38),(.42,.15,.05),(-.44,.15,.05))]
pl=[bump(rot(box((0,0,-.42+.34*i),(.34,.88,.13),.03),'z',(-18,12,-6)[i]),lambda p:.008*np.sin(p[:,0]*40)) for i in range(3)]
cuir=un(loft([(-.75,0,0,.52,.36),(-.25,0,0,.46,.33),(.25,0,0,.60,.40),(.55,0,0,.50,.32)]),mir(cone((.35,0,.52),(.55,0,.62),.20,.20)),k=.12); cuir=cut(cut(cuir,ell((0,0,.85),(.34,.6,.36)),k=.04),mir(ell((.78,0,.25),(.22,.6,.32))),k=.04)
hrow=un(both(grow(cuir,.03),lambda p:np.minimum(np.abs(p[:,2]+.30)-.06,np.abs(p[:,2]+.62)-.05),k=.01),k=0); studs=un(*[ell((x,-.42,z),(.045,.04,.045)) for x in(-.30,-.1,.1,.30) for z in(.12,)],k=0)
# a cossack sabre and a matchlock, both drawn tilted like the bow
_c=[(.34*((z+.55)/1.6)**2-.10,z) for z in np.linspace(-.62,1.05,12)]
def _bl(p):
    zz=np.clip(p[:,2],-.62,1.05); x=.34*((zz+.55)/1.6)**2-.10; w=np.interp(zz,[-.62,.55,.80,1.05],[.075,.080,.085,.004]); return np.maximum(np.maximum(np.abs(p[:,0]-x)-w,np.abs(p[:,1])-.012-.20*np.clip(p[:,0]-x+w,0,.12)),np.maximum(p[:,2]-1.05,-.62-p[:,2]))*.8
sbl=rot(_bl,'y',28); sgu=rot(un(tube([(-.36,0,-.60),(-.10,0,-.64),(.17,0,-.60)],[.045,.055,.045]),ell((-.10,0,-.64),(.075,.075,.13)),k=.03),'y',28); sgr_=rot(un(tube([(-.10,0,-.66),(-.075,0,-.88),(-.02,0,-1.02)],[.058,.062,.058]),tube([(-.02,0,-1.04),(.07,0,-1.06)],[.062,.050]),k=.03),'y',28)
mst=rot(un(tube([(-.50,0,-.02),(.85,0,-.02)],[.062,.045]),tube([(-.48,0,-.03),(-.66,0,-.09)],[.066,.060]),both(both(lambda p:np.abs(p[:,2]+.15+.16*(p[:,0]+.70)*-1*-1)-.10-.16*np.clip(-.66-p[:,0],0,1),lambda p:np.abs(p[:,1])-.045),lambda p:np.abs(p[:,0]+.88)-.24,k=.03),k=.05),'y',-32)
mba=rot(un(tube([(-.42,0,.052),(1.10,0,.052)],[.050,.036]),tube([(1.07,0,.052),(1.12,0,.052)],[.050,.050]),box((-.36,-.065,.02),(.11,.018,.045),.01),tube([(-.42,-.08,.05),(-.40,-.08,.16),(-.31,-.08,.17)],[.016,.018,.014]),tube([(-.50,0,-.09),(-.42,0,-.17),(-.34,0,-.09)],[.013]*3),k=.008),'y',-32)
mbr=rot(un(*[both(lambda p,x=x:np.hypot(p[:,1],p[:,2]-.012)-.078,lambda p,x=x:np.abs(p[:,0]-x)-.022,k=.01) for x in(.10,.45,.78)],k=0),'y',-32)
# block 33: materials and tools of the three steps
brk=lambda x,y,z,a:(lambda p:rot(box((0,0,0),(.52,.25,.155),.035),'z',a)(p-np.array([x,y,z])))
nail=lambda x,z,a:[(lambda p,q=q:rot(q,'y',a)(p-np.array([x,0,z]))) for q in(tube([(0,0,-.92),(0,0,-.55),(0,0,.50)],[.012,.060,.090]),disc((0,0,.56),.215,.055,2,.03))]
nl=[nail(-.42,-.02,16),nail(.02,.10,12),nail(.46,-.04,20)]
arcp=[(.98*np.sin(t),0,.98*np.cos(t)-.36) for t in np.linspace(-.86,.86,11)]
pickh=rot(un(tube(arcp,[.030,.060,.080,.095,.105,.112,.105,.095,.080,.060,.030]),box((0,0,.60),(.15,.13,.13),.03),k=.05),'y',30); pickw=rot(tube([(0,0,-1.02),(.0,0,-.2),(0,0,.80)],[.088,.070,.078]),'y',30)
_sc=[(.06+.70*np.cos(t),.20+.70*np.sin(t)) for t in np.linspace(-2.05,1.75,28)]
def _sick(p):
    a=np.arctan2(p[:,2]-.20,p[:,0]-.06); r=np.hypot(p[:,0]-.06,p[:,2]-.20); u=np.clip((a+2.05)/3.80,0,1); w=.105*np.clip(1.12-u,0,1)**.6+.008
    return np.maximum(np.maximum(np.abs(r-.70+.04*u)-w,np.abs(p[:,1])-.045*(1-.5*u)),np.maximum((-2.05-a)*.7,(a-1.75)*.7))*.8
sick=rot(_sick,'y',-8); sickw=rot(tube([(-.262,0,-.42),(-.34,0,-.68),(-.40,0,-1.02)],[.085,.115,.095]),'y',-8)
teeth=lambda p:.055*np.abs(((p[:,0]*6.2)%1)-.5)*2
sawb=lambda p:np.maximum(np.maximum(np.abs(p[:,2]+.42)-.125+np.where(p[:,2]<-.42,teeth(p),0),np.abs(p[:,0])-.86),np.abs(p[:,1])-.024)
sawf=un(tube([(-.86,0,-.62),(-.90,0,-.05),(-.84,0,.60)],[.070,.085,.060]),tube([(.86,0,-.62),(.90,0,-.05),(.84,0,.60)],[.070,.085,.060]),tube([(-.88,0,.02),(.88,0,.02)],[.062,.062]),k=.03)
oakl=lambda c,a,s:(lambda p:rot(both(lambda q:np.hypot(q[:,0]/1.0,q[:,2]/2.05)-(.205+.050*np.cos(q[:,2]*22)),lambda q:np.abs(q[:,1]+.25*q[:,0]**2)-.022,k=.01),'y',a)((p-np.array(c))/s)*s)
ingl=lambda c,a:(lambda p:rot(both(both(lambda q:np.abs(q[:,0])-(.74-.22*(q[:,2])),lambda q:np.abs(q[:,1])-(.185-.24*q[:,2])),lambda q:np.abs(q[:,2])-.125,k=.03),'z',a)(p-np.array(c)))
lat=un(*[(lambda p,k=k,s=s:np.maximum(np.maximum(np.abs((p[:,0]+s*p[:,2])/1.4142-k*.42)-.026,np.abs(p[:,1])-.060),np.maximum(np.abs(p[:,0])-.62,np.abs(p[:,2])-.80))) for k in(-1.5,-.5,.5,1.5) for s in(-1,1)],k=0)
pane=box((0,0,0),(.62,.030,.80),.01); fr=cut(box((0,0,0),(.76,.085,.94),.03),box((0,0,0),(.62,.3,.80),.01),k=.01)
# block 34: honey in the comb, mead, beer, candles
C.update(wax='E9B655',honey='D07F16',ale='B4702A',tallow='F3E3BC',flame='FFA62B',jug='A9583A')
def _cells(p,s=.335):
    h=s*3**.5; x,z=p[:,0],p[:,2]; a=np.hypot(x-np.round(x/s)*s,z-np.round(z/h)*h); b=np.hypot(x-(np.floor(x/s)+.5)*s,z-(np.floor(z/h)+.5)*h); return np.minimum(a,b)-.40*s
combo=lambda p:np.hypot(np.maximum(np.abs(p[:,0])-.52,0),np.maximum(np.abs(p[:,2]-.12)-.36,0))-.36+.05*np.sin(p[:,0]*7+p[:,2]*3)
cbody=cut(both(combo,lambda p:np.abs(p[:,1])-.20,k=.04),lambda p:np.maximum(_cells(p),p[:,1]+.06),k=.02)
chon=un(both(both(combo,lambda p:np.abs(p[:,1]+.02)-.07),lambda p:-(np.hypot(p[:,0]-.35,p[:,2]-.45)-.36),k=.02),tube([(-.42,-.20,-.05),(-.44,-.22,-.45),(-.43,-.21,-.80)],[.15,.085,.115]),tube([(.05,-.20,-.2),(.06,-.22,-.50),(.06,-.21,-.66)],[.12,.07,.09]),ell((-.18,-.10,-1.0),(.58,.34,.075)),k=.06)
jugb=loft([(-.92,0,0,.40,.40),(-.55,0,0,.62,.62),(-.12,0,0,.66,.66),(.26,0,0,.44,.44),(.44,0,0,.27,.27),(.66,0,0,.29,.29)])
jug=un(jugb,tube([(.40,0,.40),(.86,0,.28),(.84,0,-.16),(.58,0,-.32)],[.075,.080,.080,.070]),k=.03)
mugb=loft([(-.86,-.12,0,.60,.60),(.34,-.12,0,.52,.52)])
mug_=un(bump(mugb,lambda p:-.022*(np.abs(np.sin(np.arctan2(p[:,1],p[:,0]+.12)*7))<.16)),tube([(.36,0,.10),(.90,0,.12),(.94,0,-.46),(.42,0,-.58)],[.085,.085,.085,.085]),k=.015)
taper=lambda x,y,a,b,r:cone((x,y,a),(x,y,b),r,r*.86)
# Block 40: a fish with red fins, a hazel rod and the float of its line.
def fbody(p):
    t=np.clip((p[:,0]+.92)/1.60,0,1); h=.05+.37*np.sin(np.pi*t**.62)**.85; z=p[:,2]-.02-.05*p[:,0]
    return (np.sqrt((p[:,1]/(.52*h))**2+(z/h)**2+(np.maximum(np.abs(p[:,0]+.12)-.80,0)/.07)**2)-1)*.10
ffin=lambda c,r,a:rot(lambda p:ell(c,r)(p),'y',a)
ftail=both(lambda p:np.abs(p[:,1])-.035,lambda p:np.maximum(np.maximum(.60-p[:,0],np.abs(p[:,2]-.03)-(.06+.95*np.clip(p[:,0]-.62,0,1))),p[:,0]-1.06+.55*np.clip(.30-np.abs(p[:,2]-.03),0,1)),k=.03)
fins=un(ftail,both(lambda p:np.abs(p[:,1])-.030,lambda p:np.maximum(np.maximum(-p[:,2]+.20,p[:,2]-.62+.55*np.clip(p[:,0]+.28,0,2)),np.maximum(-.34-p[:,0],p[:,0]-.34)),k=.02),both(lambda p:np.abs(p[:,1])-.030,lambda p:np.maximum(np.maximum(p[:,2]+.20,-p[:,2]-.56+.5*np.clip(p[:,0]-.10,0,2)),np.maximum(.02-p[:,0],p[:,0]-.46)),k=.02),rot(ell((-.12,-.215,-.13),(.17,.03,.085)),'y',14),k=0)
rodl=[(-.92,0,-.98),(-.30,0,-.26),(.36,0,.44),(.90,0,.94)]
floatb=un(ell((0,0,-.10),(.34,.34,.46)),cone((0,0,-.45),(0,0,-1.0),.10,.045),k=.05)
# Block 43: the kitchen and the garden.
bowlb=cut(both(ell((0,0,.02),(.92,.92,.86)),lambda p:p[:,2]-.02,k=.03),ell((0,0,.10),(.80,.80,.74)),k=.02); bowlf=disc((0,0,-.72),.42,.10,2,.03); bowlu=un(bowlb,bowlf,k=.04)
brim=disc((0,0,-.13),.80,.07,2,.03)
bigb=lambda p:fbody(p*np.array([.86,.80,.76]))/1.2
ffried=lambda p:fbody(p-np.array([0,0,.12]))
onb=un(ell((0,0,-.18),(.66,.66,.56)),cone((0,0,.24),(.03,0,.84),.24,.05),k=.20)
cabb=bump(ell((0,0,0),(.70,.70,.66)),lambda p:.03*np.sin(np.arctan2(p[:,1],p[:,0])*5+p[:,2]*4))
cabl=un(*[rot(ell((.52*np.cos(a),-.05+.52*np.sin(a),-.30),(.44,.40,.30)),'z',0) for a in np.linspace(-3.1,3.1,7)[:-1]],k=.05); cabl=cut(cabl,grow(ell((0,0,0),(.70,.70,.66)),-.02),k=.02)
beetb=un(ell((0,0,-.28),(.54,.54,.50)),cone((0,0,-.66),(.05,0,-1.06),.15,.02),k=.16)
bstem=[(.0,0,.72),(-.34,.02,.62),(.34,-.02,.62)]
hopc=lambda x,z,s:un(*[ell((x+s*.24*np.cos(a+i*.5)*(1-.16*i),s*.24*np.sin(a+i*.5)*(1-.16*i),z+s*(.36-.26*i)),(s*.21,s*.21,s*.20)) for i in range(4) for a in np.linspace(0,2*np.pi,6)[:-1]],k=.02)
hemps=[rot(ell((0,0,.52),(.115,.05,.50)),'y',a) for a in(-78,-50,-25,0,25,50,78)]
rollb=both(disc((0,0,0),.60,.40),lambda p:-(np.hypot(p[:,0],p[:,2])-.13),k=.02); rolln=un(*[both(lambda p,r=r:np.abs(np.hypot(p[:,0],p[:,2])-r)-.018,lambda p:np.abs(p[:,1]+.40)-.02) for r in(.24,.36,.48)],k=0)
crbs=[(-.52,-.2,-.52,.20),(-.12,-.35,-.58,.17),(.34,-.25,-.54,.22),(.66,0,-.60,.14),(-.30,.1,-.26,.21),(.12,.0,-.24,.19),(.44,.15,-.24,.15),(-.74,.1,-.62,.13),(.0,.05,.08,.17)]
ICONS={
 'Crumbs':[(un(*[rock((x,y,z),(r*1.15,r,r*.85),i) for i,(x,y,z,r) in enumerate(crbs) if i%3],k=0),'crumb'),(un(*[rock((x,y,z),(r*1.1,r,r*.9),i) for i,(x,y,z,r) in enumerate(crbs) if i%3==0],k=0),'crust')],
 'BigFish':[(bigb,'bigf'),(both(grow(bigb,.012),lambda p:p[:,2]+.14+.05*np.sin(p[:,0]*3),k=.02),'belly'),(fins,'red'),(un(ell((-.80,-.175,.09),(.08,.05,.08)),k=0),'cream'),(ell((-.81,-.215,.09),(.045,.02,.045)),'dark'),(un(rot(both(disc((-.10,0,.52),.24,.07,2,.01),lambda p:.0*p[:,0]-1),'y',-8),*[cone((-.10+x,-.02,.54),(-.10+x*1.3,-.02,.80),.075,.02) for x in(-.17,0,.17)],k=.02),'brass')],
 'FriedFish':[(disc((0,0,-.50),1.02,.06,2,.04),'cream'),(disc((0,0,-.44),.70,.05,2,.03),'bowl'),(ffried,'fried'),(lambda p:fins(p-np.array([0,0,.12])),'crust'),(un(*[both(grow(ffried,.014),lambda p,x=x:np.abs(p[:,0]-x+.35*p[:,2])-.045,k=.01) for x in(-.34,-.04,.26)],k=0),'crust'),(un(ell((.60,-.55,-.36),(.24,.13,.08)),ell((.40,-.68,-.36),(.20,.11,.08)),k=.02),'leaf')],
 'Soup':[(bowlu,'bowl'),(brim,'soup'),(un(ell((-.28,-.25,-.06),(.24,.16,.07)),ell((.28,.12,-.06),(.21,.15,.07)),k=0),'belly'),(un(*[ell((x,y,-.045),(.06,.05,.03)) for x,y in((.02,-.42),(.42,-.28),(-.45,.12),(.05,.10),(-.1,.42))],k=0),'leaf')],
 'Borscht':[(bowlu,'jug'),(brim,'borsch'),(un(ell((-.02,-.20,-.05),(.27,.23,.10)),k=0),'cream'),(un(*[ell((x,y,-.045),(.07,.05,.03)) for x,y in((.38,-.36),(.45,.10),(-.46,-.10),(-.28,.32),(.12,.40))],k=0),'leaf')],
 'Onion':[(onb,'onion'),(un(*[cone((x*.3,0,.72),(x,y,1.06),.05,.03) for x,y in((-.14,0),(.04,.05),(.20,-.03))],k=.01),'leaf'),(un(*[cone((x*.4,-.02,-.70),(x,-.03,-.92),.03,.012) for x in(-.18,-.06,.06,.18)],k=0),'cream')],
 'Cabbage':[(cabb,'cab'),(cabl,'cabd')],
 'Beet':[(beetb,'beet'),(un(*[tube([(0,0,.14),(x*.5,y,.42),(x,y,z-.1)],[.06,.05,.04]) for x,y,z in bstem],k=.02),'red'),(un(*[rot(ell((0,-.02,.78),(.20,.07,.32)),'y',a) for a in(-32,0,32)],k=0),'leaf')],
 'Hops':[(un(hopc(-.36,-.22,1.0),hopc(.40,-.36,.92),k=0),'hop'),(un(tube([(-.36,0,.30),(-.18,0,.66),(.05,0,.86)],[.04,.04,.04]),tube([(.40,0,.12),(.26,0,.56),(.05,0,.86)],[.04,.04,.04]),rot(ell((.42,0,.70),(.34,.06,.20)),'y',-10),k=.02),'leaf')],
 'Hemp':[(un(*[(lambda p,f=f:f(p-np.array([0,0,-.30]))) for f in hemps],k=.01),'leaf'),(tube([(0,0,-.95),(0,0,-.25)],[.055,.05]),'reed')],
 'Bandage':[(rollb,'cloth'),(rolln,'hide'),(both(box((.42,-.02,-.60),(.62,.38,.035),.02),lambda p:p[:,0]*0-1),'cloth'),(un(box((.72,-.02,-.56),(.17,.05,.03),.01),box((.72,-.02,-.56),(.05,.17,.03),.01),k=0),'red')],
 'Compost':[(un(rock((0,0,-.62),(.90,.66,.30),1),rock((-.10,0,-.32),(.58,.46,.32),2),rock((.02,0,-.05),(.32,.28,.22),4),k=.10),'soil'),(un(*[tube([(x,y,z),(x+dx,y-.06,z+dz)],[.03,.025]) for x,y,z,dx,dz in((-.6,-.50,-.45,.32,.10),(.15,-.55,-.42,.36,-.06),(-.15,-.45,-.15,.30,.12))],k=0),'grain'),(un(rot(ell((.30,-.05,.34),(.24,.06,.13)),'y',-24),rot(ell((-.24,-.05,.36),(.22,.06,.12)),'y',26),k=.03),'leaf')],
 'Fish':[(fbody,'scale'),(both(grow(fbody,.012),lambda p:p[:,2]+.10+.05*np.sin(p[:,0]*3),k=.02),'belly'),(fins,'fin'),(un(ell((-.68,-.150,.075),(.075,.045,.075)),k=0),'cream'),(ell((-.69,-.190,.075),(.042,.02,.042)),'dark')],
 'Rod':[(tube(rodl,[.060,.050,.036,.020]),'reed'),(tube([(-.95,0,-1.01),(-.52,0,-.52)],[.082,.074]),'dark'),(un(*[ell(c,(.052,.052,.052)) for c in((-.30,0,-.26),(.36,0,.44))],k=0),'bark'),(tube([(.90,0,.94),(.98,-.02,.30),(.86,-.03,-.42)],[.014,.013,.013]),'string'),(un(ell((.86,-.03,-.52),(.10,.10,.13)),k=0),'red')],
 'Float':[(floatb,'cream'),(both(grow(floatb,.012),lambda p:-(p[:,2]+.06),k=.01),'red'),(tube([(0,0,.30),(0,0,.98)],[.045,.030]),'dark')],
 'Comb':[(cbody,'wax'),(chon,'honey')],
 'Mead':[(jug,'jug'),(both(grow(jugb,.022),lambda p:np.abs(p[:,2]+.20)-.085,k=.01),'cream'),(un(ell((0,0,.74),(.40,.40,.15)),bump(loft([(.44,0,0,.36,.36),(.72,0,0,.33,.33)]),lambda p:.035*np.sin(np.arctan2(p[:,1],p[:,0])*9)),k=.05),'wax'),(both(grow(loft([(.44,0,0,.36,.36),(.72,0,0,.33,.33)]),.04),lambda p:np.abs(p[:,2]-.58)-.045,k=.01),'red'),(un(ell((-.10,-.66,-.20),(.13,.06,.075)),k=0),'honey')],
 'Beer':[(mug_,'wood'),(un(*[both(grow(mugb,.030),lambda p,z=z:np.abs(p[:,2]-z)-.055,k=.01) for z in(-.66,.10)],k=0),'coal2'),(un(*[ell((-.12+x,y,z),(r,r,r*.8)) for x,y,z,r in((-.28,-.12,.42,.30),(.10,-.26,.46,.31),(.30,.05,.44,.28),(-.05,.25,.44,.32),(-.02,-.02,.66,.33),(-.42,-.34,.22,.16),(-.44,-.36,.04,.10))],k=.07),'white')],
 'Candle':[(un(taper(-.40,0,-.95,.28,.17),taper(.02,-.14,-.95,.52,.17),taper(.42,.02,-.95,.10,.17),*[ell((x,y,z),(.05,.04,.13)) for x,y,z in((-.50,-.13,.02),(.12,-.28,.26),(.34,-.12,-.12))],k=.02),'tallow'),(un(*[tube([(x,y,z),(x+.01,y,z+.13)],[.022,.018]) for x,y,z in((-.40,0,.26),(.02,-.14,.50),(.42,.02,.08))],k=0),'dark'),(un(*[cone((x,y,z),(x+.02,y,z+.22),.085,.012) for x,y,z in((-.40,0,.42),(.02,-.14,.66),(.42,.02,.24))],k=0),'flame'),(un(*[tube([(-.62,-.05,z),(-.36,-.24,z),(.02,-.33,z),(.40,-.20,z),(.62,0,z)],[.05]*5) for z in(-.62,)],k=0),'red')],
 'Clay':[(un(cut(cut(cut(bump(rot(box((-.10,0,-.18),(.66,.50,.46),.20),'y',-7),lambda p:.045*np.sin(p[:,0]*3.9+1)*np.sin(p[:,1]*4.3)*np.sin(p[:,2]*4.6+.5)),ell((-.42,-.34,.36),(.115,.25,.17)),k=.05),ell((-.10,-.36,.41),(.115,.25,.17)),k=.05),ell((.22,-.34,.40),(.115,.25,.17)),k=.05),bump(ell((.66,-.30,-.50),(.30,.27,.23)),lambda p:.03*np.sin(p[:,0]*9)*np.sin(p[:,2]*8)),k=.03),'clay')],
 'Lime':[(cut(loft([(-.82,0,0,.50,.50),(.10,0,0,.66,.66)]),loft([(-.60,0,0,.42,.42),(.30,0,0,.62,.62)]),k=.02),'wood'),(un(*[both(grow(loft([(-.82,0,0,.50,.50),(.10,0,0,.66,.66)]),.035),lambda p,z=z:np.abs(p[:,2]-z)-.060,k=.01) for z in(-.62,-.12)],k=0),'coal2'),(bump(un(ell((0,0,.02),(.58,.58,.30)),ell((-.10,-.05,.28),(.32,.32,.24)),k=.12),lambda p:.02*np.sin(p[:,0]*17)*np.sin(p[:,1]*19)*np.sin(p[:,2]*15)),'white')],
 'Brick':[(un(brk(-.30,.02,-.52,4),brk(.46,.20,-.52,-6),k=0),'brick'),(brk(.02,.02,-.20,12),'brickpale'),(brk(.10,-.02,.12,-8),'brick')],
 'Steel':[(un(ingl((-.02,-.24,-.42),0),ingl((.02,.26,-.42),0),k=0),'blued'),(ingl((0,.0,-.12),0),'pale2')],
 'Nails':[(un(*[q for n_ in nl for q in n_],k=0),'iron')],
 'Oak':[(un(bump(disc((-.10,.05,-.26),.52,.86),lambda p:-.035*np.abs(np.sin(np.arctan2(p[:,2]+.26,p[:,0]+.10)*9))),k=0),'oakbark'),(disc((-.10,-.83,-.26),.45,.03),'oakcut'),(un(*[both(disc((-.10,-.865,-.26),r,.02),lambda p,r=r:-(np.hypot(p[:,0]+.10,p[:,2]+.26)-r+.045)) for r in(.34,.19)],k=0),'acorn'),(oakl((.36,-.95,.50),52,1.12),'leaf'),(un(ell((.66,-.98,.06),(.13,.13,.175)),ell((.40,-.99,-.02),(.12,.12,.16)),k=0),'acorn')],
 'Glass':[(pane,'glass'),(lat,'lead'),(fr,'wood')],
 'Pick':[(pickw,'wood'),(pickh,'iron')],
 'SteelPick':[(pickw,'dark'),(pickh,'blued'),(rot(box((0,0,.60),(.175,.150,.075),.03),'y',30),'brass')],
 'Saw':[(sawf,'wood'),(sawb,'steel'),(tube([(-.84,0,.52),(.84,0,.52)],[.028,.028]),'string'),(box((0,-.03,.27),(.035,.03,.29),.01),'hide')],
 'Sickle':[(sickw,'wood'),(sick,'steel'),(rot(tube([(-.252,0,-.36),(-.285,0,-.50)],[.112,.118]),'y',-8),'dark')],
 'SteelAxe':[(axew,'dark'),(axeh,'blued'),(rot(box((0,0,.55),(.19,.118,.085),.03),'y',30),'brass')],
 'a_Yes':[(tube([(-.62,0,.02),(-.20,0,-.44),(.66,0,.56)],[.145,.165,.145]),'jade')],
 'Food':[(un(ell((-.05,0,-.15),(.85,.50,.42)),k=0),'bread'),(un(*[rot(ell((x,-.16,.06),(.07,.34,.17)),'y',18) for x in(-.45,-.08,.30)],k=.0),'crust')],
 'Wood':[(un(*[l[0] for l in logs],k=0),'bark'),(un(*[l[1] for l in logs],k=0),'cut'),(un(*[l[2] for l in logs],k=0),'wood')],
 'Stone':[(un(rock((-.28,0,-.25),(.55,.48,.44),1),rock((.42,-.12,-.38),(.40,.38,.30),4),rock((.12,.1,.28),(.42,.38,.36),7),k=0),'stone')],
 'Ore':[(rock((0,0,-.05),(.80,.62,.66),2),'rock'),(un(*[rock(c,(r,)*3,3) for c,r in(((-.35,-.42,.12),.21),((.22,-.50,-.12),.24),((.05,-.35,.42),.19),((.55,-.25,.22),.17),((-.28,-.45,-.36),.17))],k=0),'ore')],
 'Coal':[(un(rock((-.32,0,-.28),(.50,.45,.42),3),rock((.40,-.1,-.32),(.45,.42,.38),5),k=0),'coal'),(rock((.05,-.05,.28),(.46,.42,.40),8),'coal2')],
 'Seeds':[(sack,'hide'),(un(*[ell((.24*np.cos(i*2.4)*np.sqrt(i/9),.22*np.sin(i*2.4)*np.sqrt(i/9),.64),(.10,.07,.07)) for i in range(10)],*[ell((x,-.7,-.80),(.11,.07,.07)) for x in(-.45,-.15,.35)],k=0),'grain'),(both(grow(sack,.03),lambda p:np.abs(p[:,2]-.36)-.05,k=.01),'dark')],
 'Grain':[(sst,'seed'),(sgr,'grain'),(ell((0,0,-.30),(.30,.20,.10)),'red')],
 'Board':[(un(*pl,k=0),'cut')],
 'Ingot':[(un(ingot((0,-.30,-.35),0),ingot((0,.32,-.35),0),k=0),'iron'),(ingot((0,0,.02),0),'steel')],
 'Axe':[(axew,'wood'),(axeh,'steel')],'Bow':[(bow,'wood'),(bstr,'string'),(rot(ell((.32,0,0),(.10,.10,.17)),'y',-25),'red')],
 'Sabre':[(sbl,'steel'),(sgu,'brass'),(sgr_,'dark')],'Musket':[(mst,'bark'),(mba,'iron'),(mbr,'brass')],
 'Arrow':[(un(*[a[0] for a in ar],k=0),'wood'),(un(*[a[1] for a in ar],k=0),'steel'),(un(*[a[2] for a in ar],k=0),'red')],
 'Hide':[(spread(.07),'hide'),(un(ell((0,-.06,-.05),(.38,.05,.42)),k=0),'fur')],
 'Leather':[(un(tube([(-.75,0,-.35),(.75,0,-.35)],[.30,.30]),tube([(-.72,.05,.18),(.72,.05,.18)],[.26,.26]),k=0),'leather'),(un(*[both(grow(un(tube([(-.75,0,-.35),(.75,0,-.35)],[.30,.30]),tube([(-.72,.05,.18),(.72,.05,.18)],[.26,.26]),k=0),.03),lambda p,x=x:np.abs(p[:,0]-x)-.05) for x in(-.4,.4)],k=0),'seed')],
 'Armour':[(cuir,'leather'),(hrow,'dark'),(studs,'brass')],
 'Bullet':[(un(*[ell(c,(.29,)*3) for c in((-.32,-.1,-.38),(.32,-.1,-.38),(0,.35,-.38),(0,.0,.08))],k=0),'lead')],
 'Powder':[(keg,'wood'),(un(hoop(-.55),hoop(.55),k=0),'coal2'),(ell((0,0,.82),(.36,.36,.10)),'powder')],
 'Saltpeter':[(crys([((-.05,0,-.7),(0,0,.80),.27),((-.2,0,-.6),(-.62,-.05,.30),.21),((.2,0,-.6),(.60,-.05,.42),.20),((.05,-.2,-.6),(.15,-.42,.05),.17)]),'pale'),(rock((0,0,-.70),(.60,.45,.20),2),'stone')],
 'Sulfur':[(crys([((0,0,-.6),(.10,0,.55),.30),((-.2,0,-.6),(-.55,-.1,.12),.26),((.2,0,-.6),(.58,-.1,.20),.24)]),'yellow'),(rock((0,0,-.65),(.68,.50,.24),2),'rock')],
 'Coin':[(un(coin((-.28,0,-.20),18),coin((.36,-.18,.12),-14),k=0),'brass'),(un(rot(both(disc((.36,-.27,.12),.36,.03,1),lambda p:-(np.hypot(p[:,0]-.36,p[:,2]-.12)-.28)),'z',-14),k=0),'crust')],
 'a_Talk':[(bub,'white'),(un(*[ell((x,-.28,.15),(.115,.08,.115)) for x in(-.38,0,.38)],k=0),'teal')],
 'a_Follow':[(boot,'leather'),(both(grow(boot,.05),lambda p:np.abs(p[:,2]-.66)-.12,k=.02),'hide'),(both(grow(boot,.03),lambda p:p[:,2]+.66,k=.01),'dark')],
 'a_Guard':[(sh,'teal'),(both(grow(sh,.03),lambda p:-(sh(p)+.0)-.0+0*p[:,0] if False else -(both(lambda q:np.hypot(np.abs(q[:,0])+.45,q[:,2]-.25)-1.06,lambda q:q[:,2]-.60-.10*np.cos(q[:,0]*3.3))(p))),'brass'),(ell((0,-.12,.10),(.17,.10,.17)),'brass')],
 'a_Sleep':[(moon,'night'),(un(star(.42,.42,.13),star(.70,-.05,.09),star(.30,-.10,.07),k=0),'white')],
 'a_Retreat':[(house,'cream'),(roof,'roof'),(box((0,-.50,-.46),(.17,.05,.31),.02),'dark')],
 'a_Heart':[(heart,'pink')],'a_Work':[(hamw,'wood'),(hamh,'steel')],
 'a_Field':[(spr,'leaf'),(rock((0,0,-.68),(.62,.45,.24),2),'leather')],
 'a_Berries':[(un(*berries,k=0),'red'),(un(rot(ell((.25,-.1,.52),(.34,.12,.17)),'y',-25),rot(ell((-.28,-.1,.50),(.34,.12,.17)),'y',25),k=.05),'leaf')],
 'a_Snare':[(trap,'hide'),(peg,'wood')],'a_Bag':[(pack,'leather'),(flap,'hide'),(un(box((0,-.50,.12),(.09,.05,.13),.02),k=0),'brass')],
 'a_Map':[(un(*[rot(box((0,0,0),(.31,.045,.74),.02),'z',a) if False else (lambda p,x=x,a=a:rot(box((0,0,0),(.33,.045,.74),.02),'z',a)(p-np.array([x,0,0]))) for x,a in((-.62,16),(0,-16),(.62,16))],k=.01),'cream'),(tube([(-.84,-.12,-.18),(-.45,-.16,-.34),(-.05,-.10,-.12),(.35,-.10,-.42),(.84,-.16,-.24)],[.07]*5),'teal'),(un(*[(lambda p,s=s:rot(box((0,0,0),(.24,.05,.06),.01),'y',45*s)(p-np.array([.60,-.12,.40]))) for s in(-1,1)],k=0),'red'),(un(cone((-.62,-.12,.12),(-.62,-.12,.52),.20,.02),cone((-.10,-.12,.18),(-.10,-.12,.54),.17,.02),k=0),'leaf')],
 'a_Flag':[(tube([(-.72,0,-1.0),(-.72,0,.98)],[.065,.05]),'wood'),(ell((-.72,0,1.0),(.10,.10,.11)),'brass'),(both(lambda p:np.abs(p[:,1]-.10*np.sin(p[:,0]*4.2))-.05,both(lambda p:np.abs(p[:,2]-.42+.06*np.sin(p[:,0]*2))-.46,lambda p:np.maximum(-.68-p[:,0],p[:,0]-.98+.42*np.clip(1-np.abs(p[:,2]-.42)/.46,0,1))),k=.03),'teal'),(both(lambda p:np.abs(p[:,1]-.10*np.sin(p[:,0]*4.2))-.085,lambda p:np.hypot(p[:,0]+.12,p[:,2]-.42)-.19,k=.02),'grain')],
 'a_Orders':[(scr,'cream'),(rolls_,'fur'),(ln,'leather')],'a_Market':[(stall,'red'),(stall2,'white'),(post,'wood')],
 'a_Quest':[(rot(box((0,0,0),(.86,.09,.60),.05),'y',-10),'cream'),(rot(un(tube([(-.80,-.10,.54),(0,-.12,-.10),(.80,-.10,.54)],[.045]*3),k=0),'y',-10),'seed'),(rot(disc((0,-.16,-.12),.25,.07),'y',-10),'red')],
 'a_Build':[(un(*[tube([(x,0,-.85),(x,0,.10)],[.09,.09]) for x in(-.62,.62)],tube([(-.62,0,-.80),(.62,0,-.80)],[.08,.08]),tube([(-.62,0,.08),(.62,0,.08)],[.08,.08]),tube([(-.62,0,-.75),(.55,0,.02)],[.06,.06]),k=0),'wood'),(un(tube([(-.92,0,.02),(0,0,.86)],[.10,.10]),tube([(.92,0,.02),(0,0,.86)],[.10,.10]),k=0),'cut')],
 'b_Storage':[(un(box((0,0,-.40),(.72,.52,.46),.04),k=0),'wood'),(un(*[tube([(-.76,-.54,z),(.76,-.54,z)],[.07,.07]) for z in(-.74,-.52,-.30,-.08)],k=0),'bark'),(un(tube([(-.98,0,-.02),(0,0,.80)],[.12,.12]),tube([(.98,0,-.02),(0,0,.80)],[.12,.12]),both(both(lambda p:np.abs(p[:,0])*.82+p[:,2]-.80,lambda p:-p[:,2]-.02),lambda p:np.abs(p[:,1])-.62),k=.02),'grain'),(box((0,-.62,-.52),(.20,.05,.32),.02),'dark')],
 'b_Oven':[(un(box((0,0,-.68),(.82,.62,.20),.06),k=0),'stone'),(both(ell((0,0,-.42),(.74,.62,.74)),lambda p:-p[:,2]-.52,k=.04),'cream'),(tube([(.30,.12,.10),(.30,.12,.92)],[.17,.15]),'cream'),(un(disc((.30,.12,.90),.20,.06,2),k=0),'roof'),(both(ell((-.08,-.56,-.40),(.32,.16,.32)),lambda p:-p[:,2]-.52,k=.02),'dark'),(ell((-.08,-.64,-.44),(.17,.08,.11)),'ore')],
 'b_Bench':[(box((0,0,.10),(.95,.46,.10),.03),'cut'),(un(*[box((x,y,-.42),(.09,.09,.44),.02) for x in(-.74,.74) for y in(-.30,.30)],box((0,0,-.55),(.74,.06,.06),.02),k=0),'wood'),(rot(box((.35,-.1,.30),(.34,.12,.10),.03),'y',0),'red'),(tube([(-.62,-.1,.26),(-.12,-.1,.26)],[.05,.05]),'wood'),(box((-.12,-.1,.30),(.08,.20,.10),.02),'steel')],
 'b_Bed':[(un(box((0,0,-.42),(.98,.50,.12),.03),box((-.98,0,-.18),(.07,.54,.46),.03),box((.98,0,-.32),(.07,.54,.32),.03),k=0),'wood'),(box((.14,0,-.22),(.80,.48,.14),.10),'teal'),(box((-.66,0,-.12),(.24,.38,.13),.10),'cream')],
 'b_Fence':[(un(*[tube([(x,0,-.85),(x,0,.62+.08*(i%2))],[.075,.06]) for i,x in enumerate((-.85,-.28,.28,.85))],k=0),'bark'),(un(*[tube([(-1.0+.0,.10*(-1)**i,z),(-.56,-.10*(-1)**i,z),(0,.10*(-1)**i,z),(.56,-.10*(-1)**i,z),(1.0,.10*(-1)**i,z)],[.075]*5) for i,z in enumerate((-.62,-.42,-.22,-.02,.18,.38))],k=0),'hide')],
 'a_Book':[(un(*[(lambda p,s=s:rot(box((s*.46,.07,0),(.47,.045,.66),.03),'z',s*-13)(p)) for s in(-1,1)],k=.02),'red'),(un(*[(lambda p,s=s:rot(box((s*.42,-.03,0),(.41,.075,.60),.05),'z',s*-13)(p)) for s in(-1,1)],k=.01),'cream'),(un(*[(lambda p,s=s,z=z:rot(box((s*.42,-.12,z),(.27,.02,.028),.008),'z',s*-13)(p)) for s in(-1,1) for z in(-.34,-.12,.10,.32)],k=0),'leather')],
 'a_Gear':[(gear,'steel')],'a_Sun':[(ell((0,0,0),(.48,.48,.48)),'grain'),(un(*[cone((.62*np.cos(t),0,.62*np.sin(t)),(.88*np.cos(t),0,.88*np.sin(t)),.085,.05) for t in np.linspace(0,2*np.pi,9)[:-1]],k=0),'brass')]}
sc=bpy.context.scene; sc.render.engine='BLENDER_EEVEE'; sc.render.film_transparent=True; sc.render.image_settings.color_mode='RGBA'; sc.view_settings.view_transform='Standard'
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.80,.84,.92,1); bg.inputs[1].default_value=.8
for e,r,c in((3.4,(48,0,-38),(1,.94,.84)),(1.3,(65,0,140),(.75,.85,1))):
    l=bpy.data.lights.new('s','SUN'); l.energy=e; l.color=c; l.angle=.3; o=bpy.data.objects.new('s',l); o.rotation_euler=[math.radians(a) for a in r]; sc.collection.objects.link(o)
from mathutils import Vector
cam=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',cam); sc.collection.objects.link(co); sc.camera=co
def shot(path,eye,to,size,ortho=None,lens=None):
    sc.render.resolution_x=sc.render.resolution_y=size; co.location=eye; co.rotation_euler=(Vector(to)-Vector(eye)).to_track_quat('-Z','Y').to_euler()
    cam.type='ORTHO' if ortho else 'PERSP'
    if ortho: cam.ortho_scale=ortho
    else: cam.lens=lens
    sc.render.filepath=path; bpy.ops.render.render(write_still=True)
for k,c in C.items(): 
    m=material('i_'+k,hexc(c),RAMP,.55 if k not in('steel','iron','brass','lead') else .32)
only=os.environ.get('ONLY','').split()
if os.environ.get('MODELS'): # the same shapes as light meshes for the hands
    for n,subs in ICONS.items():
        if n.startswith(('a_','b_')) or n=='Axe': continue
        if n=='Rod': subs=[q for q in subs if q[1] not in('string','red')]
        full=un(*[f for f,_ in subs],k=0); obs=[]
        for f,mat in subs:
            p,q=mesh(f,(-1.25,-1.15,-1.15),(1.25,1.15,1.15),.036); me=bpy.data.meshes.new(n); me.from_pydata(p.tolist(),[],q.tolist()); t=bpy.data.objects.new('t',me); sc.collection.objects.link(t)
            d=t.modifiers.new('d','DECIMATE'); d.ratio=min(1,(1500 if mat in('grain','bark','wood','hide','bread') else 700)/(2*len(q)))
            ev=t.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); p=np.array([v.co for v in ev.vertices]); T=[tuple(x.vertices) for x in ev.polygons]; bpy.data.objects.remove(t)
            nn=grad(f,p,.006); s=ao(full,p,nn,(.04,.10,.2,.3)); me=bpy.data.meshes.new(n); me.from_pydata(p.tolist(),[],T); me.materials.append(bpy.data.materials['i_'+mat]); me.polygons.foreach_set('use_smooth',[True]*len(T))
            l=me.uv_layers.new(name='UV'); ix=np.zeros(len(me.loops),int); me.loops.foreach_get('vertex_index',ix); l.data.foreach_set('uv',np.column_stack([np.full(len(p),.03),.06+.9*s])[ix].ravel().astype(np.float32)); me.update(); me.normals_split_custom_set_from_vertices(nn.tolist())
            o=bpy.data.objects.new(n,me); sc.collection.objects.link(o); obs.append(o)
        for o in bpy.context.selected_objects: o.select_set(False)
        for o in obs: o.select_set(True)
        bpy.context.view_layer.objects.active=obs[0]; bpy.ops.object.join(); o=bpy.context.view_layer.objects.active; o.name='Item_'+n; print('ITEM',n,len(o.data.polygons))
    for o in list(bpy.data.objects):
        if not o.name.startswith('Item_'): bpy.data.objects.remove(o)
    bpy.ops.export_scene.fbx(filepath='D:/CONCLUSION/Tools/Characters/out/HandItems.fbx',object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='OFF',path_mode='STRIP')
    import json; json.dump(C,open('D:/CONCLUSION/Tools/Characters/out/items.json','w')); ICONS={}; only=['none']
for n,subs in ICONS.items():
    if only and n not in only: continue
    full=un(*[f for f,_ in subs],k=0); obs=[]
    for f,mat in subs:
        p,q=mesh(f,(-1.25,-1.15,-1.15),(1.25,1.15,1.15),.030); me=bpy.data.meshes.new(n); me.from_pydata(p.tolist(),[],q.tolist()); me.materials.append(bpy.data.materials['i_'+mat])
        nn=grad(f,p,.006); s=ao(full,p,nn,(.04,.10,.2,.3)); me.polygons.foreach_set('use_smooth',[True]*len(q)); l=me.uv_layers.new(name='UV'); ix=np.zeros(len(me.loops),int); me.loops.foreach_get('vertex_index',ix)
        l.data.foreach_set('uv',np.column_stack([np.full(len(p),.03),.06+.9*s])[ix].ravel().astype(np.float32)); me.update(); me.normals_split_custom_set_from_vertices(nn.tolist())
        ob=bpy.data.objects.new(n,me); sc.collection.objects.link(ob); obs.append(ob)
    e=(-2.2,-6,2.6) if not n.startswith('a_') or n in('a_Retreat','a_Market','a_Bag') else (-1.2,-6,1.0)
    if n in('Wood','Board','Oak') : e=(-3.4,-5,3.2)
    if n=='Oak': e=(1.6,-6,1.9)
    if n in('Axe','Bow','Sabre','Musket','Arrow','Grain','Hide','Coin','a_Work','Nails','Pick','SteelPick','SteelAxe','Saw','Sickle','Glass','a_Yes','Mead','Comb','Candle','Fish','Rod','Float','BigFish','Onion','Beet','Hops','Hemp','Bandage'): e=(-.8,-6,.9)
    shot(IC+n+'.png',e,(0,0,-.05),160,2.35)
    for o in obs: bpy.data.objects.remove(o)
if not only or 'portraits' in only or any(n.startswith('p_') for n in only):
    import kin
    P.OUTFITS['Oksana']=dict(parts=kin.WOMEN['Oksana']['parts'],scale=.93,colors={**P.OUTFITS['Oksana']['colors'],**kin.WOMEN['Oksana']['colors']})
    import json
    FAR=json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'far.json')))  # looks of the foreign courts, read back from their outfits
    for n,o in {**P.OUTFITS,**({**kin.KIN,**kin.FOLK,**FAR} if any(x.startswith(('p_Kin','p_Folk')) for x in only) else {})}.items():
        if only and 'portraits' not in only and 'p_'+n not in only: continue
        for m in MATS+['Eye']:
            if m in bpy.data.materials: bpy.data.materials.remove(bpy.data.materials[m])
        for m in MATS: material(m,hexc({**dict(Wood='8A5F3A',Metal='99A2A6'),**o['colors']}[m]),RAMP)
        material('Eye',(1,1,1,1),iris(TEX+'Iris_'+o['colors']['Iris']+'.png',o['colors']['Iris']) if 'Iris' in o['colors'] else EYE,.25); gloss()
        obs=[build(q) for q in o['parts'].split()]
        shot(IC+'p_'+n+'.png',(-.42,-1.9,1.66),(0,0,1.635 if n!='Mykyta' else 1.665),256,None,128)
        for b in obs: bpy.data.objects.remove(b)
