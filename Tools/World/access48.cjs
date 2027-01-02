// First-pass travel audit of the two sketches. Grid routing, not a Unity NavMesh test.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const html=fs.readFileSync(path.join(__dirname,'atlas47.html'),'utf8').replace('CATALOG',JSON.stringify(require('./catalog47.json')));
const script=html.split('<script>')[1].split('</script>')[0].split('try{if(query.has')[0];
const stub=new Proxy({},{get:(_,key)=>key==='getContext'?()=>stub:()=>{}});
const document={createElement:()=>stub,querySelector:()=>stub};
function audit({size,items,water,bridges,titles,anchors,tributaries}) {
 const n=400,step=size/n,side=2000/n,area=n*n,wet=new Uint8Array(area);
 const index=(x,y)=>Math.floor(y/side)*n+Math.floor(x/side);
 const xy=i=>[(i%n+.5)*side,(Math.floor(i/n)+.5)*side];
 const metres=i=>xy(i).map((v,j)=>Math.round((v-1000)*(j?-1:1)*size/2000));
 // Same water mask as the atlas, with small tributaries included.
 for(let i=0;i<area;i++){const [x,y]=xy(i);wet[i]=Number(water(x,y));}
 for(const route of tributaries)for(let k=1;k<route.length;k++){
  const [x,y]=route[k-1],dx=route[k][0]-x,dy=route[k][1]-y,l=Math.hypot(dx,dy);
  for(let i=0;i<=l;i++)for(let j=-4;j<=4;j++){
   const u=x+dx*i/l+dy*j/l,v=y+dy*i/l-dx*j/l;
   if(u>=0&&u<2000&&v>=0&&v<2000)wet[index(u,v)]=1;
  }
 }
 for(const [x,y] of bridges)for(let j=-1;j<=1;j++)for(let i=-9;i<=9;i++)wet[index(x,y)+j*n+i]=0;
 const d=new Float64Array(area).fill(Infinity),heap=[];
 function offer(i,v){
   if(v>=d[i])return;
   d[i]=v;let j=heap.length;
   while(j>0){const parent=(j-1)>>1;if(heap[parent][0]<=v)break;heap[j]=heap[parent];j=parent}
   heap[j]=[v,i];
 }
 const sources=items.filter(p=>p.g===1||p.g===9||p.g===11||p.g===6&&[0,1,2,3,7,12,14,15,16,17,19].includes(p.t)||p.g===4&&[5,6,11].includes(p.t));
 let off=0;
 for(const p of sources){const i=index(p.x,p.y);if(wet[i])off++;else offer(i,0)}
 let last=-1;
 while(heap.length){
   const [cost,i]=heap[0],end=heap.pop();
   if(heap.length){
     let a=0;
     while(2*a+1<heap.length){
       let j=2*a+1;if(j+1<heap.length&&heap[j+1][0]<heap[j][0])j++;
       if(heap[j][0]>=end[0])break;heap[a]=heap[j];a=j;
     }
     heap[a]=end;
   }
   if(cost!==d[i])continue;
   assert.ok(cost>=last);last=cost;
   for(let dy=-1;dy<=1;dy++)for(let dx=-1;dx<=1;dx++){
    const j=i+dx+n*dy;
    if(j<0||j>=area||wet[j]||i%n+dx<0||i%n+dx>=n||(!dx&&!dy))continue;
    if(dx&&dy&&(wet[i+dx]||wet[i+n*dy]))continue;
    offer(j,cost+step*(dx&&dy?Math.SQRT2:1));
   }
 }
 const list=[],gaps=[];let disconnected=0;
 for(let i=0;i<area;i++)if(!wet[i]){if(Number.isFinite(d[i]))list.push(i);else disconnected++}
 list.sort((a,b)=>d[b]-d[a]);
 for(const i of list){
   const [x,y]=metres(i);
   if(gaps.some(g=>Math.hypot(g.x-x,g.z-y)<200))continue;
   const [u,v]=xy(i);
   const closest=anchors.map(([a,b],k)=>[Math.hypot(u-a,v-b),k]).sort((a,b)=>a[0]-b[0])[0];
   gaps.push({near:titles[closest[1]],x,z:y,metres:Math.round(d[i]),seconds:Math.round(d[i]/4)});
   if(gaps.length===10)break;
 }
 assert.ok(list.length>0&&off<sources.length&&gaps.length===10);
 if(process.argv.includes('--preview')){
   const folder=path.join(__dirname,'../../Builds/Atlas47');
   fs.mkdirSync(folder,{recursive:true});
   const pixels=Buffer.alloc(3*area);
   for(let i=0;i<area;i++){
     const color=wet[i]?[51,98,133]:!Number.isFinite(d[i])?[90,55,90]:
       d[i]>360?[152,43,48]:d[i]>200?[222,115,55]:d[i]>120?[236,193,113]:
       d[i]>60?[151,178,132]:[57,115,95];
     pixels.set(color,i*3);
   }
   fs.writeFileSync(path.join(folder,'distance'+size+'.ppm'),
     Buffer.concat([Buffer.from('P6\n'+n+' '+n+'\n255\n'),pixels]));
 }
 return {size,step,targets:sources.length,wetTargets:off,disconnectedCells:disconnected,
   median:Math.round(d[list[Math.floor(list.length*.5)]]),p95:Math.round(d[list[Math.floor(list.length*.05)]]),
   over200percent:+(100*list.filter(i=>d[i]>200).length/list.length).toFixed(2),gaps};
}
new Function('document','location','audit','let streams;'+script.replace('let tributaries=','let tributaries=streams=')+`
terrain=()=>{for(let i=0;i<65536+32000*4;i++)rand()};
const result=[];
for(const k of [2000,3000]){
 build(k);result.push(audit({size:k,items,water,bridges:collection['Міст'].map(p=>[p.x,p.y]),titles,anchors,tributaries:streams}));
}
console.log(JSON.stringify(result,null,2));
`)(document,{search:''},audit);
