// Paired scenarios. Time step is a real day; no Unity or account data.
const assert=require('node:assert/strict');
const {target,trial:t}=require('./plan47.json');
const designs=[[40,18,8,2],[36,16,8,2],[32,16,8,2],[30,15,8,2],[28,14,7,2],[24,12,6,2]];
const scenarios=['peace','front','wealth','low','high'];
const runs=12, days=120, warm=30;
function rng(seed){return ()=>((seed=(1664525*seed+1013904223)>>>0)/4294967296)}
function simulate(seed,scenario){
  const rand=rng(seed),population=[],pool=[];
  const preference=scenario==='wealth'?[.40,.30,.23,.07]:[.54,.27,.15,.04];
  const chance=scenario==='low'?.24:scenario==='high'?.40:.32;
  function newcomer(d){
    const front=Math.floor(d/20)%5;
    const r=Math.floor(rand()*5);
    // Border shock moves new demand, never a building or an existing resident.
    const region=scenario!=='peace'&&rand()<.25?(front+1)%5:r;
    let x=rand(),type=0;
    while(type<3 && (x-=preference[type])>0)type++;
    const p={region,type:rand()<chance?type:-1,flat:rand()<.28,field:rand()<.35,visits:0,late:-1,last:-1};
    return population.push(p)-1;
  }
  for(let i=0;i<900;i++)pool.push(newcomer(0));
  const trace=[];
  for(let d=0;d<days;d++){
    const daily=[];
    for(let i=0;i<3*target;i++){
      const j=i+Math.floor(rand()*(900-i));
      [pool[i],pool[j]]=[pool[j],pool[i]];
      if(rand()<.02)pool[i]=newcomer(d);
      daily.push([pool[i],rand()<.95,rand()<.65,rand()<.004,rand()<.35,rand()<.08]);
    }
    trace.push(daily);
  }
  return designs.map(design=>{
    const cap=[...design,40,20],people=population.map(p=>({...p,rights:new Set()}));
    const stat=Array.from({length:8},()=>({ask:0,unmet:0,held:0,sold:0,listed:0,full:0}));
    const sites=Array.from({length:30},()=>({owners:new Set(),sales:[]}));
    let peak=0;
    for(let d=0;d<days;d++){
      const record=d>=warm;
      for(const [id,plays,,miss] of trace[d]){
        const p=people[id];
        if(plays){p.visits++;p.last=d}
        if(miss&&p.rights.size&&(p.late<0||d>=p.late+12))p.late=d;
      }
      for(let k=0;k<6;k++){
        const bids=[[],[],[],[],[]];
        for(const [id,plays,bid] of trace[d]){
          const p=people[id],home=p.rights.has(p.type);
          const wants=k<4?p.type===k&&p.visits>=3:k===4?!home&&p.flat:home&&p.field;
          if(wants&&plays&&(!p.rights.has(k))&&(p.late<0||d>=p.late+12))
            bids[p.region].push([p,bid]);
        }
        for(let r=0;r<5;r++){
          const m=sites[k*5+r],s=stat[k];
          for(const p of m.owners){
            const voluntary=k===4&&p.rights.has(p.type)||k===5&&!p.rights.has(p.type);
            const overdue=p.late>=0&&d-p.late>=10&&d-p.late<12;
            if(voluntary||d-p.last>=10||overdue){
              m.owners.delete(p);p.rights.delete(k);
              if(!voluntary&&k<4)m.sales.push(d+2);
            }
          }
          function give(p){m.owners.add(p);p.rights.add(k)}
          let closing=m.sales.filter(x=>x===d).length;
          if(record)s.listed+=closing;
          m.sales=m.sales.filter(x=>x>d);
          for(const [p,bid] of bids[r]){
            if(!closing)break;
            if(bid){give(p);closing--;if(record)s.sold++}
          }
          for(const [p] of bids[r]){
            if(m.owners.size+m.sales.length>=cap[k])break;
            if(!p.rights.has(k))give(p);
          }
          assert.ok(m.owners.size+m.sales.length<=cap[k]);
          if(record){s.held+=m.owners.size;s.full+=Number(m.owners.size+m.sales.length===cap[k]);}
        }
      }
      if(!record)continue;
      let live=0;
      for(const [i,[id,,,,inside,farms]] of trace[d].entries()){
        const p=people[id], home=p.rights.has(p.type), flat=p.rights.has(4);
        assert.ok(!(home&&flat)&&(!p.rights.has(5)||home));
        function request(k){stat[k].ask++;if(!p.rights.has(k))stat[k].unmet++}
        if(p.type>=0&&p.visits>=3)request(p.type);
        if(!home&&p.flat)request(4);
        if(home&&p.field)request(5);
        if(!home&&!flat){stat[6].ask++;if(inside)live++;}
        if(!home&&farms)stat[7].ask++;
        if((i+1)%target===0){peak=Math.max(peak,live);live=0;}
      }
    }
    return {stat,peak};
  });
}
const round=x=>+x.toFixed(2),summary=[];
for(const scenario of scenarios){
  const all=Array.from({length:runs},(_,i)=>simulate(i+4750,scenario));
  for(const [i,design] of designs.entries()){
    const n=(days-warm)*runs,cap=[...design,40,20];
    const byType=all[0][i].stat.map((_,k)=>{
      const total=key=>all.reduce((a,b)=>a+b[i].stat[k][key],0);
      return {requestsPerDay:round(total('ask')/n),...(k<6?{
        unmet:round(100*total('unmet')/Math.max(1,total('ask'))),
        fill:round(100*total('held')/n/5/cap[k]),fullDays:round(100*total('full')/n/5),
        closed30:round(30*total('listed')/n),sold30:round(30*total('sold')/n)}:{})};
    });
    const sum=key=>all.reduce((a,b)=>a+b[i].stat.slice(0,4).reduce((x,y)=>x+y[key],0),0);
    summary.push({scenario,design,homes:design.reduce((a,b)=>a+b)*5,
      unmet:round(100*sum('unmet')/sum('ask')),peak:Math.max(...all.map(a=>a[i].peak)),byType});
  }
}
assert.equal(summary.length,30);
// Trial selection: moderate scarcity in both peace and war, protect the starter tier.
const eligible=summary.filter(r=>r.scenario==='front'&&r.unmet>=15&&r.unmet<=20&&
  r.byType[0].unmet<=16&&summary.find(x=>x.scenario==='peace'&&x.homes===r.homes).unmet>=12);
assert.deepEqual(eligible.map(x=>x.design),[t.property.normal]);
console.log(JSON.stringify({runs,days,warm,summary},null,2));
