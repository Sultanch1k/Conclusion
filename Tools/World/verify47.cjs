// Offline planning check. No traffic or Unity simulation.
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const {target, trial:t, openHandsUSD:b} = require('./plan47.json');
const src = fs.readFileSync(path.resolve(__dirname, '../../conclusion/Assets/Scripts/World/Net/Link.cs'), 'utf8');
function value(name) {
  const match = src.match(new RegExp('\\b'+name+'\\s*=\\s*(\\d+(?:\\s*\\+\\s*\\d+)*)\\s*[,;]'));
  assert.ok(match, 'Review Link.cs definition of '+name);
  return match[1].split('+').reduce((n,x)=>n+Number(x),0);
}
const [protocol,limit,packet,header,pose,letters] = ['Protocol','Most','Packet','Head','Person','Letters'].map(value);
const net = path.resolve(__dirname, '../../conclusion/Assets/Scripts/World/Net');
const dedicated = fs.readFileSync(path.join(net,'Dedicated.cs'),'utf8');
const launch = fs.readFileSync(path.resolve(__dirname,'../MainWorld/friends-server.cmd'),'utf8');
const maxDedicated = Number(dedicated.match(/Largest\s*=\s*(\d+)/)?.[1]);
const seats = Number(launch.match(/-seats\s+(\d+)/)?.[1]);
assert.deepEqual([limit,seats,maxDedicated],[8,50,64]);
assert.match(src,/w\.Write\(\(ushort\)slot\)/);
assert.match(src,/w\.Write\(\(ushort\)\(id-wild\)\)/);
assert.match(src,/int Cost\(int id\).*:2\+Person/);
// Two clocks, two counts, sleep, input ack, position, mode, wildlife,
// player count and the terminating ushort. Each pose has a separate ID.
assert.equal(header,16+4+1+4+12+1+1+2+2);
const person=pose+2;
assert.equal(target,200);
assert.deepEqual([protocol,limit,packet,header,pose,letters],[38,8,1180,43,26,2],
  'Network baseline changed. Review the serializer before reusing this estimate.');
assert.equal(Object.values(b).reduce((a,c)=>a+c,0),80);
assert.equal(b.reserve,20);
assert.equal(t.stages.at(-1),target);
assert.ok(t.stages.every((v,i)=>v>(t.stages[i-1]||0)));
const primary = t.regions*t.primaryPerRegion;
const capacity = Math.floor((packet-header)/person);
const land = t.onlineShare.map(share=>{
  assert.ok(share>0 && share<=1);
  const owners=Math.ceil(target/share);
  return {share,owners,shortfall:Math.max(0,owners-primary)};
});
assert.deepEqual(land.map(row=>row.shortfall),[0,110,510]);
assert.equal(primary,t.housing.normal);
assert.equal(capacity,40);
assert.equal(capacity*letters,80);
assert.ok(capacity*person+header<=packet && (capacity+1)*person+header>packet);
console.log(JSON.stringify({protocol,limit,seats,maxDedicated,packet,header,person,upperBoundRecords:capacity,
  playerBytes:target*person,minimumPackets:Math.ceil(target/capacity),maxPerUpdate:capacity*letters,
  minimumUpdatesForAllPlayers:Math.ceil(target/(capacity*letters)),
  primary,expansion:t.regions*t.extraPerRegion,land,kin:target*t.kinPerPlayer,
  cellMeters:t.sideMeters/t.cellsPerSide,plannedUSD:80-b.reserve,reserveUSD:b.reserve},null,2));
