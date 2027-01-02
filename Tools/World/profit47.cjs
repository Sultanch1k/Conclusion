// Scenario model; inputs for fees, supplies and repairs come from the project.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const read=f=>fs.readFileSync(path.resolve(__dirname,'../../conclusion/Assets',f),'utf8');
const src=read('Scripts/World/Realm/Firms.cs');
const items=read('Scripts/World/FarmConfig.cs').match(/enum Item\s*\{([^}]+)/)[1].split(',').map(s=>s.trim());
const prices=Object.fromEntries([...read('Configs/Market.asset').matchAll(/- item: (\d+)\s+price: (\d+)/g)].map(m=>[items[m[1]],+m[2]]));
prices.Glass ??= 12; // Trial replacement cost, missing from Market.asset
const firms={};
for(const m of src.matchAll(/id="(\w+)".*?price=(\d+),fee=(\d+),guests=(\d+),need=Item\.(\w+),daily=(\d+),mend=(.+?),breaks=/g)){
  const repair=[...m[7].matchAll(/new\(Item\.(\w+),(\d+)\)/g)].reduce((s,a)=>s+prices[a[1]]*a[2],0);
  firms[m[1]]={price:+m[2],fee:+m[3],guests:+m[4],cost:prices[m[5]]*m[6],repair};
}
assert.equal(Object.keys(firms).length,14);
for(const [id,p] of Object.entries(firms))assert.ok(p.repair>0&&p.cost>0,id+JSON.stringify(p));
const types=['Shop','Shynok','Bakery','Smoke','Banya','Barber','Kavyarnia','Hunters','Archery','Fence','Yam'];
const rates=[.09,.06,.045,.02,.025,.02,.02,.015,.035,.025,.04];
const shifts=[.9,.8,.9,.75,.7,1.3,.7,.8,1.5,1.4,1.1];
const stations=['YamCrown','YamHost','YamTsar','YamKhan','YamSich'];
const target=require('./plan47.json').target;
const scenarios=['peace','front','disruption','noPlayers'];
const rows=[],round=v=>+v.toFixed(2);
for(const mode of scenarios){
  let seed=4712;
  const rand=()=>((seed=(1664525*seed+1013904223)>>>0)/4294967296);
  const sum=types.map(()=>({net:0,requests:0,served:0,loss:0,days:0,price:0,gross:0}));
  for(let run=0;run<12;run++){
    const broken=new Set();
    for(let d=0;d<120;d++){
      const front=mode==='front'||mode==='disruption',hot=Math.floor(d/20)%5;
      const traffic=Array.from({length:5},()=>Array(11).fill(0));
      for(let i=0;i<target;i++){
        const r=front&&rand()<.25?(hot+1)%5:Math.floor(rand()*5);
        for(let k=0;k<types.length;k++)if(rand()<rates[k]*(front?shifts[k]:1)&&mode!=='noPlayers')traffic[r][k]++;
      }
      for(let r=0;r<5;r++)for(let k=0;k<types.length;k++){
        const id=k===10?stations[r]:types[k],p=firms[id],s=sum[k],count=traffic[r][k],key=r*11+k;
        const hard=mode==='disruption',tax=hard?30:front&&r===hot?20:10;
        const supply=rand()<(hard?.55:front&&r===hot?.75:.95);
        const cost=hard?1.8:front&&r===hot?1.4:1;
        s.requests+=count;s.days++;s.price+=p?.price||0;
        let gross=0,net=0;
        if(!k){
          // A test basket. Shelf tax is paid by customer, independently of shop margin.
          const units=supply?count+6:0;
          gross=units*24;net=gross-units*18*cost;s.served+=supply?count:0;
        }else{
          if(broken.has(key)){
            if(rand()<(hard?.35:.85)){net-=p.repair*cost;broken.delete(key)}
            else continue;
          }
          const npc=Math.round(p.guests*p.fee*(supply?1:.35)*(.85+.3*rand()));
          const levy=x=>Math.floor((x*tax+50)/100);
          gross=npc+count*p.fee;
          net+=Math.min(p.guests*p.fee*4,npc-levy(npc)+count*(p.fee-levy(p.fee)))-(supply?p.cost*cost:0);
          s.served+=count;
          if(rand()<.12)broken.add(key);
        }
        s.net+=net;s.gross+=gross;s.loss+=Number(net<0);
      }
    }
  }
  for(const [k,s] of sum.entries()){
    assert.equal(s.days,7200);
    rows.push({mode,type:types[k],visits:round(s.requests/s.days),served:round(s.served/s.days),
      gross:round(s.gross/s.days),net:round(s.net/s.days),negativePct:round(100*s.loss/s.days),
      payback:k&&s.net>0?round(s.price/s.net):null});
  }
}
assert.equal(rows.length,44);
 // Prospective owners: one preferred type and district per applicant, no automatic reallocation.
const investors=[];
for(const applicants of [45,90,135]){
  let seed=8123;
  const rand=()=>((seed=(1664525*seed+1013904223)>>>0)/4294967296);
  const front=rows.filter(r=>r.mode==='front');
  const weights=front.map(x=>1+x.net/200+x.visits/2);
  const totals=weights.map(()=>({asks:0,waiting:0}));
  for(let trial=0;trial<1000;trial++){
    const occupied=new Set();
    for(let i=0;i<applicants;i++){
      let x=rand()*weights.reduce((a,b)=>a+b),k=0;
      while(k<weights.length-1&&(x-=weights[k])>0)k++;
      const region=rand()<.25?trial%5:Math.floor(rand()*5);
      const key=k*5+region;
      totals[k].asks++;
      if(occupied.has(key))totals[k].waiting++;
      occupied.add(key);
    }
  }
  assert.equal(totals.reduce((a,b)=>a+b.asks,0),1000*applicants);
  investors.push({applicants,types:totals.map((v,i)=>({type:types[i],requests:round(v.asks/1000),waiting:round(v.waiting/1000)}))});
}
console.log(JSON.stringify({rates,shifts,firms,rows,investors},null,2));
