// Paired synthetic demand study. Run with Node, no Unity dependencies.
const assert=require('node:assert/strict');
const {target,trial:t}=require('./plan47.json');
// Archived comparison only. Keep the original inputs for reproducibility.
const regions=t.regions,h={normal:340,capital:[136,51,51,51,51],idleDays:10,auctionDays:2};

assert.equal(h.capital.reduce((a,b)=>a+b),h.normal);
const budgets=[180,220,260,300,320,325,330,335,340,345,350,360,380,400,600,650];
const profiles=[
  ['quiet',600,2,.25,.20],
  ['base',900,3,.32,.20],
  ['capital',900,3,.32,.40],
  ['rush',1400,4,.40,.20]
];
const days=120,warm=30,runs=12;
function random(seed){
  return ()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);
}
// Precompute independent daily attendance, ability to pay and bidding choices.
function generate([name,size,shifts,demand,center],seed){
  const rand=random(seed), people=[], schedule=[];
  function create(day){
    let x=rand();
    return people.push({born:day,wants:rand()<demand,
      region:x<center?0:1+Math.floor((x-center)/(1-center)*(regions-1))})-1;
  }
  const pool=Array.from({length:size},()=>create(0));
  for(let d=0;d<days;d++){
    const online=[];
    for(let i=0;i<shifts*target;i++){
      const j=i+Math.floor(rand()*(size-i));
      [pool[i],pool[j]]=[pool[j],pool[i]];
      if(d && rand()<.02)pool[i]=create(d);
      online.push([pool[i],rand()<.95,rand()<.65,rand(),rand()<.004,rand()<.35]);
    }
    schedule.push(online);
  }
  return {people,schedule};
}
function simulate({people,schedule},total,limit=10,weighted=false){
  const standard=total/regions;
  assert.ok(Number.isInteger(standard));
  const players=people.map(p=>({...p,owner:false,lateUntil:0,active:0}));
  const markets=Array.from({length:regions},()=>({owners:new Set(),sales:[]}));
  let sold=0,closed=0,occupied=0,waiting=0,requests=0,rooms=0,peak=0,evicted=0,debts=0;
  for(let d=0;d<days;d++){
    const measured=d>=warm;
    const candidates=markets.map(()=>[]);
    for(const [id,plays,bids,price,miss] of schedule[d]){
      const p=players[id];
      if(plays){p.last=d;p.active++;}
      if(p.owner && miss && d>=p.lateUntil){p.late=d;p.lateUntil=d+12;}
      if(!p.owner && p.wants && p.active>=3 && plays && d>=p.lateUntil)
        candidates[p.region].push({p,bids,price});
    }
    for(const [r,m] of markets.entries()){
      const per=weighted ? h.capital[r] : standard;
      for(const p of m.owners){
        const debt=d<p.lateUntil && d-p.late>=limit;
        if(d-p.last>=limit || debt){
          m.owners.delete(p);p.owner=false;
          m.sales.push({end:d+h.auctionDays});
          if(measured){evicted++;if(debt)debts++;}
        }
      }
      const applicants=candidates[r];
      const claim=p=>{
        assert.ok(!p.owner && p.region===r);
        p.owner=true;m.owners.add(p);
      };
      // One bid per applicant per day, each closing auction has its own winner.
      const closing=m.sales.filter(s=>s.end===d);
      m.sales=m.sales.filter(s=>s.end>d);
      if(closing.length){
        const bids=applicants.filter(a=>a.bids).sort((a,b)=>b.price-a.price);
        const wins=Math.min(bids.length,closing.length);
        for(let i=0;i<wins;i++)claim(bids[i].p);
        if(measured){sold+=wins;closed+=closing.length;}
      }
      for(const {p} of applicants){
        if(m.owners.size+m.sales.length>=per)break;
        if(!p.owner)claim(p);
      }
      assert.ok(m.owners.size+m.sales.length<=per);
      if(measured)occupied+=m.owners.size;
    }
    if(!measured)continue;
    let live=0;
    for(const [i,[id,,,,,inside]] of schedule[d].entries()){
      const p=players[id];
      if(p.wants && p.active>=3){requests++;if(!p.owner)waiting++;}
      if(!p.owner){rooms++;if(inside)live++;}
      if((i+1)%target===0){peak=Math.max(peak,live);live=0;}
    }
  }
  const shifts=schedule[0].length/target;
  return {fill:100*occupied/((days-warm)*total), unmet:100*waiting/requests,
    rooms:rooms/((days-warm)*shifts),peak, sold:sold/3,closed:closed/3,debts:debts/3,evicted:evicted/3};
}
const results=[];
for(const profile of profiles){
  const samples=Array.from({length:runs},(_,i)=>generate(profile,4701+i));
  for(const n of [...budgets,...(profile[0]==="capital"?[-340]:[])]){
    for(const limit of (profile[0]==='base' && n===340?[7,h.idleDays,14]:[h.idleDays])){
      const rows=samples.map(s=>simulate(s,Math.abs(n),limit,n<0));
      const means=Object.fromEntries(Object.keys(rows[0]).map(k=>[k,
        +(rows.reduce((v,r)=>v+r[k],0)/runs).toFixed(2)]));
      results.push({profile:n<0?"weighted":profile[0],n:Math.abs(n),limit,...means,maxRooms:Math.max(...rows.map(r=>r.peak)),
        worst:+Math.max(...rows.map(r=>r.unmet)).toFixed(2)});
    }
  }
}
assert.equal(results.length,67);
assert.ok(results.every(r=>r.sold<=r.closed && r.fill<=100 && r.maxRooms<=target && r.rooms<=target));
const shortlist=results.filter(r=>r.profile==='base' && r.limit===h.idleDays && r.worst<=5 && r.fill>=80);
assert.ok(shortlist.some(r=>r.n===h.normal));
console.log(JSON.stringify({runs,days,warm,seedStart:4701,profiles,minimumQualifying:shortlist[0]?.n??null,results},null,2));
