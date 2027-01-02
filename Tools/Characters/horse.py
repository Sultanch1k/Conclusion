"""A saddle horse of the steppe. blender -b --factory-startup -P horse.py -- [view]   (writes out/Horse.fbx, horse.json)
Front looks to -Y, which is Unity +Z. Every moving part has its origin in the joint; joints go to horse.json."""
import sys,os; VIEW='view' in sys.argv; ICON='icon' in sys.argv
sys.argv=['x','--','none']; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from villager import *
import parts as P, json
PR=P.PARTS; PR.clear(); JOINT={}
def prop(n,at,*subs):
    at=V(*at); JOINT[n]=at.tolist()
    P.part(n,['Hips'],*[((lambda p,f=f:f(p+at)),m,tuple(V(*lo)-at),tuple(V(*hi)-at),v,t,None,None) for f,m,lo,hi,v,t in subs],slot='Prop')
def skin(f,y,z,sink=.004):
    x=np.linspace(0,.4,1600); return float(x[np.argmax(f(np.column_stack([x,np.full(1600,y),np.full(1600,z)]))>0)])-sink
B=lambda x,y0,y1,z0,z1:((-x,y0,z0),(x,y1,z1))
# ---------------------------------------------------------------- trunk with the saddle
br=un(ell((0,-.42,1.12),(.225,.33,.30)),ell((0,.02,1.09),(.250,.48,.275)),ell((0,.46,1.14),(.245,.31,.29)),ell((0,-.40,1.33),(.095,.26,.12)),ell((0,-.62,1.08),(.17,.17,.20)),k=.14)
# A woven blanket, the wooden saddle on it, the girth and the stirrups.
cloth=both(grow(br,.016),lambda p:np.maximum(np.abs(p[:,1]+.06)-.33,1.02+.02*np.sin(p[:,1]*30)-p[:,2]),k=.012)
band=both(grow(br,.021),lambda p:np.maximum(np.abs(np.abs(p[:,1]+.06)-.285)-.022,1.03-p[:,2]),k=.006)
seat=un(both(grow(br,.055),lambda p:np.maximum(np.abs(p[:,1]+.06)-.21,1.20-p[:,2]),k=.03),ell((0,-.25,1.475),(.075,.045,.085)),ell((0,.145,1.455),(.150,.045,.075)),k=.03)
girth=both(grow(br,.012),lambda p:np.abs(p[:,1]+.12)-.030,k=.006)
strap=mir(tube([(.262,-.10,1.22),(.295,-.11,1.02),(.300,-.11,.80)],[.012,.012,.012]))
iron=mir(lambda p:np.hypot(np.hypot(p[:,0]-.302,(p[:,2]-.735)*.95)-.062,p[:,1]+.11)-.011)
O=(0,0,1.10)
prop('Horse_Body',O,(br,'Horse',*B(.36,-.92,.86,.72,1.56),.020,3000))
prop('Tack_Cloth',O,(cloth,'Blanket',*B(.38,-.45,.33,.95,1.52),.015,900),(band,'BlanketEdge',*B(.38,-.45,.33,.95,1.52),.011,500))
prop('Tack_Girth',O,(girth,'LeatherDark',*B(.36,-.20,-.04,.72,1.5),.012,300))
prop('Tack_Saddle0',O,(seat,'Leather',*B(.36,-.36,.25,1.12,1.62),.012,900))
# A Cossack saddle: wooden tree with two high bows and a cushion. A Circassian one: narrow and steep, bound with silver.
flap=lambda w,z:both(grow(br,.050),lambda p:np.maximum(np.abs(p[:,1]+.06)-w,z-p[:,2]),k=.03)
bow=lambda y,z,r,h:both(lambda p:np.hypot(np.hypot(p[:,0],(p[:,2]-z)*r/h)-r,(p[:,1]-y))-.021,lambda p:z-.02-p[:,2],k=.01)
cush=ell((0,-.05,1.435),(.125,.175,.050))
prop('Tack_Saddle1',O,(un(flap(.23,1.12),k=0),'LeatherDark',*B(.38,-.36,.25,1.04,1.62),.012,800),(un(bow(-.245,1.42,.085,.17),bow(.150,1.42,.130,.13),k=0),'Wood',*B(.20,-.30,.21,1.36,1.66),.008,620),(cush,'BlanketEdge',*B(.16,-.26,.16,1.36,1.52),.010,300))
prop('Tack_Saddle2',O,(un(flap(.20,1.16),k=0),'LeatherDark',*B(.38,-.36,.25,1.04,1.62),.012,800),(un(cone((0,-.225,1.43),(0,-.265,1.625),.040,.026),ell((0,.150,1.50),(.125,.028,.100)),k=.01),'LeatherDark',*B(.20,-.32,.21,1.36,1.68),.008,500),(un(ell((0,-.268,1.635),(.036,.036,.022)),both(grow(ell((0,.150,1.50),(.125,.028,.100)),.006),lambda p:1.555-p[:,2],k=.004),both(grow(flap(.20,1.16),.006),lambda p:np.maximum(p[:,2]-1.20,-p[:,2]+1.165),k=.004),k=0),'Silver',*B(.38,-.34,.25,1.12,1.68),.008,700),(cush,'Leather',*B(.16,-.26,.16,1.36,1.52),.010,300))
prop('Tack_Stirrup0',O,(strap,'LeatherDark',*B(.36,-.16,-.06,.76,1.26),.007,220),(iron,'Iron',*B(.40,-.16,-.06,.65,.82),.006,240))
shoe_=mir(un(lambda p:np.hypot(np.hypot(p[:,0]-.302,(p[:,2]-.745)*.85)-.064,p[:,1]+.11)-.013,lambda p:np.maximum(np.maximum(np.abs(p[:,0]-.302)-.060,np.abs(p[:,1]+.11)-.085),np.abs(p[:,2]-.685)-.010),k=.008))
prop('Tack_Stirrup1',O,(strap,'LeatherDark',*B(.36,-.16,-.06,.76,1.26),.007,220),(shoe_,'Gold',*B(.40,-.22,0,.65,.85),.006,420))
# Two bags over the loins, tied to the saddle.
bag=mir(un(ell((.300,.335,1.120),(.085,.170,.165)),ell((.290,.335,1.035),(.088,.160,.110)),k=.05)); lid=mir(both(grow(lambda p:bag(p),.010),lambda p:np.maximum(1.135+.35*np.abs(p[:,1]-.335)*.6-p[:,2],0*p[:,2]-1),k=.006))
over=both(grow(br,.022),lambda p:np.maximum(np.abs(p[:,1]-.335)-.075,1.20-p[:,2]),k=.01); tie=mir(tube([(.395,.335,1.20),(.400,.335,1.09),(.385,.335,1.02)],[.011,.011,.011]))
prop('Tack_Bags',O,(bag,'Leather',*B(.44,.10,.56,.88,1.34),.013,900),(lid,'LeatherDark',*B(.44,.10,.56,.98,1.36),.011,560),(over,'LeatherDark',*B(.34,.22,.44,1.14,1.50),.012,300),(tie,'Gold',*B(.44,.28,.38,.98,1.24),.007,120))
# A long cloth of state to the knees, scalloped, with a wide border.
legs=un(ell((0,-.45,1.00),(.215,.17,.24)),ell((0,.50,1.03),(.240,.23,.27)),k=.05); out_=un(br,legs,k=.09)
hem=lambda p:.800+.026*np.abs(np.sin(p[:,1]*21)); cut_=lambda p:np.maximum(-.70-p[:,1],p[:,1]-.735)
fall=lambda p:np.where(p[:,2]<1.06,out_(np.column_stack([p[:,0],p[:,1],np.full(len(p),1.06)])),out_(p))
shell=lambda p:np.maximum(fall(p)-.030,-(fall(p)-.008))
long_=lambda p:np.maximum(np.maximum(shell(p),hem(p)-p[:,2]),np.maximum(cut_(p),.9-.9*(np.abs(p[:,0])*7+ (p[:,2]>1.2))))
edge=lambda p:np.maximum(np.maximum(np.maximum(fall(p)-.036,-(fall(p)-.004)),np.maximum(hem(p)-.008-p[:,2],p[:,2]-hem(p)-.052)),np.maximum(cut_(p)-.004,.9-.9*np.abs(p[:,0])*7))
prop('Tack_Long',O,(long_,'Blanket',*B(.44,-.74,.78,.76,1.60),.015,2400),(edge,'BlanketEdge',*B(.44,-.74,.78,.76,.92),.011,900))
# Arms on the haunch: a round badge on either side. The colour of the field and of the charge are set in the game.
px=skin(out_,.47,1.17,-.030)
prop('Tack_Crest',O,(mir(ell((px,.47,1.17),(.016,.112,.112))),'CrestField',*B(.44,.34,.60,1.04,1.30),.009,320),(mir(un(*[cone((px+.012,.47,1.17),(px+.010,.47+.082*math.sin(i*math.pi/4),1.17+.082*math.cos(i*math.pi/4)),.020,.006) for i in range(8)],k=.004)),'Gold',*B(.46,.38,.56,1.08,1.26),.007,320))
# War harness: boiled leather, and steel plates on a strap for the chest and the croup.
chest=both(grow(un(br,ell((0,-.56,1.17),(.185,.20,.21)),k=.07),.022),lambda p:np.maximum(np.maximum(p[:,1]+.47,.84-p[:,2]),p[:,2]-1.27),k=.02)
rump=both(grow(br,.024),lambda p:np.maximum(np.maximum(.36-p[:,1],p[:,1]-.72),1.10-p[:,2]),k=.02)
rows=lambda f:lambda p:f(p)+.011*np.modf(p[:,2]/.105+9)[0]
prop('Tack_Arms0',O,(rows(chest),'Leather',*B(.34,-.95,-.42,.80,1.32),.013,900),(rows(rump),'Leather',*B(.36,.32,.80,1.06,1.52),.014,800))
rim=lambda f,q,w:both(grow(f,.008),lambda p:np.abs(q(p))-w,k=.004)
prop('Tack_Arms1',O,(rows(chest),'Silver',*B(.34,-.95,-.42,.80,1.32),.013,900),(rows(rump),'Silver',*B(.36,.32,.80,1.06,1.52),.014,800),(un(rim(chest,lambda p:p[:,2]-.855,.013),rim(chest,lambda p:p[:,2]-1.255,.013),rim(rump,lambda p:p[:,2]-1.115,.013),k=0),'Gold',*B(.38,-.97,.80,.80,1.32),.010,900))
# Gilding: a breast strap and a crupper with round plates.
bs=both(grow(un(br,ell((0,-.56,1.17),(.185,.20,.21)),k=.07),.014),lambda p:np.maximum(np.abs(p[:,2]-1.10-.22*(p[:,1]+.70))-.019,p[:,1]+.30),k=.005); cr=both(grow(br,.014),lambda p:np.maximum(np.abs(p[:,2]-1.20+.16*(p[:,1]-.30))-.016,.24-p[:,1]),k=.005)
fb=un(br,ell((0,-.56,1.17),(.185,.20,.21)),k=.07)
def studs():
    s=[ell((0,-.800,1.085),(.046,.022,.052))]
    for y in(-.68,-.55,-.42): z=1.10+.22*(y+.70); x=skin(fb,y,z,-.016); s.append(mir(ell((x,y,z),(.016,.026,.026))))
    for y in(.34,.48,.62): z=1.20-.16*(y-.30); x=skin(br,y,z,-.016); s.append(mir(ell((x,y,z),(.016,.026,.026))))
    return un(*s,k=0)
prop('Tack_Gilt',O,(un(bs,cr,k=0),'LeatherDark',*B(.36,-.95,.86,.96,1.30),.010,900),(studs(),'Gold',*B(.36,-.88,.70,1.02,1.28),.007,900))
# ---------------------------------------------------------------- neck and head in one piece
nk=un(cone((0,-.56,1.17),(0,-.88,1.62),.185,.105),ell((0,-.60,1.13),(.17,.17,.21)),cone((0,-.52,1.30),(0,-.80,1.62),.095,.075),k=.09)
sk=un(ell((0,-.955,1.690),(.092,.145,.105)),mir(ell((.040,-.95,1.645),(.058,.105,.080))),cone((0,-1.02,1.670),(0,-1.300,1.470),.080,.056),ell((0,-1.315,1.455),(.060,.062,.058)),k=.055)
hd=un(nk,sk,k=.06); ex=skin(hd,-1.035,1.708,-.003)
def mane(p):
    y=p[:,1]; top=np.interp(y,[-.98,-.90,-.80,-.70,-.60,-.48,-.40],[1.800,1.800,1.765,1.665,1.545,1.440,1.40]); s=np.abs(np.modf((y*.8+p[:,2]*.6+4)/.050)[0]-.5)*2
    # It falls to the right side of the neck.
    side=np.clip(top-p[:,2],0,.3); c=np.interp(side,[0,.05,.3],[0,.055,.150])
    return np.maximum(np.maximum(p[:,2]-top-.012*(1-s),top-p[:,2]-.23-.03*np.sin(y*46)),np.abs(p[:,0]-c)-.026-.012*s)*.55
strap_=lambda q,w:both(grow(hd,.008),lambda p:np.abs(q(p))-w,k=.004)
nose=strap_(lambda p:(p[:,1]+1.185)*.80+(p[:,2]-1.555)*.58,.013); cheek=strap_(lambda p:np.maximum(np.abs(p[:,2]-1.62-.62*(p[:,1]+1.02))-.0,-1.175-p[:,1])*1.,.012); brow=strap_(lambda p:np.where(p[:,2]>1.60,(p[:,1]+.915)*.95-(p[:,2]-1.70)*.25,1.),.013)
ear=mir(un(both(cone((.058,-.895,1.775),(.078,-.905,1.905),.036,.006),lambda p:-(ell((.070,-.945,1.850),(.018,.026,.055))(p)),k=.006),k=0))
blaze=both(grow(hd,.004),lambda p:np.maximum(np.maximum(np.abs(p[:,0])-.020-.012*np.sin(p[:,2]*22),1.50+.0*p[:,2]-p[:,2]),p[:,1]*.62+p[:,2]*-.78+1.965),k=.006)
rein=mir(tube([(.070,-1.245,1.475),(.135,-.95,1.40),(.155,-.62,1.44),(.070,-.36,1.555),(0,-.30,1.575)],[.0085]*5))
prop('Horse_Head',(0,-.56,1.22),(hd,'Horse',*B(.24,-1.42,-.34,.88,1.86),.0145,2600),(ear,'Horse',*B(.14,-.98,-.84,1.72,1.93),.007,360),(blaze,'HorsePale',*B(.08,-1.40,-1.0,1.44,1.80),.008,220),(both(grow(hd,.003),lambda p:p[:,1]+1.285,k=.01),'Muzzle',*B(.10,-1.40,-1.24,1.36,1.54),.008,240),
 (mir(ell((.026,-1.365,1.475),(.012,.013,.015))),'EyeDark',*B(.06,-1.39,-1.33,1.44,1.51),.005,80),(mir(ell((ex,-1.035,1.708),(.013,.022,.021))),'EyeDark',*B(.13,-1.08,-1.0,1.67,1.75),.005,140))
N=(0,-.56,1.22); lock=ell((.012,-1.02,1.775),(.036,.085,.040)); crest_=lambda y:np.interp(y,[-.98,-.90,-.80,-.70,-.60,-.48,-.40],[1.800,1.800,1.765,1.665,1.545,1.440,1.40])
prop('Mane_0',N,(mane,'Mane',*B(.24,-1.02,-.36,1.14,1.84),.011,1100),(lock,'Mane',*B(.08,-1.14,-.90,1.70,1.85),.010,160))
# Cut short and standing, as for war.
prop('Mane_1',N,(lambda p:np.maximum(np.maximum(p[:,2]-crest_(p[:,1])-.052-.010*np.abs(np.sin(p[:,1]*70)),crest_(p[:,1])-.05-p[:,2]),np.maximum(np.abs(p[:,0])-.022,np.maximum(p[:,1]+.42,-1.0-p[:,1])))*.7,'Mane',*B(.06,-1.03,-.38,1.34,1.90),.010,700))
# Long, in waves, on both sides of the neck.
def flow(p):
    y=p[:,1]; top=crest_(y); x=np.abs(p[:,0]); side=np.clip(top-p[:,2],0,.5); c=np.interp(side,[0,.05,.25,.5],[0,.060,.165,.215]); w=.5+.5*np.sin((y*1.0+p[:,2]*.55)*64+np.sin(p[:,2]*17)*1.6)
    return np.maximum(np.maximum(p[:,2]-top-.018-.010*w,top-p[:,2]-.31-.05*np.sin(y*24+1)-.03*w),np.abs(x-c)-.020-.014*w)*.5
prop('Mane_2',N,(lambda p:np.maximum(flow(p),np.maximum(p[:,1]+.37,-1.0-p[:,1])),'Mane',*B(.28,-1.03,-.34,.94,1.86),.0115,1700),(un(ell((.010,-1.03,1.77),(.040,.095,.042)),cone((.018,-1.06,1.76),(.030,-1.17,1.60),.030,.012),k=.03),'Mane',*B(.09,-1.22,-.90,1.56,1.85),.009,260))
# Plaits with golden ties.
ys=[-.90,-.80,-.70,-.60,-.50]
plait=lambda y:tube([(0,y,crest_(y)+.004),(.095,y+.005,crest_(y)-.045),(.150,y+.010,crest_(y)-.15),(.168,y+.012,crest_(y)-.27)],[.030,.030,.026,.014])
ties=un(*[ell((.160,y+.011,crest_(y)-.205),(.026,.026,.014)) for y in ys],*[ell((.030,y,crest_(y)+.018),(.024,.024,.020)) for y in ys],k=0)
prop('Mane_3',N,(un(*[plait(y) for y in ys],tube([(0,-.94,1.80),(0,-.80,1.772),(0,-.70,1.672),(0,-.60,1.552),(0,-.44,1.425)],[.024,.026,.026,.026,.020]),lock,k=.012),'Mane',*B(.22,-1.14,-.38,1.06,1.86),.010,1500),(ties,'Gold',*B(.20,-.94,-.44,1.18,1.84),.008,500))
prop('Tack_Bridle0',N,(nose,'LeatherDark',*B(.12,-1.27,-1.05,1.40,1.66),.007,260),(brow,'LeatherDark',*B(.14,-1.0,-.84,1.56,1.84),.007,300))
jaw_=mir(tube([(.088,-.930,1.765),(.100,-.985,1.640),(.082,-1.120,1.555),(.074,-1.200,1.500)],[.010]*4)); disc=mir(un(ell((.094,-.945,1.735),(.014,.024,.024)),ell((.080,-1.190,1.508),(.014,.022,.022)),k=0))
prop('Tack_Bridle1',N,(un(nose,brow,jaw_,k=0),'LeatherDark',*B(.14,-1.27,-.84,1.40,1.84),.0065,760),(un(disc,ell((0,-1.040,1.772),(.022,.024,.022)),k=0),'Gold',*B(.13,-1.24,-.90,1.46,1.82),.006,300))
face_=both(grow(hd,.014),lambda p:np.maximum(np.maximum(p[:,1]*.62+p[:,2]*-.78+2.03,-1.275-p[:,1]),p[:,1]+.915),k=.008); hole=mir(cone((ex-.02,-1.035,1.708),(ex+.05,-1.035,1.708),.034,.036))
prop('Tack_Face',N,(cut(face_,hole,k=.004),'Silver',*B(.16,-1.32,-.86,1.44,1.86),.008,760),(un(ell((0,-1.070,1.775),(.030,.034,.030)),both(grow(face_,.005),lambda p:np.abs(p[:,0])-.010,k=.003),k=0),'Gold',*B(.06,-1.32,-.86,1.44,1.86),.007,360))
top=(0,-.985,1.800)
def feather(a,l,w): # an ostrich feather: a stem that bends back and a soft fan of barbs
    q=[V(*top)+V(math.sin(a)*.30*s*l,(.18*s+.75*s**3)*l,(1.25*s-.55*s**3)*l) for s in(0,.25,.5,.75,1)]
    return un(tube([tuple(x) for x in q],[.008,w*.7,w*1.15,w*1.05,w*.45]),ell(tuple(q[4]+V(0,.012,-.016)),(w*.8,w*.9,w*.9)),k=.03)
socket=ell(top,(.022,.022,.030))
prop('Tack_Plume0',N,(feather(0,.20,.026),'Plume',*B(.10,-1.06,-.66,1.78,2.12),.008,320),(socket,'Gold',*B(.05,-1.04,-.94,1.75,1.85),.006,100))
prop('Tack_Plume1',N,(un(feather(-1.2,.24,.030),feather(1.2,.24,.030),feather(0,.32,.038),k=.008),'Plume',*B(.20,-1.08,-.56,1.78,2.24),.009,800),(socket,'Gold',*B(.05,-1.04,-.94,1.75,1.85),.006,100))
prop('Tail_0',(0,.72,1.24),(un(tube([(0,.70,1.26),(0,.82,1.22),(0,.90,1.02),(0,.90,.78),(0,.87,.55)],[.030,.052,.070,.066,.018]),k=0),'Mane',*B(.12,.62,1.02,.48,1.34),.013,520))
T=(0,.72,1.24)
prop('Tail_1',T,(lambda p:un(tube([(0,.70,1.26),(0,.84,1.25),(0,.96,1.08),(0,.99,.80),(0,.97,.48),(0,.93,.20)],[.032,.056,.082,.094,.078,.016]),k=0)(p)+.010*np.sin(p[:,0]*95+p[:,2]*9),'Mane',*B(.16,.62,1.14,.14,1.36),.013,900))
# Tied up in a knot, so that nobody catches it.
prop('Tail_2',T,(un(tube([(0,.70,1.26),(0,.82,1.23),(0,.89,1.10),(0,.90,.98)],[.030,.050,.058,.040]),ell((0,.895,.93),(.070,.066,.075)),k=.02),'Mane',*B(.12,.62,1.02,.80,1.34),.012,420),(ell((0,.895,1.005),(.056,.054,.018)),'Ribbon',*B(.10,.80,1.0,.96,1.05),.008,140))
# ---------------------------------------------------------------- block 69: the one horse that shied at its own shadow. A full sun on dark red, the head of a bull on the chest, a meander on the bridle, a star.
SC=(.255,1.110); sunlow=.845; sc_=lambda p:np.maximum(np.maximum(-.36-p[:,1],p[:,1]-.60),sunlow-p[:,2])
suncloth=lambda p:np.maximum(np.maximum(fall(p)-.030,-(fall(p)+.022)),sc_(p))
sunrim=lambda p:np.maximum(np.maximum(np.maximum(fall(p)-.036,-(fall(p)-.004)),sc_(p)-.003),-(sc_(p)+.030))
def sun(p):
    y,z=p[:,1]-SC[0],p[:,2]-SC[1]; r=np.hypot(y,z); a=np.arctan2(z,y)/(2*np.pi)*16; off=np.abs(a-np.round(a))*2*np.pi/16*r; long=np.where(np.round(a).astype(int)%2==0,.270,.215)
    ray=np.maximum(off-.0200*np.clip(1-(r-.060)/(long-.060),0,1)*np.clip(.55+r*6,0,1),np.maximum(.062-r,r-long)); return np.maximum(np.maximum(np.minimum(r-.058,ray),np.maximum(fall(p)-.042,-(fall(p)-.010))),.12-np.abs(p[:,0]))
prop('Tack_Sun',O,(suncloth,'SunCloth',*B(.44,-.40,.64,.80,1.60),.014,1900),(sunrim,'Gold',*B(.44,-.40,.64,.80,1.60),.009,1500),(sun,'Gold',*B(.46,-.04,.55,.82,1.40),.0062,4200))
bq=V(0,-.845,1.085); BH=lambda x,y,z:tuple(bq+V(x,y,z))
bull=un(ell(BH(0,.004,.030),(.046,.030,.040)),cone(BH(0,-.004,.020),BH(0,-.022,-.052),.036,.024),ell(BH(0,-.026,-.060),(.028,.020,.017)),mir(ell(BH(.060,.006,.026),(.024,.010,.013))),mir(tube([BH(.030,.002,.060),BH(.074,-.002,.070),BH(.098,-.010,.104),BH(.088,-.018,.140)],[.016,.015,.011,.004])),mir(ell(BH(.026,-.022,.022),(.008,.009,.007))),k=.010)
under=both(grow(un(br,ell((0,-.56,1.17),(.185,.20,.21)),k=.07),.014),lambda p:np.maximum(np.maximum(np.abs(p[:,0])-.020,p[:,2]-1.06),p[:,1]+.16),k=.005)
prop('Tack_Bull',O,(un(bs,under,k=0),'LeatherDark',*B(.36,-.95,-.10,.72,1.30),.010,900),(bull,'Gold',*B(.13,-.91,-.78,.98,1.25),.0052,1500))
mv=lambda q,w,L:lambda p:(lambda u,v:np.minimum(np.abs(np.abs(v)-w)-.0022,np.minimum(np.maximum(np.abs(np.abs(np.mod(u/L,1)-.5)*L-L*.27)-.0024,np.abs(v)-w*.9),np.abs(np.hypot(0*v,v-w*.15)-.0)-.0020+np.where(np.abs(np.mod(u/L,1)-.5)*L<L*.20,0,1))))(p[:,0]+p[:,2]*.9,q(p))
nq=lambda p:(p[:,1]+1.185)*.80+(p[:,2]-1.555)*.58; bq2=lambda p:np.where(p[:,2]>1.60,(p[:,1]+.915)*.95-(p[:,2]-1.70)*.25,1.)
nose2=strap_(nq,.019); brow2=strap_(bq2,.017); gilt2=un(both(grow(hd,.0125),mv(nq,.014,.040),k=0),both(grow(hd,.0125),mv(bq2,.012,.040),k=0),disc,k=0)
prop('Tack_Bridle2',N,(un(nose2,brow2,jaw_,k=0),'LeatherDark',*B(.14,-1.27,-.84,1.40,1.84),.0065,820),(gilt2,'Gold',*B(.14,-1.27,-.84,1.40,1.84),.0036,3000))
def star_(p):
    c=V(0,-1.065,1.760); q=p-c; u=q[:,0]; v=q[:,1]*.78+q[:,2]*.62; r=np.hypot(u,v); a=np.arctan2(u,v)/(2*np.pi)*5; t=np.abs(a-np.round(a))*2; return np.maximum(np.maximum(hd(p)-.005,-(hd(p)+.004)),r-(.050*(1-t)**1.6+.016))
prop('Face_Star',N,(star_,'HorsePale',*B(.07,-1.16,-.97,1.68,1.84),.0036,520))
def wild(p):
    q=p.copy(); drop=np.clip(crest_(q[:,1])-q[:,2],0,.7); q[:,1]=q[:,1]-drop*.62-.05*np.sin(drop*11)*drop*3; y=q[:,1]; top=crest_(y); x=np.abs(q[:,0]); side=np.clip(top-q[:,2],0,.62); c=np.interp(side,[0,.05,.25,.6],[0,.064,.175,.245]); w=.5+.5*np.sin((y+q[:,2]*.25)*60+np.sin(q[:,2]*13)*1.9)
    return np.maximum(np.maximum(np.maximum(q[:,2]-top-.030-.014*w,top-q[:,2]-.43-.08*np.sin(y*21+1)-.05*w),np.abs(x-c)-.024-.017*w),np.maximum(y+.35,-1.0-y))*.42
prop('Mane_4',N,(wild,'Mane',*B(.32,-1.03,.10,.74,1.88),.0115,2400),(un(ell((.014,-.98,1.79),(.036,.060,.036)),cone((.030,-1.01,1.78),(.085,-1.08,1.64),.022,.008),k=.02),'Mane',*B(.12,-1.20,-.90,1.56,1.85),.009,260))
# ---------------------------------------------------------------- legs
hoof=lambda y:both(cone((0,y-.030,.0),(0,y-.004,.105),.066,.046),lambda p:-p[:,2]+.003,k=.008)
prop('Horse_Fore',(0,-.46,1.00),(un(ell((0,-.45,1.00),(.085,.150,.215)),cone((0,-.46,.90),(0,-.47,.58),.076,.046),k=.07),'Horse',*B(.14,-.66,-.24,.50,1.24),.014,640))
prop('Horse_ForeShin',(0,-.47,.58),(un(ell((0,-.475,.57),(.047,.052,.060)),tube([(0,-.47,.56),(0,-.465,.36),(0,-.465,.20),(0,-.490,.10)],[.040,.031,.038,.036]),k=.02),'HorseLeg',*B(.08,-.58,-.38,.06,.65),.009,480),(hoof(-.50),'Hoof',*B(.10,-.62,-.40,-.01,.12),.009,240))
prop('Horse_Hind',(0,.50,1.04),(un(ell((0,.50,1.03),(.105,.215,.250)),cone((0,.50,.88),(0,.66,.60),.100,.050),k=.09),'Horse',*B(.16,.22,.80,.52,1.32),.015,700))
prop('Horse_HindShin',(0,.66,.61),(un(tube([(0,.645,.63),(0,.675,.585),(0,.640,.38),(0,.605,.20),(0,.580,.10)],[.044,.048,.034,.040,.036]),k=.02),'HorseLeg',*B(.08,.50,.76,.06,.70),.009,480),(hoof(.575),'Hoof',*B(.10,.45,.68,-.01,.12),.009,240))
fringe=lambda y:lambda p:(np.hypot(p[:,0],p[:,1]-y)-np.interp(p[:,2],[.035,.07,.16,.27,.30],[.070,.080,.060,.043,.034])-.007*np.sin(np.arctan2(p[:,0],p[:,1]-y)*9))*.6
slab=lambda f,a,b:lambda p:np.maximum(f(p),np.maximum(a-p[:,2],p[:,2]-b))
fs=un(tube([(0,-.47,.56),(0,-.465,.36),(0,-.465,.20),(0,-.490,.10)],[.040,.031,.038,.036]),k=0); hs=un(tube([(0,.645,.63),(0,.675,.585),(0,.640,.38),(0,.605,.20),(0,.580,.10)],[.044,.048,.034,.040,.036]),k=0)
prop('Fringe_Fore',(0,-.47,.58),(slab(fringe(-.482),.04,.29),'Mane',*B(.13,-.62,-.35,.02,.32),.010,500)); prop('Fringe_Hind',(0,.66,.61),(slab(fringe(.590),.04,.29),'Mane',*B(.13,.46,.72,.02,.32),.010,500))
prop('Sock_Fore',(0,-.47,.58),(slab(grow(fs,.004),.095,.30),'HorsePale',*B(.08,-.56,-.40,.08,.32),.009,220)); prop('Sock_Hind',(0,.66,.61),(slab(grow(hs,.004),.095,.30),'HorsePale',*B(.08,.50,.74,.08,.32),.009,220))
COLORS=dict(Gold='D9A63A',SunCloth='7A1830',Silver='A9B0B8',Wood='8A5F3A',Plume='C93A32',Ribbon='C93A32',CrestField='2F5FA8',Horse='8A5230',HorseLeg='4A2F20',HorsePale='EFE3CF',Muzzle='5A3B2C',Mane='2E2019',EyeDark='17120F',Hoof='2B2320',Blanket='9C2F2A',BlanketEdge='E0B24A',Leather='7A4A28',LeatherDark='4B2D1B',Iron='8C9096')
for m,c in COLORS.items(): material(m,hexc(c),RAMP)
for x in [x for x in bpy.data.objects]: bpy.data.objects.remove(x)
obs={n:build(n) for n in PR}
for b in obs.values(): b.vertex_groups.clear()
print('TRIS',sum(len(b.data.polygons) for b in obs.values()))
if VIEW:
    shown=[]; want=os.environ.get('SET','Cloth Girth Saddle0 Stirrup0 Bridle0 Mane_0 Tail_0').split()
    for n,b in obs.items():
        j=JOINT[n]; sx=0
        if not n.startswith('Horse_') and n.replace('Tack_','') not in want: b.hide_render=True; continue
        if 'Fore' in n or 'Hind' in n:
            w=.125 if 'Fore' in n else .13
            c=b.copy(); bpy.context.scene.collection.objects.link(c); c.location=(-w,j[1],j[2]); sx=w; shown.append(c)
        b.location=(sx,j[1],j[2]); shown.append(b)
    stage(shown,{'side':((4.9,-.6,1.5),(0,-.2,.95),50),'front':((2.4,-3.9,1.9),(0,-.2,1.0),50)},'v-Horse-'+os.environ.get('TAG','')+'-'); sys.exit()
if ICON: # head and neck for the belt and the backpack
    from mathutils import Vector
    sc=bpy.context.scene; sc.render.engine='BLENDER_EEVEE'; sc.render.film_transparent=True; sc.render.image_settings.color_mode='RGBA'; sc.view_settings.view_transform='Standard'; sc.render.resolution_x=sc.render.resolution_y=160
    w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.80,.84,.92,1); bg.inputs[1].default_value=.8
    for e,r,c in((3.4,(48,0,-38),(1,.94,.84)),(1.3,(65,0,140),(.75,.85,1))):
        l=bpy.data.lights.new('s','SUN'); l.energy=e; l.color=c; l.angle=.3; o=bpy.data.objects.new('s',l); o.rotation_euler=[math.radians(a) for a in r]; sc.collection.objects.link(o)
    for n,b in obs.items():
        b.location=JOINT[n]; b.hide_render=n not in('Horse_Head','Mane_0','Tack_Bridle0')
    cam=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',cam); sc.collection.objects.link(co); sc.camera=co; cam.type='ORTHO'; cam.ortho_scale=1.12
    co.location=(-5.2,-3.2,2.5); co.rotation_euler=(Vector((0,-.88,1.46))-Vector(co.location)).to_track_quat('-Z','Y').to_euler()
    os.makedirs(TEX+'icons',exist_ok=True); sc.render.filepath=TEX+'icons/Horse.png'; bpy.ops.render.render(write_still=True); sys.exit()
bpy.ops.export_scene.fbx(filepath=TEX+'Horse.fbx',object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='OFF',bake_anim=False,path_mode='STRIP',bake_space_transform=True)
json.dump(dict(colors=COLORS,joints=JOINT),open(TEX+'horse.json','w'),indent=1); print('PART done')
