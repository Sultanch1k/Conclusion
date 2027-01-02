// Check inventory by category and phase without counting rooms as buildings.
const assert=require('node:assert/strict');
const {target,trial:t}=require('./plan47.json');
const p=t.property, h=t.housing, n=t.regions;
const sum=a=>a.reduce((x,y)=>x+y,0);
assert.equal(p.normal.length,p.yardTypes.length);
assert.ok(p.normal.every(x=>Number.isInteger(x)&&x>0));
assert.equal(sum(p.normal),t.primaryPerRegion);
assert.equal(sum(p.normal)*n,h.normal);
assert.equal(new Set(p.businessesPerRegion).size,10);
assert.equal(p.businessesPerRegion.length,10);
assert.equal(p.concurrentStarterRooms,target);
const buildings=n*p.apartmentsPerRegion, inns=n*p.innsPerRegion;
const summary={yards:p.normal.map(x=>n*x),buildings,apartments:buildings*p.unitsPerBuilding,
  inns,businesses:n*p.businessesPerRegion.length,fields:n*t.extraPerRegion,
  common:n*p.commonFieldsPerRegion,stations:n};
assert.deepEqual(summary,{yards:[160,80,40,10],buildings:25,apartments:200,inns:10,
  businesses:50,fields:100,common:10,stations:5});
console.log(summary);
