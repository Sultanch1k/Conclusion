"""Things of the big world. blender -b --factory-startup -P land.py -- [only names]   (writes out/Lands.fbx, lands.json)
Shares tools and colours with village.py. The front looks to -Y."""
import sys,os
ONLY=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
sys.argv=['x','--','none']; HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE); __file__=os.path.join(HERE,'village.py')
src=open(__file__,encoding='utf8').read(); exec(src[:src.index('def clear():')]); PR.clear(); LOD.clear()

# ---------------------------------------------------------------- one span of the bridge, 5 m along X, the next one goes on
pl=lambda i:(-2.5+.3125*(i+.5))
planks=un(*[box((pl(i),.03*math.sin(i*2.3),.035+.012*math.sin(i*5.1)),(.143,1.92+.05*math.sin(i*3.7),.040),.018) for i in range(16)],k=0)
logs3=un(*[tube([(-2.52,y,-.14),(0,y,-.155),(2.52,y,-.14)],[.125,.13,.125]) for y in(-1.45,0,1.45)],k=0)
rail=un(*[tube([(x,y,-.25),(x,y+.012*math.sin(x*4),.55),(x,y,1.13)],[.075,.068,.058]) for x in(-1.25,1.25) for y in(-1.82,1.82)],*[tube([(-2.52,y,z),(0,y+.02,z+.02),(2.52,y,z)],[.050,.054,.050]) for y in(-1.80,1.80) for z in(1.06,.60)],k=.012)
piles=un(*[tube([(0+.03*y,y,-2.4),(0,y,-.2)],[.17,.15]) for y in(-1.6,0,1.6)],tube([(0,-2.05,-.36),(0,2.05,-.36)],[.13,.13]),cone((0,-1.6,-1.5),(0,1.6,-.5),.06),k=.02)
prop('BridgeSpan',(planks,'Wood',*bx(2.56,2.1,-.06,.14),.030,4200),(logs3,'Bark',*bx(2.56,1.7,-.34,.05),.045,700),(rail,'WoodDark',*bx(2.56,2.0,-.35,1.2),.028,2000),(piles,'WoodDark',(-.35,-2.2,-2.45),(.35,2.2,-.12),.045,800),lod=.3)

# ---------------------------------------------------------------- wayside cross with a small roof and an embroidered cloth
wood3=un(box((0,0,1.80),(.105,.085,1.82),.03),box((0,0,2.45),(.72,.080,.095),.03),k=.02)
gable=un(*[box((s*.42,0,3.33),(.52,.20,.028),.012,R('Y',s*38)) for s in(1,-1)],k=0)
stones=un(*[rock((.42*math.cos(a),.36*math.sin(a),.10),(.27,.24,.22),30+i,7) for i,a in enumerate((.2,1.3,2.5,3.6,4.7,5.6))],k=.02)
def cloth(p):
    x,z=p[:,0],p[:,2]; s=np.abs(x); drape=2.56-.10*np.clip((s-.12)/.3,0,1)-0*z; hang=np.where((s>.36)&(s<.62),1.62,2.30+.35*(s<.36)*(1-s/.36)); y=-.105-.02*np.sin(x*31)
    return np.maximum(np.maximum(np.abs(p[:,1]-y)-.016,s-.62),np.maximum(z-drape-.03,hang-z))*.6
band=lambda p:np.maximum(cloth(p)-.006,np.minimum(np.abs(p[:,2]-1.74)-.035,np.abs(p[:,2]-1.86)-.014))
prop('WayCross',(wood3,'WoodDark',*bx(.8,.16,-.05,3.7),.026,900),(gable,'Shingle',*bx(1.0,.26,2.9,3.75),.026,240),(stones,'Stone',*bx(.85,.75,-.05,.42),.036,700),(cloth,'Linen',(-.68,-.16,1.55),(.68,-.06,2.66),.018,900),(band,'Berry',(-.68,-.17,1.65),(.68,-.05,1.95),.014,500))

# ---------------------------------------------------------------- well with a sweep
def crib(p):
    r=.095; z=p[:,2]; ax,ay=np.abs(p[:,0]),np.abs(p[:,1]); s=.18
    def row(off): i=np.clip(np.round((z-.09-off)/s),0,4); return z-.09-off-i*s
    f=np.maximum(np.hypot(row(0),ay-.62)-r,ax-.84); q=np.maximum(np.hypot(row(.09),ax-.62)-r,ay-.84); return np.minimum(f,q)
sweep=un(tube([(3.3,0,-.05),(3.25,0,1.6),(3.2,0,3.0)],[.17,.15,.12]),tube([(3.2,0,2.9),(3.15,-.22,3.35),(3.12,-.25,3.72)],[.09,.075,.06]),tube([(3.2,0,2.9),(3.15,.22,3.35),(3.12,.25,3.72)],[.09,.075,.06]),k=.05)
beam3=un(tube([(5.6,0,1.55),(3.13,0,3.42),(.05,0,5.75)],[.13,.10,.055]),cone((3.13,-.32,3.42),(3.13,.32,3.42),.045),k=.02)
rod=un(tube([(.05,0,5.7),(.03,0,3.4),(0,0,1.45)],[.022,.022,.022]),k=0)
pail=lambda p:np.maximum(np.abs(np.hypot(p[:,0],p[:,1])-(.135+.03*(p[:,2]-1.0)))-.016,np.abs(p[:,2]-1.12)-.14)
prop('CraneWell',(crib,'Log',*bx(.9,.9,-.02,.95),.030,2200),(lambda p:box((0,0,.45),(.5,.5,.02),.01)(p),'Soot',*bx(.55,.55,.4,.5),.05,40),(un(sweep,beam3,k=.0),'WoodDark',(-.1,-.5,-.05),(5.8,.5,5.9),.036,1700),(rod,'Withy',(-.1,-.08,1.35),(.15,.08,5.8),.020,240),(un(pail,box((0,0,1.0),(.13,.13,.015),.01),k=0),'Wood',*bx(.2,.2,.95,1.3),.016,420),
 (un(tube([(5.45,-.25,1.35),(5.45,.25,1.35)],[.17,.17]),box((1.35,0,.14),(.62,.26,.14),.04),k=0),'Bark',(.6,-.4,-.02),(5.8,.4,1.6),.035,500))

# ---------------------------------------------------------------- windmill
taper=lambda p:1-.030*(p[:,2]-1.9)
def hull(p):
    q=np.column_stack([p[:,0]/taper(p),p[:,1]/taper(p),p[:,2]]); d=box((0,0,3.75),(1.55,1.65,1.95),.05)(q); side=np.abs(q[:,0])/1.55>np.abs(q[:,1])/1.65; u=np.where(side,q[:,1],q[:,0])/.27; j=np.floor(u); return d+.022*np.clip((np.abs(u-j-.5)-.40)/.08,0,1)-.010*hash2(j,side*1.)
def top(p): # a gable along Y with shingles
    H,ex=1.75,1.92; a=(np.abs(p[:,0])*H+(p[:,2]-7.2)*ex)/math.hypot(H,ex); c=(7.2-p[:,2])/.28; i=np.floor(c); u=p[:,1]/.25+.5*(i%2); j=np.floor(u); d=a-.050*(c-i)-.014*hash2(i,j)
    return smax(smax(d,-(a+.16),.05),np.abs(p[:,1])-2.0,.03)*.8
face=lambda p:np.maximum(np.maximum((np.abs(p[:,0])*1.75+(p[:,2]-7.05)*1.92)/2.6,np.abs(p[:,1])-1.56),5.5-p[:,2])
base=un(*[box((0,0,z),(2.5,.17,.17),.05,R('Z',a)) for z,a in((.17,45),(.42,-45))],tube([(0,0,.3),(0,0,2.0)],[.30,.27]),*[cone((1.62*math.cos(a),1.62*math.sin(a),.45),(.18*math.cos(a),.18*math.sin(a),1.75),.10) for a in(.785,2.356,3.927,5.498)],k=.03)
ladder=un(*[tube([(x,3.75,.0),(x,1.62,2.05)],[.065,.06]) for x in(-.42,.42)],*[box((0,3.55-.236*i,.24+.226*i),(.44,.11,.028),.012) for i in range(8)],tube([(-.95,4.9,.12),(-.7,3.2,1.2),(-.5,1.7,2.3)],[.085,.08,.075]),k=0)
dm=un(box((0,1.60,2.95),(.42,.06,.88),.02),k=0); wm=un(*[box((x,-1.56,4.3),(.22,.05,.26),.02) for x in(-.85,.85)],k=0)
AX=5.75
prop('Windmill',(un(hull,face,k=0),'Log',*bx(1.75,1.85,1.7,7.2),.050,5200),(top,'Shingle',*bx(2.15,2.15,5.2,7.5),.045,5200),(base,'WoodDark',*bx(2.1,2.1,-.02,2.1),.045,1600),(ladder,'Wood',(-1.1,1.5,-.02),(.6,5.0,2.5),.032,1500),(dm,'WoodDark',(-.5,1.5,2.0),(.5,1.72,3.9),.03,160),(wm,'Glass',(-1.15,-1.65,4.0),(1.15,-1.45,4.6),.03,120),(cone((0,-1.2,AX),(0,-2.45,AX+.10),.17,.15),'WoodDark',(-.25,-2.6,5.4),(.25,-1.1,6.1),.03,260),lod=.2)
def sails(p,bars):
    """Four lattice wings around the origin in the plane XZ"""
    o=np.ones(len(p))*9
    for i in range(4):
        a=math.radians(45+90*i); u=p[:,0]*math.cos(a)+p[:,2]*math.sin(a); v=-p[:,0]*math.sin(a)+p[:,2]*math.cos(a); y=p[:,1]
        if bars=='beam': o=np.minimum(o,np.maximum(np.hypot(v,y)-(.095-.012*np.clip(u,0,4)),np.maximum(-.2-u,u-4.35)))
        elif bars=='lath':
            k=np.clip(np.round((u-1.0)/.42),0,7); d=np.hypot(u-1.0-k*.42,y+.03)-.022; o=np.minimum(o,np.maximum(d,np.maximum(-.10-v,v-.98)))
            for q in(.50,.94): o=np.minimum(o,np.maximum(np.hypot(v-q,y+.045)-.022,np.maximum(.85-u,u-4.1)))
        else: o=np.minimum(o,np.maximum(np.abs(y+.030-.02*np.sin(u*3.1+i))-.022,np.maximum(np.maximum(.98-u,u-3.96),np.maximum(.06-v,v-.90))))
    return o
prop('Sails',(lambda p:sails(p,'beam'),'WoodDark',(-3.3,-.14,-3.3),(3.3,.14,3.3),.045,900),(lambda p:sails(p,'lath'),'Wood',(-3.5,-.09,-3.5),(3.5,.02,3.5),.028,3600),(lambda p:sails(p,'cloth')*.8,'Linen',(-3.4,-.11,-3.4),(3.4,.05,3.4),.024,2600),lod=.25)

# ---------------------------------------------------------------- a stake that marks free land
prop('LandPost',(un(tube([(0,0,-.1),(.01,0,.6),(0,0,1.18)],[.075,.070,.062]),k=0),'WoodDark',*bx(.12,.12,-.05,1.22),.022,180),(lambda p:np.maximum(np.abs(np.hypot(p[:,0],p[:,1])-.075)-.012,np.abs(p[:,2]-.98)-.045),'Berry',*bx(.12,.12,.9,1.06),.016,160))

# ---------------------------------------------------------------- small growth, drawn by thousands
def growth():
    out=[]
    for name,n,s,m,seed in(('Tuft_A',7,1.05,'Grass',1),('Tuft_B',9,1.25,'Grass',2),('Tuft_C',6,.85,'Grass',3),('Dry_A',8,1.3,'GrassDry',4),('Dry_B',6,1.5,'GrassDry',5)):
        g=np.random.default_rng(seed); c=Poly()
        for i in range(n): a=g.uniform(0,6.3); q=.10*s*g.random(); c.blade(q*math.cos(a),q*math.sin(a),a,g.uniform(.18,.34)*s,g.uniform(.014,.021)*s,g.uniform(.25,.75),m)
        out.append(c.make(name))
    for name,m,seed in(('Bloom_Poppy','Poppy',6),('Bloom_Corn','Corn',7),('Bloom_Daisy','Daisy',8),('Bloom_Butter','Butter',9)):
        g=np.random.default_rng(seed); c=Poly()
        for j in range(4): c.flower(g.normal()*.20,g.normal()*.20,g.uniform(.24,.42),m,g)
        for j in range(5): a=g.uniform(0,6.3); c.blade(g.normal()*.16,g.normal()*.16,a,g.uniform(.18,.30),.016,.5,'Grass')
        out.append(c.make(name))
    g=np.random.default_rng(10); c=Poly()
    for j in range(9): t=g.uniform(0,6.3); r=.22*g.random(); c.blade(r*math.cos(t),r*math.sin(t),t,g.uniform(.9,1.5),.022,g.uniform(.08,.30),'Reed')
    for j in range(2): x,y,hh=g.normal()*.12,g.normal()*.12,g.uniform(1.2,1.5); c.blade(x,y,j*2.,hh,.012,.02,'Reed'); c.blob((x,y,hh),(.035,.035,.13),'Cattail',6)
    out.append(c.make('Reeds'))
    g=np.random.default_rng(11); c=Poly()     # a fern of the forest
    for j in range(8): a=j*.785+g.uniform(-.2,.2); c.blade(.03*math.cos(a),.03*math.sin(a),a,g.uniform(.34,.50),.055,g.uniform(.85,1.15),'Reed',dark=.35)
    out.append(c.make('Fern')); return out
def clear():
    for l in [x for x in bpy.data.objects if x.type in('LIGHT','CAMERA')]: bpy.data.objects.remove(l)
obs=[]
for n in ONLY or list(PR):
    if n in PR:
        for l in((1.,) if ONLY else (1.,LOD[n])): b=build(n,l); b.vertex_groups.clear(); obs.append(b)
if ONLY:
    if 'growth' in ONLY: obs+=growth()
    x=0
    for b in obs: w=max(b.dimensions.x,.5); b.location.x=x+w/2-(b.bound_box[0][0]+b.bound_box[6][0])/2; x+=w+.4
    if ONLY==['Windmill','Sails']: obs[0].location.x=0; obs[1].location=(0,-2.45,AX); x=4
    H=max(b.dimensions.z for b in obs)+.2; W=x; stage(obs,{'':((W/2-W*.35-1.5,-1.7*max(W,H*1.2),H*.8+.4),(W/2 if len(obs)!=2 or ONLY[0]!='Windmill' else 0,0,H*.45),42)},'l-'+ONLY[0]); sys.exit()
obs+=growth()
bpy.ops.export_scene.fbx(filepath=TEX+'Lands.fbx',object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='OFF',bake_anim=False,path_mode='STRIP',bake_space_transform=True)
json.dump(COLORS,open(TEX+'lands.json','w'),indent=1); print('PART done')
