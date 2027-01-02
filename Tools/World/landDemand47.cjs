// Historical 400-lot comparison, independent of the selected launch plan.
// Synthetic cohorts, not live player data. Run with node Tools/World/landDemand47.cjs.
const assert = require('node:assert/strict');
const { target, trial:t } = require('./plan47.json');
const capacity = t.regions*t.baselinePerRegion;
function model(days, newcomers, holdDays, hot=false) {
  // Fixed group and new one-day visitors replacing each other daily.
  // Everyone requests a home. Waiting residents retry before today's newcomers.
  const lots = new Map(), queue = new Map();
  let archived=0, peakWaiting=0, firstShortage=null;
  for(let day=1;day<=days;day++) {
    for(const [id,home] of lots) {
      if(day-home.last>holdDays) { lots.delete(id); archived++; }
    }
    const used=Array(t.regions).fill(0);
    for(const home of lots.values()) used[home.region]++;
    for(let i=0;i<target;i++) {
      const id = i<target-newcomers ? i : target+(day-1)*newcomers+i-(target-newcomers);
      const region = hot && i<target/2 ? 0 : hot ? 1+i%(t.regions-1) : id%t.regions;
      if(lots.has(id)) lots.get(id).last=day;
      else queue.set(id,region);
    }
    let waiting=0;
    for(const [id,region] of queue) {
      if(used[region]<t.baselinePerRegion) {
        lots.set(id,{region,last:day}); used[region]++; queue.delete(id);
      } else {
        waiting++;
        if(id>=target) queue.delete(id); // one-day visitors leave after today
      }
    }
    if(waiting && !firstShortage) firstShortage=day;
    peakWaiting=Math.max(peakWaiting,waiting);
    assert.ok(lots.size<=capacity && used.every(n=>n<=t.baselinePerRegion));
  }
  return {newcomers,holdDays,hot,firstShortage,peakWaiting,occupied:lots.size,archived};
}
const rows=[model(30,0,Infinity),model(30,20,Infinity),model(30,20,7),
  model(30,20,14),model(30,40,7),model(30,0,Infinity,true)];
assert.deepEqual(rows.map(r=>r.firstShortage),[null,12,null,12,7,1]);
assert.deepEqual(rows.map(r=>r.peakWaiting),[0,20,0,20,40,20]);
assert.equal(rows[2].occupied,340);
assert.equal(rows[2].archived,440);
assert.equal(rows[5].occupied,180);
console.table(rows);
