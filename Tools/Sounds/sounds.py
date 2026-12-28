"""python sounds.py  Synthesises every CONCLUSION effect from noise and damped modes. No samples are used."""
import numpy as np,wave,os
R=44100; OUT='D:/CONCLUSION/Tools/Sounds/out/'; os.makedirs(OUT,exist_ok=True); g=np.random.default_rng(1648)
T=lambda s:np.arange(int(s*R))/R
def filt(x,lo=0,hi=22050,soft=.25):
    f=np.fft.rfftfreq(len(x),1/R); m=1/(1+np.exp(-(np.log2(np.maximum(f,1))-np.log2(max(lo,1)))/soft*3)) if lo else np.ones_like(f)
    m=m/(1+np.exp((np.log2(np.maximum(f,1))-np.log2(hi))/soft*3)); return np.fft.irfft(np.fft.rfft(x)*m,len(x))
noise=lambda s,lo,hi:(lambda x:x/np.abs(x).max())(filt(g.standard_normal(int(s*R)),lo,hi))
env=lambda s,a,d:np.minimum(T(s)/a,1)*np.exp(-np.maximum(T(s)-a,0)/d)
def modes(s,fs,ds,amps,bend=0): t=T(s); return sum(a*np.sin(2*np.pi*f*(t+bend*(1-np.exp(-t*60))/60))*np.exp(-t/d) for f,d,a in zip(fs,ds,amps))
def put(buf,x,at,k=1.):
    i=int(at*R); n=min(len(x),len(buf)-i); 
    if n>0: buf[i:i+n]+=k*x[:n]
def save(n,x,peak=.7,loop=False,rate=R):
    x=np.asarray(x); x=x-x.mean(); 
    if not loop: f=int(.004*R); x[:32]*=np.linspace(0,1,32); x[-f:]*=np.linspace(1,0,f)
    x=x/np.abs(x).max()*peak; ch=1 if x.ndim==1 else x.shape[1]
    w=wave.open(OUT+n+'.wav','wb'); w.setnchannels(ch); w.setsampwidth(2); w.setframerate(R); w.writeframes((x*32767).astype('<i2').tobytes()); w.close()
    print(f'{n:14} {len(x)/R:5.2f}s peak {20*np.log10(peak):5.1f} rms {20*np.log10(np.sqrt((x**2).mean())):6.1f} dBFS')
for i in range(4): # soft boot on grass: heel thump, then crushed blades
    s=.24; x=np.zeros(int(s*R)); put(x,modes(.10,[82+7*i,150+9*i],[.022,.012],[1,.35],bend=.5),0,.9); put(x,noise(.09,500,2600)*env(.09,.004,.022),.002,.35); put(x,noise(.14,1400,6200)*env(.14,.018,.034),.045,.22+.03*i); save(f'step_{i}',filt(x,50,7000),.5)
for i in range(3): # axe in green wood
    s=.42; p=1+.06*(i-1); x=np.zeros(int(s*R)); put(x,noise(.02,900,7500)*env(.02,.0006,.005),0,.9); put(x,modes(.3,[172*p,318*p,512*p,905*p],[.060,.040,.026,.012],[1,.65,.45,.25]),.001,.8); put(x,noise(.12,300,1800)*env(.12,.002,.026),.002,.4)
    for k in range(3): put(x,noise(.02,1500,6000)*env(.02,.0008,.004),.07+.05*k+.02*g.random(),.10)
    save(f'chop_{i}',x,.72)
for i in range(3): # pick on rock
    s=.5; p=1+.05*(i-1); x=np.zeros(int(s*R)); put(x,noise(.015,2200,12000)*env(.015,.0004,.003),0,.7); put(x,modes(.45,[2140*p,3320*p,4870*p,6410*p],[.075,.05,.03,.016],[.5,.34,.2,.12]),0,.42); put(x,modes(.12,[240*p,410*p],[.02,.014],[1,.6]),0,.7); put(x,noise(.2,1200,5000)*env(.2,.02,.035),.05,.13); save(f'pick_{i}',x,.6)
for i in range(3): # leaves and berries
    s=.42; x=np.zeros(int(s*R))
    for k in range(9+i): at=.02+.27*g.random(); d=.03+.05*g.random(); put(x,noise(d+.05,1300+900*g.random(),7800)*env(d+.05,.012,d*.4),at,.25+.5*g.random())
    put(x,modes(.05,[620+90*i,980],[.007,.005],[1,.4]),.30,.35); save(f'rustle_{i}',filt(x,350,9000),.42)
for i in range(2): # sickle through straw
    s=.46; t=T(s); sw=np.exp(-((t-.15)/.06)**2); x=noise(s,900,5200)*sw*.5+noise(s,3600,10500)*np.exp(-((t-.21)/.05)**2)*(.6+.4*np.abs(np.sin(2*np.pi*(46+6*i)*t))); save(f'reap_{i}',x,.42)
s=.34; t=T(s); save('jump',noise(s,260,1900)*np.exp(-((t-.09)/.055)**2)+.5*noise(s,1500,5000)*np.exp(-((t-.05)/.03)**2),.34)
x=np.zeros(int(.34*R)); put(x,modes(.2,[68,118,190],[.045,.028,.014],[1,.6,.3],bend=.6),0,1); put(x,noise(.2,500,3800)*env(.2,.004,.04),.004,.38); save('land',x,.62)
s=.9; x=np.zeros(int(s*R))
for k,at in enumerate((0,.27,.54)): put(x,modes(.2,[430,760,1220],[.035,.02,.012],[1,.5,.3]),at,.8); put(x,noise(.015,1500,8000)*env(.015,.0005,.004),at,.5)
save('craft',x,.5)
def tone(f,s,d,k=(1,.25,.08)): t=T(s); return sum(a*np.sin(2*np.pi*f*(j+1)*t)*np.exp(-t/(d/(1+.7*j))) for j,a in enumerate(k))*np.minimum(t/.004,1)
def chime(n,notes,gap,d,peak): x=np.zeros(int((gap*len(notes)+d*5)*R)); [put(x,tone(f,d*5,d),i*gap) for i,f in enumerate(notes)]; save(n,x,peak)
chime('ui_open',(523.25,783.99),.055,.07,.26); chime('ui_close',(659.25,440),.050,.055,.22); chime('ui_click',(880,),.02,.022,.22); chime('ui_hover',(1318.5,),.01,.010,.08); chime('ui_done',(523.25,659.25,783.99,1046.5),.085,.13,.30); chime('ui_error',(233.08,196),.10,.08,.28); chime('ui_talk',(587.33,739.99,659.25),.075,.06,.24)
x=np.zeros(int(.6*R))
for k in range(5): p=1+.10*g.random(); put(x,modes(.35,[2650*p,4180*p,6230*p],[.07,.045,.025],[1,.6,.3]),.055*k+.02*g.random(),.5+.4*g.random())
save('coins',x,.34)
s=.16; x=np.zeros(int(s*R)); put(x,modes(.12,[190,330],[.02,.012],[1,.5]),0,.8); put(x,noise(.08,700,4200)*env(.08,.003,.018),.0,.3); save('item',x,.38)
# --- stereo beds, crossfaded into seamless loops
def bed(n,s,make,peak):
    F=2.; x=make(s+F); k=int(F*R); u=np.linspace(0,1,k)[:,None]; y=x[:int(s*R)].copy(); y[:k]=y[:k]*np.sqrt(u)+x[int(s*R):int(s*R)+k]*np.sqrt(1-u); save(n,y,peak,True)
def wind(s,a): 
    t=T(s); return np.column_stack([noise(s,90,620)*(.55+.25*np.sin(2*np.pi*t/9.1+p)+.18*np.sin(2*np.pi*t/3.7+2*p))+.30*noise(s,1400,4600)*(.4+.35*np.sin(2*np.pi*t/7.3+p)) for p in(0,.7)])*a
def day(s):
    x=wind(s,.20); at=.6
    while at<s-1.2:
        pan=g.random(); far=.25+.75*g.random(); kind=g.integers(3); b=np.zeros(int(1.1*R))
        if kind==0:
            f0=3000+900*g.random()
            for k in range(g.integers(3,7)): d=.055; t=T(d); f=f0*(1+.16*np.sin(np.pi*t/d)); put(b,np.sin(2*np.pi*np.cumsum(f)/R)*np.sin(np.pi*t/d)**2,.095*k)
        elif kind==1:
            f0=2300+500*g.random()
            for k,r in enumerate((1,1.24,.92)): d=.13; t=T(d); f=f0*r*(1-.10*t/d); put(b,np.sin(2*np.pi*np.cumsum(f)/R)*np.sin(np.pi*t/d)**1.5,.17*k)
        else:
            d=.7; t=T(d); f=3900+320*np.sin(2*np.pi*19*t); put(b,np.sin(2*np.pi*np.cumsum(f)/R)*np.sin(np.pi*t/d)**2*.7,0)
        i=int(at*R); n=min(len(b),len(x)-i); x[i:i+n]+=(.11*far*b[:n])[:,None]*np.array([np.sqrt(1-pan),np.sqrt(pan)]); at+=.7+2.6*g.random()
    return x
def night(s):
    x=wind(s,.15); t=T(s)
    for f,rt,pan,a in((4150,2.1,.25,.050),(4420,1.7,.8,.042),(3870,2.6,.55,.030)):
        gate=np.clip(np.sin(2*np.pi*rt*t+pan*9)*3-.6,0,1)*(.5+.5*np.sin(2*np.pi*31*t)); x+=(a*np.sin(2*np.pi*f*t)*gate)[:,None]*np.array([np.sqrt(1-pan),np.sqrt(pan)])
    return x
bed('amb_day',32,day,.40); bed('amb_night',20,night,.32)
# --- hunting
s=.5; t=T(s); save('draw',noise(s,350,1700)*np.clip(np.sin(2*np.pi*(17+26*t)*t),0,1)**6*np.linspace(.4,1,len(t)),.26)
x=np.zeros(int(.42*R)); put(x,modes(.3,[146,293,441],[.055,.035,.02],[1,.5,.25],bend=.4),0,1); put(x,noise(.02,900,6000)*env(.02,.0006,.005),0,.7); put(x,noise(.3,1400,6500)*env(.3,.03,.07),.02,.32); save('shot',x,.6)
s=.36; t=T(s); save('swing',noise(s,350,2600)*np.exp(-((t-.19)/.055)**2),.4)
for i in range(2): x=np.zeros(int(.26*R)); put(x,modes(.2,[118+16*i,204,330],[.03,.02,.012],[1,.6,.3],bend=.5),0,1); put(x,noise(.09,500,3200)*env(.09,.001,.018),0,.55); save(f'hit_{i}',x,.62)
def voice(s,f0,forms,rough,breath,shape):
    t=T(s); f=f0(t/s); ph=2*np.pi*np.cumsum(f*(1+rough*filt(g.standard_normal(len(t)),0,40)*6))/R; src=sum(np.sin(k*ph)/k**.9 for k in range(1,26))+breath*noise(s,300,5000)*3
    return sum(a*filt(src,c*.72,c*1.38,.18) for c,a in forms)*shape(t/s)
bell=lambda a,b:(lambda u:np.clip(u/a,0,1)*np.clip((1-u)/b,0,1))
save('hurt',voice(.34,lambda u:178-62*u,[(620,1),(1080,.55),(2400,.15)],.02,.10,bell(.07,.7)),.5)
x=np.zeros(int(.62*R)); put(x,voice(.24,lambda u:92-22*u,[(330,1),(760,.6),(1700,.2)],.16,.35,bell(.1,.6)),0,1); put(x,voice(.28,lambda u:80-20*u,[(300,1),(700,.6),(1500,.2)],.18,.4,bell(.1,.6)),.30,.8); save('grunt',x,.55)
save('squeal',voice(.62,lambda u:520+430*np.sin(np.pi*np.clip(u*1.15,0,1))-120*u,[(1050,1),(2300,.8),(3700,.35)],.05,.12,bell(.06,.45)),.42)
save('growl',voice(1.0,lambda u:74+16*np.sin(np.pi*u),[(280,1),(640,.7),(1350,.3)],.22,.45,bell(.2,.4)),.5)
save('howl',voice(2.6,lambda u:330+300*np.clip(u/.28,0,1)**.7-190*np.clip((u-.62)/.38,0,1)**1.5+9*np.sin(2*np.pi*5*u*2.6)*np.clip(u*2-.5,0,1),[(520,1),(1050,.35),(1900,.08)],.01,.03,bell(.16,.4)),.5)
save('yelp',voice(.30,lambda u:640+420*np.exp(-((u-.25)/.2)**2)-260*u,[(950,1),(1900,.6),(3100,.2)],.02,.06,bell(.05,.6)),.42)

# --- roe deer: a hoarse bark of alarm and a cry of pain
save('bark',voice(.36,lambda u:395-215*u,[(780,1),(1580,.7),(2700,.3)],.20,.55,bell(.05,.6)),.5)
save('bleat',voice(.46,lambda u:700+170*np.sin(np.pi*u)-170*u,[(1250,1),(2500,.6),(3900,.25)],.05,.14,bell(.07,.5)),.38)

# --- firearms, steel and the bear
x=np.zeros(int(1.9*R)); put(x,noise(.05,300,11000)*env(.05,.0004,.012),.0,1.); put(x,modes(.5,[46,71,118],[.11,.07,.04],[1,.8,.4],bend=.9),.001,1.3); put(x,noise(.5,60,1500)*env(.5,.001,.075),.002,1.1); put(x,noise(1.8,80,900)*env(1.8,.05,.42),.05,.30); [put(x,noise(.6,90,700)*env(.6,.02,.13),at,k) for at,k in((.34,.20),(.62,.12),(.95,.07))]; save('musket',x,.85)
x=np.zeros(int(1.25*R)); [put(x,noise(.30,1500,6500)*np.sin(np.pi*T(.30)/.30)**2,at,.32) for at in(.0,.36,.68)]; [put(x,modes(.12,[620,1480,2650],[.02,.014,.008],[1,.6,.3]),at,.6) for at in(.31,.66,1.02)]; put(x,modes(.1,[1900,3300],[.012,.008],[1,.5]),1.08,.7); save('reload',x,.36)
s=.42; t=T(s); x=noise(s,900,6800)*np.exp(-((t-.17)/.05)**2); put(x,modes(.32,[2380,3910,5630],[.09,.06,.035],[1,.55,.3]),.10,.12); save('blade',x,.42)
save('roar',voice(1.7,lambda u:66+34*np.sin(np.pi*np.clip(u*1.2,0,1))-14*u,[(260,1),(560,.9),(1150,.45),(2300,.12)],.24,.55,bell(.16,.45)),.72)
save('bear',voice(.9,lambda u:58+12*np.sin(np.pi*u),[(230,1),(520,.7),(1000,.3)],.26,.5,bell(.15,.5)),.55)

x=np.zeros(int(3.2*R)) # an iron rail struck in alarm
for k in range(6): at=.36*k; put(x,modes(1.5,[523,1187,1746,2610,3480],[.42,.30,.20,.12,.07],[1,.7,.45,.3,.15]),at,.8+.1*(k%2)); put(x,noise(.02,1500,9000)*env(.02,.0005,.005),at,.4)
save('alarm',x,.5)
# a tree goes down: the trunk creaks and cracks, the crown rushes through the air, the ground answers at 1.5 s
s=3.0; x=np.zeros(int(s*R)); h=np.random.default_rng(23)
for at in np.sort(h.uniform(0,1.05,26)): put(x,modes(.09,[h.uniform(210,420),h.uniform(700,1300)],[.016,.008],[1,.5],bend=.3),at,.10+.30*at)
for at in (.02,.55,.98): put(x,modes(.3,[96,187,340],[.05,.03,.02],[1,.7,.4],bend=.6),at,.5); put(x,noise(.12,900,7000)*env(.12,.001,.022),at,.55)
t=T(1.7); put(x,noise(1.7,500,5200)*np.clip(t/1.5,0,1)**2.4*np.exp(-np.maximum(t-1.5,0)/.06),0,.55)
put(x,modes(.7,[44,67,103],[.16,.10,.05],[1,.8,.5],bend=.7),1.5,1.25); put(x,noise(1.2,300,4200)*env(1.2,.004,.20),1.5,.75); put(x,noise(1.1,1800,8000)*env(1.1,.03,.30),1.52,.28)
save('fall',filt(x,38,9000),.72)
for i in range(3): # hammer on hot iron over an anvil: a dull blow, then the ring of the horn
    s=.9; p=1+.035*(i-1); x=np.zeros(int(s*R)); put(x,noise(.012,1800,11000)*env(.012,.0004,.0025),0,.55); put(x,modes(.85,[1180*p,2460*p,3710*p,5230*p,6890*p],[.19,.14,.085,.05,.03],[.5,.42,.26,.14,.08]),.0006,.55); put(x,modes(.16,[196*p,352*p],[.030,.020],[1,.55]),0,.8)
    if i==2: put(x,modes(.3,[1230*p,2510*p,3790*p],[.07,.05,.03],[.4,.3,.2]),.17,.28)
    save(f'anvil_{i}',filt(x,120,9500),.55)
for i in range(2): # a blunt blade drawn over a stretched hide
    s=.62; t=T(s); a=np.exp(-((t-.26)/.13)**2); x=noise(s,420,2600)*a*(.72+.28*np.sin(2*np.pi*(31+5*i)*t))+.35*noise(s,2400,6200)*a; put(x,modes(.2,[118,176],[.05,.03],[1,.5]),.06,.22); save(f'scrape_{i}',x,.34)
