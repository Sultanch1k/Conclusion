"""Stalls of a yard (block 59): one bay, 1.95 wide and 3.2 deep, that stands in a row as often as the home allows, a wall for the open end, and the door of a place that is locked.
blender -b --factory-startup -P stable.py -- [preview names]   (writes out/Stable.fbx, stable.json).   The front looks to -Y. Every country builds them from its own material."""
import os
_Q=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'station.py'),encoding='utf8').read()
exec(_Q.split('\n# ---- the regiment')[0])
PR.clear(); LOD.clear()
H=.975; F,K=-1.5,1.5                               # half of a bay, the front, the back
pal=lambda x0,x1,y,h:[cone((x0+(x1-x0)*(i+.5)/n,y,0),(x0+(x1-x0)*(i+.5)/n,y,h+.05*((i*7)%3)),.125,.105) for n in[max(1,round(abs(x1-x0)/.244))] for i in range(n)]
paly=lambda y0,y1,x,h:[cone((x,y0+(y1-y0)*(i+.5)/n,0),(x,y0+(y1-y0)*(i+.5)/n,h),.125,.105) for n in[round((y1-y0)/.25)] for i in range(n)]
back=slab(-H,H,K-.16,K,-.02,2.3,.0); side=slab(-.08,.08,-.3,K,-.02,2.3,.02)
def eave(p): return both_(move(roof(9,2.15,2.05,3.05,8.6,p,.18),0,0),box((0,0,2.6),(H+.06,2.3,1.2),.0))
def bay(name,wall,mat,pole,roofk,roofm,rib):
    z=2.20
    prop('StallBay_'+name,(wall(back),mat,*B(-H,H,K-.3,K+.1,0,2.5),.045,900),
     # The left post and the boards between two horses; the last right post belongs to the end wall.
     (un(post(-H,F,z+.08,.095),box((0,F,z),(H,.075,.085),.0),box((-H,0,z+.02),(.06,1.5,.07),.01),plank(-H-.035,-H+.035,-.95,1.35,.14,1.20,0,1) if False else slab(-H-.035,-H+.035,-.95,1.38,.14,1.22,.015),box((-H,.2,1.27),(.05,1.2,.045),.015),k=.01),pole,*B(-H-.12,H,F-.12,K,0,2.4),.028,1500),
     # A rack with hay on the back wall, a manger under it.
     (un(slab(-.72,.72,.92,.98,.34,.80,.01),slab(-.72,.72,1.28,1.34,.34,.80,.01),slab(-.72,.72,.95,1.32,.34,.40,.01),*[slab(x-.03,x+.03,.95,1.32,.34,.80,.01) for x in(-.70,.70)],*[cone((-.66+.22*i,1.05,1.02),(-.66+.22*i,1.02,1.62),.018) for i in range(7)],box((0,1.05,1.02),(.72,.03,.03),.01),box((0,1.02,1.62),(.72,.03,.03),.01),k=0),'Wood',*B(-.8,.8,.88,1.4,.3,1.7,.04),.020,1500),
     (un(bump(ell((0,1.13,.76),(.60,.17,.13)),lambda p:.03*np.sin(p[:,0]*31+p[:,2]*9)*np.sin(p[:,1]*27+p[:,2]*19)),bump(ell((0,1.18,1.36),(.62,.13,.24)),lambda p:.03*np.sin(p[:,0]*29+p[:,2]*11)*np.sin(p[:,1]*27+p[:,2]*21)),bump(slab(-.86,.86,-1.25,.9,-.05,.04,.03),lambda p:.014*np.sin(p[:,0]*23+p[:,1]*7)*np.sin(p[:,1]*19-p[:,0]*5)),k=0),'Straw' if 'Straw' in COLORS else 'Thatch',*B(-.9,.9,-1.3,1.35,-.05,1.65),.030,1300),
     # The bar before the chest of the horse, an iron ring, a bucket.
     (un(cone((-H+.1,F,1.02),(H-.1,F,1.02),.045),k=0),pole,*B(-H,H,F-.1,F+.1,.9,1.15,.04),.018,220),
     (un(ring(-H,F-.10,1.55,.075,.016),ring(.55,K-.18,1.95,.10,.016),k=0),'Iron',*B(-H-.15,.75,F-.25,K,1.4,2.1,.04),.012,260),
     (eave(roofk),roofm,*B(-H-.07,H+.07,-2.4,2.4,1.6,3.3),.050,2600),*rib,lod=.25)
    prop('StallEnd_'+name,(wall(un(side,k=0)),mat,*B(-.3,.3,-.45,K+.1,0,2.4),.045,700),
     (un(post(0,F,z+.08,.095),box((0,0,z+.02),(.06,1.5,.07),.01),k=.01),pole,*B(-.15,.15,F-.15,K,0,2.4),.026,500),
     (wall(un(both_(lambda p:np.maximum(np.abs(p[:,0])-.07,p[:,2]-(2.95-.44*np.abs(p[:,1]))),slab(-.1,.1,-1.5,1.5,2.18,3.0,.0)),k=0)),mat,*B(-.15,.15,-1.6,1.6,2.1,3.05),.040,300),lod=.25)
bay('Host',clay,'Lime','WoodDark','thatch','Thatch',())
bay('Tsar',logs_,'Beam','WoodDark','shake','Shake',())
bay('Crown',plas,'White','WoodDark','tile','Tile',())
bay('Khan',plas,'Sand','WoodDark','tile','Tile',())
bay('Free',lambda f:un(f,k=0) if False else grooves(f,.25,.05),'Pole','Pole','thatch','Thatch',())
# The place that is locked: a door of boards, two crossed bars, a padlock.
prop('StallLock',(un(*[slab(-.86+.246*i,-.86+.246*i+.226,F-.03,F+.02,.10,1.95-.03*(i%2),.01) for i in range(7)],k=0),'Wood',*B(-.9,.9,F-.1,F+.1,0,2.0,.04),.022,900),
 (un(box((0,F-.055,.42),(.86,.025,.065),.01),box((0,F-.055,1.62),(.86,.025,.065),.01),box((0,F-.06,1.02),(1.00,.022,.06),.01,R('Y',34)),box((0,F-.06,1.02),(1.00,.022,.06),.01,R('Y',-34)),k=0),'WoodDark',*B(-.95,.95,F-.12,F,.3,1.75,.04),.020,700),
 (un(box((0,F-.13,1.00),(.105,.035,.095),.02),cone((-.06,F-.13,1.08),(-.06,F-.13,1.17),.014),cone((.06,F-.13,1.08),(.06,F-.13,1.17),.014),cone((-.06,F-.13,1.17),(.06,F-.13,1.17),.014),k=.004),'Gilt',*B(-.15,.15,F-.2,F-.05,.85,1.25,.03),.009,420),lod=.3)
_E=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'folk.py'),encoding='utf8').read().split('\nsc=bpy.context.scene; RES=')[1]
exec('sc=bpy.context.scene; RES='+_E.replace('Folk.fbx','Stable.fbx').replace('folk.json','stable.json').replace('+.35','+.8'))
