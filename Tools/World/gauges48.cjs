// Compare full-population windows only. No raw player identifiers in output.
const fs=require('node:fs'),path=require('node:path');
for(const dir of process.argv.slice(2)){
 const log=fs.readFileSync(path.join(dir,'server.log'),'utf8').replaceAll(',','.');
 const rows=[...log.matchAll(/GAUGE t (\d+) people 200 frame ([\d./]+) net ([\d./]+) script ([\d./]+) fps (\d+) sent KB\/s (\d+)/g)].map(m=>[+m[1],...m.slice(2,5).flatMap(x=>x.split('/').map(Number)),+m[5],+m[6]]);
 if(!rows.length)throw Error('No full population window: '+dir);
 const median=i=>{const a=rows.map(r=>r[i]).sort((a,b)=>a-b);return +(0.5*(a[Math.floor(a.length/2)]+a[Math.floor((a.length-1)/2)])).toFixed(2)};
 console.log(JSON.stringify({run:path.basename(dir),windows:rows.length,start:rows[0][0],end:rows.at(-1)[0],medianOfWindows:{frame:[1,2,3].map(median),net:[4,5,6].map(median),script:[7,8,9].map(median),fps:median(10),KBs:median(11)},exceptionLines:(log.match(/^.*Exception:/gm)||[]).length}));
}

