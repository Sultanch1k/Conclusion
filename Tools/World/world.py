"""The lands around the hamlet. python world.py   (any Python with numpy, the one of Blender is enough)
Writes out/: height.raw (R16), splat0.png, splat1.png, layer_*.png, woods.bytes, world.json, map.png and preview.png.
One unit is a metre, x to the east, z to the north, the hamlet stays in the middle. Everything here is [ПРОПОЗИЦІЯ] and is changed by numbers."""
import os,json,math,zlib,struct
import numpy as np
HERE=os.environ.get('WORLD_HERE') or os.path.dirname(os.path.abspath(__file__)); OUT=os.environ.get('WORLD_OUT') or os.path.join(HERE,'out'); os.makedirs(OUT,exist_ok=True)
HALF=400.; OLD=200.; RIM=40.; FULL=2*(HALF+RIM)      # where people walk, the hills around it, the whole ground
HRES=2049; SRES=2048; LOW,HIGH=-4.,28.     # height map, paint, range of heights
WATER=-.28
rng=np.random.default_rng(1648)

# ------------------------------------------------------------------ the plan
ROADS={ # name: (half width, points)
 'Західний шлях':(1.7,[(-17,3),(-30,3.4),(-46,1),(-66,-6),(-92,-2),(-118,8),(-150,3),(-182,10),(-214,8),(-246,12),(-276,7),(-298,6),(-320,6)]),
 'Східний шлях':(1.7,[(16.6,3),(30,3.6),(48,8),(70,13),(87,12),(102,12),(122,17),(150,14),(182,20),(214,18),(246,24),(276,23),(300,24),(318,24)]),
 'Північний шлях':(1.5,[(-19,3.2),(-21.6,14),(-20,30),(-11,50),(-7,78),(-15,108),(-6,140),(2,172),(0,214),(4,246),(1,274),(0,294),(0,318)]),
 'Південний шлях':(1.6,[(16.8,-16),(20.5,-24),(21,-38),(15,-60),(17,-88),(27,-116),(20,-150),(26,-182),(24,-214),(28,-246),(23,-276),(22,-296),(22,-316)]),
 'Дорога до броду':(1.2,[(15.4,-66),(36,-74),(62,-78),(84,-79),(106,-80),(126,-76),(146,-66)]),
 'Дорога до каменоломні':(1.2,[(120,16.6),(126,34),(131,56),(134,80),(133,104)]),
 'Стежка до озера':(.9,[(-14.6,106),(-32,112),(-52,112),(-70,106)]),
 'Лісовий шлях':(1.2,[(3,250),(-40,262),(-96,250),(-150,268),(-214,256),(-270,262),(-286,214),(-272,150),(-286,84),(-272,8)]),
 'Степовий шлях':(1.2,[(27,-250),(-20,-262),(-80,-250),(-140,-272),(-200,-262),(-262,-268),(-284,-214),(-270,-140),(-284,-70),(-270,6)]),
 'Дорога до руїн':(1.2,[(262,23),(272,-30),(262,-90),(276,-150),(268,-214),(284,-262)]),
 'Дорога до рудні':(1.2,[(258,24),(268,76),(258,134),(274,190),(262,246),(256,268)]),
 'Дорога до діброви':(1.,[(-66,-6),(-72,-26),(-78,-48),(-96,-74),(-118,-92)]),
}
RIVER=[(150,446),(138,404),(148,360),(134,318),(140,280),(128,246),(118,205),(104,168),(100,132),(108,98),(101,62),(94,34),(94.5,10),(101,-18),(107,-46),(97,-80),(99,-112),(114,-142),(110,-176),(98,-210),(102,-246),(114,-286),(104,-326),(116,-366),(106,-404),(112,-446)]
BRIDGE=(94.5,12.); FORD=(97.,-79.)
# Block 44: one ring of roads through all the capitals, two more fords, and a way to every empty place. They come after the trees have their numbers, see RING() below.
MORE={
 'Північне коло':(1.5,[(2,284),(40,286),(80,292),(112,297),(137,298),(170,296),(205,288),(236,276),(256,268)]),
 'Південне коло':(1.5,[(284,-262),(250,-282),(212,-286),(176,-276),(140,-292),(110,-301),(98,-293),(84,-288),(60,-286),(38,-284),(23,-278)]),
 'Козацький шлях':(1.4,[(146,-66),(156,-71),(184,-73),(191,-92),(190,-112),(182,-150),(148,-184),(136,-204),(134,-222),(136,-248),(150,-276),(152,-285)]),
 'До лазні':(1.,[(112,297),(112,288)]),'До станції на півночі':(1.,[(-44,262),(-44,267)]),'До кав’ярні':(1.,[(-46,-256),(-46,-262)]),'До стрільбища':(1.,[(-106,-260),(-106,-269)]),
 'До станції на півдні':(1.,[(54,-285),(54,-277)]),'До фехтувальників':(1.,[(-200,9),(-200,18)]),'До цирульника':(1.,[(-206,9),(-206,0)]),'До станції на заході':(1.,[(-283,72),(-269,67)]),
 'До шинку':(1.,[(134,-232),(131,-236)]),'До коптильні':(1.,[(136,-206),(131,-206)]),'До станції на Січі':(1.,[(142,-262),(146,-262)]),'До проскурні':(1.,[(262,46),(273,46)]),
 'До мисливців':(1.1,[(-114,-90.4),(-124,-92),(-134,-92)]),'До станції на хуторі':(1.,[(60,10),(61,-1)]),
 'До Чорного лісу':(1.,[(-268,260),(-282,278),(-294,290)]),'До Дикого Поля':(1.,[(-140,-272),(-152,-286),(-157,-297)]),
 'До Княжої могили':(1.,[(-218,-263),(-226,-278),(-224,-291)]),'До Вовчих горбів':(1.,[(256,268),(284,298),(306,328)]),
 'До Дальнього бору':(1.,[(-279,176),(-306,172),(-328,165)]),'До Соляних ям':(1.,[(98,-293),(95,-303),(88,-311),(82,-315)]),'До руїн':(1.,[(284,-262),(289,-275)])}
FORDS=[FORD,(137.,298.),(110.,-301.)]; NOW=[FORD]
LAIRS=[('Bor',-337,163),('Steppe',-160,-306),('Salt',80,-322),('Forest',-300,300),('Mine',258,254),('Grave',-224,-300),('Hills',318,340),('Ruins',291,-284)]
# Block 46: places of business, each on its own piece of even ground by a road.
FIRMS=[('Banya',112,280),('YamTsar',-44,274),('Kavyarnia',-46,-270),('Archery',-106,-278),('YamKhan',54,-270),('Fence',-200,26),('Barber',-206,-8),('YamCrown',-262,66),('Shynok',124,-236),('Smoke',124,-206),('YamSich',154,-262),('Bakery',280,46),('Hunters',-140,-92),('YamHost',62,-8)]
LAKE=(-104.,112.,33.,24.)
# Eight places for homesteads: x, z, half sizes, the road point the drive leaves from
LANDS=[('Тернова балка',-58,38,17,15,(-46,1)),('Заозерна',-150,52,17,15,(-150,3)),('Діброва',-50,-58,17,15,(-78,-48)),('Калинівка',58,-42,17,15,(62,-78)),
 ('Липовий кут',52,58,17,15,(56,9.8)),('Зарічна',158,-22,17,15,(150,14)),('Березівка',162,-96,17,15,(146,-66)),('Соснова',30,140,17,15,(-6,140))]
QUARRY=(150.,120.)
KURGANS=[(-132,-34,15,4.2),(60,-128,14,3.8),(172,58,13,3.6),(-60,165,14,3.8),(-252,-300,15,4.2),(-190,-338,14,3.6),(-316,-214,14,3.8),(170,-300,14,3.8),(-130,-330,12,3.2)]
# Work far from home. kind, how many, middle, radius
# What stood there before the lands grew keeps its place and its number (block 41). Only the new places are looked for.
BASE=json.load(open(os.path.join(HERE,'base-world.json'),encoding='utf8'))
WORK=[('Timber',6,(-70,300),14),('Timber',6,(-220,300),16),('Timber',6,(-330,190),16),('Timber',5,(90,330),14),('Timber',5,(210,220),14),('Timber',5,(330,130),14),('Timber',4,(330,-90),14),('Timber',4,(-330,-90),14),
 ('Berry',5,(-60,240),10),('Berry',5,(-320,280),12),('Berry',5,(230,330),12),('Berry',5,(320,-40),12),('Berry',4,(-240,60),10),('Berry',4,(230,-120),10),
 ('Stone',6,(268,292),10),('Stone',5,(300,-300),12),('Stone',4,(-330,120),10),('Ore',5,(246,292),9),('Ore',3,(-300,-120),8),('Coal',5,(238,276),9),('Coal',3,(330,-200),9),
 ('Sulfur',4,(80,-340),12),('Saltpeter',4,(-60,-320),14),('Sulfur',2,(-230,-330),8),('Saltpeter',3,(-330,-330),12),('Snare',4,(-250,330),16),('Snare',4,(330,330),16),('Snare',4,(-300,-300),18)]
# breed, size of the group, place
BEASTS=[('Boar',3,(-180,330)),('Boar',3,(330,220)),('Boar',2,(-340,60)),('Boar',2,(220,-60)),('Boar',2,(210,130)),('Boar',3,(-340,-160)),
 ('Wolf',4,(-310,320)),('Wolf',3,(300,360)),('Wolf',4,(-220,-300)),('Wolf',3,(200,-340)),('Wolf',3,(340,-150)),('Wolf',3,(-90,-350)),('Bear',1,(-250,290)),('Bear',1,(200,300)),('Bear',1,(-350,240)),('Bear',1,(350,-340))]
# name, place, radius, written on the map
PLACES=[('Міст',94.5,11,13,True),('Брід',97,-79,13,True),('Озеро',-104,112,40,True),('Каменоломня',148,116,28,True),('Вітряк',44,24,12,True),('Криниця',-4.6,76,8,False),
 ('Вовчий яр',-162,152,30,True),('Сосновий бір',-60,158,34,True),('Дубовий гай',-70,-128,40,True),('Глухий кут',160,-160,34,True),('Козацька могила',60,-128,16,True),('Стара могила',-132,-34,16,True),('Ягідна поляна',-26,-92,13,False),('Березовий ліс',160,166,30,True),
 ('Чорний ліс',-300,300,46,True),('Дике Поле',-160,-306,60,True),('Стара рудня',254,284,26,True),('Руїни замку',290,-288,26,True),('Княжа могила',-252,-300,16,True),('Вовчі горби',330,340,40,True),('Соляні ями',80,-340,24,True),('Дальній бір',-330,170,36,True)]
CROSSES=[(-64.2,-1.8),(118.4,12.6),(25.4,-112)]
WELLS=[(-4.6,76)]
MILL=(44.,24.)
# The settlement by the well (block 28). It came later than the forest, so it only paints over the ground: trees, numbers and heights stay as they were.
# Houses: x, z, where the door looks. Lanes: half width and points. Yards: x, z, radius
SLOBODA=dict(name='Криничне',at=(-19,71),r=27,
 houses=[(-20,88,'S'),(-37,80,'E'),(-33,57.5,'E'),(-20,52,'N'),(0,66,'W')],sheds=[(-34.4,-29.6,66.3,71.7)],
 lanes=[(1.1,[(-8.9,64),(-13,64.6),(-19,67)]),(1.0,[(-20,76),(-20,84)]),(.9,[(-26,73),(-30,77),(-33.2,79.8)]),(1.0,[(-26,69),(-30,69)]),(.9,[(-25,64),(-27.5,59.5),(-29.4,57.6)]),(.9,[(-20,64),(-20,56)]),(.8,[(-8.1,69),(-6.4,66.8),(-4,66)]),(.8,[(-7.2,75.5),(-5.6,75)]),(.7,[(-29.2,57),(-27.6,53),(-29,50.5)]),(.7,[(-5,65.6),(-5.4,60),(-3,57.4)])],
 yards=[(-20,70,8.2),(-26.6,80.6,3.6),(-30.5,69,3.),(-15.4,58.2,2.4),(-29.5,50.5,2.6),(-4.9,76,2.2)])

# The camp of the army in the clearing by the Southern road (block 30), painted over in the same way.
CAMP=dict(name='Військовий табір',at=(-4,-73),r=24,tents=[(-11.7,-73,2.6),(-5.4,-60.2,1.6),(4.8,-63.4,1.6),(-11.7,-63.9,1.6),(4.6,-83,1.6)],
 lanes=[(1.5,[(15.2,-72.2),(9,-73),(2,-73)]),(1.1,[(-6,-73),(-8,-73),(-10.4,-73)]),(.9,[(-4,-70),(-3.4,-66.5),(-3.2,-63.6)]),(.9,[(-4,-76),(-5,-79),(-5.6,-80.8)]),(.7,[(-1.6,-70.6),(2.2,-67),(4.4,-64.6)]),(.7,[(-1,-76),(2,-79.4),(3.6,-81)])],
 yards=[(-4,-73,4.6),(8.4,-73,3.),(-7.4,-71.2,2.2),(-3,-63.2,2.6),(-6.4,-81.4,3.),(3.4,-65.2,1.6),(-10.6,-65.6,1.5),(3.6,-81,1.8)])

# The town over the river and two more homesteads there (block 32). They came later than the forest too. The ground is made even for them and the trees in the way
# keep their numbers with a size of nought, so that a world saved before still knows its trees.
TOWN=dict(name='Мостище',at=(154,41),r=30,wall=[(159.5,59.5),(135.5,57.5),(134.5,22.8),(171,24),(176,41.5)],mound=(173.,55.,9.6,15.,2.4),
 houses=[(139.8,31,'E'),(140.8,52.3,'S'),(150.2,52.6,'S'),(160.2,43.8,'S'),(167,33.6,'W'),(174.6,58,'S')],sheds=[(157.7,163.1,26.2,31.),(147.4,154.6,40.7,46.7),(173.6,178.4,47.3,52.1)],
 lanes=[(1.5,[(150,15),(150,20),(150,27)]),(1.4,[(128.4,42.6),(135,43),(145,41.4)]),(1.1,[(145,40),(143.6,46),(141.6,48.6)]),(1.1,[(146,41),(146.2,47.6),(150,48.8)]),(1.2,[(156,38),(155.6,46),(158,51),(163.4,55),(168,55)]),(1.,[(157,34),(163,34)]),(.9,[(145,31),(147,32)])],
 yards=[(151,34,7.2),(147,36.5,4.),(156,34.5,4.2),(150,24,2.6),(136,43,2.4),(160.4,33.2,2.6),(171.5,53,5.),(149.6,48.4,2.4)])
# Block 40: the court of the king at the end of the road to the oak wood. Even ground, no trees, the walls look to the east. Middle, half sizes, the gate.
# Block 46: it stands in the west, where the Commonwealth lies, and the Sich went down the river to the south.
COURT=dict(name='Королівський двір',at=(-324.,6.),r=30,hx=30.,hz=24.,gate=(-306.,6.),lanes=[(2.2,[(-274,7),(-290,6),(-307,6)])],yards=[(-295,6,7.4)])
# Block 33: clay pits (x, z, turn) near the lots and the old yard, and the old adit in the quarry (x, z, half sizes). Only trees, grass and paint give way to them.
PITS=[(-84,82,0),(81,59,90),(85,-17,45),(118,-30,323),(-43,-8,225),(88,142,90)]
ADIT=(146.,123.4,7.6,6.)
def dug(X,Z):
    """How far it is to the nearest place where people dig."""
    d=boxed(X,Z,*ADIT)
    for x,z,_ in PITS: d=np.minimum(d,np.hypot(X-x,Z-z)-3.3)
    return d
# Block 41: the lands beyond. Even ground for four places: middle, half sizes, gate, houses (id, x, z, where the door looks), lanes and yards.
WIDE=[dict(name='Путивль',side='Tsar',at=(0.,322.),r=36,hx=35.,hz=29.,gate=(0,294),wall=True,
  houses=[('Voivode',0,342,'S'),('Prikaz',-19,335,'S'),('Streltsy',19,335,'S'),('Merchant',-21,309,'E'),('Armourer',21,309,'W')],
  lanes=[(1.7,[(0,288),(0,300),(0,316),(0,336)]),(1.1,[(0,326),(-10,328),(-19,330)]),(1.1,[(0,326),(10,328),(19,330)]),(1.,[(-4,311),(-16,309)]),(1.,[(4,311),(16,309)])],yards=[(0,315,8.6),(0,335,3.4),(-24,322,3.),(25,322,3.)]),
 dict(name='Ор-Капи',side='Khan',at=(22.,-322.),r=36,hx=35.,hz=27.,gate=(22,-296),wall=True,
  houses=[('OrBey',22,-342,'N'),('Customs',2,-309,'E'),('Garrison',42,-309,'W'),('Herdsman',42,-327,'W'),('Bazaar',2,-327,'E')],
  lanes=[(1.7,[(22,-290),(22,-302),(22,-318),(22,-337)]),(1.,[(18,-309),(7,-309)]),(1.,[(26,-309),(37,-309)]),(1.,[(18,-327),(7,-327)]),(1.,[(26,-327),(37,-327)])],yards=[(22,-318,9.),(10,-341,4.),(35,-341,4.),(22,-335,3.)]),
 dict(name='Кіш',side='Host',at=(168.,-222.),r=27,hx=25.,hz=23.,gate=(144,-222),wall=True,
  houses=[('Kosh',184,-232,'W'),('Kurin',184,-212,'W'),('Forge',164,-238,'N')],
  lanes=[(1.6,[(134,-222),(150,-222),(168,-222)]),(1.,[(168,-224),(179,-232)]),(1.,[(168,-220),(179,-212)]),(1.,[(166,-224),(164,-233)])],yards=[(168,-222,7.6),(158,-207,3.4),(118,-222,7.)]),
 dict(name='Печерний монастир',side='Host',at=(322.,24.),r=25,hx=23.,hz=21.,gate=(300,24),wall=True,
  houses=[('Abbot',337,34,'W'),('Hospice',337,14,'W')],
  lanes=[(1.4,[(294,24),(306,24),(320,24)]),(1.,[(322,26),(332,34)]),(1.,[(322,22),(332,14)])],yards=[(320,24,6.4),(312,12,3.)])]
def beyond(X,Z):
    d=np.full(X.shape,1e3)
    for w in WIDE: d=np.minimum(d,boxed(X,Z,*w['at'],w['hx'],w['hz']))
    for _,x,z in LAIRS+FIRMS: d=np.minimum(d,boxed(X,Z,x,z,8.,8.))
    return d
LATER=[('Займище',126,-97,17,15,(126,-76)),('Перевіз',134,-51,15,13,(136,-71)),
 # Block 42: room for eight players and for the fields of the good houses. Found by Checks/b42/find.py on ground without work places.
 ('Дворики',28,262,17,15,(3,259)),('Посадська',-26,232,17,15,(-16,257)),('Заруддя',28,220,17,15,(1,225)),('Лукашівка',-92,274,17,15,(-90,250)),
 ('Ковилова',52,-242,17,15,(28,-244)),('Солончак',-14,-236,17,15,(-9,-261)),('Джерельна',52,-200,17,15,(25,-196)),('Кермечик',-2,-194,17,15,(25,-198)),
 ('Низова',-248,-14,17,15,(-273,-8)),('Вільна',-248,34,17,15,(-248,12)),
 ('Тополина',-104,34,17,15,(-112,7)),('Боровиця',-38,136,17,15,(-40,113)),('Верхня',-26,178,17,15,(2,178)),('Грушева',-170,-20,17,15,(-162,5)),
 ('Лугова',208,-8,17,15,(208,18)),('Явірна',220,-50,17,15,(266,-62)),('Підгірна',220,-92,17,15,(262,-90))]
WHOSE=dict.fromkeys(('Дворики','Посадська','Заруддя','Лукашівка'),'Tsar')|dict.fromkeys(('Ковилова','Солончак','Джерельна','Кермечик'),'Khan')|dict.fromkeys(('Явірна','Підгірна'),'Free')|dict.fromkeys(('Зарічна','Березівка','Займище','Перевіз','Лугова','Низова','Вільна'),'Crown')
CROWN=('Зарічна','Березівка','Займище','Перевіз')

# ------------------------------------------------------------------ tools
st=lambda a,b,t:(lambda q:q*q*(3-2*q))(np.clip((t-a)/(b-a),0,1))
def curve(p,step=2.):
    p=np.array(p,float); q=np.vstack([2*p[0]-p[1],p,2*p[-1]-p[-2]]); out=[]
    for i in range(1,len(q)-2):
        a,b,c,d=q[i-1:i+3]; n=max(2,int(np.linalg.norm(c-b)/step))
        for t in np.arange(n)/n: out.append(.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    return np.array(out+[p[-1]])
class Noise:
    def __init__(s,seed,size): g=np.random.default_rng(seed); s.a=g.random((257,257)); s.size=size; s.a[-1]=s.a[0]; s.a[:,-1]=s.a[:,0]
    def __call__(s,x,z):
        u=np.mod(x/s.size+77.3,256); v=np.mod(z/s.size+31.7,256); i,j=u.astype(int),v.astype(int); u,v=u-i,v-j; u,v=u*u*(3-2*u),v*v*(3-2*v); a=s.a
        return (a[j,i]*(1-u)+a[j,i+1]*u)*(1-v)+(a[j+1,i]*(1-u)+a[j+1,i+1]*u)*v
def fbm(seed,size,oct=3):
    n=[Noise(seed+i,size/2**i) for i in range(oct)]; w=[.5**i for i in range(oct)]; return lambda x,z:sum(a*b(x,z) for a,b in zip(w,n))/sum(w)
WOOD,ROLL,KIND,FINE,DRY0=fbm(11,62,3),fbm(21,46,3),fbm(31,85,2),fbm(41,5,3),fbm(51,48,3)
steppe=lambda Z:st(-196,-262,np.asarray(Z,float))
DRY=lambda x,z:DRY0(x,z)+.24*steppe(z)
def along(line,X,Z,reach=46.):
    """Distance to a line and the place on it, only near the line."""
    d=np.full(X.shape,1e3); t=np.zeros(X.shape); flat=X.ndim==1
    for i in range(len(line)-1):
        a,b=line[i],line[i+1]
        if flat: s=(np.abs(X-(a[0]+b[0])/2)<reach+3)&(np.abs(Z-(a[1]+b[1])/2)<reach+3); x,z=X[s],Z[s]
        else:
            c0,c1=np.searchsorted(X[0],[min(a[0],b[0])-reach,max(a[0],b[0])+reach]); r0,r1=np.searchsorted(Z[:,0],[min(a[1],b[1])-reach,max(a[1],b[1])+reach]); s=np.s_[r0:r1,c0:c1]; x,z=X[s],Z[s]
        if x.size==0: continue
        e=b-a; q=np.clip(((x-a[0])*e[0]+(z-a[1])*e[1])/(e@e),0,1); k=np.hypot(x-a[0]-q*e[0],z-a[1]-q*e[1]); near=k<d[s]
        w=d[s]; w[near]=k[near]; d[s]=w; w=t[s]; w[near]=(i+q[near])/(len(line)-1); t[s]=w
    return d,t
roads={n:(w,curve(p)) for n,(w,p) in ROADS.items()}
def close(line,p): return line[np.argmin(np.hypot(*(line-np.array(p)).T))]
drives=[]; GATES=[]
for name,x,z,hx,hz,start in LANDS:
    a=min((close(l,start) for _,l in roads.values()),key=lambda q:math.hypot(q[0]-start[0],q[1]-start[1]))
    gate,way=min(((np.array([x-sx*hx,z-sz*hz]),np.array([sx,sz],float)) for sx,sz in((0,1),(0,-1),(1,0),(-1,0))),key=lambda q:math.hypot(*(q[0]-a)))
    drives.append((name,1.1,curve([a,(a+gate)/2+np.array([(gate-a)[1],-(gate-a)[0]])*.08,gate-way*3.,gate+way*5.]))); GATES.append((gate,way))
def drive(l):
    name,x,z,hx,hz,start=l; a=min((close(l,start) for _,l in roads.values()),key=lambda q:math.hypot(q[0]-start[0],q[1]-start[1]))
    gate,way=min(((np.array([x-sx*hx,z-sz*hz]),np.array([sx,sz],float)) for sx,sz in((0,1),(0,-1),(1,0),(-1,0))),key=lambda q:math.hypot(*(q[0]-a)))
    return curve([a,(a+gate)/2+np.array([(gate-a)[1],-(gate-a)[0]])*.08,gate-way*3.,gate+way*5.]),gate,way
NEW=[drive(l) for l in LATER]
def inside(poly,X,Z):
    """Metres outside of a ring of points that runs against the clock or with it, less than nought within."""
    d=np.full(X.shape,1e3); on=np.zeros(X.shape,bool)
    for (ax,az),(bx,bz) in zip(poly,poly[1:]+poly[:1]):
        ex,ez=bx-ax,bz-az; q=np.clip(((X-ax)*ex+(Z-az)*ez)/(ex*ex+ez*ez),0,1); d=np.minimum(d,np.hypot(X-ax-q*ex,Z-az-q*ez))
        on^=((az>Z)!=(bz>Z))&(X<(bx-ax)*(Z-az)/(bz-az+1e-9)+ax)
    return np.where(on,-d,d)
boxed=lambda X,Z,x,z,hx,hz:np.hypot(np.maximum(np.abs(X-x)-hx,0),np.maximum(np.abs(Z-z)-hz,0))+np.minimum(np.maximum(np.abs(X-x)-hx,np.abs(Z-z)-hz),0)
court=lambda X,Z:boxed(X,Z,*COURT['at'],COURT['hx'],COURT['hz'])
def later(X,Z):
    """How far it is to the land of the newcomers: the town and the two homesteads."""
    d=np.minimum(inside(TOWN['wall'],X,Z)-2.4,np.hypot(X-TOWN['mound'][0],Z-TOWN['mound'][1])-TOWN['mound'][3]-1.)
    for _,x,z,hx,hz,_ in LATER: d=np.minimum(d,boxed(X,Z,x,z,hx,hz))
    return np.minimum(np.minimum(d,court(X,Z)),beyond(X,Z))
def level(H,X,Z):
    even=st(9,.5,later(X,Z)); H=np.where((H>0)|(court(X,Z)<9)|(beyond(X,Z)<9),H*(1-even),H); x,z,r,R,t=TOWN['mound']; far=np.hypot(X-x,Z-z); return np.where(far<R,np.maximum(H,t*st(R,r,far)),H)
river=curve(RIVER)
_was=curve(RIVER[5:-5]); _off=int(np.argmin(np.hypot(*(river-_was[60]).T)))-60
wide=lambda t:(lambda t:6.3+1.5*np.sin(t*23)+1.*np.sin(t*51+1))((np.asarray(t)*(len(river)-1)-_off)/(len(_was)-1))   # as wide as it was before it grew
SITES=[]
# village.py continues these roads over the old meadow
json.dump([dict(w=w,line=[[round(float(u),3) for u in p] for p in l if max(abs(p[0])-34,abs(p[1])-32)<0]) for w,l in roads.values() if any(max(abs(p[0])-32,abs(p[1])-30)<0 for p in l)],open(os.path.join(OUT,'exits.json'),'w'))
def fields(X,Z):
    f={}; wob=.5*(FINE(X,Z)-.5)+.35*np.sin(X*.31+Z*.17)*np.sin(Z*.27-X*.11)
    road=np.full(X.shape,1e3)
    for w,l in list(roads.values())+[(w,l) for _,w,l in drives]: road=np.minimum(road,along(l,X,Z)[0]-w)
    f['road']=road+wob*.7
    d,t=along(river,X,Z); f['river']=d-wide(t)+1.4*(FINE(X*.5,Z*.5)-.5)
    q=np.hypot((X-LAKE[0])/LAKE[2],(Z-LAKE[1])/LAKE[3])+.22*(ROLL(X*1.7,Z*1.7)-.5); f['lake']=(q-1)*28
    f['water']=np.minimum(f['river'],f['lake'])
    f['home']=np.maximum(np.abs(X)-32,np.abs(Z)-30)
    land=np.full(X.shape,1e3)
    for _,x,z,hx,hz,_ in LANDS: a=np.maximum(np.abs(X-x)-hx,0); b=np.maximum(np.abs(Z-z)-hz,0); land=np.minimum(land,np.hypot(a,b)+np.minimum(np.maximum(np.abs(X-x)-hx,np.abs(Z-z)-hz),0))
    f['land']=land+2.4*(FINE(X*.6,Z*.6)-.5)
    site=np.full(X.shape,1e3)
    for s in SITES: site=np.minimum(site,np.hypot(X-s[1],Z-s[2]))
    f['site']=site
    f['edge']=np.maximum(np.abs(X),np.abs(Z))-HALF
    # the quarry: a bowl of rock open to the south-west
    r=np.hypot(X-QUARRY[0]-6,(Z-QUARRY[1]-4)*1.1); o=np.hypot(X-QUARRY[0]+3,(Z-QUARRY[1]+8)*1.05); f['rock']=np.maximum(r-29,18-o)+2.6*(FINE(X*.7,Z*.7)-.5); f['pit']=o-18
    f['ford']=np.minimum.reduce([np.hypot(X-a,Z-b) for a,b in NOW]); f['bridge']=np.hypot(X-BRIDGE[0],Z-BRIDGE[1])
    f['mill']=np.hypot(X-MILL[0],Z-MILL[1])
    return f
def height(X,Z,f):
    calm=st(3,20,f['road'])*st(2,24,f['water'])*st(3,22,f['land'])*st(3,30,f['home'])*st(4,14,f['site'])*st(4,20,f['mill'])
    h=calm*np.maximum(0,ROLL(X,Z)-.42)*11
    for x,z,r,t in KURGANS: h=np.maximum(h,t*st(1,0,np.hypot(X-x,Z-z)/r)*st(1.5,5,f['road']))
    e=f['edge']-3; far=np.maximum(0,e); notch=(1-.94*st(44,2,f['road']))*(1-.94*st(40,3,f['river']))
    h=h+st(0,38,far)*(9+16*ROLL(X*.8,Z*.8))*notch
    h=np.where(f['pit']<0,h*st(0,-3,f['pit'])*0,h)
    h=h+6.8*st(0,-3.4,f['rock'])*(.8+.5*FINE(X*.5,Z*.5))
    bed=-1.55-.25*FINE(X,Z); ford=np.maximum.reduce([st(8.5,4.5,np.abs(Z-b+.12*(X-a)))*(np.abs(X-a)<16) for a,b in NOW]); bed=bed*(1-ford)+(-.40)*ford
    k=st(.4,-3.,f['water']); return h*(1-k)+bed*k
def sloboda(X,Z):
  """How far the trodden ground of the settlement is, and the floors of its houses."""
  d=np.full(X.shape,1e3)
  for _,l in [(0,n[0]) for n in NEW]: d=np.minimum(d,along(l,X,Z,12.)[0]-1.1)
  for T in[SLOBODA,CAMP,TOWN,COURT]+WIDE:
    for w,l in T['lanes']: d=np.minimum(d,along(curve(l,.8),X,Z,12.)[0]-w)
    for x,z,r in T['yards']: d=np.minimum(d,np.hypot(X-x,Z-z)-r-min(r,5)*.42*(FINE(X*.8+x,Z*.8)-.5)-.10*r*np.sin(3*np.arctan2(Z-z,X-x)+x))
  d=np.minimum(d,boxed(X,Z,-157.5,-92.,20.5,20.5)) # inside the walls of the court
  d=d+.9*(FINE(X*1.2,Z*1.2)-.5)
  for x,z,to in SLOBODA['houses']+TOWN['houses']+[h[1:] for q in WIDE for h in q['houses']]: hx,hz=(4.5,3.4) if to in 'NS' else (3.4,4.5); d=np.minimum(d,np.maximum(np.abs(X-x)-hx,np.abs(Z-z)-hz))
  for a,b,e,g in SLOBODA['sheds']+TOWN['sheds']: d=np.minimum(d,np.maximum(np.maximum(a-X,X-b),np.maximum(e-Z,Z-g)))
  return d
def paint(X,Z,h,f,slope):
    """grass, forest grass, dry steppe, forest floor | trodden earth, sand, rock, cut meadow"""
    w=wood(X,Z,f); g=np.zeros(X.shape+(8,)); n=FINE(X*1.4,Z*1.4)
    dark=st(.15,.6,w); dry=st(.50,.68,DRY(X,Z))*(1-dark); near=st(26,2,np.maximum(f['home'],0)); dark=np.maximum(dark*(1-near),near)
    g[...,0]=1; 
    def lay(i,a): a=np.clip(a,0,1)[...,None]; g[:]=g*(1-a); g[...,i]+=a[...,0]
    lay(2,dry*.85*(1-near)); lay(1,dark); lay(3,st(.55,.95,w)*st(.35,.7,n)*.75*(1-near)); lay(7,st(2,-2,f['land'])*.8)
    lay(6,st(.75,1.1,slope)*(1-st(1,-1,f['water']))); lay(4,st(.5,-1.5,f['pit'])*.75*(f['rock']>-1)); lay(6,st(.6,-.6,f['rock']))
    lay(5,st(2.2,.6,f['water']+1.2*(n-.5))); lay(4,st(.35,-.35,f['road']+.5*(n-.5))*st(-4.2,-2.4,f['water']))
    return g
def wood(X,Z,f):
    m=np.maximum(np.abs(X),np.abs(Z)); e=st(120,196,m)*st(262,206,m); s=steppe(Z)
    w=WOOD(X,Z)+.16*e+.035*st(210,270,m)*st(-120,120,Z)-.02+.05*st(60,34,np.maximum(np.abs(X),np.abs(Z)))
    w=st(.47,.60,w)*(1-.93*s)
    w=np.maximum(w,.8*st(4,20,f['edge'])*(1-.8*s))
    return w*st(1.2,5,f['road'])*st(1.5,4.5,f['water'])*st(.5,5,f['land'])*st(-1,4,f['home'])*st(2.4,5,f['site'])*st(5,11,f['mill'])*np.where((f['pit']<1)|(f['rock']<1.5),0,1)*st(4,9,f['bridge'])

# ------------------------------------------------------------------ work places first, the ground makes room for them
SITES+=[(s['kind'],s['x'],s['z']) for s in BASE['sites']]
g=np.random.default_rng(41)
for kind,n,(cx,cz),r in WORK:
    made=0; tries=0
    while made<n and tries<4000:
        tries+=1; a=g.uniform(0,6.283); d=r*math.sqrt(g.random()); x,z=cx+d*math.cos(a),cz+d*math.sin(a)
        if any(math.hypot(x-s[1],z-s[2])<(4.6 if kind=='Timber' else 3.4) for s in SITES): continue
        f=fields(np.array([x]),np.array([z]))
        if min(f['road'][0]-1.8,f['water'][0]-3,f['land'][0]-2,f['rock'][0]-1.6)<0: continue
        SITES.append((kind,round(x,2),round(z,2))); made+=1
    if made<n: print('only',made,'of',n,kind,cx,cz)

OLDROADS=dict(roads); NEWROADS={n:(w,curve(p)) for n,(w,p) in MORE.items()}
def RING(on):
    roads.clear(); roads.update(OLDROADS); NOW[:]=FORDS if on else [FORD]
    if on: roads.update(NEWROADS)
RING(True)
# ------------------------------------------------------------------ ground
def grid(n,mid):
    a=(np.arange(n)+.5)/n*FULL-FULL/2 if mid else np.arange(n)/(n-1)*FULL-FULL/2; return np.meshgrid(a,a)
X,Z=grid(HRES,False); F=fields(X,Z); H=height(X,Z,F)
H=level(H,X,Z); inner=F['home']<-1.6; H=np.where(inner,H-.35*st(-1.6,-3.2,F['home']),H)      # the old meadow lies above this ground
np.clip((H-LOW)/(HIGH-LOW)*65535+.5,0,65535).astype('<u2').tofile(os.path.join(OUT,'height.raw'))
def png(path,a):
    a=np.clip(a,0,255).astype(np.uint8); h,w,c=a.shape; raw=np.zeros((h,w*c+1),np.uint8); raw[:,1:]=a[::-1].reshape(h,-1)
    ch=lambda t,b:struct.pack('>I',len(b))+t+b+struct.pack('>I',zlib.crc32(t+b)); open(path,'wb').write(b'\x89PNG\r\n\x1a\n'+ch(b'IHDR',struct.pack('>IIBBBBB',w,h,8,{3:2,4:6,1:0}[c],0,0,0))+ch(b'IDAT',zlib.compress(raw.tobytes(),7))+ch(b'IEND',b''))
gy,gx=np.gradient(H,FULL/(HRES-1)); S0=np.hypot(gx,gy)
sample=lambda A,x,z:A[np.clip(((np.asarray(z)+FULL/2)/FULL*(HRES-1)+.5).astype(int),0,HRES-1),np.clip(((np.asarray(x)+FULL/2)/FULL*(HRES-1)+.5).astype(int),0,HRES-1)]
def exact(x,z):
    u=(np.asarray(x)+FULL/2)/FULL*(HRES-1); v=(np.asarray(z)+FULL/2)/FULL*(HRES-1); i=np.clip(u.astype(int),0,HRES-2); j=np.clip(v.astype(int),0,HRES-2); u,v=u-i,v-j
    return (H[j,i]*(1-u)+H[j,i+1]*u)*(1-v)+(H[j+1,i]*(1-u)+H[j+1,i+1]*u)*v
x,z=grid(SRES,True); f=fields(x,z); P=paint(x,z,None,f,sample(S0,x,z)); W=wood(x,z,f)
gone=later(x,z); W=W*st(1,5,gone)
for i,a in((0,st(4,0,gone)),(7,st(2,-2,np.minimum.reduce([boxed(x,z,*l[1:5]) for l in LATER])+2.4*(FINE(x*.6,z*.6)-.5))*.8)): P=P*(1-a[...,None]); P[...,i]+=a
for q_,i in((dug(x,z)-.2-1.1*(FINE(x*.9,z*.9)-.5),4),(np.minimum.reduce([np.hypot(x-p,z-q)-3.1 for p,q,_ in PITS])-.5*(FINE(x*1.3,z*1.3)-.5),5)): a=(st(1.1,-.5,q_)*(.85 if i==4 else .55)*st(.85,.45,sample(S0,x,z)))[...,None]; P=P*(1-a); P[...,i]+=a[...,0] # not up the cliff
a=st(.35,-.35,sloboda(x,z)+.5*(FINE(x*1.4,z*1.4)-.5))[...,None]; P=P*(1-a); P[...,4]+=a[...,0]
p8=np.round(P*255); png(os.path.join(OUT,'splat0.png'),p8[...,:4]); png(os.path.join(OUT,'splat1.png'),p8[...,4:])

# ------------------------------------------------------------------ trees and stones
KINDS=['Fir_A','Fir_B','Tree_Oak','Tree_Linden','Tree_Birch','Bush','Outcrop','Stump','RiverStone']
old_=[]
with open(os.path.join(HERE,'base-woods.bytes'),'rb') as i_:
    _,n_,_,_=struct.unpack('<4sIIf',i_.read(16))
    for _ in range(n_): k_,x_,y_,z_,s_,r_=struct.unpack('<Bfffff',i_.read(21)); old_.append((k_,x_,z_,y_,s_,r_))
a_=np.array([(t[1],t[2]) for t in old_]); f_=fields(a_[:,0],a_[:,1]); w_=wood(a_[:,0],a_[:,1],f_); y_=exact(a_[:,0],a_[:,1]); m_=np.abs(a_).max(1)
# The ring of hills and woods at the old edge opens. Whatever has to go keeps its number and has no size.
ALL_=(LATER,NEW); LATER,NEW=LATER[:2],NEW[:2]; RING(False)   # the trees grow as before block 42, so every one keeps its number; the new lots only hide some
bad_=(m_>OLD-3)&((w_<.30)|(f_['road']<1.6)|(f_['water']<1.4)|(later(a_[:,0],a_[:,1])<1.6))
old_=[(t[0],t[1],t[2],float(y_[i]) if m_[i]>120 else t[3],0. if bad_[i] else t[4],t[5]) for i,t in enumerate(old_)]
trees=[]
def grow(step,chance,pick,size,seed):
    g=np.random.default_rng(seed); n=int(FULL/step); a=np.arange(n)*step-FULL/2+step/2; x,z=np.meshgrid(a,a); x=x.ravel()+g.uniform(-.42,.42,n*n)*step; z=z.ravel()+g.uniform(-.42,.42,n*n)*step
    s=(np.abs(x)<HALF+RIM-2)&(np.abs(z)<HALF+RIM-2); x,z=x[s],z[s]; f=fields(x,z); keep=g.random(x.size)<chance(x,z,f)*(np.maximum(np.abs(x),np.abs(z))>OLD+1); x,z=x[keep],z[keep]; f={k:v[keep] for k,v in f.items()}
    k=pick(x,z,f,g); lo,hi=size; return list(zip(k,x,z,exact(x,z),g.uniform(lo,hi,x.size),g.uniform(0,360,x.size)))
def species(x,z,f,g):
    n=KIND(x,z); north=st(-80,90,z-.25*x); pine=st(.40,.62,n*.55+north*.45); wet=st(16,4,f['water']); r=g.random(x.size); q=g.random(x.size)
    birch=np.maximum(st(.62,.74,KIND(x+300,z-90)),wet)*.75
    k=np.where(q<.60,2,3); k=np.where(r<pine,np.where(q<.64,0,1),k); return np.where(g.random(x.size)<birch,4,k)
trees+=grow(3.5,lambda x,z,f:wood(x,z,f)*np.where(f['edge']>4,.36,.60)*(S0[0,0]*0+1),species,(.86,1.34),101)
edgewood=lambda x,z,f:(lambda w:st(.02,.3,w)*st(.95,.5,w))(wood(x,z,f))
trees+=grow(4.6,lambda x,z,f:edgewood(x,z,f)*.42*(f['edge']<0),lambda x,z,f,g:np.full(x.size,5),(.8,1.35),102)
trees+=grow(13.,lambda x,z,f:.10*(f['road']>4)*(f['water']>4)*(f['land']>3)*(f['home']>4)*(f['site']>6)*(f['edge']<2)*(f['mill']>12)*(f['pit']>3),lambda x,z,f,g:np.where(g.random(x.size)<.6,3,2),(1.,1.4),103)   # lone trees in the steppe
trees+=grow(9.,lambda x,z,f:.10*(f['road']>2.2)*(f['water']>3)*(f['land']>2)*(f['home']>3)*(f['site']>3)*(f['edge']<4)*(f['mill']>7)*(f['pit']>1),lambda x,z,f,g:np.where(g.random(x.size)<.35,6,7),(.7,1.25),104)
trees+=grow(3.4,lambda x,z,f:.8*(f['rock']<2.4)*(f['rock']>.5)*(f['pit']>-2),lambda x,z,f,g:np.full(x.size,6),(.9,1.9),105)
trees+=grow(2.6,lambda x,z,f:.30*(f['water']<.5)*(f['water']>-1.6)*(f['ford']>7)*(f['edge']<6)*(f['bridge']>5),lambda x,z,f,g:np.full(x.size,8),(.6,1.7),106)
kept=[]; cell={}
for t in old_:
    if t[4]>0: cell.setdefault((int(t[1]//4),int(t[2]//4)),[]).append((1.05 if t[0]<5 else .7,t[1],t[2]))
for t in trees: # nothing grows into another thing
    k,tx,tz=t[0],t[1],t[2]; r={5:.7,6:1.1,7:.5,8:.3}.get(int(k),1.05); c=(int(tx//4),int(tz//4)); bad=False
    for i in range(-1,2):
        for j in range(-1,2):
            for o,ox,oz in cell.get((c[0]+i,c[1]+j),()): bad|=math.hypot(tx-ox,tz-oz)<r+o
    if bad: continue
    cell.setdefault(c,[]).append((r,tx,tz)); kept.append(t)
LATER,NEW=ALL_; RING(True); o1_,o2_=np.array([t[1] for t in old_]),np.array([t[2] for t in old_]); gone_=(np.minimum.reduce([boxed(o1_,o2_,*l[1:5]) for l in LATER[2:]])<1.6)|(np.minimum.reduce([along(n[0],o1_,o2_,12.)[0]-1.1 for n in NEW[2:]]+[along(l,o1_,o2_,12.)[0]-w for w,l in NEWROADS.values()])<1.4)|(beyond(o1_,o2_)<1.6)
old_=[tuple(t[:4])+(0. if gone_[i] else t[4],)+tuple(t[5:]) for i,t in enumerate(old_)]
tx_,tz_=np.array([t[1] for t in kept]),np.array([t[2] for t in kept]); away=later(tx_,tz_); lanes=np.minimum.reduce([along(l,tx_,tz_,12.)[0]-1.1 for l in [n[0] for n in NEW]+[l for _,l in NEWROADS.values()]+[curve(l,.8) for _,l in sum([q['lanes'] for q in WIDE],[])]])
dig=dug(tx_,tz_)
trees=[tuple(t[:4])+(0. if away[i]<1.6 or lanes[i]<1.4 or dig[i]<.6 else t[4],)+tuple(t[5:]) for i,t in enumerate(kept)]
trees=old_+trees
# Block 46: the wood of block 45 keeps every number, only what stands in the way of the new places goes. What grew over the empty yard of the old court comes at the end.
grown=trees; trees=[]
with open(os.path.join(HERE,'base45-woods.bytes'),'rb') as i_:
    _,n_,_,_=struct.unpack('<4sIIf',i_.read(16))
    for _ in range(n_): k_,x_,y_,z_,s_,r_=struct.unpack('<Bfffff',i_.read(21)); trees.append((k_,x_,z_,y_,s_,r_))
px_,pz_=np.array([t[1] for t in trees]),np.array([t[2] for t in trees]); py_=exact(px_,pz_)
hide_=(np.minimum(court(px_,pz_),beyond(px_,pz_))<1.6)|(np.minimum.reduce([along(l,px_,pz_,12.)[0]-w for w,l in NEWROADS.values()]+[along(curve(l,.8),px_,pz_,12.)[0]-1.1 for _,l in sum([q['lanes'] for q in WIDE+[COURT]],[])])<1.4)
trees=[(t[0],t[1],t[2],float(py_[i]) if m_h else t[3],0. if hide_[i] else t[4],t[5]) for i,t in enumerate(trees) for m_h in(max(abs(t[1]),abs(t[2]))>120,)]
trees+=[t for t in grown if t[4]>0 and abs(t[1]+156)<29 and abs(t[2]+92)<23 and boxed(t[1],t[2],-140,-92,8.,8.)>1.6]
# grass: how much grows on every metre and of what sort. 0 none, 1 meadow, 2 dry steppe, 3 forest, 4 reeds
n=int(FULL); a=np.arange(n)+.5-FULL/2; x,z=np.meshgrid(a,a); f=fields(x,z); w=wood(x,z,f); sort=np.ones(x.shape,np.uint8); sort[DRY(x,z)>.57]=2; sort[w>.45]=3
lane=sloboda(x,z); sort[later(x,z)<2]=1; dike=np.abs(inside(TOWN['wall'],x,z))<1.9
bare=(lane<.35)|(f['road']<.45)|(f['water']<1.1)|(f['home']<-1)|(f['rock']<.8)|(f['pit']<.5)|(f['edge']>14)|(f['mill']<3.5)|dike&(x<172)
for tx,tz,r in CAMP['tents']: bare|=np.hypot(x-tx,z-tz)<r+.8
bare|=dug(x,z)<.5
sort[bare]=0
reed=(f['water']<.9)&(f['water']>-1.3)&(FINE(x*.35,z*.35)>.50)&(f['ford']>9)&(f['bridge']>7)&(f['edge']<4); sort[reed]=4
# the trees by the yards that were set by hand (Tools/MainWorld/Yardwood.cs). Always at the end, so that no number changes
with open(os.path.join(OUT,'woods.bytes'),'wb') as o:
    o.write(struct.pack('<4sIIf',b'WOOD',len(trees),n,FULL))
    for k,tx,tz,ty,s,r in trees: o.write(struct.pack('<Bfffff',int(k),tx,ty,tz,s,r))
    o.write(sort.tobytes())

# ------------------------------------------------------------------ the textures of the ground, 16 m wide and without seams
def tile(seed,cells,n=1024):
    g=np.random.default_rng(seed); a=g.random((cells,cells)); u=(np.arange(n)+.5)/n*cells; i=u.astype(int); t=u-i; t=t*t*(3-2*t); j=(i+1)%cells
    r=a[:,i]*(1-t)+a[:,j]*t; return r[i]*(1-t[:,None])+r[j]*t[:,None]
C=lambda s:np.array([int(s[i:i+2],16)/255 for i in(0,2,4)]); mix=lambda a,b,t:a*(1-t[...,None])+b*t[...,None]; full=lambda c:np.broadcast_to(C(c),(1024,1024,3))
def layers():
    n1,n2,n3,n4=tile(1,3),tile(2,10),tile(3,38),tile(4,155); fine=(1+.10*(n3-.5)+.10*(n4-.5))[...,None]
    grass=mix(mix(full('93A94E'),C('A9B45C'),st(.35,.8,n1*.6+n2*.4)),C('7E9644'),st(.55,.85,n2*.5+n3*.5)*.7)
    yield 'Meadow',grass*fine
    yield 'Woods',mix(grass,C('6F8443'),np.full(n1.shape,.65))*fine
    yield 'Steppe',mix(mix(full('B4AC5E'),C('C2B46A'),st(.35,.8,n1*.5+n2*.5)),C('98A050'),st(.5,.85,n2*.4+n3*.6)*.8)*fine
    yield 'Needles',mix(mix(full('7C7440'),C('8E7C4A'),st(.3,.8,n2)),C('5F6E38'),st(.5,.8,n3*.6+n2*.4)*.8)*fine
    yield 'Road',mix(mix(full('C39A62'),C('D3AD75'),st(.3,.75,n2)),C('AD8552'),st(.55,.9,n3)*.45)*(1+.09*(n4-.5))[...,None]
    yield 'Sand',mix(full('CDB57C'),C('B7A467'),st(.4,.8,n2*.6+n3*.4)*.7)*(1+.08*(n4-.5))[...,None]
    crack=np.abs(tile(8,9)-.5)*2; yield 'Rock',mix(mix(full('9C978E'),C('B0AA9E'),st(.3,.8,n2)),C('7F7A72'),st(.10,.0,crack)*st(.45,.7,n2)*.45)*(1+.16*(n3-.5)+.08*(n4-.5))[...,None]
    yield 'Glade',mix(mix(full('A2B457'),C('B6BE66'),st(.35,.8,n1*.6+n2*.4)),C('8AA24A'),st(.55,.85,n3)*.6)*fine
TILES=dict(layers())
png(os.path.join(OUT,'Layers.png'),np.concatenate([TILES[n] for n in reversed(list(TILES))])*255)   # the first paint is on top

# ------------------------------------------------------------------ water: bodies people cannot enter
def blocks():
    out=[]; dist=np.concatenate([[0],np.cumsum(np.hypot(*np.diff(river,axis=0).T))]); s=0; step=5.
    while s<dist[-1]-step:
        t=(s+step/2)/dist[-1]; a=np.array([np.interp(s,dist,river[:,i]) for i in(0,1)]); b=np.array([np.interp(s+step,dist,river[:,i]) for i in(0,1)]); c=(a+b)/2; s+=step
        if max(abs(c))>HALF+8 or abs(c[1]-BRIDGE[1])<4.6 and abs(c[0]-BRIDGE[0])<9 or min(math.hypot(c[0]-a,c[1]-b) for a,b in FORDS)<9.5: continue
        i=np.argmin(np.hypot(*(river-c).T)); half=float(wide(np.array([i/(len(river)-1)]))[0])-1.0
        out.append((round(float(c[0]),2),round(float(c[1]),2),round(2*half,2),round(step+1.0,2),round(math.degrees(math.atan2(b[0]-a[0],b[1]-a[1])),1)))
    for zz in np.arange(LAKE[1]-LAKE[3]-6,LAKE[1]+LAKE[3]+6,3.):
        xs=np.arange(LAKE[0]-LAKE[2]-8,LAKE[0]+LAKE[2]+8,.5); q=fields(xs,np.full(xs.shape,zz+1.5))['lake']<-1.1
        if q.any(): a,b=xs[q].min(),xs[q].max(); out.append((round(float(a+b)/2,2),round(float(zz)+1.5,2),round(float(b-a),2),3.05,0.))
    return out
half=wide(np.linspace(0,1,len(river)))
P2=lambda a:[[round(float(u),2) for u in q] for q in a]
beasts=list(BASE['beasts'])
for breed,n,(cx,cz) in BEASTS:
    k=0; g=np.random.default_rng(abs(int(cx*31+cz)));
    while k<n:
        px,pz=cx+g.uniform(-4,4),cz+g.uniform(-4,4); q=fields(np.array([px]),np.array([pz]))
        if min(q['water'][0]-3,q['road'][0]-3,q['land'][0]-3)<0: cx+=g.uniform(-2,2); cz+=g.uniform(-2,2); continue
        beasts.append(dict(breed=breed,x=round(px,2),z=round(pz,2),group=len(beasts)-k)); k+=1
world=dict(half=HALF,rim=RIM,low=LOW,high=HIGH,water=WATER,heightSize=HRES,paintSize=SRES,layers=list(TILES),kinds=KINDS,
 river=[dict(x=round(float(p[0]),2),z=round(float(p[1]),2),half=round(float(h),2)) for p,h in zip(river,half)],lake=dict(x=LAKE[0],z=LAKE[1],rx=LAKE[2]+4,rz=LAKE[3]+4),
 bridge=dict(x=BRIDGE[0],z=BRIDGE[1]),ford=dict(x=FORD[0],z=FORD[1]),blocks=[dict(x=a,z=b,wide=c,long=d,turn=e) for a,b,c,d,e in blocks()],
 lands=[dict(name=n,x=x,z=z,hx=hx,hz=hz,gateX=round(float(q[0]),2),gateZ=round(float(q[1]),2),inX=float(w[0]),inZ=float(w[1]),crown=n in CROWN,side=WHOSE.get(n,"Host")) for (n,x,z,hx,hz,_),(q,w) in zip(LANDS+LATER,GATES+[n[1:] for n in NEW])],
 wide=[dict(name=w['name'],side=w['side'],x=w['at'][0],z=w['at'][1],hx=w['hx'],hz=w['hz'],gate=w['gate'],houses=[list(h) for h in w['houses']]) for w in WIDE],oldSites=len(BASE['sites']),oldBeasts=len(BASE['beasts']),
 town=dict(wall=TOWN['wall'],mound=TOWN['mound'],houses=TOWN['houses']),
 sites=[dict(kind=k,x=x,z=z,y=round(float(exact(x,z)),3)) for k,x,z in SITES],beasts=beasts,
 places=[dict(name=n,x=x,z=z,r=r,chart=c) for n,x,z,r,c in PLACES]+[dict(name=T['name'],x=T['at'][0],z=T['at'][1],r=T['r'],chart=True,side=T.get('side','Host')) for T in[SLOBODA,CAMP,TOWN,COURT]+WIDE],
 props=[dict(name='Cross',x=x,z=z) for x,z in CROSSES]+[dict(name='CraneWell',x=x,z=z) for x,z in WELLS]+[dict(name='Windmill',x=MILL[0],z=MILL[1])],
 kurgans=[dict(x=x,z=z,r=r) for x,z,r,_ in KURGANS],quarry=dict(x=QUARRY[0],z=QUARRY[1]),pits=[dict(x=x,z=z,turn=t) for x,z,t in PITS],adit=dict(x=ADIT[0],z=ADIT[1]))
json.dump(world,open(os.path.join(OUT,'world.json'),'w',encoding='utf8'),ensure_ascii=False,indent=0)

# ------------------------------------------------------------------ ripples of the water, a normal map without seams
def ripples(n=512):
    h=np.zeros((n,n)); g=np.random.default_rng(4); t=np.arange(n)/n*2*np.pi; x,z=np.meshgrid(t,t)
    for i in range(26): a,b=g.integers(-9,10,2); h+=np.sin(a*x+b*z+g.uniform(0,6.3))/(3+math.hypot(a,b)) if a or b else 0
    dx=(np.roll(h,-1,1)-np.roll(h,1,1))*7; dz=(np.roll(h,-1,0)-np.roll(h,1,0))*7; k=1/np.sqrt(1+dx*dx+dz*dz); return np.stack([-dx*k*.5+.5,-dz*k*.5+.5,k*.5+.5],-1)
png(os.path.join(OUT,'Ripples.png'),ripples()*255)

# ------------------------------------------------------------------ the map of the player, drawn like ink on paper
def chart(n=2048):
    a=(np.arange(n)+.5)/n*2*HALF-HALF; X,Z=np.meshgrid(a,a); f=fields(X,Z); gone=later(X,Z); w=wood(X,Z,f)*st(1,5,gone); h=exact(X,Z); fine=FINE(X*1.3,Z*1.3); blot=ROLL(X*.6,Z*.6)
    c=np.broadcast_to(C('EBD9B0'),X.shape+(3,)).copy(); c=mix(c,C('DCC596'),st(.35,.75,blot)*.7); c*=(1+.05*(fine-.5))[...,None]
    c=mix(c,C('B9BE86'),st(.1,.7,w)*.75); c=mix(c,C('D9C184'),st(.5,.68,DRY(X,Z))*(1-w)*.5)
    gz,gx=np.gradient(h,a[1]-a[0]); c=c*(1-np.clip(gx*.5-gz*.5,-.16,.30))[...,None]
    c=mix(c,C('A9A294'),st(.8,-.8,f['rock'])); c=mix(c,C('D8BE8C'),st(.6,-.6,f['pit'])*(f['rock']>0))
    water=f['water']; c=mix(c,C('8FB4B4'),st(.7,-.3,water)); c=mix(c,C('A5C4C0'),st(-1.5,-5,water)*.7); c=mix(c,C('4E6F72'),st(1.1,.2,np.abs(water+.1))*.9)
    road=np.minimum(f['road'],sloboda(X,Z)); c=mix(c,C('8A6238'),st(.9,.1,road)*(water>-.5)); c=mix(c,C('E2C48C'),st(-.1,-.7,road)*(water>-.5))
    px=n/(2*HALF); dots=[t for t in trees if int(t[0])<5 and t[4]>0 and max(abs(t[1]),abs(t[2]))<HALF-2]
    dots.sort(key=lambda t:-t[2]); yy,xx=np.mgrid[-6:7,-6:7]
    for i,(k,tx,tz,ty,s,r) in enumerate(dots):
        if (i*7919)%100>=46: continue
        u,v=int((tx+HALF)*px),int((tz+HALF)*px)
        if not(7<u<n-8 and 7<v<n-8): continue
        shape=(np.abs(xx)<(5-yy)*.55)&(yy>-4)&(yy<5) if k<2 else (xx**2+(yy-1)**2<15)
        rim=shape&~(np.roll(shape,1,0)&np.roll(shape,-1,0)&np.roll(shape,1,1)&np.roll(shape,-1,1)); part=c[v-6:v+7,u-6:u+7]
        part[shape]=(C('5E7D55') if k<2 else C('8FA35F') if k<4 else C('A9B670')); part[shape&(xx+yy>2)]*=1.10; part[rim]=C('3F4F33')
    def rect(x0,x1,z0,z1,fill,line='4A3524'):
        u0,u1,v0,v1=[int((q+HALF)*px) for q in(x0,x1,z0,z1)]; c[v0:v1,u0:u1]=C(line); c[v0+1:v1-1,u0+1:u1-1]=C(fill)
    for x0,x1,z0,z1 in((-3.6,3.6,7.6,12.4),(-14.6,-7.4,6.6,11.4),(7.4,14.6,6.6,11.4),(-2.5,3.2,-19.5,-14.5)): rect(x0,x1,z0,z1,'B4793F')
    ring=np.abs(inside(TOWN['wall'],X,Z)); ring=np.where((np.hypot(X-TOWN['mound'][0],Z-TOWN['mound'][1])<TOWN['mound'][3]-1)|(np.hypot(X-150,Z-23.2)<2.4)|(np.hypot(X-135,Z-43)<2.4),9,ring); ring=np.minimum(ring,np.where((np.abs(Z-55)<2)&(X<168),9,np.abs(np.hypot(X-TOWN['mound'][0],Z-TOWN['mound'][1])-TOWN['mound'][2]-.4)+.35)); c=mix(c,C('4A3524'),st(1.25,.85,ring)); c=mix(c,C('A5835A'),st(.8,.5,ring))
    for q in WIDE:
        (x0,z0),a,b=q['at'],q['hx']-1,q['hz']-1; (g0,g1)=q['gate']; o=np.maximum(np.abs(X-x0)-a,np.abs(Z-z0)-b); o=np.where(np.hypot(X-g0,Z-g1)<3.6,9,np.abs(o)); c=mix(c,C({'Tsar':'6B4A2C','Khan':'8D7D68'}.get(q['side'],'7A5230')),st(1.1,.6,o))
    for x0,z0,to in SLOBODA['houses']+TOWN['houses']+[h[1:] for q in WIDE for h in q['houses']]: hx,hz=(3.6,2.5) if to in 'NS' else (2.5,3.6); rect(x0-hx,x0+hx,z0-hz,z0+hz,'B4793F')
    for x0,x1,z0,z1 in SLOBODA['sheds']+TOWN['sheds']: rect(x0,x1,z0,z1,'8E6A44')
    for x0,x1,z0,z1,t in((-179,-137,-114,-111.4,'B9A788'),(-179,-137,-72.6,-70,'B9A788'),(-139.4,-136.6,-113,-95,'B9A788'),(-139.4,-136.6,-89,-71,'B9A788'),(-141,-135,-99.6,-94.8,'8D7D68'),(-141,-135,-89.2,-84.4,'8D7D68'),(-175,-166,-104,-80,'A94B34')): rect(x0-168,x1-168,z0+98,z1+98,t)
    for _,x0,z0 in FIRMS: rect(x0-3.4,x0+3.4,z0-2.6,z0+2.6,'9A6FB0')
    for x0,z0,r in CAMP['tents']: rect(x0-r,x0+r,z0-r,z0+r,'E6D9B4','8E3B2E')
    for x0,x1 in((-17,-11),(-10.4,-4.4)): rect(x0,x1,-8,0,'D8B24E')
    bx,bz=int((BRIDGE[0]+HALF)*px),int((BRIDGE[1]+HALF)*px); c[bz-5:bz+6,bx-25:bx+26]=C('4A3524'); c[bz-3:bz+4,bx-25:bx+26]=C('B98A52'); c[bz-3:bz+4,bx-24:bx+26:6]=C('6B4A2C')
    for x0,z0,_ in PITS: # an open pit: yellow within, dark at the rim
        q=np.hypot(X-x0,(Z-z0)*1.15); c=mix(c,C('4A3524'),st(4.3,3.7,q)); c=mix(c,C('D9A24E'),st(3.4,2.9,q)); c=mix(c,C('8C6739'),st(1.9,1.4,q))
    q=np.maximum(np.abs(X-ADIT[0])-2.6,np.where(Z>ADIT[1]-2.4,np.hypot(X-ADIT[0],Z-ADIT[1]+2.4)-2.6,ADIT[1]-6.-Z)); c=mix(c,C('E2D2A4'),st(1.5,.9,q)); c=mix(c,C('2B211A'),st(.4,-.1,q))
    ford=st(9,6,f['ford'])*(water<.5)*(np.mod(X*1.1+np.sin(Z),3.)<1.2); c=mix(c,C('E2D2A4'),ford*.8)
    pond=np.hypot((X-15)/6,(Z+5)/4.5); c=mix(c,C('4E6F72'),st(1.12,1.0,pond)); c=mix(c,C('A5C4C0'),st(.98,.88,pond))
    for name,x,z,hx,hz,_ in LANDS+LATER: # a dashed line around free land
        q=np.maximum(np.abs(X-x)-hx,np.abs(Z-z)-hz); on=(np.abs(q)<.38)&(np.mod(X+Z,4.2)<2.6); c[on]=C('8E3B2E')
    e=np.maximum(np.abs(X),np.abs(Z)); c=c*(1-.35*st(HALF-26,HALF,e+6*(blot-.5)))[...,None]
    return c
png(os.path.join(OUT,'Chart.png'),chart()*255)

# ------------------------------------------------------------------ pictures
cols=np.array([TILES[n].mean((0,1)) for n in TILES]); img=np.einsum('ijk,kl->ijl',P,cols); hh=H[:-1,:-1]; gy,gx=np.gradient(hh); light=np.clip(1+.9*(-gx*.7+gy*.7),.6,1.4); img=img*light[...,None]
img[hh<WATER]=np.array([.36,.62,.66])
pr=np.clip(img.copy(),0,1); pp=SRES/FULL; col={0:(.20,.36,.24),1:(.30,.45,.28),2:(.33,.46,.22),3:(.44,.58,.24),4:(.60,.68,.34),5:(.36,.50,.22),6:(.55,.53,.50),7:(.45,.30,.18),8:(.6,.6,.58)}
for k,tx,tz,ty,s,r in [t for t in trees if t[4]>0]:
    u,v=(tx+FULL/2)*pp,(tz+FULL/2)*pp; rad=int({5:1,6:2,7:1,8:1}.get(int(k),3)); u,v=int(u),int(v); pr[max(0,v-rad):v+rad,max(0,u-rad):u+rad]=col[int(k)]
for s in SITES: u,v=int((s[1]+FULL/2)*pp),int((s[2]+FULL/2)*pp); pr[v-2:v+3,u-2:u+3]=(.9,.2,.2)
for b in beasts: u,v=int((b['x']+FULL/2)*pp),int((b['z']+FULL/2)*pp); pr[v-2:v+3,u-2:u+3]=(.6,.1,.7)
png(os.path.join(OUT,'preview.png'),pr*255)
np.savez_compressed(os.path.join(OUT,'fields.npz'),W=W.astype(np.float16),P=P.astype(np.float16),H=H.astype(np.float32),water=f['water'].astype(np.float16))
walk=(F['edge']<-2)&(F['rock']>1)&(F['water']>1)&(F['home']>2); print('slope: over 20 deg %.2f%%, over 30 deg %.2f%%, highest walk %.1f, river at the bridge %.1f'%(100*(S0[walk]>.364).mean(),100*(S0[walk]>.577).mean(),H[walk].max(),float(wide(np.array([np.argmin(np.hypot(*(river-np.array(BRIDGE)).T))/(len(river)-1)]))[0])))
print('trees',len(trees),{KINDS[k]:sum(1 for t in trees if int(t[0])==k) for k in range(9)},'sites',len(SITES),'beasts',len(beasts),'blocks',len(world['blocks']),'height %.1f..%.1f'%(H.min(),H.max()),'inside max %.1f'%H[F['edge']<-6].max())
