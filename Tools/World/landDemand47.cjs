// Reconstructed from Land47.md; historical stress scenarios, not allocation policy.
const assert = require('node:assert/strict');
const {target, trial} = require('./plan47.json');
function simulate(perRegion, visitors, hold, residents) {
  const waiting = [];
  let first = null, peak = 0, occupied = 0;
  for (let day = 1; day <= 30; day++) {
    if (day > hold + 1) waiting.shift();
    let denied = 0, total = 0;
    const admitted = residents.map((base, i) => {
      const used = base + waiting.reduce((n, row) => n + row[i], 0);
      const next = Math.min(visitors, Math.max(0, perRegion - used));
      denied += Math.max(0, used - perRegion) + visitors - next;
      total += Math.min(used, perRegion) + next;
      return next;
    });
    waiting.push(admitted);
    if (denied && first === null) first = day;
    peak = Math.max(peak, denied);
    occupied = Math.max(occupied, total);
  }
  return {first, peak, occupied};
}
for (const capacity of [trial.baselinePerRegion, trial.primaryPerRegion]) {
  for (const [newcomers, hold, first, peak] of [[0,Infinity,null,0],[20,Infinity,12,20],
      [20,7,null,0],[20,14,12,20],[40,7,7,40],[0,Infinity,1,20]]) {
    const residents = first === 1 ? [100,25,25,25,25] : Array(trial.regions).fill((target-newcomers)/trial.regions);
    const result = simulate(capacity, newcomers/trial.regions, hold, residents);
    if (capacity === 80) assert.deepEqual([result.first,result.peak], [first,peak]);
    if (capacity === 58 && newcomers === 20 && hold === 7) assert.equal(result.first,6);
    console.log(capacity, newcomers, hold, residents[0], result);
  }
}
