# Block 59. The economy of horses for 5, 25, 100 and 200 players, with the numbers read from the game itself.
#   python -X utf8 Tools/World/horse59.py > Docs/Research/Horses59.md
# The same seeds give the same tables. What is assumed and not measured stands in ASSUMED and in the report.
import re, random, statistics as st
RULES=open('Checks/Estate56/Assets/Scripts/World/Horses/HorseRules.cs',encoding='utf-8').read()
def num(key,d): m=re.search(r'(?<![\w.])'+key+r'=(-?[\d.]+)f?',d); return float(m.group(1)) if m else None
def arr(name): m=re.search(name+r'=\{([^}]*)\}',RULES); return [float(x.strip().rstrip('f')) for x in m.group(1).split(',')]
LINES=[]
for m in re.finditer(r'new\(\)\{id="(\w+)",name="([^"]+)"(.*)',RULES):
    b=m.group(3); rank={'Work':0,'Saddle':1,'Noble':2}[re.search(r'HorseClass\.(\w+)',b).group(1)]
    LINES.append(dict(id=m.group(1),name=m.group(2),rank=rank,legend='horse="' in b,royal='royal=true' in b,side=re.search(r'Side\.(\w+)',b).group(1) if 'side=' in b else 'any',**{k:num(k,b) or d for k,d in dict(tier=1,price=0,kmh=35,gain=5,breath=950,turn=1,load=6,eats=0).items()}))
WEEK,TAX=arr('week'),arr('entry'); WORTH,HASTE,SPARE=arr('worth'),arr('haste'),arr('spare')
R={k:num(k,RULES.split('public int[] week')[1]) for k in ('brand','dealer','heal','shoe','tack','shoes','harness','rest','again','mail','trot','cut','fine','licence','loanMore','loanFirst')}
REACH=[tuple(float(v.rstrip('f')) for v in p) for p in re.findall(r'new\((\d+),(\d+)\)',re.search(r'reach=\{(.*?)\}',RULES).group(1))]
TRUST,SEASON=arr('trusted'),num('season',RULES)
care=lambda l:l['price']**.5*6
ASSUMED=dict(talk=14,turns=.82,back=.55,late=.06,other=420,grain=1.0)   # s at the keeper, streets slow one down, share of the way back without a letter, late letters, coins/h of the other trades, coins for a grain

def ride(l,metres,sharp=0):
    """Seconds for a road: pace rises by gain, gallop takes breath, the rest is trot."""
    top,v,s,t,breath,tired,dt=l['kmh']/3.6,0,0,0,l['breath'],False,.1; next_turn=40
    while s<metres:
        want=top*(R['trot'] if tired else 1); v=min(want,v+l['gain']*dt) if v<want else max(want,v-20*dt)
        if sharp and s>=next_turn: v*=max(.35,1-.5/l['turn']*sharp); next_turn+=40
        s+=v*dt; t+=dt
        if tired:
            breath+=l['breath']/R['rest']*dt; tired=breath<l['breath']*R['again']
        else:
            breath-=v*dt; tired=breath<=0
    return t
known={}
def best_kind(l):
    if l["name"] not in known: known[l["name"]]=find_kind(l)
    return known[l["name"]]
def find_kind(l):
    """The best work for the horse: coins an hour before care, and metres an hour."""
    best=None
    for k in range(5):
        if [0,0,1,2,0][k]>l['rank']: continue
        m=sum(REACH[k])/2; t=ride(l,m)/ASSUMED['turns']*(1/.88 if k==4 else 1)
        if t>m/(6.4*HASTE[k])+SPARE[k]: continue
        pay=max(3,m*R['mail']*WORTH[k]*(l['load']/10 if k==4 else 1)*TRUST[int(l['tier'])])*(1-ASSUMED['late'])
        full=t*(1+ASSUMED['back'])+ASSUMED['talk']; c=(pay*3600/full,m*(1+ASSUMED['back'])*3600/full,k)
        if best is None or c[0]>best[0]: best=c
    return best
def upkeep(l,metres): return care(l)*(R['shoe']*metres/R['shoes']+R['tack']*metres/R['harness'])
def hour(l,grain=1.0,war=False):
    pay,metres,k=best_kind(l); eat=l['eats']*3*ASSUMED['grain']*grain        # three days of the game in an hour
    wounds=care(l)*R['heal']*(.9 if war else .05)
    return pay-upkeep(l,metres)-eat-wounds,pay,k
def f(v): return f'{v:,.0f}'.replace(',',' ')
KIND=['лист','пакунок','термінова','грамота','вантаж']
foot=dict(name='позичений',tier=0,kmh=LINES[0]['kmh']*.85,gain=4.5,breath=900,turn=1,load=6,eats=0,price=0,rank=0)
market=[l for l in LINES if not l['legend'] and not l['royal']]
ladder=[min((l for l in market if l['tier']==t),key=lambda l:l['price']) for t in range(1,8)]

class Player:
    def __init__(s,r,share):
        s.hours=r.choice([.5,1,1,2,2,3,5]); s.rider=r.random()<r.choice([.3,.6,.9]); s.coins=0; s.tier=0; s.got={}; s.hired=r.random()<share; s.home=r.choices([0,1,2,3],[.62,.22,.12,.04])[0]; s.stock=[]; s.quit=None; s.fight=r.random()<.3
def world(n,seed,days=60,share=.05,war=False,grain=1,resale=.5,premium=0.,quits=.01):
    r=random.Random(seed); ps=[Player(r,share) for _ in range(n)]; into=out=0.; noble=0; refused=0; second=[]; sold=0; lost=0; elite={6:0,7:0}; want=0
    for d in range(days):
        # A noble horse of every line comes once in a season, and what nobody bought does not add up.
        each=int((d+1)*72/SEASON)-int(d*72/SEASON); fresh={6:3*each,7:each}
        for p in ps:
            if p.quit is not None: continue
            if r.random()<quits: p.quit=d; continue
            if r.random()>.72: continue
            t=p.hours*r.uniform(.6,1.4); l=ladder[p.tier-1] if p.tier else foot; rides=p.rider and r.random()<.8
            if p.tier==0 and not rides: rides=r.random()<.3
            clear,pay,_=hour(l,grain,war and p.fight) if rides else (0,0,0)
            got=(pay if rides else ASSUMED['other'])*t; into+=got; spent=(pay-clear)*t if rides else 0; out+=spent; p.coins+=got-spent-min(got*.35,160*t); out+=min(got*.35,160*t)   # a third goes for bread, house, clothes
            if p.tier:
                w=WEEK[p.tier]/7; out+=w; p.coins-=w
                if p.coins<-w*14: p.tier=0; lost+=1; p.coins=0; continue
            while p.tier<7:
                nxt=ladder[p.tier]; price=nxt['price']; cost=price*(1+R['brand'])+WEEK[p.tier+1]+(R['licence'] if p.tier==2 else 0); old=ladder[p.tier-1]['price'] if p.tier else 0
                used=[x for x in second if x==p.tier+1]; cheap=bool(used) and r.random()<resale
                if cheap: cost-=price*.3
                back=old*(.65 if r.random()<resale else R['dealer']*.9)
                if p.coins+back<cost*1.15: break
                if p.tier+1>=6 and not cheap:
                    want+=1
                    if fresh[p.tier+1]<1: refused+=1; break
                    fresh[p.tier+1]-=1; elite[p.tier+1]+=1
                if r.random()<premium and p.tier+1>=6: p.coins-=0; p.tier=min(7,p.tier+1); p.got.setdefault(p.tier,d); continue      # he bought the horse of the royal stable instead
                p.coins+=back-cost
                if back>old*.5: second.append(p.tier)
                else: into+=back
                if cheap: second.remove(p.tier+1); out+=price*R['cut']; sold+=1
                else: out+=cost
                p.tier+=1; p.got.setdefault(p.tier,d)
    alive=[p for p in ps if p.quit is None]; return ps,alive,into,out,refused,want,sold,lost,len(second),elite
def hours_to():
    rows=[]; total=0; l=foot
    for t in range(1,8):
        nxt=ladder[t-1]; clear=hour(l)[0]; need=nxt['price']*(1+R['brand'])+WEEK[t]+(60 if t==3 else 0)-(l['price']*.45); total+=need/(clear*.7); rows.append((t,nxt,clear,total)); l=nxt
    return rows
print('# Блок 59 · Економіка коней\n\n[ТЕСТ] Усі прогнози синтетичні. Числа коней, робіт і податків читаються просто з `HorseRules.cs`, тому після зміни правил таблиці перераховуються однією командою: `python -X utf8 Tools/World/horse59.py > Docs/Research/Horses59.md`. Насіння сталі, повтор дає ті самі таблиці.\n')
print('Припущення, яких гра не міряла: біля стайничого 14 с, вулиці й повороти забирають 18% швидкості, 55% дороги назад без листа, 6% листів пізно, інше ремесло дає 420 монет за годину, третина заробітку йде на хліб, дім і одяг, гравець заходить у 72% днів на 0,5–5 годин, щодня 1% кидає гру.\n')
print('## Скільки приносить кінь\n\n| Клас | Найдешевший кінь | Ціна | Найкраща робота | Виручка за годину | Чистими за годину | За нестачі корму ×5 | На війні | Податок за тиждень | Годин від початку гри |\n|---|---|---:|---|---:|---:|---:|---:|---:|---:|')
for t,l,_,tot in hours_to():
    c,p,k=hour(l); print(f"| {['','I','II','III','IV','V','VI','VII'][t]} | {l['name']} | {f(l['price'])} | {KIND[k]} | {f(p)} | {f(c)} | {f(hour(l,5)[0])} | {f(hour(l,1,True)[0])} | {f(WEEK[t])} | {tot:.1f} |")
c,p,k=hour(foot); print(f"| 0 | {foot['name']} | 0 | {KIND[k]} | {f(p)} | {f(c)} | | | 0 | 0 |")
print('\nГодини рахують лише листи й 70% заробітку в коня. Хто має ще дім чи ремесло, іде повільніше.\n')
print('## Чи перемагає преміальний\n\nОднаковий вершник, без спорядження. Секунди, менше краще.\n\n| Кінь | Здобувають | Ривок 120 м | 800 м | 5 км | 800 м із 20 поворотами |\n|---|---|---:|---:|---:|---:|')
pick=[l for l in LINES if l['tier']>=6]; best={}
for c,(m,s) in enumerate([(120,0),(800,0),(5000,0),(800,1)]): best[c]=min((ride(l,m,s),l['name'],l['royal']) for l in pick)
for l in sorted(pick,key=lambda l:(l['royal'],-l['kmh'])): print(f"| {l['name']} | {'тестова вітрина' if l['royal'] else 'великий торг' if l['legend'] else 'служба'} | "+' | '.join(f'{ride(l,m,s):.1f}' for m,s in [(120,0),(800,0),(5000,0),(800,1)])+' |')
print('\nПерші місця: '+'; '.join(f"{n}: {best[c][1]}{' (преміальний)' if best[c][2] else ''}" for c,n in enumerate(['ривок','800 м','5 км','повороти']))+'.\n')
print('## Світ за 60 реальних днів\n\nСереднє з 20 світів на рядок.\n\n| Гравців | Умови | Приплив за день на гравця | Вилучено, % | Мають свого коня, % | III і вище, % | VI і вище, % | Перший кінь, медіана днів | Не дістали елітного цього дня, % спроб | Продано між гравцями | Втратили за борг, % |\n|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|')
def line(n,word,**k):
    runs=[world(n,1000+i,**k) for i in range(20)]; A=lambda g:st.mean(g(x) for x in runs); alive=lambda x:max(1,len(x[1]))
    first=[p.got[1] for x in runs for p in x[0] if 1 in p.got]
    print(f"| {n} | {word} | {f(A(lambda x:x[2]/60/n))} | {A(lambda x:100*x[3]/max(1,x[2])):.0f} | {A(lambda x:100*sum(p.tier>0 for p in x[1])/alive(x)):.0f} | {A(lambda x:100*sum(p.tier>2 for p in x[1])/alive(x)):.0f} | {A(lambda x:100*sum(p.tier>5 for p in x[1])/alive(x)):.0f} | {st.median(first):.0f} | {A(lambda x:100*x[4]/max(1,x[5])):.0f} | {A(lambda x:x[6]):.0f} | {A(lambda x:100*x[7]/n):.1f} |"); return runs
for n in (5,25,100,200): line(n,'мир')
line(200,'війна',war=True); line(200,'нестача корму ×5',grain=5); line(200,'усі перепродають',resale=1.); line(200,'ніхто не перепродує',resale=0.)
a=line(200,'преміальний замість елітного у 10%',premium=.1); b=line(200,'преміальний замість елітного у 40%',premium=.4)
print('\n## Попит на стійла\n\n| Дім | Частка гравців | Місць | З підпискою |\n|---|---:|---:|---:|\n| Хата | 62% | 2 | 2 |\n| Садиба | 22% | 2 | 2 |\n| Міський дім | 12% | 2 | 3 |\n| Маєток | 4% | 5 | 5 |')
for s in (.05,.15,.4): print(f'\nПідписка у {s*100:.0f}% гравців: третє стійло відкривається лише власникам міського дому, тобто {s*.12*100:.1f}% усіх гравців, це {200*s*.12:.1f} коня на сервер із 200.')
print('\n## Чи є нескінченні гроші\n')
for l in (ladder[0],ladder[2],ladder[5],ladder[6]): print(f"- {l['name']}: купити за {f(l['price'])} і відразу здати стайничому дає {f(l['price']*R['dealer'])}, втрата {f(l['price']*(1-R['dealer']))}. Продати гравцеві за ту саму ціну: мито {f(l['price']*R['cut'])} і нове тавро {f(l['price']*R['brand'])}.")
