// Proposed policy only. Inputs are elapsed real days excluding server downtime.
const assert = require('node:assert/strict');
function property({idle=0, overdue=0, dispute=false, archived=true, listed=0}={}) {
  if(dispute) return 'review';
  const age=Math.max(idle,overdue);
  if(age<5) return 'held';
  if(age<7) return 'warning';
  if(age<10) return 'grace';
  if(!archived) return 'archive-required';
  return listed<2 ? 'auction' : 'settlement-review';
}
function office(days) {
  return days>=7?'vacancy':days>=3?'deputy':'active';
}
const cases=[
  [{},'held'],[{idle:5},'warning'],[{idle:7},'grace'],[{overdue:7},'grace'],
  [{idle:9.99},'grace'],[{idle:10,archived:false},'archive-required'],
  [{idle:10},'auction'],[{overdue:10},'auction'],[{idle:10,dispute:true},'review'],
  [{idle:12,listed:2},'settlement-review'],[{idle:0,overdue:8},'grace'],
  [{idle:8,overdue:0},'grace']
];
for(const [input,expected] of cases) assert.equal(property(input),expected);
assert.deepEqual([0,3,6,7].map(office),['active','deputy','deputy','vacancy']);
console.log('PASS: 12 pre-transfer property scenarios, 4 office scenarios. No persistent state changed.');
