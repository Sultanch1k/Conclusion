const fs=require("node:fs"),assert=require("node:assert/strict");
const m=JSON.parse(fs.readFileSync(process.argv[2]||"Checks/OH48/Tools/World/map48.json","utf8"));
const read=f=>fs.readFileSync("conclusion/Assets/Scripts/World/Net/"+f+".cs","utf8");
const scale=+read("Look").match(/const float Fine=(\d+)/)[1];
const bits=read("Link").includes("w.Write((byte)lot)")?8:16;
for(const [fine,width] of [[scale,bits],[30,16]]){
const outside=m.plots.filter(p=>[p.x,p.z].some(v=>Math.round(v*fine)>32767||Math.round(v*fine)<-32768));
const collisions=m.plots.length-new Set(m.plots.map((_,i)=>i%(2**width))).size;
console.log({fine,width,clipped:outside.length,collisions});
if(fine===30&&width===16)assert.equal(outside.length+collisions,0);
}
