// Screening only: no game state is modified. Confirm the cash flow in Unity.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const read=f=>fs.readFileSync(path.resolve(__dirname,'../../conclusion/Assets',f),'utf8');
const src=read('Scripts/World/Realm/Firms.cs'),market=read('Configs/Market.asset');
const names=read('Scripts/World/FarmConfig.cs').match(/enum Item\s*\{([^}]+)/)[1].split(',').map(x=>x.trim());
const prices={};
for(const m of market.matchAll(/- item: (\d+)\s+price: (\d+)\s+target: (\d+)\s+initial: (\d+)\s+daily: (\d+)/g)){
  const [i,price,target,stock,daily]=m.slice(1).map(Number);
  prices[names[i]]={price,target,stock,daily};
}
assert.match(src,/if\(d.who!="" && fee>0\) Earn\(p,d,fee\)/);
assert.match(src,/d.treat==FolkDays\+1/);
const results=[];
for(const m of src.matchAll(/new\(\)\{id="(\w+)"[^\n]*?fee=(\d+),guests=\d+[^\n]*(?=\n([^\n]*))/g)){
 const goods=m[3].match(/gives=Item\.(\w+),givesN=(\d+)/);
 if(!goods||m[3].includes('takes=Item.'))continue;
 const [_,name,q]=goods,qty=+q,g=prices[name],fee=+m[2];
 assert.ok(g&&g.daily>=qty,name);
 for(const tax of [10,20,30]){
   const levy=Math.floor((tax*fee+50)/100);
   let payout=0;
   for(let j=1;j<=qty;j++)payout+=Math.floor(g.price*Math.max(.5,Math.min(2,Math.sqrt((g.target+1)/(g.stock+j+1))))*.85);
   const sellerTax=Math.floor((payout*tax+50)/100);
   results.push({firm:m[1],name,qty,tax,fee,creditedToOwner:fee-levy,netCost:levy,
     grossResale:payout,afterHypotheticalSaleTax:payout-sellerTax-levy,withoutRebate:payout-sellerTax-fee});
 }
}
assert.equal(results.length,12);
console.log(JSON.stringify(results,null,2));

